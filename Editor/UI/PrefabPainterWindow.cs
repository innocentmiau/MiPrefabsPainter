using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.UI
{
    // Dockable palette and options window, the counterpart of the scene view brush.
    public class PrefabPainterWindow : EditorWindow
    {

        private const float ARM_BUTTON_WIDTH = 110f;
        private const float MODE_BUTTON_WIDTH = 52f;
        private const float TOOLBAR_BUTTON_WIDTH = 86f;
        private const float SELECT_BUTTON_WIDTH = 44f;
        private const float PALETTE_BUTTON_WIDTH = 26f;

        // The palette body is a thumbnail grid and a full width drop area, neither
        // of which follows indentLevel, so indenting it would only skew the header.
        private static readonly FoldoutSection PALETTE_SECTION = new FoldoutSection("Palette", true, false);
        private static readonly FoldoutSection OUTPUT_SECTION = new FoldoutSection("Output");

        private PrefabPaletteView _paletteView;
        private Vector2 _scrollPosition;

        [MenuItem("Tools/Mi Prefabs Painter")]
        private static void Open()
        {
            PrefabPainterWindow window = GetWindow<PrefabPainterWindow>("Mi Prefabs Painter");
            window.minSize = new Vector2(280f, 360f);
        }

        private void OnEnable()
        {
            _paletteView = new PrefabPaletteView(this);
            PrefabPainterSettings.PaintEnabledChanged += Repaint;
        }

        private void OnDisable()
        {
            PrefabPainterSettings.PaintEnabledChanged -= Repaint;
        }

        private void OnGUI()
        {
            PrefabPainterSettings settings = PrefabPainterSettings.instance;

            if (settings.PruneAllPalettes())
                settings.Persist();

            DrawToolbar(settings);

            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
            PALETTE_SECTION.Draw(() => DrawPaletteSection(settings));
            PrefabPainterOptionsView.Draw(settings);
            OUTPUT_SECTION.Draw(() => DrawOutputSection(settings));
            EditorGUILayout.EndScrollView();

            // Thumbnails stream in over several frames, keep repainting until they land.
            if (AssetPreview.IsLoadingAssetPreviews())
                Repaint();
        }

        private void DrawToolbar(PrefabPainterSettings settings)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            bool armed = GUILayout.Toggle(settings.PaintEnabled, settings.PaintEnabled ? "Painting: ON" : "Painting: OFF", EditorStyles.toolbarButton, GUILayout.Width(ARM_BUTTON_WIDTH));
            if (armed != settings.PaintEnabled)
                settings.SetPaintEnabled(armed);

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Add Selected", EditorStyles.toolbarButton, GUILayout.Width(TOOLBAR_BUTTON_WIDTH)))
                AddSelection(settings);

            if (GUILayout.Button("Clear", EditorStyles.toolbarButton))
                ClearPalette(settings);

            EditorGUILayout.EndHorizontal();

            DrawModeRow(settings);
        }

        // Four modes on their own row, sharing the width evenly. Crammed in beside
        // the arm button they would not survive a narrow docked window.
        private void DrawModeRow(PrefabPainterSettings settings)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            DrawModeButton(settings, PaintMode.PAINT, "Paint", "Place instances on the surface under the cursor.");
            DrawModeButton(settings, PaintMode.ERASE, "Erase", "Remove painted instances under the brush.");
            DrawModeButton(settings, PaintMode.SELECT, "Select", "Select painted instances in the hierarchy without disarming the brush. Drag or hold Ctrl to add to the selection.");
            DrawModeButton(settings, PaintMode.REPLACE, "Replace", "Swap painted instances for the prefab the brush would paint, leaving them exactly where they stand.");

            EditorGUILayout.EndHorizontal();
        }

        private void DrawModeButton(PrefabPainterSettings settings, PaintMode mode, string label, string tooltip)
        {
            bool selected = GUILayout.Toggle(settings.Mode == mode, new GUIContent(label, tooltip), EditorStyles.toolbarButton, GUILayout.MinWidth(MODE_BUTTON_WIDTH), GUILayout.ExpandWidth(true));
            if (selected && settings.Mode != mode)
                settings.SetMode(mode);
        }

        // Switching palettes switches the prefabs, their weights and their
        // selection all at once, so a scene can keep one palette per biome.
        private void DrawPaletteSection(PrefabPainterSettings settings)
        {
            EditorGUILayout.BeginHorizontal();

            EditorGUI.BeginChangeCheck();
            int index = EditorGUILayout.Popup(new GUIContent("Palette", "The palette the brush is painting from."), settings.ActivePaletteIndex, BuildPaletteNames(settings));

            if (EditorGUI.EndChangeCheck())
            {
                settings.ActivePaletteIndex = index;
                Commit(settings);
            }

            if (GUILayout.Button(new GUIContent("+", "New palette"), EditorStyles.miniButtonLeft, GUILayout.Width(PALETTE_BUTTON_WIDTH)))
                AddPalette(settings);

            if (GUILayout.Button(new GUIContent("D", "Duplicate this palette"), EditorStyles.miniButtonMid, GUILayout.Width(PALETTE_BUTTON_WIDTH)))
                DuplicatePalette(settings);

            using (new EditorGUI.DisabledScope(settings.Palettes.Count < 2))
            {
                if (GUILayout.Button(new GUIContent("-", "Delete this palette"), EditorStyles.miniButtonRight, GUILayout.Width(PALETTE_BUTTON_WIDTH)))
                    RemovePalette(settings);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUI.BeginChangeCheck();
            string name = EditorGUILayout.DelayedTextField(new GUIContent("Name", "Rename this palette."), settings.ActivePalette.Name);

            if (EditorGUI.EndChangeCheck())
            {
                settings.ActivePalette.Name = name;
                Commit(settings);
            }

            EditorGUILayout.Space();
            DrawSelectionRow(settings);
            _paletteView.Draw(settings);
        }

        private void DrawSelectionRow(PrefabPainterSettings settings)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Painting", DescribeSelection(settings));

            if (GUILayout.Button("All", EditorStyles.miniButtonLeft, GUILayout.Width(SELECT_BUTTON_WIDTH)))
                RunOnPalette(settings, settings.ActivePalette.SelectAll);

            if (GUILayout.Button("None", EditorStyles.miniButtonRight, GUILayout.Width(SELECT_BUTTON_WIDTH)))
                RunOnPalette(settings, settings.ActivePalette.ClearSelection);

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.HelpBox("Click a thumbnail to paint just that prefab. Ctrl click to add more, Shift click for a range. Pick Order decides how several selected prefabs share the brush.", MessageType.None);
        }

        private void DrawOutputSection(PrefabPainterSettings settings)
        {
            EditorGUI.BeginChangeCheck();

            Transform parent = EditorGUILayout.ObjectField(new GUIContent("Parent", "Optional scene object every painted instance is parented under. Resets when you enter Play mode."), settings.SpawnParent, typeof(Transform), true) as Transform;

            // Only write on a real edit, the getter resolves an entity id every repaint.
            if (EditorGUI.EndChangeCheck())
                settings.SpawnParent = parent;
        }

        private static string[] BuildPaletteNames(PrefabPainterSettings settings)
        {
            string[] names = new string[settings.Palettes.Count];

            for (int i = 0; i < names.Length; i++)
                names[i] = settings.Palettes[i].Name;

            return names;
        }

        private static string DescribeSelection(PrefabPainterSettings settings)
        {
            PrefabPalette palette = settings.ActivePalette;
            int count = palette.SelectedCount;

            if (count == 0) return "nothing selected";
            if (count == 1) return FirstSelectedName(palette);

            if (settings.PickOrder == PrefabPickOrder.SEQUENTIAL) return $"{count} prefabs, cycled in order";
            if (settings.PickOrder == PrefabPickOrder.WEIGHTED) return $"{count} prefabs, by weight";

            return $"{count} prefabs, equal odds each";
        }

        private static string FirstSelectedName(PrefabPalette palette)
        {
            foreach (PaletteEntry entry in palette.Entries)
            {
                if (entry.Selected) return entry.Prefab.name;
            }

            return "nothing selected";
        }

        private void AddPalette(PrefabPainterSettings settings)
        {
            settings.AddPalette("Palette");
            Commit(settings);
        }

        private void DuplicatePalette(PrefabPainterSettings settings)
        {
            settings.DuplicateActivePalette();
            Commit(settings);
        }

        private void RemovePalette(PrefabPainterSettings settings)
        {
            if (!EditorUtility.DisplayDialog("Delete Palette", $"Delete the palette \"{settings.ActivePalette.Name}\"?", "Delete", "Cancel")) return;

            settings.RemoveActivePalette();
            Commit(settings);
        }

        private void AddSelection(PrefabPainterSettings settings)
        {
            if (PaletteAssetCollector.Collect(Selection.objects, settings) == 0) return;

            Commit(settings);
        }

        private void ClearPalette(PrefabPainterSettings settings)
        {
            if (!EditorUtility.DisplayDialog("Clear Palette", $"Remove every prefab from \"{settings.ActivePalette.Name}\"?", "Clear", "Cancel")) return;

            settings.ActivePalette.Clear();
            Commit(settings);
        }

        private void RunOnPalette(PrefabPainterSettings settings, System.Action action)
        {
            action();
            Commit(settings);
        }

        private void Commit(PrefabPainterSettings settings)
        {
            settings.Persist();
            SceneView.RepaintAll();
            Repaint();
        }
    }
}
