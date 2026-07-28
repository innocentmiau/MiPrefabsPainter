using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.UI
{
    // The thumbnail grid of the active palette, its drop target, the per entry
    // weight field and the per entry context menu.
    public class PrefabPaletteView
    {

        private const float CELL_WIDTH = 78f;
        private const float CELL_HEIGHT = 94f;
        private const float WEIGHTED_CELL_HEIGHT = 112f;
        private const float THUMBNAIL_SIZE = 74f;
        private const float DROP_AREA_HEIGHT = 34f;
        private const float LABEL_HEIGHT = 16f;
        private const float WEIGHT_FIELD_WIDTH = 62f;
        private const float SCROLLBAR_ALLOWANCE = 28f;

        private static readonly Color ACTIVE_CELL_COLOR = new Color(.24f, .48f, .90f, .35f);

        private readonly EditorWindow _owner;
        private int _lastClickedIndex = -1;

        public PrefabPaletteView(EditorWindow owner)
        {
            _owner = owner;
        }

        public void Draw(PrefabPainterSettings settings)
        {
            DrawDropArea(settings);
            DrawGrid(settings);
        }

        private void DrawDropArea(PrefabPainterSettings settings)
        {
            Rect dropRect = GUILayoutUtility.GetRect(0f, DROP_AREA_HEIGHT, GUILayout.ExpandWidth(true));
            GUI.Box(dropRect, $"Drag prefabs or a folder into {settings.ActivePalette.Name}", EditorStyles.helpBox);
            HandleDrop(settings, dropRect);
        }

        private void DrawGrid(PrefabPainterSettings settings)
        {
            PrefabPalette palette = settings.ActivePalette;

            if (palette.Entries.Count == 0)
            {
                EditorGUILayout.HelpBox("This palette is empty. Drag prefabs in above, or select prefabs in the Project window and press Add Selected.", MessageType.Info);
                return;
            }

            bool weighted = settings.PickOrder == PrefabPickOrder.WEIGHTED;
            float cellHeight = weighted ? WEIGHTED_CELL_HEIGHT : CELL_HEIGHT;
            int columns = Mathf.Max(1, Mathf.FloorToInt((EditorGUIUtility.currentViewWidth - SCROLLBAR_ALLOWANCE) / CELL_WIDTH));
            int column = 0;

            EditorGUILayout.BeginHorizontal();

            for (int i = 0; i < palette.Entries.Count; i++)
            {
                if (column >= columns)
                {
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.BeginHorizontal();
                    column = 0;
                }

                DrawCell(settings, palette, palette.Entries[i], i, weighted, cellHeight);
                column++;
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawCell(PrefabPainterSettings settings, PrefabPalette palette, PaletteEntry entry, int index, bool weighted, float cellHeight)
        {
            Rect rect = GUILayoutUtility.GetRect(CELL_WIDTH, cellHeight, GUILayout.Width(CELL_WIDTH), GUILayout.Height(cellHeight));

            if (entry.Selected)
                EditorGUI.DrawRect(rect, ACTIVE_CELL_COLOR);

            Rect thumbnailRect = new Rect(rect.x + (CELL_WIDTH - THUMBNAIL_SIZE) * .5f, rect.y + 2f, THUMBNAIL_SIZE, THUMBNAIL_SIZE);
            Texture2D preview = AssetPreview.GetAssetPreview(entry.Prefab);

            if (preview)
                GUI.DrawTexture(thumbnailRect, preview, ScaleMode.ScaleToFit);
            else
                GUI.Box(thumbnailRect, EditorGUIUtility.ObjectContent(entry.Prefab, typeof(GameObject)));

            GUI.Label(new Rect(rect.x, rect.y + THUMBNAIL_SIZE + 2f, CELL_WIDTH, LABEL_HEIGHT), entry.Prefab.name, EditorStyles.miniLabel);

            if (weighted)
                DrawWeightField(palette, entry, rect);

            HandleCellClick(settings, palette, entry, index, rect);
        }

        // The share is only meaningful for entries that are actually selected, an
        // unselected weight would read as 0 percent and look broken.
        private void DrawWeightField(PrefabPalette palette, PaletteEntry entry, Rect rect)
        {
            Rect weightRect = new Rect(rect.x + (CELL_WIDTH - WEIGHT_FIELD_WIDTH) * .5f, rect.y + THUMBNAIL_SIZE + LABEL_HEIGHT + 2f, WEIGHT_FIELD_WIDTH, LABEL_HEIGHT);

            EditorGUI.BeginChangeCheck();
            float weight = EditorGUI.DelayedFloatField(weightRect, entry.Weight, EditorStyles.miniTextField);

            if (EditorGUI.EndChangeCheck())
            {
                entry.Weight = weight;
                CommitSelection();
            }

            float total = palette.SelectedWeight;
            string share = entry.Selected && total > 0f ? $"{entry.Weight / total * 100f:0}%" : "-";
            GUI.Label(new Rect(rect.x, weightRect.y + LABEL_HEIGHT, CELL_WIDTH, LABEL_HEIGHT), share, EditorStyles.centeredGreyMiniLabel);
        }

        // Plain click selects only this prefab, Ctrl toggles it in and out of the
        // selection, Shift extends from the last cell that was clicked.
        private void HandleCellClick(PrefabPainterSettings settings, PrefabPalette palette, PaletteEntry entry, int index, Rect rect)
        {
            Event current = Event.current;
            if (current.type != EventType.MouseDown || !rect.Contains(current.mousePosition)) return;

            GameObject prefab = entry.Prefab;

            if (current.button == 0)
            {
                if (current.control || current.command)
                    palette.ToggleSelection(prefab);
                else if (current.shift && _lastClickedIndex >= 0)
                    palette.SelectRange(_lastClickedIndex, index);
                else
                    palette.SelectOnly(prefab);

                _lastClickedIndex = index;
                CommitSelection();
                current.Use();
                return;
            }

            if (current.button != 1) return;

            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("Select Only"), false, () => RunOnPalette(palette, () => palette.SelectOnly(prefab)));
            menu.AddItem(new GUIContent("Toggle In Selection"), entry.Selected, () => RunOnPalette(palette, () => palette.ToggleSelection(prefab)));
            menu.AddItem(new GUIContent("Reset Weight"), false, () => RunOnPalette(palette, () => entry.Weight = PaletteEntry.DEFAULT_WEIGHT));
            menu.AddItem(new GUIContent("Ping In Project"), false, () => EditorGUIUtility.PingObject(prefab));
            menu.AddSeparator(string.Empty);
            menu.AddItem(new GUIContent("Remove"), false, () => Remove(palette, prefab));
            menu.ShowAsContext();
            current.Use();
        }

        private void HandleDrop(PrefabPainterSettings settings, Rect dropRect)
        {
            Event current = Event.current;
            if (!dropRect.Contains(current.mousePosition)) return;

            if (current.type == EventType.DragUpdated)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                current.Use();
                return;
            }

            if (current.type != EventType.DragPerform) return;

            DragAndDrop.AcceptDrag();
            PaletteAssetCollector.Collect(DragAndDrop.objectReferences, settings);
            CommitSelection();
            current.Use();
        }

        private void RunOnPalette(PrefabPalette palette, System.Action action)
        {
            action();
            CommitSelection();
        }

        private void Remove(PrefabPalette palette, GameObject prefab)
        {
            palette.Remove(prefab);
            _lastClickedIndex = -1;
            CommitSelection();
        }

        private void CommitSelection()
        {
            PrefabPainterSettings.instance.Persist();
            SceneView.RepaintAll();
            _owner.Repaint();
        }
    }
}
