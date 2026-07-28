using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Diagnostics;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Placement;
using MiPrefabsPainter.Sampling;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Painting
{
    // Drives painting from the scene view. While the brush is armed the default
    // control is claimed so clicks paint instead of changing the selection, and
    // alt is left alone so camera orbiting keeps working.
    [InitializeOnLoad]
    public static class PrefabPainterSceneHook
    {

        private const float PAINT_RAY_DISTANCE = 100000f;
        private const float RADIUS_MIN_STEP = .1f;
        private const float RADIUS_STEP_FRACTION = .1f;

        private static readonly PaintStroke _stroke = new PaintStroke();
        private static readonly PlacementRegistry _registry = new PlacementRegistry();
        private static readonly List<SurfaceHit> _samples = new List<SurfaceHit>();

        private static SurfaceHit _cursorHit;
        private static bool _cursorHasHit;

        static PrefabPainterSceneHook()
        {
            SceneView.duringSceneGui += OnSceneGui;
        }

        private static void OnSceneGui(SceneView sceneView)
        {
            PrefabPainterSettings settings = PrefabPainterSettings.instance;
            if (!settings.PaintEnabled) return;

            Event current = Event.current;
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

            // The repaint that follows draws the resized brush, nothing else in
            // this pass would be looking at an up to date radius.
            if (HandleBrushScroll(sceneView, settings, current)) return;

            PaintMode mode = ResolveMode(settings, current);
            bool hasHit = TryRaycastCursor(settings, current, out SurfaceHit hit);

            // Handles draw during a repaint and nowhere else, so working any of this
            // out on the other events is pure cost. It is not a small amount of work
            // either: the lattice outline walks every cell under the brush.
            if (hasHit && current.type == EventType.Repaint)
            {
                PrefabPainterBrushGizmo.DrawBrush(hit, settings, mode, PlacementFilter.PassesSlope(hit, settings));

                if (mode == PaintMode.PAINT && PaintSampler.UsesGrid(settings))
                    PrefabPainterBrushGizmo.DrawFoliageGrid(hit, settings);

                // The ghost runs the per sample filter itself rather than the
                // centre slope test, so a brush straddling the edge of the slope
                // range previews exactly the instances that would survive it.
                if (settings.ShowGhost && mode == PaintMode.PAINT)
                    PrefabGhostRenderer.Draw(hit, settings, _stroke.DirectionTo(hit.Point));
            }

            PrefabPainterBrushGizmo.DrawHint(sceneView, settings, mode, _stroke.Placed);
            SpawnNotification.Draw(sceneView, settings);
            HandleInput(settings, current, mode, hasHit, hit);

            if (current.type == EventType.MouseMove || current.type == EventType.MouseDrag)
                sceneView.Repaint();
        }

        // Shift and the wheel resize the brush, adding Ctrl changes the density
        // instead. Shift is the brush modifier here because plain Ctrl is already
        // the eraser flip, and a bare wheel has to stay as the camera zoom.
        private static bool HandleBrushScroll(SceneView sceneView, PrefabPainterSettings settings, Event current)
        {
            if (current.type != EventType.ScrollWheel || !current.shift) return false;

            // Wheel up is a negative delta, and only the sign matters here.
            bool up = current.delta.y < 0f;

            if (current.control || current.command)
                settings.BrushDensity += up ? 1 : -1;
            else
                settings.BrushRadius += ResolveRadiusStep(settings) * (up ? 1f : -1f);

            settings.Persist();
            current.Use();
            sceneView.Repaint();
            return true;
        }

        // A fraction of the current radius so the brush grows smoothly at any size,
        // with a floor so it can still climb away from zero.
        private static float ResolveRadiusStep(PrefabPainterSettings settings) =>
            Mathf.Max(RADIUS_MIN_STEP, settings.BrushRadius * RADIUS_STEP_FRACTION);

        // Ctrl (or Cmd) flips to the eraser and back, so it is always one modifier
        // away. Select is the exception: there Ctrl adds to the selection, so it
        // must leave the mode alone.
        private static PaintMode ResolveMode(PrefabPainterSettings settings, Event current)
        {
            if (settings.Mode == PaintMode.SELECT) return PaintMode.SELECT;
            if (!current.control && !current.command) return settings.Mode;

            return settings.Mode == PaintMode.ERASE ? PaintMode.PAINT : PaintMode.ERASE;
        }

        private static bool TryRaycastCursor(PrefabPainterSettings settings, Event current, out SurfaceHit hit)
        {
            // Repaint follows Layout in the same frame with the same cursor, so
            // reuse that result rather than walking the scene twice per frame.
            if (current.type == EventType.Repaint)
            {
                hit = _cursorHit;
                return _cursorHasHit;
            }

            Ray ray = HandleUtility.GUIPointToWorldRay(current.mousePosition);
            _cursorHasHit = SurfaceRaycaster.TryRaycast(ray, PAINT_RAY_DISTANCE, settings.PaintLayers, settings.UseMeshFallback, out _cursorHit);

            hit = _cursorHit;
            return _cursorHasHit;
        }

        private static void HandleInput(PrefabPainterSettings settings, Event current, PaintMode mode, bool hasHit, SurfaceHit hit)
        {
            if (current.alt || current.button != 0) return;

            if (current.type == EventType.MouseDown)
            {
                _stroke.Begin(ResolveUndoLabel(mode));
                _registry.Clear();
                PrefabPicker.ResetSequence();

                // Reset here rather than anywhere else: a stroke is the unit that has
                // to be reproducible, and this is where one begins.
                if (settings.UseStrokeSeed)
                    Random.InitState(settings.StrokeSeed);

                WarnIfNothingToPaint(settings, mode);
                TryApply(settings, current, mode, hasHit, hit);
                return;
            }

            if (current.type == EventType.MouseDrag)
            {
                // Paint On Drag is a painting option. Sweeping the eraser, the
                // selector or the replacer is the only way to use them at all.
                if (mode == PaintMode.PAINT && !settings.ContinuousStroke) return;
                if (!hasHit || !_stroke.ShouldPlace(hit.Point, ResolveSpacing(settings, mode))) return;

                TryApply(settings, current, mode, true, hit);
                return;
            }

            if (current.type == EventType.MouseUp)
            {
                // Reported per stroke rather than per dab: a drag is one action as far
                // as anyone watching is concerned, and a running count that reset
                // itself every few pixels would be unreadable.
                if (mode == PaintMode.PAINT)
                    ReportStroke();

                _stroke.End();

                // Release is the one moment nothing is waiting on the index, and it
                // is right after a stroke has finished creating or destroying the
                // entries that make compacting worth doing.
                PaintedInstanceIndex.Compact();
            }
        }

        // Only a stroke that tried to paint has anything to report. Pressing and
        // releasing without moving over a surface is not a result worth announcing.
        private static void ReportStroke()
        {
            if (_stroke.Placed > 0)
            {
                SpawnNotification.Report(_stroke.Placed);
                return;
            }

            if (_stroke.Attempted)
                SpawnNotification.ReportNothing();
        }

        // Spacing paces the paint brush so instances do not pile up. Nothing piles
        // up in the other modes, they should reach everything the sweep passes over.
        private static float ResolveSpacing(PrefabPainterSettings settings, PaintMode mode) =>
            mode == PaintMode.PAINT ? settings.StrokeSpacing : 0f;

        private static string ResolveUndoLabel(PaintMode mode)
        {
            if (mode == PaintMode.ERASE) return PrefabEraser.UNDO_LABEL;
            if (mode == PaintMode.REPLACE) return PrefabReplacer.UNDO_LABEL;

            return PrefabPlacer.UNDO_LABEL;
        }

        private static void TryApply(PrefabPainterSettings settings, Event current, PaintMode mode, bool hasHit, SurfaceHit hit)
        {
            if (!hasHit) return;
            if (!Act(settings, current, mode, hit)) return;

            _stroke.Mark(hit.Point);
            current.Use();
        }

        private static bool Act(PrefabPainterSettings settings, Event current, PaintMode mode, SurfaceHit hit)
        {
            if (mode == PaintMode.ERASE) return PrefabEraser.Erase(hit, settings) > 0;
            if (mode == PaintMode.REPLACE) return PrefabReplacer.Replace(hit, settings) > 0;
            if (mode == PaintMode.SELECT) return PrefabSelector.Select(hit, IsAdditiveSelect(current));

            return Paint(settings, hit);
        }

        // A drag is a sweep, and a sweep that replaced the selection on every event
        // would only ever leave the last thing it touched selected.
        private static bool IsAdditiveSelect(Event current) =>
            current.control || current.command || current.shift || current.type == EventType.MouseDrag;

        private static bool Paint(PrefabPainterSettings settings, SurfaceHit hit)
        {
            // Asked before anything is worked out, not after. Sampling a dab is the
            // expensive part of painting, and a stroke that has hit its ceiling used
            // to run the whole of it, raycast every candidate, and only then find out
            // there was no room for any of them. Held down at the limit, that was a
            // full dab's work per event for nothing.
            if (!_stroke.HasRoom(settings.MaxInstancesPerStroke))
            {
                ReportStrokeLimit(settings);
                return false;
            }

            _stroke.CountAttempt();

            // Read before the stroke is marked, so this is the travel that led to
            // this dab rather than a zero length step.
            Vector3 strokeDirection = _stroke.DirectionTo(hit.Point);

            PaintSampler.Sample(hit, settings, ResolveBudget(hit, settings), _samples);
            PaintDebugRecorder.BeginDab(hit.Point, settings, _samples.Count);
            bool placed = false;

            foreach (SurfaceHit sample in _samples)
            {
                if (!_stroke.HasRoom(settings.MaxInstancesPerStroke))
                {
                    ReportStrokeLimit(settings);
                    break;
                }

                PlacementOutcome outcome = PlacementFilter.Evaluate(sample, settings, _registry);

                if (outcome != PlacementOutcome.ALLOWED)
                {
                    PaintDebugRecorder.Record(sample.Point, outcome, null);
                    continue;
                }

                GameObject prefab = PrefabPicker.Next(settings);
                if (!PrefabPlacer.Place(prefab, sample, settings, strokeDirection)) continue;

                PaintDebugRecorder.Record(sample.Point, outcome, prefab.name);

                // Only points that actually received an instance block their
                // neighbours, otherwise a rejected sample would carve a hole.
                _registry.Add(sample.Point);
                _stroke.CountPlaced();
                placed = true;
            }

            return placed;
        }

        // The grid works out its own count from the cells it finds empty, so all it
        // needs handing is a ceiling. The uniform scatter has to be told outright.
        //
        // Either way the answer is capped by what the stroke has left. Handing over
        // the whole ceiling on every dab meant a stroke with one place left still
        // asked for a full dab's worth of candidates and raycast all of them, only to
        // throw away everything past the first.
        private static int ResolveBudget(SurfaceHit hit, PrefabPainterSettings settings)
        {
            int remaining = _stroke.Remaining(settings.MaxInstancesPerStroke);

            if (!PaintSampler.UsesGrid(settings)) return Mathf.Min(FoliageBudget.Resolve(hit, settings), remaining);

            return remaining;
        }

        private static void ReportStrokeLimit(PrefabPainterSettings settings)
        {
            if (!_stroke.ShouldReportLimit()) return;

            Debug.LogWarning($"Mi Prefabs Painter stopped at the stroke limit of {settings.MaxInstancesPerStroke} instances. Release and paint again to continue, or raise Max Per Stroke in the Brush options.");
        }

        private static void WarnIfNothingToPaint(PrefabPainterSettings settings, PaintMode mode)
        {
            if (mode == PaintMode.ERASE || settings.HasAnyPrefab) return;

            Debug.LogWarning("Mi Prefabs Painter has no prefab selected. Add one from Tools > Mi Prefabs Painter.");
        }
    }
}
