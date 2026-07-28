using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Sampling
{
    // How many instances one dab should add. Additive painting answers with the
    // brush density every time, which is why clicking twice on the same spot
    // doubles up. Foliage filling answers with what is missing.
    //
    // The target is a real density, instances per square metre, so resizing the
    // brush covers more ground at the same spacing rather than packing tighter.
    // Counting only the prefabs currently selected keeps a patch of grass from
    // being considered full because rocks were painted there earlier.
    public static class FoliageBudget
    {

        public static int Resolve(SurfaceHit hit, PrefabPainterSettings settings)
        {
            if (!settings.FoliageFill) return settings.BrushDensity;

            // Density over an area is meaningless without an area to spread it on.
            if (settings.BrushRadius <= 0f) return 0;

            int target = TargetCount(settings);
            int existing = PaintedInstanceIndex.CountSelectedWithin(hit.Point, settings.BrushRadius, settings);

            return Mathf.Max(0, target - existing);
        }

        // How many instances a dab of the eraser should leave standing. Zero clears
        // the brush, anything above it thins the patch down to that density.
        public static int ResolveErase(SurfaceHit hit, PrefabPainterSettings settings)
        {
            int keep = EraseTargetCount(settings);
            int existing = PaintedInstanceIndex.CountSelectedWithin(hit.Point, settings.BrushRadius, settings);

            return Mathf.Max(0, existing - keep);
        }

        public static int TargetCount(PrefabPainterSettings settings) => CountFor(settings.FoliageDensity, settings.BrushRadius);

        public static int EraseTargetCount(PrefabPainterSettings settings) => CountFor(settings.FoliageEraseDensity, settings.BrushRadius);

        private static int CountFor(float density, float radius) => Mathf.RoundToInt(density * Mathf.PI * radius * radius);
    }
}
