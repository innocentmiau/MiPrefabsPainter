using UnityEngine;

namespace MiPrefabsPainter.Painting
{
    // One renderable piece of a prefab, with where it sits relative to the prefab
    // root. Gathered once per prefab so the ghost does not walk a hierarchy on
    // every repaint.
    public readonly struct GhostMesh
    {

        private readonly Mesh _mesh;
        private readonly Matrix4x4 _rootToPiece;

        public Mesh Mesh => _mesh;
        public Matrix4x4 RootToPiece => _rootToPiece;

        public GhostMesh(Mesh mesh, Matrix4x4 rootToPiece)
        {
            _mesh = mesh;
            _rootToPiece = rootToPiece;
        }
    }
}
