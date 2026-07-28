using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Placement
{
    // Decides whether a candidate point is allowed to receive an instance, before
    // anything is instantiated. Two rules: the face has to be within the slope
    // range, and nothing already painted may sit closer than the spacing.
    //
    // Density cannot do the second job. A density is an average over the whole
    // brush, so a brush lying half over full ground and half over empty ground
    // still reports a shortfall, and the points it scatters to make that up land
    // on both halves. Spacing is the only thing keeping the ones over the full
    // half from landing on top of what is already there.
    public static class PlacementFilter
    {

        public static bool Accepts(SurfaceHit hit, PrefabPainterSettings settings, PlacementRegistry registry) =>
            Evaluate(hit, settings, registry) == PlacementOutcome.ALLOWED;

        public static PlacementOutcome Evaluate(SurfaceHit hit, PrefabPainterSettings settings, PlacementRegistry registry)
        {
            if (!PassesSlope(hit, settings)) return PlacementOutcome.BLOCKED_SLOPE;

            float spacing = settings.EffectiveMinDistance;

            if (registry.IsTooClose(hit.Point, spacing)) return PlacementOutcome.BLOCKED_STROKE_NEIGHBOUR;
            if (PaintedInstanceLookup.AnyWithin(hit.Point, spacing, settings)) return PlacementOutcome.BLOCKED_SCENE_NEIGHBOUR;

            return PlacementOutcome.ALLOWED;
        }

        // Angle between world up and the face: 0 is a floor, 90 is a wall, 180 is
        // a ceiling. Everything outside the configured band is skipped.
        public static bool PassesSlope(SurfaceHit hit, PrefabPainterSettings settings)
        {
            float angle = Vector3.Angle(Vector3.up, hit.Normal);
            return angle >= settings.MinSlope && angle <= settings.MaxSlope;
        }
    }
}
