using UnityEngine;

namespace MiPrefabsPainter.Surfaces
{
    // One sample of a surface, the world point the ray touched and the normal of
    // the face it touched. Every placement is driven from this pair.
    public readonly struct SurfaceHit
    {

        private readonly Vector3 _point;
        private readonly Vector3 _normal;
        private readonly Transform _transform;

        public Vector3 Point => _point;
        public Vector3 Normal => _normal;
        public Transform Transform => _transform;

        public SurfaceHit(Vector3 point, Vector3 normal, Transform transform)
        {
            _point = point;
            _normal = normal;
            _transform = transform;
        }

        public static SurfaceHit None => new SurfaceHit(Vector3.zero, Vector3.up, null);
    }
}
