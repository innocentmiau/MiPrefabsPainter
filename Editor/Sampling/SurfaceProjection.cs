using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Sampling
{
    // Drops a scattered point onto the surface beneath it. Both scatters need this
    // and both used to carry their own copy of it, which is exactly how they came to
    // disagree about the one case that matters: what to do when there is nothing
    // under the point at all. The lattice skipped it, the uniform scatter placed the
    // instance on the tangent plane anyway, and that is how prefabs ended up standing
    // in mid air past the edge of the ground.
    public static class SurfaceProjection
    {

        private const float MIN_HEIGHT = 2f;

        // Cast from far enough above that the ray starts clear of anything the brush
        // is sitting on, and never so short that a wide brush over a tall rise misses
        // the top of it.
        public static float ResolveHeight(float radius) => Mathf.Max(MIN_HEIGHT, radius * 2f);

        public static bool TryProject(Vector3 point, SurfaceHit center, PrefabPainterSettings settings, float height, out SurfaceHit hit)
        {
            if (TryProjectOnSurface(point, center, settings, height, out hit)) return true;

            // Nothing under the point. Refusing is the default and the reason the
            // option exists, but a brush deliberately laying instances out on the
            // plane of the face, over a gap or off an edge, is a real thing to want.
            if (settings.SpawnOnlyInMeshes) return false;

            hit = new SurfaceHit(point, center.Normal, center.Transform);
            return true;
        }

        // Was there really a surface there. Asked by anything that has to know the
        // difference rather than just wanting a point back, which is why it is
        // separate from the question Spawn Only In Meshes answers.
        public static bool TryProjectOnSurface(Vector3 point, SurfaceHit center, PrefabPainterSettings settings, float height, out SurfaceHit hit)
        {
            Ray ray = new Ray(point + center.Normal * height, -center.Normal);

            return SurfaceRaycaster.TryRaycast(ray, height * 2f, settings.PaintLayers, settings.UseMeshFallback, out hit);
        }
    }
}
