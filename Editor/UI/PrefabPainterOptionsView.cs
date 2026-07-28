using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Diagnostics;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Sampling;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.UI
{
    // Every knob that changes how an instance lands on the surface it was painted on.
    public static class PrefabPainterOptionsView
    {

        private const float RESCAN_BUTTON_WIDTH = 60f;

        // Index order has to match PrefabPickOrder.
        private static readonly string[] PICK_ORDER_LABELS = { "Sequential", "Random", "Weighted" };

        // Index order has to match YawMode.
        private static readonly string[] YAW_MODE_LABELS = { "Keep Prefab", "Random", "Face Target", "Along Stroke" };

        // Index order has to match GhostDetail.
        private static readonly string[] GHOST_DETAIL_LABELS = { "Full", "Bounds Only", "Points Only" };

        // Index order has to match GridAlignment.
        private static readonly string[] GRID_ALIGNMENT_LABELS = { "World", "Scope Root" };

        private static readonly FoldoutSection SURFACE_SECTION = new FoldoutSection("Surface");
        private static readonly FoldoutSection ORIENTATION_SECTION = new FoldoutSection("Orientation");
        private static readonly FoldoutSection BRUSH_SECTION = new FoldoutSection("Brush");
        private static readonly FoldoutSection FOLIAGE_SECTION = new FoldoutSection("Foliage", false);
        private static readonly FoldoutSection SETTINGS_SECTION = new FoldoutSection("Settings", false);
        private static readonly FoldoutSection DEBUG_SECTION = new FoldoutSection("Debug", false);

        public static void Draw(PrefabPainterSettings settings)
        {
            EditorGUI.BeginChangeCheck();

            // The brush as a whole comes first, then the options it is made of. Read
            // top down that is a name and then its details, rather than four sections
            // of switches with nothing saying what they add up to.
            BrushPresetBar.Draw(settings);
            DrawPaletteOverride(settings);

            EditorGUILayout.Space();

            SURFACE_SECTION.Draw(() => DrawSurfaceSection(settings));
            ORIENTATION_SECTION.Draw(() => DrawOrientationSection(settings));
            BRUSH_SECTION.Draw(() => DrawBrushSection(settings));
            FOLIAGE_SECTION.Draw(() => DrawFoliageSection(settings));

            // Last of the option sections, and separated, because everything above it
            // is what a brush is and nothing in it is.
            EditorGUILayout.Space();
            SETTINGS_SECTION.Draw(() => DrawSettingsSection(settings));

            if (EditorGUI.EndChangeCheck())
                settings.Persist();

            // Outside the change check: recording writes a file, it is not a setting.
            DEBUG_SECTION.Draw(() => DrawDebugSection(settings));
        }

        // Two fields both called Density, one of them dead, is the single most
        // confusing thing the window used to show. While filling, the count is worked
        // out from the area and the target, so the brush density has nothing to say
        // and the row says where the number really comes from instead.
        private static void DrawDensity(PrefabPainterSettings settings)
        {
            if (settings.FoliageFill)
            {
                EditorGUILayout.LabelField(new GUIContent("Density", "While Fill To Density is on, how many instances a dab places is worked out from the target density and the area of the brush."), new GUIContent("from Fill To Density, in Foliage"), EditorStyles.miniLabel);
                return;
            }

            using (new EditorGUI.DisabledScope(settings.BrushRadius <= 0f))
                settings.BrushDensity = EditorGUILayout.IntField(new GUIContent("Density", "How many instances one click scatters inside the brush radius."), settings.BrushDensity);
        }

        private static void DrawMinDistance(PrefabPainterSettings settings)
        {
            if (settings.FoliageFill && settings.FoliageAutoSpacing)
            {
                EditorGUILayout.LabelField(new GUIContent("Min Distance", "Auto Spacing in the Foliage section is working this out from the cell size and the jitter."), new GUIContent($"{settings.EffectiveMinDistance:0.00} m, from Auto Spacing"), EditorStyles.miniLabel);
                return;
            }

            settings.MinDistance = EditorGUILayout.FloatField(new GUIContent("Min Distance", "Smallest allowed world distance between two painted instances. 0 lets them overlap freely."), settings.MinDistance);
        }

        // Only means anything once the brush has more than one prefab to walk.
        private static void DrawPickOrder(PrefabPainterSettings settings)
        {
            if (settings.ActivePalette.SelectedCount < 2)
            {
                EditorGUILayout.LabelField(new GUIContent("Pick Order", "How the brush chooses between several selected prefabs. Select more than one in the palette above for this to have anything to decide."), new GUIContent("one prefab selected, nothing to choose"), EditorStyles.miniLabel);
                return;
            }

            settings.PickOrder = (PrefabPickOrder)EditorGUILayout.Popup(new GUIContent("Pick Order", "How the brush walks a multi prefab selection. Sequential cycles them in palette order for a perfectly even spread, Random is even on average but clumps, Weighted rolls against the per prefab weights shown on the thumbnails."), (int)settings.PickOrder, PICK_ORDER_LABELS);

            if (settings.PickOrder == PrefabPickOrder.WEIGHTED)
                EditorGUILayout.HelpBox("Each thumbnail now shows a weight field and the share it works out to across the selection.", MessageType.None);
        }

        // Reproducible painting. Off by default: a fixed seed means every stroke rolls
        // the same numbers, so the first instance of each stroke gets the same scale
        // and the same yaw, which is not what you want while placing props by hand.
        private static void DrawStrokeSeed(PrefabPainterSettings settings)
        {
            settings.UseStrokeSeed = EditorGUILayout.Toggle(new GUIContent("Fixed Seed", "Start every stroke's random sequence from the same number, so the same stroke over the same ground places the same instances. Turn it on for a version controlled scene or to make a bug reproducible."), settings.UseStrokeSeed);

            if (!settings.UseStrokeSeed) return;

            EditorGUI.indentLevel++;

            settings.StrokeSeed = EditorGUILayout.IntField(new GUIContent("Seed", "The number every stroke starts from. Change it to get a different but equally repeatable scatter."), settings.StrokeSeed);
            EditorGUILayout.LabelField(" ", "the ghost now previews exactly what the click will place", EditorStyles.miniLabel);

            EditorGUI.indentLevel--;
        }

        // Above the sections rather than inside one, because it changes where several
        // of the options below are read from and written to. The options themselves do
        // not move or change label: they simply start acting on the palette.
        private static void DrawPaletteOverride(PrefabPainterSettings settings)
        {
            string paletteName = settings.ActivePalette.Name;

            EditorGUI.BeginChangeCheck();
            bool wanted = EditorGUILayout.Toggle(new GUIContent("Per Palette Setup", "Save Density, Yaw, Yaw Offset and the scale range on the active palette instead of globally, so switching palettes switches the whole brush setup and not just the prefabs."), settings.ActivePalette.Placement.Enabled);

            if (EditorGUI.EndChangeCheck())
                settings.SetPaletteOverride(wanted);

            EditorGUI.indentLevel++;

            EditorGUILayout.LabelField(" ", settings.ActivePalette.Placement.Enabled
                ? $"Density, Yaw and scale belong to \"{paletteName}\"."
                : "Every option below is shared by all palettes.", EditorStyles.miniLabel);

            EditorGUI.indentLevel--;
        }

        private static void DrawSurfaceSection(PrefabPainterSettings settings)
        {
            settings.PaintLayers = EditorLayerMaskField.Draw(new GUIContent("Layer Mask", "Layers the paint ray is allowed to hit."), settings.PaintLayers);
            settings.SitOnSurface = EditorGUILayout.Toggle(new GUIContent("Sit On Surface", "Seat the instance by the bottom of its renderers instead of by its pivot, so props rest on the surface no matter where the pivot was authored."), settings.SitOnSurface);
            settings.SurfaceOffset = EditorGUILayout.FloatField(new GUIContent("Surface Offset", "Push the instance along the face normal after it is placed. Applies on top of Sit On Surface."), settings.SurfaceOffset);

            DrawSlopeRange(settings);
        }

        // 0 is a floor, 90 is a wall, 180 is a ceiling. Faces outside the band are
        // skipped, which is what lets one stroke cover ground but not cliffs.
        private static void DrawSlopeRange(PrefabPainterSettings settings)
        {
            float min = settings.MinSlope;
            float max = settings.MaxSlope;

            EditorGUILayout.MinMaxSlider(new GUIContent("Slope Range", "Which faces accept paint, as the angle between world up and the face. 0 is a floor, 90 is a wall, 180 is a ceiling."), ref min, ref max, 0f, 180f);

            settings.MinSlope = min;
            settings.MaxSlope = max;

            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField(" ", $"{settings.MinSlope:0} to {settings.MaxSlope:0} degrees", EditorStyles.miniLabel);
            EditorGUI.indentLevel--;
        }

        private static void DrawOrientationSection(PrefabPainterSettings settings)
        {
            settings.AlignToNormal = EditorGUILayout.Toggle(new GUIContent("Align To Face", "Rotate the instance so its up axis matches the face it was painted on."), settings.AlignToNormal);

            using (new EditorGUI.DisabledScope(!settings.AlignToNormal))
                settings.NormalBlend = EditorGUILayout.Slider(new GUIContent("Normal Blend", "0 keeps world up, 1 fully matches the face."), settings.NormalBlend, 0f, 1f);

            DrawYawSection(settings);

            settings.MaxTilt = EditorGUILayout.Slider(new GUIContent("Random Tilt", "Largest random lean away from the face, in degrees, in a random direction around it. A couple of degrees stops a scatter looking machine placed."), settings.MaxTilt, 0f, 90f);
            settings.RandomizeScale = EditorGUILayout.Toggle(new GUIContent("Randomize Scale", "Multiply the prefab scale by a random factor for every instance."), settings.RandomizeScale);

            if (settings.RandomizeScale)
                DrawScaleRange(settings);
        }

        // Records a session to a text file: the settings behind it, every dab and
        // the counts it decided from, every candidate and which rule took it or
        // turned it down, and which placed instances ended up closer together than
        // the spacing should have allowed.
        private static void DrawDebugSection(PrefabPainterSettings settings)
        {
            if (!PaintDebugRecorder.Recording)
            {
                if (GUILayout.Button("Start Recording"))
                    PaintDebugRecorder.Start(settings);

                EditorGUILayout.HelpBox("Records a painting session to a text file next to the Assets folder. Start it, reproduce the problem, then stop.", MessageType.None);
                return;
            }

            if (GUILayout.Button("Stop Recording And Write Report"))
                PaintDebugRecorder.Stop(settings);

            EditorGUILayout.HelpBox("Recording. Paint what goes wrong, then stop.", MessageType.Info);
        }

        // Filling to a target rather than adding on every click. The brush stops
        // contributing once the ground under it holds what it is asked to hold.
        private static void DrawFoliageSection(PrefabPainterSettings settings)
        {
            settings.FoliageFill = EditorGUILayout.Toggle(new GUIContent("Fill To Density", "Treat Density as a target for the area under the brush instead of an amount to add. Painting over ground that already holds enough adds nothing."), settings.FoliageFill);

            // The whole section is one switch and its consequences. Off, there is
            // nothing here to set, and a dozen dimmed rows only invite the question of
            // which of them still matter.
            if (!settings.FoliageFill)
            {
                EditorGUILayout.LabelField(" ", "off, the brush adds on every click instead", EditorStyles.miniLabel);
                DrawScopeRoot(settings);
                return;
            }

            EditorGUI.indentLevel++;

            settings.FoliageDensity = EditorGUILayout.FloatField(new GUIContent("Density", "Instances per square metre the brush fills up to. Resizing the brush then covers more ground at the same spacing instead of packing tighter."), settings.FoliageDensity);
            EditorGUILayout.LabelField(" ", DescribeCount(settings, FoliageBudget.TargetCount(settings)), EditorStyles.miniLabel);

            settings.FoliageEraseDensity = EditorGUILayout.FloatField(new GUIContent("Erase Density", "Instances per square metre the eraser leaves standing. 0 clears the brush, anything above it thins the patch down to that density."), settings.FoliageEraseDensity);
            EditorGUILayout.LabelField(" ", DescribeCount(settings, FoliageBudget.EraseTargetCount(settings)), EditorStyles.miniLabel);

            settings.FoliageLatticeErase = EditorGUILayout.Toggle(new GUIContent("Erase On Lattice", "Thin by lattice cell instead of at random, leaving one instance per cell. Survivors then sit where filling expects them, so a patch can be thinned and filled again without drifting."), settings.FoliageLatticeErase);

            if (settings.FoliageEraseDensity >= settings.FoliageDensity && settings.FoliageDensity > 0f)
                EditorGUILayout.HelpBox("Erase Density is not below Density, so the eraser will never find anything to thin.", MessageType.Warning);

            DrawGridOptions(settings);

            EditorGUI.indentLevel--;

            DrawScopeRoot(settings);

            if (settings.BrushRadius <= 0f)
                EditorGUILayout.HelpBox("Filling needs an area to fill. Give the brush a Radius.", MessageType.Warning);
        }

        // The lattice is what makes a density mean something. Showing its cell size
        // next to the jitter is the quickest way to judge whether a density suits
        // the props being painted.
        private static void DrawGridOptions(PrefabPainterSettings settings)
        {
            settings.FoliageJitter = EditorGUILayout.Slider(new GUIContent("Cell Jitter", "How far inside its own cell an instance may wander. 0 is a rigid lattice, 1 lets neighbouring cells touch."), settings.FoliageJitter, 0f, 1f);
            settings.FoliageAutoSpacing = EditorGUILayout.Toggle(new GUIContent("Auto Spacing", "Work the minimum distance out from the cell size and the jitter instead of using the Min Distance in the Brush section."), settings.FoliageAutoSpacing);
            settings.GridAlignment = (GridAlignment)EditorGUILayout.Popup(new GUIContent("Grid Alignment", "What the lattice is anchored to. World lays it out on the world axes. Scope Root lays it out on the Scope Root's own axes, which is what a rotated terrain wants so the lattice follows it instead of cutting across it."), (int)settings.GridAlignment, GRID_ALIGNMENT_LABELS);

            if (settings.GridAlignment == GridAlignment.SCOPE_ROOT && !settings.ScopeRoot)
                EditorGUILayout.HelpBox("Grid Alignment is set to Scope Root but there is no Scope Root, so the lattice stays on the world axes.", MessageType.Warning);

            EditorGUILayout.LabelField(" ", $"cell {settings.FoliageCellSize:0.00} m, spacing {settings.EffectiveMinDistance:0.00} m", EditorStyles.miniLabel);
        }

        private static string DescribeCount(PrefabPainterSettings settings, int count)
        {
            if (settings.BrushRadius <= 0f) return "no brush area";

            return $"{count} in the current brush";
        }

        // Filling has to know what is already there, and the honest answer is a
        // scan. Pointing it at the subtree that holds painted content keeps that
        // scan cheap enough to run whenever it is needed.
        private static void DrawScopeRoot(PrefabPainterSettings settings)
        {
            EditorGUILayout.BeginHorizontal();

            EditorGUI.BeginChangeCheck();
            Transform root = EditorGUILayout.ObjectField(new GUIContent("Scope Root", "Object whose children the tool scans for instances that are already placed. Point it at the parent everything painted lives under. Leave it empty to scan the whole scene, which is correct but much slower."), settings.ScopeRoot, typeof(Transform), true) as Transform;

            if (EditorGUI.EndChangeCheck())
            {
                settings.ScopeRoot = root;
                SceneView.RepaintAll();
            }

            if (GUILayout.Button(new GUIContent("Rescan", "Read the scope again. Needed after adding instances by hand rather than with the brush."), EditorStyles.miniButton, GUILayout.Width(RESCAN_BUTTON_WIDTH)))
                Rescan(settings);

            EditorGUILayout.EndHorizontal();

            if (!settings.ScopeRoot)
                EditorGUILayout.HelpBox("No Scope Root. The whole scene is scanned instead, which is slower on large scenes.", MessageType.None);
        }

        private static void Rescan(PrefabPainterSettings settings)
        {
            settings.InvalidateScopeRoot();
            PaintedInstanceIndex.Invalidate();
            SceneMeshIndex.Invalidate();
            SceneView.RepaintAll();
        }

        // Uniform keeps a prop in proportion. Per axis rolls each axis separately,
        // which is what makes a row of the same bush read as different plants.
        private static void DrawScaleRange(PrefabPainterSettings settings)
        {
            EditorGUI.indentLevel++;

            settings.UniformScale = EditorGUILayout.Toggle(new GUIContent("Uniform", "On rolls one factor for all three axes. Off rolls each axis on its own, which stretches and squashes the prefab."), settings.UniformScale);

            if (settings.UniformScale)
            {
                Vector3 min = settings.MinScale;
                Vector3 max = settings.MaxScale;

                min.x = EditorGUILayout.FloatField(new GUIContent("Min", "Lowest scale multiplier."), min.x);
                max.x = EditorGUILayout.FloatField(new GUIContent("Max", "Highest scale multiplier."), max.x);

                settings.MinScale = new Vector3(min.x, min.x, min.x);
                settings.MaxScale = new Vector3(max.x, max.x, max.x);
            }
            else
            {
                settings.MinScale = EditorGUILayout.Vector3Field(new GUIContent("Min", "Lowest scale multiplier per axis."), settings.MinScale);
                settings.MaxScale = EditorGUILayout.Vector3Field(new GUIContent("Max", "Highest scale multiplier per axis."), settings.MaxScale);
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawYawSection(PrefabPainterSettings settings)
        {
            settings.YawMode = (YawMode)EditorGUILayout.Popup(new GUIContent("Yaw", "What decides the spin around the face. Keep Prefab leaves the authored rotation, Random scatters it, Face Target turns every instance to look at one scene object, Along Stroke turns them to follow the drag."), (int)settings.YawMode, YAW_MODE_LABELS);

            if (settings.YawMode == YawMode.FACE_TARGET)
                DrawFaceTarget(settings);

            if (settings.YawMode == YawMode.ALONG_STROKE)
                EditorGUILayout.HelpBox("Turn Paint On Drag on and drag to lay a line. The first instance of a stroke has no direction yet and keeps its prefab yaw.", MessageType.None);

            // A random spin discards any offset, so the field would do nothing.
            using (new EditorGUI.DisabledScope(settings.YawMode == YawMode.RANDOM))
                settings.YawOffset = EditorGUILayout.FloatField(new GUIContent("Yaw Offset", "Extra spin in degrees applied after the yaw above. Use it when the model's forward axis is not +Z, or 180 to face away from the target."), settings.YawOffset);
        }

        private static void DrawFaceTarget(PrefabPainterSettings settings)
        {
            EditorGUI.indentLevel++;

            // Its own change check because this writes to session state, not to the
            // settings asset the outer check persists.
            EditorGUI.BeginChangeCheck();
            Transform target = EditorGUILayout.ObjectField(new GUIContent("Face Target", "Scene object every painted instance turns to look at. Only the spin around the face changes, so instances keep standing on the surface."), settings.FaceTarget, typeof(Transform), true) as Transform;

            if (EditorGUI.EndChangeCheck())
            {
                settings.FaceTarget = target;
                SceneView.RepaintAll();
            }

            if (!settings.FaceTarget)
                EditorGUILayout.HelpBox("No Face Target assigned, instances keep their prefab yaw.", MessageType.Warning);

            EditorGUI.indentLevel--;
        }

        private static void DrawBrushSection(PrefabPainterSettings settings)
        {
            settings.BrushRadius = EditorGUILayout.FloatField(new GUIContent("Radius", "World radius of the brush. 0 places a single instance exactly under the cursor. Shift and the wheel resize it in the scene view, and it is the one option a saved brush does not set."), settings.BrushRadius);

            DrawDensity(settings);
            DrawMinDistance(settings);
            DrawPickOrder(settings);

            settings.ContinuousStroke = EditorGUILayout.Toggle(new GUIContent("Paint On Drag", "Keep painting while the mouse is held down and moved."), settings.ContinuousStroke);

            if (settings.ContinuousStroke)
            {
                EditorGUI.indentLevel++;
                settings.StrokeSpacing = EditorGUILayout.FloatField(new GUIContent("Stroke Spacing", "Minimum world distance between two dabs of the same stroke."), settings.StrokeSpacing);
                EditorGUI.indentLevel--;
            }

            settings.MaxInstancesPerStroke = EditorGUILayout.IntField(new GUIContent("Max Per Stroke", "Ceiling on how many instances one press-drag-release can create. 0 removes the ceiling."), settings.MaxInstancesPerStroke);

            if (settings.MaxInstancesPerStroke <= 0)
                EditorGUILayout.HelpBox("No ceiling. A wide brush at high density can spawn thousands of objects in one drag.", MessageType.Warning);

            settings.EraseOnlyPalettePrefabs = EditorGUILayout.Toggle(new GUIContent("Erase Palette Only", "Restrict the eraser to prefabs that are in the palette, so it cannot delete the surface you are painting on."), settings.EraseOnlyPalettePrefabs);
        }

        // How the tool behaves, as opposed to what the brush paints. Kept out of the
        // brush on purpose: turning the ghost off because the prefabs in this project
        // are heavy, and having it come back on at the next brush, is not what anybody
        // means by picking a brush. Nothing here is saved into or loaded from one.
        private static void DrawSettingsSection(PrefabPainterSettings settings)
        {
            settings.UseMeshFallback = EditorGUILayout.Toggle(new GUIContent("Mesh Fallback", "Raycast MeshFilter geometry when nothing with a collider was hit. Needs Read/Write enabled on the mesh."), settings.UseMeshFallback);

            DrawSpawnOnlyInMeshes(settings);
            DrawRealisticArea(settings);
            DrawGhostOptions(settings);
            DrawStrokeSeed(settings);

            settings.NotificationSeconds = EditorGUILayout.FloatField(new GUIContent("Notification Time", "How long the scene view says what a stroke placed, in seconds. It fades out over its last second, so anything under one second is only a fade. 0 turns it off."), settings.NotificationSeconds);

            EditorGUILayout.LabelField(" ", "kept out of brushes, these stay put when one is loaded", EditorStyles.miniLabel);
        }

        // A brush wider than what it is aimed at hangs over open space, and a point out
        // there has no surface to stand on. On by default, because an instance placed
        // in mid air past the edge of the ground is a bug in every case but the one
        // where somebody deliberately wanted it.
        private static void DrawSpawnOnlyInMeshes(PrefabPainterSettings settings)
        {
            settings.SpawnOnlyInMeshes = EditorGUILayout.Toggle(new GUIContent("Spawn Only In Meshes", "Only place where the brush actually finds a surface. Off, a point with nothing under it is placed on the plane of the face the brush is aimed at instead, which puts instances past the edge of the ground."), settings.SpawnOnlyInMeshes);

            if (!settings.SpawnOnlyInMeshes)
            {
                EditorGUILayout.HelpBox("Instances can now be placed where there is no surface, standing on the plane of the face under the cursor.", MessageType.Warning);
                return;
            }

            EditorGUI.indentLevel++;

            settings.ForceFullDensity = EditorGUILayout.Toggle(new GUIContent("Force Full Density", "Keep throwing points at the brush until the density is met, instead of giving up on the ones that found no surface. Turn it on when the brush is much wider than what it is painting, where the dice otherwise find the mesh so rarely that a click can place nothing at all."), settings.ForceFullDensity);
            EditorGUILayout.LabelField(" ", settings.ForceFullDensity ? "retries each point until it lands, within a fixed budget" : "points that miss are dropped, so a dab can place fewer", EditorStyles.miniLabel);

            EditorGUI.indentLevel--;
        }

        // The ring is drawn on the plane of the face under the cursor, so on anything
        // but flat ground it claims area the brush will not reach. This drops the disc
        // onto the surface and highlights what it lands on instead.
        private static void DrawRealisticArea(PrefabPainterSettings settings)
        {
            settings.RealisticArea = EditorGUILayout.Toggle(new GUIContent("Realistic Area", "Highlight the ground the brush will actually reach instead of drawing a flat ring. Follows slopes and rises, and shows a gap where there is nothing under the brush. Costs a grid of raycasts each time the cursor moves."), settings.RealisticArea);

            if (!settings.RealisticArea) return;

            EditorGUI.indentLevel++;
            EditorGUILayout.LabelField(" ", settings.BrushRadius > 0f ? "follows the surface under the brush" : "needs a Radius, a point brush has no area", EditorStyles.miniLabel);
            EditorGUI.indentLevel--;
        }

        private static void DrawGhostOptions(PrefabPainterSettings settings)
        {
            settings.ShowGhost = EditorGUILayout.Toggle(new GUIContent("Show Ghost", "Draw the prefab that is about to be painted as a translucent silhouette under the cursor. Turn it off for very heavy prefabs."), settings.ShowGhost);

            // Indented rather than greyed out. A row that is dimmed with nothing saying
            // why reads as broken, one that is tucked under the switch controlling it
            // reads as waiting for that switch.
            if (!settings.ShowGhost) return;

            EditorGUI.indentLevel++;

            settings.MaxGhosts = EditorGUILayout.IntField(new GUIContent("Max Ghosts", "How many silhouettes the preview may draw at once. Past this it thins out evenly across the brush rather than previewing only part of it. Lower it for heavy prefabs, raise it to preview a wide foliage brush in full."), settings.MaxGhosts);
            settings.GhostDetail = (GhostDetail)EditorGUILayout.Popup(new GUIContent("Ghost Detail", "How much of each instance the preview draws. Full is every mesh the prefab carries. Bounds Only is one box each, which keeps a heavy prefab previewable across the whole brush. Points Only marks where each instance would land and nothing else."), (int)settings.GhostDetail, GHOST_DETAIL_LABELS);

            EditorGUI.indentLevel--;
        }
    }
}
