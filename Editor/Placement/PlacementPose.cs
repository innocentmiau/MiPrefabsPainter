using UnityEngine;

namespace MiPrefabsPainter.Placement
{
    // Where one instance ends up. Solved once and then either written onto a real
    // transform or fed to the ghost, so both go through the same arithmetic.
    // Position excludes the Sit On Surface offset, because seating depends on
    // geometry the two callers measure differently, and Up is carried along so
    // each can apply its own measurement along the right axis.
    public readonly struct PlacementPose
    {

        private readonly Vector3 _position;
        private readonly Quaternion _rotation;
        private readonly Vector3 _scale;
        private readonly Vector3 _up;

        public Vector3 Position => _position;
        public Quaternion Rotation => _rotation;
        public Vector3 Scale => _scale;
        public Vector3 Up => _up;

        public PlacementPose(Vector3 position, Quaternion rotation, Vector3 scale, Vector3 up)
        {
            _position = position;
            _rotation = rotation;
            _scale = scale;
            _up = up;
        }

        public Matrix4x4 ToMatrix() => Matrix4x4.TRS(_position, _rotation, _scale);

        public Matrix4x4 ToOrientationMatrix() => Matrix4x4.TRS(Vector3.zero, _rotation, _scale);
    }
}
