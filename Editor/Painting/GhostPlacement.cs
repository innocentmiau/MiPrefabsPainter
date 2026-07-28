using UnityEngine;

namespace MiPrefabsPainter.Painting
{
    // One mesh of one resolved ghost, with the finished world matrix to draw it at.
    // Flat rather than nested per prefab: sampling, raycasting, solving the pose and
    // multiplying out the piece matrices all happen while the dab is being resolved,
    // so the repaint that follows is a bare walk over this list.
    public readonly struct GhostPlacement
    {

        private readonly Mesh _mesh;
        private readonly Matrix4x4 _matrix;

        public Mesh Mesh => _mesh;
        public Matrix4x4 Matrix => _matrix;

        public GhostPlacement(Mesh mesh, Matrix4x4 matrix)
        {
            _mesh = mesh;
            _matrix = matrix;
        }
    }
}
