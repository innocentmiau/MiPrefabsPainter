using System.Collections.Generic;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Sampling
{
    // Spreads a single cursor hit into the points one brush dab should fill.
    // Each scattered point is re-cast against the surface so instances follow the
    // geometry instead of sitting on the tangent plane of the center hit.
    //
    // What happens to a point with nothing under it is Spawn Only In Meshes' to
    // decide. The brush is a disc in the plane of the face it is aimed at, and
    // nothing says the surface fills that disc: aim near an edge with a brush wider
    // than the mesh and most of it hangs over open space.
    //
    // With the option on, which is the default, such a point produces no sample, so
    // a dab can place fewer instances than the density asks for. That is the honest
    // answer, the ones left out had nowhere to stand.
    public static class BrushSampler
    {

        // How many throws Force Full Density is allowed per instance it is trying to
        // land. A ceiling rather than a promise: a brush aimed so that almost none of
        // it is over the mesh would otherwise spin forever, and every throw is a
        // raycast. Twenty four is enough to reliably fill a brush that is only a
        // twentieth surface, and cheap enough to do on every dab.
        private const int ATTEMPTS_PER_INSTANCE = 24;

        // The caller decides how many points to generate, because the answer differs
        // between an additive dab, a foliage dab filling only what is missing, and a
        // ghost previewing a capped handful of either.
        public static void Sample(SurfaceHit center, PrefabPainterSettings settings, int count, List<SurfaceHit> results)
        {
            results.Clear();
            if (count <= 0) return;

            float radius = settings.BrushRadius;
            if (radius <= 0f)
            {
                results.Add(center);
                return;
            }

            // Any axis that is not parallel to the normal gives a usable tangent frame.
            Vector3 reference = Mathf.Abs(center.Normal.y) > .99f ? Vector3.right : Vector3.up;
            Vector3 tangent = Vector3.Cross(center.Normal, reference).normalized;
            Vector3 bitangent = Vector3.Cross(center.Normal, tangent);
            float resampleHeight = SurfaceProjection.ResolveHeight(radius);

            // One throw per instance normally. With Force Full Density on, keep
            // throwing at the ones that missed until the count is met or the budget
            // runs out, so the part of the brush that is over the mesh gets filled
            // instead of the dab quietly coming back empty.
            int budget = settings.ForceFullDensity ? count * ATTEMPTS_PER_INSTANCE : count;

            for (int attempt = 0; attempt < budget && results.Count < count; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                Vector3 samplePoint = center.Point + tangent * offset.x + bitangent * offset.y;

                if (SurfaceProjection.TryProject(samplePoint, center, settings, resampleHeight, out SurfaceHit hit))
                    results.Add(hit);
            }
        }
    }
}
