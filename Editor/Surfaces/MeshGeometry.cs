using UnityEngine;

namespace MiPrefabsPainter.Surfaces
{
    // Flattened copy of a mesh, so the triangle raycaster never touches the
    // Mesh API once the geometry has been read.
    public class MeshGeometry
    {

        private readonly Vector3[] _vertices;
        private readonly int[] _triangles;

        public Vector3[] Vertices => _vertices;
        public int[] Triangles => _triangles;

        public MeshGeometry(Mesh mesh)
        {
            _vertices = mesh.vertices;
            _triangles = mesh.triangles;
        }
    }
}
