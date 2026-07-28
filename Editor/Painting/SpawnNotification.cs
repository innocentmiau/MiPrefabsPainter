using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.Painting
{
    // Says what a stroke actually placed, in the corner of the scene view, for a few
    // seconds. Painting is aimed at the cursor and the result can land behind a hill
    // or off the edge of the mesh, so "did that do anything" is a real question, and
    // the honest answers include none. Without this the only way to be sure is to go
    // and count the hierarchy.
    public static class SpawnNotification
    {

        // The fade is the last second of the time on show rather than extra on top of
        // it, so the number in Settings is the whole life of the message.
        private const float FADE_SECONDS = 1f;

        private const float MARGIN = 10f;
        private const float WIDTH = 190f;
        private const float HEIGHT = 22f;

        private static string _message = string.Empty;
        private static double _shownAt;

        public static void Report(int placed)
        {
            _message = placed == 1 ? "Placed 1 instance" : $"Placed {placed} instances";
            _shownAt = EditorApplication.timeSinceStartup;
        }

        // A stroke that placed nothing is the case worth saying out loud, so it gets
        // its own wording rather than a zero.
        public static void ReportNothing()
        {
            _message = "Placed nothing, no surface under the brush";
            _shownAt = EditorApplication.timeSinceStartup;
        }

        public static void Draw(SceneView sceneView, PrefabPainterSettings settings)
        {
            float alpha = ResolveAlpha(settings);
            if (alpha <= 0f) return;

            Handles.BeginGUI();

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);

            GUI.Label(new Rect(sceneView.position.width - WIDTH - MARGIN, MARGIN, WIDTH, HEIGHT), _message, EditorStyles.helpBox);

            GUI.color = previous;
            Handles.EndGUI();

            // Fading needs frames to fade over, and nothing else is asking for them
            // while the cursor sits still.
            sceneView.Repaint();
        }

        private static float ResolveAlpha(PrefabPainterSettings settings)
        {
            if (string.IsNullOrEmpty(_message)) return 0f;

            float life = settings.NotificationSeconds;
            if (life <= 0f) return 0f;

            float elapsed = (float)(EditorApplication.timeSinceStartup - _shownAt);
            if (elapsed >= life) return 0f;

            float fadeStart = Mathf.Max(0f, life - FADE_SECONDS);
            if (elapsed <= fadeStart) return 1f;

            return Mathf.InverseLerp(life, fadeStart, elapsed);
        }
    }
}
