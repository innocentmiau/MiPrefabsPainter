using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MiPrefabsPainter.Surfaces
{
    // Reading mesh.vertices / mesh.triangles allocates a fresh array every call,
    // so each mesh is read once and kept until the scene or the assets change.
    [InitializeOnLoad]
    public static class MeshGeometryCache
    {

        private static readonly Dictionary<Mesh, MeshGeometry> _entries = new Dictionary<Mesh, MeshGeometry>();

        public static int UnreadableMeshCount { get; private set; }

        static MeshGeometryCache()
        {
            // Only a reimported or deleted asset can make cached geometry stale.
            // Hierarchy changes must not clear it, painting fires those constantly.
            EditorApplication.projectChanged += Clear;
        }

        public static void Clear()
        {
            _entries.Clear();
            UnreadableMeshCount = 0;
        }

        public static bool TryGet(Mesh mesh, out MeshGeometry geometry)
        {
            geometry = null;
            if (!mesh) return false;

            if (_entries.TryGetValue(mesh, out geometry)) return true;

            if (!mesh.isReadable)
            {
                UnreadableMeshCount++;
                return false;
            }

            geometry = new MeshGeometry(mesh);
            _entries[mesh] = geometry;
            return true;
        }
    }
}
