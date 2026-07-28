using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Sampling;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Placement
{
    // Removes painted instances under the brush. Only whole prefab roots are ever
    // destroyed, and by default only prefabs that are in the palette, so sweeping
    // the eraser across the floor cannot delete the floor.
    //
    // While foliage filling is on the eraser thins instead of clearing: it takes a
    // patch down to the erase density and leaves the rest standing, which is the
    // counterpart of filling up to the paint density.
    public static class PrefabEraser
    {

        public const string UNDO_LABEL = "Erase Prefab";

        private static readonly HashSet<GameObject> _roots = new HashSet<GameObject>();
        private static readonly List<GameObject> _candidates = new List<GameObject>();
        private static readonly Dictionary<Vector2Int, List<GameObject>> _byCell = new Dictionary<Vector2Int, List<GameObject>>();
        private static readonly List<Vector2Int> _cellOrder = new List<Vector2Int>();

        // Sorted rather than left in the order the index happened to return, so the
        // stride below walks the patch in a straight line across it and thins evenly.
        // Qualified: a bare using System here would make Random ambiguous with
        // UnityEngine.Random, which the random thinning below uses.
        private static readonly System.Comparison<Vector2Int> CELL_ORDER =
            (left, right) => left.x != right.x ? left.x.CompareTo(right.x) : left.y.CompareTo(right.y);

        public static int Erase(SurfaceHit hit, PrefabPainterSettings settings)
        {
            int erased = settings.FoliageFill && settings.BrushRadius > 0f ? Thin(hit, settings) : Clear(hit, settings);

            // The ground under the brush is not what it was, so anything holding an
            // answer derived from the index has to hear about it. The preview is the
            // one that shows: erase under a still cursor and the ghosts have to
            // reappear in the cells that were just emptied.
            if (erased > 0) PaintedInstanceIndex.NotifyRemoved();

            return erased;
        }

        private static int Clear(SurfaceHit hit, PrefabPainterSettings settings)
        {
            PaintedRootCollector.Collect(hit, settings, settings.EraseOnlyPalettePrefabs, _roots);

            foreach (GameObject root in _roots)
                Undo.DestroyObjectImmediate(root);

            int erased = _roots.Count;
            _roots.Clear();
            return erased;
        }

        // Thinning acts on the selected prefabs only, the same accounting filling
        // uses, so taking a patch of grass down does not pull up the rocks that
        // share the ground with it.
        private static int Thin(SurfaceHit hit, PrefabPainterSettings settings)
        {
            PaintedInstanceIndex.CollectSelectedWithin(hit.Point, settings.BrushRadius, settings, _candidates);

            int remove = Mathf.Min(FoliageBudget.ResolveErase(hit, settings), _candidates.Count);
            if (remove <= 0) return 0;

            int removed = settings.FoliageLatticeErase ? RemoveByCell(hit, settings, remove) : RemoveRandom(remove);

            _candidates.Clear();
            return removed;
        }

        // Thinning by cell rather than by dice, so what is left standing is one
        // instance per lattice cell. That is the shape filling expects to find, so a
        // patch can be thinned and filled again and land back on the same cells.
        // Random thinning leaves survivors wherever they fell, and refilling then
        // works around them, which is what makes a patch drift over a few passes.
        private static int RemoveByCell(SurfaceHit hit, PrefabPainterSettings settings, int remove)
        {
            GroupByCell(hit, settings);

            // Extras first. A cell is meant to hold one instance, so anything beyond
            // the first in a cell is the overlap that caused the drift in the first
            // place, and it is the least useful thing standing there.
            int removed = RemoveExtras(remove);

            // Still too many, so whole cells have to go. Strided across the sorted
            // cells so the patch comes out evenly sparser rather than with a bite
            // taken out of one side.
            if (removed < remove)
                removed += RemoveWholeCells(remove - removed);

            _byCell.Clear();
            _cellOrder.Clear();
            return removed;
        }

        private static void GroupByCell(SurfaceHit hit, PrefabPainterSettings settings)
        {
            _byCell.Clear();
            _cellOrder.Clear();

            float cellSize = settings.FoliageCellSize;
            LatticeFrame frame = LatticeFrame.Resolve(settings);
            FoliageGrid.ResolveAxes(frame.DirectionToLattice(hit.Normal), out int axisA, out int axisB, out int axisUp);

            foreach (GameObject candidate in _candidates)
            {
                if (!candidate) continue;

                Vector3 position = frame.ToLattice(candidate.transform.position);
                Vector2Int cell = new Vector2Int(FoliageGrid.CellIndex(position[axisA], cellSize), FoliageGrid.CellIndex(position[axisB], cellSize));

                if (!_byCell.TryGetValue(cell, out List<GameObject> occupants))
                {
                    occupants = new List<GameObject>();
                    _byCell[cell] = occupants;
                    _cellOrder.Add(cell);
                }

                occupants.Add(candidate);
            }

            _cellOrder.Sort(CELL_ORDER);
        }

        private static int RemoveExtras(int remove)
        {
            int removed = 0;

            foreach (Vector2Int cell in _cellOrder)
            {
                List<GameObject> occupants = _byCell[cell];

                while (occupants.Count > 1 && removed < remove)
                {
                    Destroy(occupants[occupants.Count - 1]);
                    occupants.RemoveAt(occupants.Count - 1);
                    removed++;
                }

                if (removed >= remove) break;
            }

            return removed;
        }

        private static int RemoveWholeCells(int remove)
        {
            int stride = Mathf.Max(1, _cellOrder.Count / remove);
            int removed = 0;

            for (int i = 0; i < _cellOrder.Count && removed < remove; i += stride)
            {
                List<GameObject> occupants = _byCell[_cellOrder[i]];

                if (occupants.Count == 0) continue;

                Destroy(occupants[0]);
                occupants.Clear();
                removed++;
            }

            // A stride wide enough to skip past what was asked for leaves a shortfall,
            // so the cells it stepped over are swept in order to make it up.
            for (int i = 0; i < _cellOrder.Count && removed < remove; i++)
            {
                List<GameObject> occupants = _byCell[_cellOrder[i]];

                if (occupants.Count == 0) continue;

                Destroy(occupants[0]);
                occupants.Clear();
                removed++;
            }

            return removed;
        }

        private static void Destroy(GameObject instance)
        {
            if (!instance) return;

            Undo.DestroyObjectImmediate(instance);
        }

        // Chosen at random across the brush rather than from the middle outwards.
        // Thinning should read as a patch getting sparser, not as a hole being
        // bored through the centre of it.
        private static int RemoveRandom(int remove)
        {
            for (int i = 0; i < remove; i++)
            {
                int pick = Random.Range(i, _candidates.Count);
                GameObject chosen = _candidates[pick];

                _candidates[pick] = _candidates[i];
                _candidates[i] = chosen;

                Destroy(chosen);
            }

            return remove;
        }
    }
}
