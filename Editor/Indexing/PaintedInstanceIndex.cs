using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.Indexing
{
    // Everything the painter knows is already in the scene, in a spatial grid.
    // Physics only sees instances that carry a collider, which would leave the
    // eraser, Min Distance and foliage filling blind to everything else.
    //
    // A Scope Root turns the rescan from a walk over every transform in the scene
    // into a walk over one declared subtree, which is what makes rescanning cheap
    // enough to simply do rather than avoid.
    [InitializeOnLoad]
    public static class PaintedInstanceIndex
    {

        // How far the ideal cell size may drift from the one the grid was built with
        // before it is worth rebuilding. A factor of two either way: past that a
        // query is either sweeping several times the cells it needs or finding the
        // whole neighbourhood in one bucket.
        private const float MAX_CELL_SIZE_DRIFT = 2f;

        private static readonly SpatialHashGrid _grid = new SpatialHashGrid();
        private static readonly List<PaintedInstance> _query = new List<PaintedInstance>();
        private static readonly List<Transform> _scan = new List<Transform>();
        private static readonly List<GameObject> _selected = new List<GameObject>();

        private static bool _dirty = true;
        private static Transform _builtRoot;
        private static float _builtCellSize;

        static PaintedInstanceIndex()
        {
            EditorSceneManager.sceneOpened += (scene, mode) => Invalidate();
            Undo.undoRedoPerformed += Invalidate;
        }

        // Bumped by anything that changes what the index would answer. Callers that
        // cache a result derived from the index hold on to the version it came from
        // and recompute when it moves, which is cheaper than every one of them
        // subscribing to every event that could matter.
        public static int Version { get; private set; }

        public static void Invalidate()
        {
            _dirty = true;
            Version++;
        }

        // Instances were destroyed. There is no rescan to do, the grid drops dead
        // entries as it meets them, but anything caching an answer from the index
        // needs to know the answer moved.
        public static void NotifyRemoved() => Version++;

        public static void Register(Transform instance)
        {
            // A pending rescan will pick this up on its own, adding it now would
            // only risk a duplicate entry.
            if (_dirty || !instance) return;

            _grid.Add(new PaintedInstance(instance, PrefabUtility.GetCorrespondingObjectFromOriginalSource(instance.gameObject)));
            Version++;
        }

        public static bool AnyWithin(Vector3 point, float radius, PrefabPainterSettings settings)
        {
            if (radius <= 0f) return false;

            Gather(point, radius, settings);
            return _query.Count > 0;
        }

        public static void CollectWithin(Vector3 point, float radius, PrefabPainterSettings settings, HashSet<GameObject> results)
        {
            if (radius <= 0f) return;

            Gather(point, radius, settings);

            foreach (PaintedInstance entry in _query)
                results.Add(entry.Instance.gameObject);
        }

        // The instances of the prefabs currently being painted that already stand
        // inside the brush. Filling subtracts this count from its target, and the
        // eraser thins this set back down to its own.
        public static void CollectSelectedWithin(Vector3 point, float radius, PrefabPainterSettings settings, List<GameObject> results)
        {
            results.Clear();
            if (radius <= 0f) return;

            Gather(point, radius, settings);
            PrefabPalette palette = settings.ActivePalette;

            foreach (PaintedInstance entry in _query)
            {
                if (entry.Source && palette.IsSelected(entry.Source))
                    results.Add(entry.Instance.gameObject);
            }
        }

        public static int CountSelectedWithin(Vector3 point, float radius, PrefabPainterSettings settings)
        {
            CollectSelectedWithin(point, radius, settings, _selected);
            return _selected.Count;
        }

        private static void Gather(Vector3 point, float radius, PrefabPainterSettings settings)
        {
            EnsureBuilt(settings);

            _query.Clear();
            _grid.CollectWithin(point, radius, _query);
        }

        // Dead entries are dropped by the queries that meet them, which leaves the
        // ones under ground the brush never came back to. Called when a stroke ends:
        // nothing is waiting on the result there, and it is the point at which a
        // burst of erasing has just finished making entries dead.
        public static void Compact()
        {
            // A pending rescan throws the whole grid away and rebuilds it, so there
            // is nothing here worth tidying first.
            if (_dirty) return;

            if (_grid.Compact() > 0)
                Version++;
        }

        private static void EnsureBuilt(PrefabPainterSettings settings)
        {
            Transform root = settings.ScopeRoot;
            float cellSize = ResolveCellSize(settings);

            // Nothing pushes the scope root at us when it changes, this is where the
            // change is noticed. A different subtree has to mean a rebuild: what is
            // in the grid is whatever the old subtree held.
            if (root != _builtRoot) Invalidate();

            // Likewise the cell size, which is only ever as good as the brush radius
            // it was chosen for. Sized to a small brush and then queried by a large
            // one, every query sweeps hundreds of cells to find what a rebuild would
            // put in a handful.
            if (Drifted(cellSize)) Invalidate();

            if (!_dirty) return;

            _grid.SetCellSize(cellSize);
            _grid.Clear();

            CollectCandidates(root);

            foreach (Transform candidate in _scan)
                Index(candidate, settings);

            _scan.Clear();
            _builtRoot = root;
            _builtCellSize = cellSize;
            _dirty = false;
        }

        // Cells about the size of the queries they serve. Both the brush radius and
        // the minimum distance ask questions of the grid, so it is sized to whichever
        // of them reaches further.
        private static float ResolveCellSize(PrefabPainterSettings settings) =>
            Mathf.Max(SpatialHashGrid.MIN_CELL_SIZE, settings.BrushRadius, settings.MinDistance);

        private static bool Drifted(float cellSize)
        {
            // Nothing built yet, so there is nothing to have drifted from. The build
            // that follows is what sets the baseline.
            if (_builtCellSize <= 0f) return false;

            float ratio = cellSize / _builtCellSize;

            return ratio > MAX_CELL_SIZE_DRIFT || ratio < 1f / MAX_CELL_SIZE_DRIFT;
        }

        // A declared Scope Root keeps the walk to the subtree that actually holds
        // painted content. Without one there is nothing to do but sweep the scene.
        private static void CollectCandidates(Transform root)
        {
            _scan.Clear();

            if (root)
            {
                root.GetComponentsInChildren(true, _scan);
                return;
            }

            _scan.AddRange(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        }

        private static void Index(Transform candidate, PrefabPainterSettings settings)
        {
            GameObject root = PaintedInstanceLookup.GetRoot(candidate.gameObject, settings, true);

            // Every child of an instance resolves to the same root, only the root
            // itself should end up in the grid.
            if (!root || root.transform != candidate) return;

            _grid.Add(new PaintedInstance(candidate, PrefabUtility.GetCorrespondingObjectFromOriginalSource(root)));
        }
    }
}
