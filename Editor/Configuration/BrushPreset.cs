using System;
using UnityEngine;

namespace MiPrefabsPainter.Configuration
{
    // A whole brush setup under one name. The options that make a brush behave the
    // way it does are spread across four sections, and knowing which of them matter
    // for scattering grass as opposed to placing props is most of what makes the
    // window hard to read. A preset is that knowledge, written down and reloadable.
    //
    // The brush radius is deliberately not part of one. It is the option that gets
    // changed constantly while working, with Shift and the wheel, and a preset that
    // came undone every time the brush was resized would be worthless.
    //
    // Neither are the things that belong to the scene rather than to the brush: the
    // layer mask, the Scope Root, the parent, and the palette itself.
    //
    // Nor anything in the Settings section. Those are preferences about how the tool
    // itself behaves, the preview and the mesh fallback and the fixed seed, and they
    // should hold still while brushes are swapped underneath them. Turning the ghost
    // off because the prefabs are heavy, and having it come back on at the next
    // brush, is not what anybody means by picking a brush.
    [Serializable]
    public class BrushPreset
    {

        [SerializeField] private string name = "Preset";
        [SerializeField] private bool builtIn = false;

        [SerializeField] private bool sitOnSurface;
        [SerializeField] private float surfaceOffset;
        [SerializeField] private float minSlope;
        [SerializeField] private float maxSlope;

        [SerializeField] private bool alignToNormal;
        [SerializeField] private float normalBlend;
        [SerializeField] private YawMode yawMode;
        [SerializeField] private float yawOffset;
        [SerializeField] private float maxTilt;
        [SerializeField] private bool randomizeScale;
        [SerializeField] private bool uniformScale;
        [SerializeField] private Vector3 minScale;
        [SerializeField] private Vector3 maxScale;

        [SerializeField] private int brushDensity;
        [SerializeField] private float minDistance;
        [SerializeField] private PrefabPickOrder pickOrder;
        [SerializeField] private bool continuousStroke;
        [SerializeField] private int maxInstancesPerStroke;
        [SerializeField] private float strokeSpacing;
        [SerializeField] private bool eraseOnlyPalettePrefabs;

        [SerializeField] private bool foliageFill;
        [SerializeField] private float foliageDensity;
        [SerializeField] private float foliageEraseDensity;
        [SerializeField] private bool foliageAutoSpacing;
        [SerializeField] private float foliageJitter;
        [SerializeField] private GridAlignment gridAlignment;
        [SerializeField] private bool foliageLatticeErase;

        public string Name { get => name; set => name = string.IsNullOrWhiteSpace(value) ? "Preset" : value; }
        public bool BuiltIn => builtIn;

        public BrushPreset(string name, bool builtIn)
        {
            this.name = name;
            this.builtIn = builtIn;
        }

        public static BrushPreset Capture(string name, PrefabPainterSettings settings)
        {
            BrushPreset preset = new BrushPreset(name, false);
            preset.ReadFrom(settings);

            return preset;
        }

        // How the built in presets are declared. Long, but every value a preset holds
        // has to come from somewhere, and named arguments at the call site say which
        // option each one is far better than thirty assignments would.
        public void ApplyValues(
            bool sitOnSurface, float surfaceOffset, float minSlope, float maxSlope,
            bool alignToNormal, float normalBlend, YawMode yaw, float yawOffset, float maxTilt,
            bool randomizeScale, bool uniformScale, Vector3 minScale, Vector3 maxScale,
            int density, float minDistance, PrefabPickOrder pickOrder, bool onDrag,
            int maxPerStroke, float spacing, bool erasePaletteOnly,
            bool fill, float fillDensity, float eraseDensity, bool autoSpacing, float jitter,
            GridAlignment alignment, bool latticeErase)
        {
            this.sitOnSurface = sitOnSurface;
            this.surfaceOffset = surfaceOffset;
            this.minSlope = minSlope;
            this.maxSlope = maxSlope;

            this.alignToNormal = alignToNormal;
            this.normalBlend = normalBlend;
            yawMode = yaw;
            this.yawOffset = yawOffset;
            this.maxTilt = maxTilt;
            this.randomizeScale = randomizeScale;
            this.uniformScale = uniformScale;
            this.minScale = minScale;
            this.maxScale = maxScale;

            brushDensity = density;
            this.minDistance = minDistance;
            this.pickOrder = pickOrder;
            continuousStroke = onDrag;
            maxInstancesPerStroke = maxPerStroke;
            strokeSpacing = spacing;
            eraseOnlyPalettePrefabs = erasePaletteOnly;

            foliageFill = fill;
            foliageDensity = fillDensity;
            foliageEraseDensity = eraseDensity;
            foliageAutoSpacing = autoSpacing;
            foliageJitter = jitter;
            gridAlignment = alignment;
            foliageLatticeErase = latticeErase;
        }

        public void ReadFrom(PrefabPainterSettings settings)
        {
            sitOnSurface = settings.SitOnSurface;
            surfaceOffset = settings.SurfaceOffset;
            minSlope = settings.MinSlope;
            maxSlope = settings.MaxSlope;

            alignToNormal = settings.AlignToNormal;
            normalBlend = settings.NormalBlend;
            yawMode = settings.YawMode;
            yawOffset = settings.YawOffset;
            maxTilt = settings.MaxTilt;
            randomizeScale = settings.RandomizeScale;
            uniformScale = settings.UniformScale;
            minScale = settings.MinScale;
            maxScale = settings.MaxScale;

            brushDensity = settings.BrushDensity;
            minDistance = settings.MinDistance;
            pickOrder = settings.PickOrder;
            continuousStroke = settings.ContinuousStroke;
            maxInstancesPerStroke = settings.MaxInstancesPerStroke;
            strokeSpacing = settings.StrokeSpacing;
            eraseOnlyPalettePrefabs = settings.EraseOnlyPalettePrefabs;

            foliageFill = settings.FoliageFill;
            foliageDensity = settings.FoliageDensity;
            foliageEraseDensity = settings.FoliageEraseDensity;
            foliageAutoSpacing = settings.FoliageAutoSpacing;
            foliageJitter = settings.FoliageJitter;
            gridAlignment = settings.GridAlignment;
            foliageLatticeErase = settings.FoliageLatticeErase;
        }

        // Written through the same properties the window writes through, so a preset
        // loaded while a palette carries its own setup lands on that palette, exactly
        // as typing the values in by hand would.
        public void ApplyTo(PrefabPainterSettings settings)
        {
            settings.SitOnSurface = sitOnSurface;
            settings.SurfaceOffset = surfaceOffset;

            // Widened before either end is set, so a range moving wholesale cannot be
            // clamped away by the range it is replacing.
            settings.MinSlope = 0f;
            settings.MaxSlope = maxSlope;
            settings.MinSlope = minSlope;

            settings.AlignToNormal = alignToNormal;
            settings.NormalBlend = normalBlend;
            settings.YawMode = yawMode;
            settings.YawOffset = yawOffset;
            settings.MaxTilt = maxTilt;
            settings.RandomizeScale = randomizeScale;
            settings.UniformScale = uniformScale;

            // Same reason as the slope range: the maximum is floored by the minimum.
            settings.MinScale = Vector3.one * PrefabPainterSettings.MIN_SCALE_FACTOR;
            settings.MaxScale = maxScale;
            settings.MinScale = minScale;

            settings.BrushDensity = brushDensity;
            settings.MinDistance = minDistance;
            settings.PickOrder = pickOrder;
            settings.ContinuousStroke = continuousStroke;
            settings.MaxInstancesPerStroke = maxInstancesPerStroke;
            settings.StrokeSpacing = strokeSpacing;
            settings.EraseOnlyPalettePrefabs = eraseOnlyPalettePrefabs;

            settings.FoliageFill = foliageFill;
            settings.FoliageDensity = foliageDensity;
            settings.FoliageEraseDensity = foliageEraseDensity;
            settings.FoliageAutoSpacing = foliageAutoSpacing;
            settings.FoliageJitter = foliageJitter;
            settings.GridAlignment = gridAlignment;
            settings.FoliageLatticeErase = foliageLatticeErase;
        }

        // Whether the brush still is what this preset describes. Asked every time the
        // window draws, which is what lets the name go back to none the moment
        // anything is touched, without every option having to announce itself.
        public bool Matches(PrefabPainterSettings settings) =>
            sitOnSurface == settings.SitOnSurface
            && surfaceOffset == settings.SurfaceOffset
            && minSlope == settings.MinSlope
            && maxSlope == settings.MaxSlope
            && alignToNormal == settings.AlignToNormal
            && normalBlend == settings.NormalBlend
            && yawMode == settings.YawMode
            && yawOffset == settings.YawOffset
            && maxTilt == settings.MaxTilt
            && randomizeScale == settings.RandomizeScale
            && uniformScale == settings.UniformScale
            && minScale == settings.MinScale
            && maxScale == settings.MaxScale
            && brushDensity == settings.BrushDensity
            && minDistance == settings.MinDistance
            && pickOrder == settings.PickOrder
            && continuousStroke == settings.ContinuousStroke
            && maxInstancesPerStroke == settings.MaxInstancesPerStroke
            && strokeSpacing == settings.StrokeSpacing
            && eraseOnlyPalettePrefabs == settings.EraseOnlyPalettePrefabs
            && foliageFill == settings.FoliageFill
            && foliageDensity == settings.FoliageDensity
            && foliageEraseDensity == settings.FoliageEraseDensity
            && foliageAutoSpacing == settings.FoliageAutoSpacing
            && foliageJitter == settings.FoliageJitter
            && gridAlignment == settings.GridAlignment
            && foliageLatticeErase == settings.FoliageLatticeErase;
    }
}
