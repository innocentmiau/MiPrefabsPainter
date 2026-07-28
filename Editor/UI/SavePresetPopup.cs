using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.UI
{
    // Asks for a name and saves the current brush under it. A popup rather than a
    // dialog window so it opens under the button that summoned it and closes as soon
    // as focus leaves, which is the behaviour of every other name field in the editor.
    public class SavePresetPopup : PopupWindowContent
    {

        private const float WIDTH = 260f;
        private const float HEIGHT = 76f;
        private const string FIELD_NAME = "MiPrefabsPainterPresetName";

        private readonly PrefabPainterSettings _settings;

        private string _name;
        private bool _focused;

        public SavePresetPopup(PrefabPainterSettings settings, string suggestion)
        {
            _settings = settings;
            _name = suggestion;
        }

        public override Vector2 GetWindowSize() => new Vector2(WIDTH, HEIGHT);

        public override void OnGUI(Rect rect)
        {
            EditorGUILayout.LabelField("Save brush as", EditorStyles.boldLabel);

            GUI.SetNextControlName(FIELD_NAME);
            _name = EditorGUILayout.TextField(_name);

            // The point of the popup is to type a name, so the caret starts there
            // rather than making the field the first thing that has to be clicked.
            if (!_focused)
            {
                EditorGUI.FocusTextInControl(FIELD_NAME);
                _focused = true;
            }

            bool submitted = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return;

            EditorGUILayout.BeginHorizontal();

            using (new EditorGUI.DisabledScope(!IsUsable()))
            {
                if (GUILayout.Button("Save") || (submitted && IsUsable()))
                    Save();
            }

            if (GUILayout.Button("Cancel")) editorWindow.Close();

            EditorGUILayout.EndHorizontal();

            if (BrushPresetLibrary.IsBuiltIn(_name.Trim()))
                EditorGUILayout.LabelField("That name belongs to a built in brush.", EditorStyles.miniLabel);
        }

        // The two that ship with the tool cannot be written over, so their names are
        // not available to save under either.
        private bool IsUsable() => !string.IsNullOrWhiteSpace(_name) && !BrushPresetLibrary.IsBuiltIn(_name.Trim());

        private void Save()
        {
            _settings.SaveUserPreset(_name);
            _settings.Persist();
            editorWindow.Close();
        }
    }
}
