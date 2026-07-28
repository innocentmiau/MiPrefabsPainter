using System;
using UnityEditor;

namespace MiPrefabsPainter.UI
{
    // A collapsible section header, drawn the way the built in windows draw theirs.
    // Open and closed state is per user and outlives the session, so a window
    // trimmed down to the sections someone actually uses stays that way.
    public class FoldoutSection
    {

        private const string KEY_PREFIX = "MiPrefabsPainter.Section.";

        private readonly string _title;
        private readonly string _key;
        private readonly bool _openByDefault;
        private readonly bool _indentBody;

        public FoldoutSection(string title, bool openByDefault = true, bool indentBody = true)
        {
            _title = title;
            _key = KEY_PREFIX + title;
            _openByDefault = openByDefault;
            _indentBody = indentBody;
        }

        public bool Expanded
        {
            get => EditorPrefs.GetBool(_key, _openByDefault);
            set => EditorPrefs.SetBool(_key, value);
        }

        public void Draw(Action body)
        {
            bool expanded = EditorGUILayout.BeginFoldoutHeaderGroup(Expanded, _title);

            if (expanded != Expanded)
                Expanded = expanded;

            if (expanded)
                DrawBody(body);

            // Closed whether or not the body drew: the header group is a layout
            // scope, not a conditional one, and leaving it open corrupts the rest.
            EditorGUILayout.EndFoldoutHeaderGroup();
        }

        private void DrawBody(Action body)
        {
            if (_indentBody)
                EditorGUI.indentLevel++;

            body();

            if (_indentBody)
                EditorGUI.indentLevel--;
        }
    }
}
