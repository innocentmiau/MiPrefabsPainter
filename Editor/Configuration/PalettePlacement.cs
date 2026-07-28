using System;
using UnityEngine;

namespace MiPrefabsPainter.Configuration
{
    // One palette's own brush setup. Grass and trees want different densities,
    // different scale variation and a different yaw, and without this switching
    // palettes only switches the prefabs and leaves the brush set up for whatever
    // was painted last.
    //
    // Off by default, and while it is off the palette carries these values without
    // anything reading them, so turning it on and off does not lose them.
    [Serializable]
    public class PalettePlacement
    {

        [SerializeField] private bool enabled = false;
        [SerializeField] private float foliageDensity = 2f;
        [SerializeField] private YawMode yawMode = YawMode.RANDOM;
        [SerializeField] private float yawOffset = 0f;
        [SerializeField] private bool randomizeScale = false;
        [SerializeField] private bool uniformScale = true;
        [SerializeField] private Vector3 minScale = new Vector3(.9f, .9f, .9f);
        [SerializeField] private Vector3 maxScale = new Vector3(1.1f, 1.1f, 1.1f);

        public bool Enabled { get => enabled; set => enabled = value; }
        public float FoliageDensity { get => foliageDensity; set => foliageDensity = Mathf.Max(0f, value); }
        public YawMode YawMode { get => yawMode; set => yawMode = value; }
        public float YawOffset { get => yawOffset; set => yawOffset = value; }
        public bool RandomizeScale { get => randomizeScale; set => randomizeScale = value; }
        public bool UniformScale { get => uniformScale; set => uniformScale = value; }
        public Vector3 MinScale { get => minScale; set => minScale = PlacementLimits.ClampFloor(value, PrefabPainterSettings.MIN_SCALE_FACTOR); }
        public Vector3 MaxScale { get => maxScale; set => maxScale = PlacementLimits.Max(value, minScale); }

        // Everything here goes into the preview key, so a palette whose own setup is
        // in force previews with that setup rather than with the global one.
        public int Hash
        {
            get
            {
                HashCode hash = new HashCode();

                hash.Add(enabled);
                hash.Add(foliageDensity);
                hash.Add(yawMode);
                hash.Add(yawOffset);
                hash.Add(randomizeScale);
                hash.Add(uniformScale);
                hash.Add(minScale);
                hash.Add(maxScale);

                return hash.ToHashCode();
            }
        }

        // Seeded from whatever is in force when the override is first turned on, so
        // switching it on is a starting point rather than a reset to the defaults.
        public void CopyFrom(PrefabPainterSettings settings)
        {
            foliageDensity = settings.FoliageDensity;
            yawMode = settings.YawMode;
            yawOffset = settings.YawOffset;
            randomizeScale = settings.RandomizeScale;
            uniformScale = settings.UniformScale;
            minScale = settings.MinScale;
            maxScale = settings.MaxScale;
        }

        public PalettePlacement Duplicate()
        {
            PalettePlacement copy = new PalettePlacement();

            copy.enabled = enabled;
            copy.foliageDensity = foliageDensity;
            copy.yawMode = yawMode;
            copy.yawOffset = yawOffset;
            copy.randomizeScale = randomizeScale;
            copy.uniformScale = uniformScale;
            copy.minScale = minScale;
            copy.maxScale = maxScale;

            return copy;
        }
    }
}
