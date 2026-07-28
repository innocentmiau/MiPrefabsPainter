using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MiPrefabsPainter.Surfaces
{
    // FindObjectsByType walks the whole scene, and the mesh fallback needs the
    // list on every cursor move and on every scatter sample. Scanning once and
    // then keeping it current turns that into a list read.
    //
    // Painting changes the hierarchy on every dab, so rescanning on every change
    // notification would cost more than the cache saves. Instead the notification
    // is held back for the duration of a stroke, during which newly painted
    // meshes are appended directly, and the rescan happens once when the stroke
    // ends.
    [InitializeOnLoad]
    public static class SceneMeshIndex
    {

        private static readonly List<MeshFilter> _meshFilters = new List<MeshFilter>();
        private static readonly List<MeshFilter> _registered = new List<MeshFilter>();
        private static readonly List<Collider> _colliders = new List<Collider>();

        private static bool _dirty = true;
        private static bool _batching;
        private static bool _missedChange;

        static SceneMeshIndex()
        {
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
        }

        public static void Invalidate() => _dirty = true;

        public static void BeginBatch() => _batching = true;

        public static void EndBatch()
        {
            _batching = false;

            if (!_missedChange) return;

            _missedChange = false;
            _dirty = true;
        }

        // Keeps a freshly painted object usable as a surface straight away, which
        // matters when stacking props on top of each other during one stroke.
        public static void Register(GameObject instance)
        {
            if (_dirty || !instance) return;

            instance.GetComponentsInChildren(_registered);

            foreach (MeshFilter candidate in _registered)
                Add(candidate);
        }

        public static List<MeshFilter> Get()
        {
            if (!_dirty) return _meshFilters;

            _meshFilters.Clear();

            foreach (MeshFilter candidate in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                Add(candidate);

            _dirty = false;

            return _meshFilters;
        }

        private static void Add(MeshFilter meshFilter)
        {
            if (NeedsFallback(meshFilter))
                _meshFilters.Add(meshFilter);
        }

        // The fallback exists for geometry physics cannot see. A mesh that carries a
        // collider has already had its chance in the collider pass, so walking its
        // triangles again is work that cannot change the answer.
        //
        // It is not a small saving. The fallback only runs on rays that hit nothing,
        // which is exactly what a brush hanging over an edge produces by the hundred,
        // and every one of those rays used to walk every prefab ever painted into the
        // scene. Unity's own Cube comes with a box collider, so a few hundred painted
        // cubes were a few hundred meshes swept per missed ray, for nothing.
        //
        // Triggers and disabled colliders do not count. Physics ignores those, so the
        // geometry behind them really is invisible without this.
        private static bool NeedsFallback(MeshFilter meshFilter)
        {
            if (!meshFilter || !meshFilter.sharedMesh) return false;

            meshFilter.GetComponents(_colliders);

            foreach (Collider candidate in _colliders)
            {
                if (candidate.enabled && !candidate.isTrigger) return false;
            }

            return true;
        }

        private static void OnHierarchyChanged()
        {
            if (_batching)
            {
                _missedChange = true;
                return;
            }

            _dirty = true;
        }
    }
}
