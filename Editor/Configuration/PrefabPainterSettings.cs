using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MiPrefabsPainter.Configuration
{
    // Palette and placement options live in ProjectSettings so a team shares them.
    // Whether painting is armed and which mode is active are session state instead,
    // so toggling the brush never dirties a version controlled file and the editor
    // never reopens with the brush still live.
    [FilePath("ProjectSettings/MiPrefabsPainter.asset", FilePathAttribute.Location.ProjectFolder)]
    public class PrefabPainterSettings : ScriptableSingleton<PrefabPainterSettings>
    {

        public const float MIN_STROKE_SPACING = .01f;
        public const float MIN_SCALE_FACTOR = .01f;
        public const float AUTO_SPACING_MARGIN = .9f;
        public const float MIN_CELL_SIZE = .05f;
        public const int DEFAULT_STROKE_SEED = 20260728;

        private const string PAINT_ENABLED_KEY = "MiPrefabsPainter.PaintEnabled";
        private const string MODE_KEY = "MiPrefabsPainter.Mode";
        private const string SPAWN_PARENT_KEY = "MiPrefabsPainter.SpawnParent";
        private const string FACE_TARGET_KEY = "MiPrefabsPainter.FaceTarget";

        public static event Action PaintEnabledChanged;

        [SerializeField] private List<PrefabPalette> palettes = new List<PrefabPalette>();
        [SerializeField] private int activePaletteIndex = 0;
        [SerializeField] private LayerMask layerMask = ~0;
        [SerializeField] private float minDistance = 0f;
        [SerializeField] private float minSlope = 0f;
        [SerializeField] private float maxSlope = 180f;
        [SerializeField] private bool useMeshFallback = true;
        [SerializeField] private bool alignToNormal = true;
        [SerializeField] private float normalBlend = 1f;
        [SerializeField] private float surfaceOffset = 0f;
        [SerializeField] private YawMode yawMode = YawMode.RANDOM;
        [SerializeField] private float yawOffset = 0f;
        [SerializeField] private float maxTilt = 0f;
        [SerializeField] private bool sitOnSurface = false;
        [SerializeField] private bool randomizeScale = false;
        [SerializeField] private bool uniformScale = true;
        [SerializeField] private Vector3 minScale = new Vector3(.9f, .9f, .9f);
        [SerializeField] private Vector3 maxScale = new Vector3(1.1f, 1.1f, 1.1f);
        [SerializeField] private bool showGhost = true;
        [SerializeField] private int maxGhosts = 160;
        [SerializeField] private GhostDetail ghostDetail = GhostDetail.FULL;
        [SerializeField] private bool realisticArea = false;
        [SerializeField] private bool spawnOnlyInMeshes = true;
        [SerializeField] private bool forceFullDensity = false;
        [SerializeField] private float notificationSeconds = 3f;
        [SerializeField] private float brushRadius = 0f;
        [SerializeField] private int brushDensity = 1;
        [SerializeField] private PrefabPickOrder pickOrder = PrefabPickOrder.RANDOM;
        [SerializeField] private bool foliageFill = false;
        [SerializeField] private float foliageDensity = 2f;
        [SerializeField] private float foliageEraseDensity = 0f;
        [SerializeField] private bool foliageAutoSpacing = true;
        [SerializeField] private float foliageJitter = .75f;
        [SerializeField] private GridAlignment gridAlignment = GridAlignment.WORLD;
        [SerializeField] private bool foliageLatticeErase = false;
        [SerializeField] private SceneObjectReference scopeRoot = new SceneObjectReference();
        [SerializeField] private int maxInstancesPerStroke = 500;
        [SerializeField] private bool continuousStroke = true;
        [SerializeField] private float strokeSpacing = 1f;
        [SerializeField] private bool eraseOnlyPalettePrefabs = true;
        [SerializeField] private bool useStrokeSeed = false;
        [SerializeField] private int strokeSeed = DEFAULT_STROKE_SEED;
        [SerializeField] private List<BrushPreset> userPresets = new List<BrushPreset>();

        public List<PrefabPalette> Palettes => palettes;
        public LayerMask PaintLayers { get => layerMask; set => layerMask = value; }
        public float MinDistance { get => minDistance; set => minDistance = Mathf.Max(0f, value); }
        public float MinSlope { get => minSlope; set => minSlope = Mathf.Clamp(value, 0f, maxSlope); }
        public float MaxSlope { get => maxSlope; set => maxSlope = Mathf.Clamp(value, minSlope, 180f); }
        public bool UseMeshFallback { get => useMeshFallback; set => useMeshFallback = value; }
        public bool AlignToNormal { get => alignToNormal; set => alignToNormal = value; }
        public float NormalBlend { get => normalBlend; set => normalBlend = Mathf.Clamp01(value); }
        public float SurfaceOffset { get => surfaceOffset; set => surfaceOffset = value; }
        // Seven options can be overridden per palette. Each one reads and writes
        // through the override while the active palette has one, so the window keeps
        // editing "the option" and does not have to know where the value lives, and
        // switching palettes switches the whole brush rather than only the prefabs.
        //
        // The fields below stay the global setup, which is both what an unoverridden
        // palette uses and what a settings file written by an older version already
        // holds.
        private bool HasOverride => ActivePalette.Placement.Enabled;
        private PalettePlacement Override => ActivePalette.Placement;

        public YawMode YawMode
        {
            get => HasOverride ? Override.YawMode : yawMode;
            set
            {
                if (HasOverride) Override.YawMode = value;
                else yawMode = value;
            }
        }

        public float YawOffset
        {
            get => HasOverride ? Override.YawOffset : yawOffset;
            set
            {
                if (HasOverride) Override.YawOffset = value;
                else yawOffset = value;
            }
        }
        public float MaxTilt { get => maxTilt; set => maxTilt = Mathf.Clamp(value, 0f, 90f); }
        public bool SitOnSurface { get => sitOnSurface; set => sitOnSurface = value; }
        public bool RandomizeScale
        {
            get => HasOverride ? Override.RandomizeScale : randomizeScale;
            set
            {
                if (HasOverride) Override.RandomizeScale = value;
                else randomizeScale = value;
            }
        }

        public bool UniformScale
        {
            get => HasOverride ? Override.UniformScale : uniformScale;
            set
            {
                if (HasOverride) Override.UniformScale = value;
                else uniformScale = value;
            }
        }

        public Vector3 MinScale
        {
            get => HasOverride ? Override.MinScale : minScale;
            set
            {
                if (HasOverride) Override.MinScale = value;
                else minScale = PlacementLimits.ClampFloor(value, MIN_SCALE_FACTOR);
            }
        }

        public Vector3 MaxScale
        {
            get => HasOverride ? Override.MaxScale : maxScale;
            set
            {
                if (HasOverride) Override.MaxScale = value;
                else maxScale = PlacementLimits.Max(value, minScale);
            }
        }
        public bool ShowGhost { get => showGhost; set => showGhost = value; }
        public int MaxGhosts { get => maxGhosts; set => maxGhosts = Mathf.Max(1, value); }
        public GhostDetail GhostDetail { get => ghostDetail; set => ghostDetail = value; }

        // Draw the brush as the patch of ground it will actually reach rather than as
        // a ring on the plane of the face under the cursor. Costs a grid of raycasts
        // whenever the cursor moves, which is why it is a choice rather than the only
        // way the brush is drawn.
        public bool RealisticArea { get => realisticArea; set => realisticArea = value; }

        // Only place where there is actually a surface. The brush is a disc in the
        // plane of the face it is aimed at, so a brush wider than what it is aimed at
        // hangs over open space, and a scattered point that finds nothing beneath it
        // has nowhere to stand. On, the point is dropped. Off, it stands on the plane
        // of the face, which is how instances used to end up past the edge of the
        // ground without anybody asking for it.
        public bool SpawnOnlyInMeshes { get => spawnOnlyInMeshes; set => spawnOnlyInMeshes = value; }

        // Keep throwing points at the brush until the density is met rather than
        // giving up on the ones that missed. A wide brush over a small mesh is mostly
        // open space, so the dice find the mesh rarely and a click can quietly place
        // nothing at all. On a large scene that is not something you notice without
        // going to look for it.
        public bool ForceFullDensity { get => forceFullDensity; set => forceFullDensity = value; }

        // How long the scene view says what a stroke placed. It fades out over its
        // last second, so anything under that is only a fade.
        public float NotificationSeconds { get => notificationSeconds; set => notificationSeconds = Mathf.Max(0f, value); }
        public float BrushRadius { get => brushRadius; set => brushRadius = Mathf.Max(0f, value); }
        public int BrushDensity { get => brushDensity; set => brushDensity = Mathf.Max(1, value); }
        public PrefabPickOrder PickOrder { get => pickOrder; set => pickOrder = value; }
        public bool FoliageFill { get => foliageFill; set => foliageFill = value; }
        public float FoliageDensity
        {
            get => HasOverride ? Override.FoliageDensity : foliageDensity;
            set
            {
                if (HasOverride) Override.FoliageDensity = value;
                else foliageDensity = Mathf.Max(0f, value);
            }
        }

        public float FoliageEraseDensity { get => foliageEraseDensity; set => foliageEraseDensity = Mathf.Max(0f, value); }
        public bool FoliageAutoSpacing { get => foliageAutoSpacing; set => foliageAutoSpacing = value; }
        public float FoliageJitter { get => foliageJitter; set => foliageJitter = Mathf.Clamp01(value); }
        public GridAlignment GridAlignment { get => gridAlignment; set => gridAlignment = value; }
        public bool FoliageLatticeErase { get => foliageLatticeErase; set => foliageLatticeErase = value; }

        // Side of one lattice cell. One instance per cell of side 1/sqrt(density)
        // gives exactly that density per square metre, so the whole of filling
        // follows from this number. Pure maths on the density, which is why it
        // lives with the density rather than with the lattice that consumes it.
        public float FoliageCellSize =>
            foliageDensity <= 0f ? MIN_CELL_SIZE : Mathf.Max(MIN_CELL_SIZE, 1f / Mathf.Sqrt(foliageDensity));

        // The lattice already guarantees one instance per cell, so this only has to
        // catch the leftover case: two instances in neighbouring cells that both
        // jittered towards the border between them. Derived from what the jitter
        // can actually produce, so it can never reject a cell the grid offered and
        // leave the ground unfillable.
        public float EffectiveMinDistance
        {
            get
            {
                if (!foliageFill || !foliageAutoSpacing || foliageDensity <= 0f) return minDistance;

                return FoliageCellSize * (1f - foliageJitter) * AUTO_SPACING_MARGIN;
            }
        }
        public int MaxInstancesPerStroke { get => maxInstancesPerStroke; set => maxInstancesPerStroke = Mathf.Max(0, value); }

        // The subtree the index scans for instances that are already there. Kept as
        // a GlobalObjectId so it outlives a restart, unlike the spawn parent.
        // Setting it does not notify the index, the index notices for itself the
        // next time it is asked for anything.
        public Transform ScopeRoot { get => scopeRoot.Value; set => scopeRoot.Value = value; }

        public void InvalidateScopeRoot() => scopeRoot.Invalidate();
        public bool ContinuousStroke { get => continuousStroke; set => continuousStroke = value; }
        public float StrokeSpacing { get => strokeSpacing; set => strokeSpacing = Mathf.Max(MIN_STROKE_SPACING, value); }
        public bool EraseOnlyPalettePrefabs { get => eraseOnlyPalettePrefabs; set => eraseOnlyPalettePrefabs = value; }

        // Every stroke starts its random sequence from the same number, so the same
        // stroke over the same ground lays down the same instances. Worth having for a
        // version controlled scene, where an unreproducible scatter is a diff nobody
        // can review, and for a bug report, where it is the difference between "it
        // sometimes does this" and a case that can be replayed.
        public bool UseStrokeSeed { get => useStrokeSeed; set => useStrokeSeed = value; }
        public int StrokeSeed { get => strokeSeed; set => strokeSeed = value; }

        public bool PaintEnabled => SessionState.GetBool(PAINT_ENABLED_KEY, false);

        public PaintMode Mode => (PaintMode)SessionState.GetInt(MODE_KEY, (int)PaintMode.PAINT);

        // Kept as an entity id so the choice survives a domain reload without
        // writing a scene reference into a project asset that cannot hold one.
        public Transform SpawnParent
        {
            get => EditorUtility.EntityIdToObject(SessionState.GetInt(SPAWN_PARENT_KEY, 0)) as Transform;
            set => SessionState.SetInt(SPAWN_PARENT_KEY, value ? value.GetEntityId() : 0);
        }

        // Also a scene reference, so it is session state for the same reason the
        // spawn parent is: a project asset cannot hold one.
        public Transform FaceTarget
        {
            get => EditorUtility.EntityIdToObject(SessionState.GetInt(FACE_TARGET_KEY, 0)) as Transform;
            set => SessionState.SetInt(FACE_TARGET_KEY, value ? value.GetEntityId() : 0);
        }

        // Every option that changes what a dab would produce, folded into one number.
        // The ghost preview caches the dab it resolved and redraws that cache until
        // this changes, so an option missing from here is an option that leaves a
        // stale preview on screen. It lives next to the fields so that adding a
        // field and forgetting the hash is a one line mistake to spot.
        //
        // Deliberately excluded: the options that only pace a stroke or drive the
        // eraser, since neither changes the dab under the cursor.
        public int PreviewStateHash
        {
            get
            {
                HashCode hash = new HashCode();

                hash.Add(activePaletteIndex);
                hash.Add(ActivePalette.SelectionHash);
                hash.Add(layerMask.value);
                hash.Add(minDistance);
                hash.Add(minSlope);
                hash.Add(maxSlope);
                hash.Add(useMeshFallback);
                hash.Add(spawnOnlyInMeshes);
                hash.Add(forceFullDensity);
                hash.Add(alignToNormal);
                hash.Add(normalBlend);
                hash.Add(surfaceOffset);
                hash.Add(yawMode);
                hash.Add(yawOffset);
                hash.Add(maxTilt);
                hash.Add(sitOnSurface);
                hash.Add(randomizeScale);
                hash.Add(uniformScale);
                hash.Add(minScale);
                hash.Add(maxScale);
                hash.Add(maxGhosts);
                hash.Add(ghostDetail);
                hash.Add(brushRadius);
                hash.Add(brushDensity);
                hash.Add(pickOrder);
                hash.Add(foliageFill);
                hash.Add(foliageDensity);
                hash.Add(foliageAutoSpacing);
                hash.Add(foliageJitter);
                hash.Add(gridAlignment);
                hash.Add(maxInstancesPerStroke);

                // The preview rolls from the stroke seed when there is one, so that
                // what is previewed is what will actually be painted.
                hash.Add(useStrokeSeed);
                hash.Add(strokeSeed);

                return hash.ToHashCode();
            }
        }

        public bool HasAnyPrefab => ActivePalette.SelectedCount > 0;

        // Always returns a usable palette, creating the first one on demand so no
        // caller ever has to guard against an empty list.
        public PrefabPalette ActivePalette
        {
            get
            {
                if (palettes.Count == 0)
                    palettes.Add(new PrefabPalette("Default"));

                activePaletteIndex = Mathf.Clamp(activePaletteIndex, 0, palettes.Count - 1);
                return palettes[activePaletteIndex];
            }
        }

        public int ActivePaletteIndex
        {
            get => Mathf.Clamp(activePaletteIndex, 0, Mathf.Max(0, palettes.Count - 1));
            set => activePaletteIndex = Mathf.Clamp(value, 0, Mathf.Max(0, palettes.Count - 1));
        }

        // The eraser and the minimum distance check ask this, and they mean "did
        // this tool put it here", not "is it in the palette I happen to be on".
        public bool IsInAnyPalette(GameObject prefab)
        {
            foreach (PrefabPalette candidate in palettes)
            {
                if (candidate.Contains(prefab)) return true;
            }

            return false;
        }

        public PrefabPalette AddPalette(string desiredName)
        {
            PrefabPalette created = new PrefabPalette(BuildUniqueName(desiredName));
            palettes.Add(created);
            activePaletteIndex = palettes.Count - 1;
            return created;
        }

        public void DuplicateActivePalette()
        {
            PrefabPalette copy = ActivePalette.Duplicate(BuildUniqueName(ActivePalette.Name));
            palettes.Add(copy);
            activePaletteIndex = palettes.Count - 1;
        }

        public void RemoveActivePalette()
        {
            if (palettes.Count == 0) return;

            palettes.RemoveAt(ActivePaletteIndex);
            activePaletteIndex = Mathf.Clamp(activePaletteIndex, 0, Mathf.Max(0, palettes.Count - 1));
        }

        private string BuildUniqueName(string desired)
        {
            string candidate = string.IsNullOrWhiteSpace(desired) ? "Palette" : desired;
            int suffix = 2;

            while (NameTaken(candidate))
            {
                candidate = $"{desired} {suffix}";
                suffix++;
            }

            return candidate;
        }

        private bool NameTaken(string candidate)
        {
            foreach (PrefabPalette existing in palettes)
            {
                if (existing.Name == candidate) return true;
            }

            return false;
        }

        public void Persist() => Save(true);

        public void SetPaintEnabled(bool value)
        {
            if (PaintEnabled == value) return;

            SessionState.SetBool(PAINT_ENABLED_KEY, value);
            PaintEnabledChanged?.Invoke();
            SceneView.RepaintAll();
        }

        public void SetMode(PaintMode value)
        {
            if (Mode == value) return;

            SessionState.SetInt(MODE_KEY, (int)value);
            SceneView.RepaintAll();
        }

        // Presets the project has saved, on top of the two that ship with the tool.
        // Filled in on demand for the same reason the palette's own setup is: a
        // settings file written before presets existed has no entry for it.
        public List<BrushPreset> UserPresets => userPresets ??= new List<BrushPreset>();

        public void SaveUserPreset(string presetName)
        {
            string wanted = string.IsNullOrWhiteSpace(presetName) ? "Preset" : presetName.Trim();

            // Saving over a preset of the same name replaces it rather than making a
            // second one that cannot be told apart in the list.
            BrushPreset existing = FindUserPreset(wanted);

            if (existing != null)
            {
                existing.ReadFrom(this);
                return;
            }

            userPresets.Add(BrushPreset.Capture(wanted, this));
        }

        public void DeleteUserPreset(string presetName) =>
            userPresets.RemoveAll(candidate => candidate.Name == presetName);

        public BrushPreset FindUserPreset(string presetName)
        {
            foreach (BrushPreset candidate in UserPresets)
            {
                if (candidate.Name == presetName) return candidate;
            }

            return null;
        }

        public void AddToPalette(GameObject prefab) => ActivePalette.Add(prefab);

        // Turning an override on copies whatever is in force into it, so the brush
        // does not jump the moment it is enabled. Turning it off leaves the values
        // where they are, so it can be turned back on without losing them.
        public void SetPaletteOverride(bool value)
        {
            if (HasOverride == value) return;

            if (value)
                Override.CopyFrom(this);

            Override.Enabled = value;
        }

        public bool PruneAllPalettes()
        {
            bool changed = false;

            foreach (PrefabPalette candidate in palettes)
                changed |= candidate.Prune();

            return changed;
        }
    }
}
