using UnityEngine;

namespace MiPrefabsPainter.Surfaces
{
    // Finds the surface under a ray. Colliders are tried first because they are
    // cheap and exact, raw mesh geometry is only walked when nothing was hit.
    public static class SurfaceRaycaster
    {

        public static bool TryRaycast(Ray ray, float maxDistance, LayerMask layerMask, bool useMeshFallback, out SurfaceHit hit)
        {
            ray.direction = ray.direction.normalized;

            if (TryRaycastColliders(ray, maxDistance, layerMask, out hit)) return true;
            if (!useMeshFallback) return false;

            return MeshFallbackRaycaster.TryRaycast(ray, maxDistance, layerMask, out hit);
        }

        private static bool TryRaycastColliders(Ray ray, float maxDistance, LayerMask layerMask, out SurfaceHit hit)
        {
            hit = SurfaceHit.None;

            if (!Physics.Raycast(ray, out RaycastHit physicsHit, maxDistance, layerMask, QueryTriggerInteraction.Ignore)) return false;

            hit = new SurfaceHit(physicsHit.point, physicsHit.normal, physicsHit.transform);
            return true;
        }
    }
}
