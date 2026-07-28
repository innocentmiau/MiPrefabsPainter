using UnityEngine;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.Sampling
{
    // The space the foliage lattice is laid out in. Everything about the lattice,
    // which cell a point falls in and where a cell's centre is, is worked out in this
    // space and converted back at the end, so aligning the lattice to something
    // other than the world is a change of frame rather than a change to the maths.
    //
    // Rotation and position only, never the root's scale. The cell size is a real
    // world distance derived from a density per square metre, and a scaled frame
    // would quietly make the density mean something else.
    //
    // The default value is the world frame, and it converts by doing nothing, so the
    // common case costs nothing to pass around.
    public readonly struct LatticeFrame
    {

        private readonly Matrix4x4 _toLattice;
        private readonly Matrix4x4 _toWorld;
        private readonly bool _aligned;

        private LatticeFrame(Matrix4x4 toWorld)
        {
            _toWorld = toWorld;
            _toLattice = toWorld.inverse;
            _aligned = true;
        }

        // Falls back to the world frame when there is no Scope Root to align to,
        // rather than refusing to fill. The lattice still works, it is just anchored
        // where it always was.
        public static LatticeFrame Resolve(PrefabPainterSettings settings)
        {
            Transform root = settings.ScopeRoot;

            if (settings.GridAlignment == GridAlignment.WORLD || !root) return default;

            return new LatticeFrame(Matrix4x4.TRS(root.position, root.rotation, Vector3.one));
        }

        public Vector3 ToLattice(Vector3 worldPoint) => _aligned ? _toLattice.MultiplyPoint3x4(worldPoint) : worldPoint;

        public Vector3 ToWorld(Vector3 latticePoint) => _aligned ? _toWorld.MultiplyPoint3x4(latticePoint) : latticePoint;

        // Directions ignore the translation, which is what keeps a normal a normal.
        public Vector3 DirectionToLattice(Vector3 worldDirection) => _aligned ? _toLattice.MultiplyVector(worldDirection) : worldDirection;
    }
}
