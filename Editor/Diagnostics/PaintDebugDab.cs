using UnityEngine;

namespace MiPrefabsPainter.Diagnostics
{
    // One click or drag step, as the recorder saw it. The three counts are the
    // whole of the filling decision: what the area should hold, what it was found
    // to already hold, and what that left to place.
    public readonly struct PaintDebugDab
    {

        private readonly Vector3 _center;
        private readonly float _radius;
        private readonly int _target;
        private readonly int _existing;
        private readonly int _requested;

        public Vector3 Center => _center;
        public float Radius => _radius;
        public int Target => _target;
        public int Existing => _existing;
        public int Requested => _requested;

        public PaintDebugDab(Vector3 center, float radius, int target, int existing, int requested)
        {
            _center = center;
            _radius = radius;
            _target = target;
            _existing = existing;
            _requested = requested;
        }
    }
}
