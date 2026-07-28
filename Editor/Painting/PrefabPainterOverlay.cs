using UnityEditor;
using UnityEditor.Overlays;
using UnityEditor.Toolbars;

namespace MiPrefabsPainter.Painting
{
    // Scene view overlay holding the arm toggle, so the brush can be switched on
    // without the palette window being open.
    [Overlay(typeof(SceneView), OVERLAY_ID, "Mi Prefabs Painter", true, defaultDockZone = DockZone.TopToolbar, defaultDockPosition = DockPosition.Top)]
    public class PrefabPainterOverlay : ToolbarOverlay
    {

        private const string OVERLAY_ID = "mi-prefabs-painter-overlay";

        public PrefabPainterOverlay() : base(PrefabPainterToggle.ID) { }
    }
}
