using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.UI
{
    // The brush the options below add up to, named, at the top where it can be read
    // before any of them are. Picking one sets the lot in a single step, and touching
    // anything afterwards puts the name back to none, so the line always says either
    // "this is a known brush" or "this is your own".
    public static class BrushPresetBar
    {

        private const string NONE_LABEL = "None (custom)";
        private const float BUTTON_WIDTH = 54f;

        private static readonly List<string> _labels = new List<string>();
        private static readonly List<BrushPreset> _presets = new List<BrushPreset>();

        public static void Draw(PrefabPainterSettings settings)
        {
            BrushPresetLibrary.Resolve(settings, _presets);

            string active = BrushPresetLibrary.ResolveActiveName(settings);
            bool custom = string.IsNullOrEmpty(active);

            BuildLabels(_presets, custom);

            EditorGUILayout.BeginHorizontal();

            // With the none row present every preset sits one lower than its own index.
            int selected = custom ? 0 : IndexOf(_presets, active);
            int chosen = EditorGUILayout.Popup(new GUIContent("Brush", "A whole brush setup under one name. Picking one sets every option below except the Radius, which stays where you left it."), selected, _labels.ToArray());

            if (chosen != selected)
                Load(settings, _presets, custom ? chosen - 1 : chosen);

            DrawSaveButton(settings, active);
            DrawDeleteButton(settings, active);

            EditorGUILayout.EndHorizontal();

            DrawNote(custom, active);
        }

        // The none entry only exists while the brush matches nothing, so the list does
        // not carry a permanently unselectable row.
        private static void BuildLabels(List<BrushPreset> presets, bool custom)
        {
            _labels.Clear();

            if (custom)
                _labels.Add(NONE_LABEL);

            foreach (BrushPreset preset in presets)
                _labels.Add(preset.BuiltIn ? preset.Name : $"{preset.Name} (saved)");
        }

        private static int IndexOf(List<BrushPreset> presets, string name)
        {
            for (int i = 0; i < presets.Count; i++)
            {
                if (presets[i].Name == name) return i;
            }

            return 0;
        }

        private static void Load(PrefabPainterSettings settings, List<BrushPreset> presets, int index)
        {
            // Selecting the none row is not a command to do anything, there is nothing
            // to go back to.
            if (index < 0 || index >= presets.Count) return;

            presets[index].ApplyTo(settings);
            settings.Persist();
            SceneView.RepaintAll();
        }

        private static void DrawSaveButton(PrefabPainterSettings settings, string active)
        {
            Rect anchor = GUILayoutUtility.GetRect(new GUIContent("Save"), EditorStyles.miniButton, GUILayout.Width(BUTTON_WIDTH));

            if (!GUI.Button(anchor, new GUIContent("Save", "Save the current options as a brush you can come back to."), EditorStyles.miniButton)) return;

            PopupWindow.Show(anchor, new SavePresetPopup(settings, SuggestName(settings, active)));
        }

        // Saving on top of one of your own offers its name back, so tweaking a saved
        // brush and saving again updates it instead of making a near duplicate.
        private static string SuggestName(PrefabPainterSettings settings, string active) =>
            string.IsNullOrEmpty(active) || BrushPresetLibrary.IsBuiltIn(active) ? "My Brush" : active;

        private static void DrawDeleteButton(PrefabPainterSettings settings, string active)
        {
            bool deletable = !string.IsNullOrEmpty(active) && !BrushPresetLibrary.IsBuiltIn(active);

            using (new EditorGUI.DisabledScope(!deletable))
            {
                if (!GUILayout.Button(new GUIContent("Delete", deletable ? "Delete this saved brush." : "The two brushes that ship with the tool cannot be deleted."), EditorStyles.miniButton, GUILayout.Width(BUTTON_WIDTH))) return;

                if (!EditorUtility.DisplayDialog("Delete brush", $"Delete the saved brush \"{active}\"?", "Delete", "Cancel")) return;

                settings.DeleteUserPreset(active);
                settings.Persist();
            }
        }

        private static void DrawNote(bool custom, string active)
        {
            EditorGUI.indentLevel++;

            EditorGUILayout.LabelField(" ", custom
                ? "Options no longer match a saved brush. Save to keep this setup."
                : $"Every option below is set as \"{active}\" describes it.", EditorStyles.miniLabel);

            EditorGUI.indentLevel--;
        }
    }
}
