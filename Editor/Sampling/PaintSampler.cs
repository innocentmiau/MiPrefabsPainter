using System.Collections.Generic;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Sampling
{
    // Which scatter a dab uses. Additive painting throws its points anywhere in the
    // brush, which is what you want when placing props by hand. Foliage fills a
    // world anchored lattice instead, one instance per cell, which is what makes a
    // density mean something and what keeps a second pass from piling up.
    public static class PaintSampler
    {

        public static void Sample(SurfaceHit center, PrefabPainterSettings settings, int maxSamples, List<SurfaceHit> results)
        {
            if (UsesGrid(settings))
            {
                FoliageGridSampler.Sample(center, settings, maxSamples, results);
                return;
            }

            BrushSampler.Sample(center, settings, Mathf.Min(settings.BrushDensity, maxSamples), results);
        }

        public static bool UsesGrid(PrefabPainterSettings settings) => settings.FoliageFill && settings.BrushRadius > 0f;
    }
}
