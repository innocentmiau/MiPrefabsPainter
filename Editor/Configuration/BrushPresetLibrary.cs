using System.Collections.Generic;
using UnityEngine;

namespace MiPrefabsPainter.Configuration
{
    // The presets on offer: two that ship with the tool and whatever the project has
    // saved on top of them.
    //
    // The two built in ones are the answer to "which of these options do I actually
    // need to touch". Basic is the brush for placing props by hand, Foliage is the
    // brush for covering ground, and the difference between them is a dozen options
    // spread over four sections, which is precisely why picking one from a list
    // beats setting them one at a time.
    public static class BrushPresetLibrary
    {

        public const string BASIC_NAME = "Basic Brush";
        public const string FOLIAGE_NAME = "Foliage Brush";

        // The two that ship are fixed, so they are built once. Nothing writes to a
        // preset except the save path, which only ever touches the user's own.
        private static readonly BrushPreset BASIC = BuildBasic();
        private static readonly BrushPreset FOLIAGE = BuildFoliage();

        private static readonly List<BrushPreset> _lookup = new List<BrushPreset>();

        // Fills a list the caller owns rather than handing back a shared one. Two
        // callers holding what they think are two lists, and finding they hold the
        // same one, is the kind of bug that only shows up once there are presets in
        // it.
        public static void Resolve(PrefabPainterSettings settings, List<BrushPreset> results)
        {
            results.Clear();
            results.Add(BASIC);
            results.Add(FOLIAGE);

            foreach (BrushPreset saved in settings.UserPresets)
                results.Add(saved);
        }

        // The name the brush currently answers to, or empty when it matches nothing.
        // Worked out by comparison rather than remembered, so editing an option puts
        // it back to nothing on its own.
        public static string ResolveActiveName(PrefabPainterSettings settings)
        {
            Resolve(settings, _lookup);

            foreach (BrushPreset candidate in _lookup)
            {
                if (candidate.Matches(settings)) return candidate.Name;
            }

            return string.Empty;
        }

        public static bool IsBuiltIn(string name) => name == BASIC_NAME || name == FOLIAGE_NAME;

        // One instance at a time, placed where the cursor is. No filling and no
        // lattice, so a click puts down exactly what the cursor is over.
        private static BrushPreset BuildBasic()
        {
            BrushPreset preset = new BrushPreset(BASIC_NAME, true);

            preset.ApplyValues(
                sitOnSurface: true, surfaceOffset: 0f, minSlope: 0f, maxSlope: 180f,
                alignToNormal: true, normalBlend: 1f, yaw: YawMode.RANDOM, yawOffset: 0f, maxTilt: 0f,
                randomizeScale: false, uniformScale: true, minScale: Vector3.one, maxScale: Vector3.one,
                density: 1, minDistance: 0f, pickOrder: PrefabPickOrder.RANDOM, onDrag: true,
                maxPerStroke: 500, spacing: 1f, erasePaletteOnly: true,
                fill: false, fillDensity: 2f, eraseDensity: 0f, autoSpacing: true, jitter: .75f,
                alignment: GridAlignment.WORLD, latticeErase: false);

            return preset;
        }

        // Ground cover. Fills to a density rather than adding on every click, seats
        // instances on the surface, varies their scale and lean so a patch does not
        // read as machine placed, and thins on the lattice so it can be filled again
        // without drifting. Held to slopes under fifty degrees, since grass on a
        // cliff face is rarely what is wanted.
        private static BrushPreset BuildFoliage()
        {
            BrushPreset preset = new BrushPreset(FOLIAGE_NAME, true);

            preset.ApplyValues(
                sitOnSurface: true, surfaceOffset: 0f, minSlope: 0f, maxSlope: 50f,
                alignToNormal: true, normalBlend: .5f, yaw: YawMode.RANDOM, yawOffset: 0f, maxTilt: 4f,
                randomizeScale: true, uniformScale: true, minScale: Vector3.one * .85f, maxScale: Vector3.one * 1.15f,
                density: 1, minDistance: 0f, pickOrder: PrefabPickOrder.RANDOM, onDrag: true,
                maxPerStroke: 2000, spacing: .5f, erasePaletteOnly: true,
                fill: true, fillDensity: 2f, eraseDensity: 0f, autoSpacing: true, jitter: .75f,
                alignment: GridAlignment.WORLD, latticeErase: true);

            return preset;
        }
    }
}
