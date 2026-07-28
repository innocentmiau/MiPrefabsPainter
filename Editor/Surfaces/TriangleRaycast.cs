using UnityEngine;

namespace MiPrefabsPainter.Surfaces
{
    // Moller-Trumbore ray / triangle intersection, used by the mesh fallback when
    // the surface under the cursor has no collider.
    public static class TriangleRaycast
    {

        private const float EPSILON = 1e-6f;

        public static bool Intersect(Vector3 origin, Vector3 direction, Vector3 v0, Vector3 v1, Vector3 v2, out float distance)
        {
            distance = 0f;

            Vector3 edge1 = v1 - v0;
            Vector3 edge2 = v2 - v0;
            Vector3 h = Vector3.Cross(direction, edge2);
            float determinant = Vector3.Dot(edge1, h);

            if (determinant > -EPSILON && determinant < EPSILON) return false;

            float inverseDeterminant = 1f / determinant;
            Vector3 s = origin - v0;
            float u = inverseDeterminant * Vector3.Dot(s, h);

            if (u < 0f || u > 1f) return false;

            Vector3 q = Vector3.Cross(s, edge1);
            float v = inverseDeterminant * Vector3.Dot(direction, q);

            if (v < 0f || u + v > 1f) return false;

            distance = inverseDeterminant * Vector3.Dot(edge2, q);
            return distance > EPSILON;
        }
    }
}
