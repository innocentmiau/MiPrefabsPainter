using UnityEngine;

namespace MiPrefabsPainter.Surfaces
{
    // Raycasts raw MeshFilter geometry for surfaces that have no collider.
    // Meshes need Read/Write enabled in their import settings to be hit.
    public static class MeshFallbackRaycaster
    {

        public static bool TryRaycast(Ray ray, float maxDistance, LayerMask layerMask, out SurfaceHit hit)
        {
            hit = SurfaceHit.None;
            float bestDistance = float.MaxValue;
            bool found = false;

            foreach (MeshFilter meshFilter in SceneMeshIndex.Get())
            {
                // The list outlives individual objects, so entries can still be
                // present after the object behind them was destroyed.
                if (!meshFilter) continue;
                if ((layerMask.value & (1 << meshFilter.gameObject.layer)) == 0) continue;
                if (!TryRaycastMeshFilter(meshFilter, ray, bestDistance, out SurfaceHit candidate, out float distance)) continue;
                if (distance > maxDistance) continue;

                bestDistance = distance;
                hit = candidate;
                found = true;
            }

            return found;
        }

        private static bool TryRaycastMeshFilter(MeshFilter meshFilter, Ray ray, float bestDistance, out SurfaceHit hit, out float hitDistance)
        {
            hit = SurfaceHit.None;
            hitDistance = 0f;

            Mesh mesh = meshFilter.sharedMesh;
            if (!mesh) return false;

            Transform meshTransform = meshFilter.transform;
            Vector3 localOrigin = meshTransform.InverseTransformPoint(ray.origin);
            Vector3 localDirection = meshTransform.InverseTransformDirection(ray.direction);

            // Bounds first. Reading the geometry copies the whole vertex and index
            // buffer, and most meshes in a scene are nowhere near the ray.
            if (!mesh.bounds.IntersectRay(new Ray(localOrigin, localDirection))) return false;
            if (!MeshGeometryCache.TryGet(mesh, out MeshGeometry geometry)) return false;

            float bestLocal = float.MaxValue;
            Vector3 bestNormal = Vector3.up;
            bool found = false;

            for (int i = 0; i < geometry.Triangles.Length; i += 3)
            {
                Vector3 v0 = geometry.Vertices[geometry.Triangles[i]];
                Vector3 v1 = geometry.Vertices[geometry.Triangles[i + 1]];
                Vector3 v2 = geometry.Vertices[geometry.Triangles[i + 2]];

                if (!TriangleRaycast.Intersect(localOrigin, localDirection, v0, v1, v2, out float distance)) continue;
                if (distance >= bestLocal) continue;

                bestLocal = distance;
                bestNormal = Vector3.Cross(v1 - v0, v2 - v0).normalized;
                found = true;
            }

            if (!found) return false;

            Vector3 point = meshTransform.TransformPoint(localOrigin + localDirection * bestLocal);
            hitDistance = Vector3.Distance(ray.origin, point);

            // A mesh further away than the current best cannot win, and scaled
            // transforms mean local distance is not comparable across meshes.
            if (hitDistance >= bestDistance) return false;

            Vector3 normal = meshTransform.localToWorldMatrix.inverse.transpose.MultiplyVector(bestNormal).normalized;

            // Back faces come back pointing away from the viewer, flip them so the
            // painted prefab always stands on the side the ray came from.
            if (Vector3.Dot(normal, ray.direction) > 0f)
                normal = -normal;

            hit = new SurfaceHit(point, normal, meshTransform);
            return true;
        }
    }
}
