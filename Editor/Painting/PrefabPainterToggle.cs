using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine.UIElements;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.Painting
{
    // The overlay button itself. It mirrors the shared setting in both directions
    // so the window toolbar and the scene overlay never disagree.
    [EditorToolbarElement(ID, typeof(SceneView))]
    public class PrefabPainterToggle : EditorToolbarToggle
    {

        public const string ID = "mi-prefabs-painter-overlay/toggle";

        public PrefabPainterToggle()
        {
            text = "Paint";
            tooltip = "Arm prefab painting in this scene view. Pick the prefab in Tools > Mi Prefabs Painter.";

            SetValueWithoutNotify(PrefabPainterSettings.instance.PaintEnabled);
            this.RegisterValueChangedCallback(OnValueChanged);
            RegisterCallback<AttachToPanelEvent>(OnAttach);
            RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        private void OnValueChanged(ChangeEvent<bool> evt)
        {
            PrefabPainterSettings.instance.SetPaintEnabled(evt.newValue);
        }

        // Overlays detach and reattach their elements whenever the overlay is
        // docked, moved, collapsed or rebuilt. Binding here instead of in the
        // constructor means the subscription comes back every time, and the button
        // resyncs on attach in case the setting changed while it was detached.
        private void OnAttach(AttachToPanelEvent evt)
        {
            PrefabPainterSettings.PaintEnabledChanged -= OnSettingsChanged;
            PrefabPainterSettings.PaintEnabledChanged += OnSettingsChanged;
            OnSettingsChanged();
        }

        private void OnDetach(DetachFromPanelEvent evt)
        {
            PrefabPainterSettings.PaintEnabledChanged -= OnSettingsChanged;
        }

        private void OnSettingsChanged()
        {
            SetValueWithoutNotify(PrefabPainterSettings.instance.PaintEnabled);
        }
    }
}
