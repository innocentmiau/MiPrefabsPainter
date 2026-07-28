using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Placement
{
    // Tracks one press-drag-release gesture. It enforces the spacing between dabs,
    // so dragging across a surface lays down an even trail instead of a pile, and
    // it owns the undo group so a whole stroke collapses into a single undo step
    // instead of one step per instance.
    public class PaintStroke
    {

        private bool _active;
        private int _undoGroup;
        private int _placed;
        private bool _attempted;
        private bool _limitWarned;
        private Vector3 _lastPoint;

        public bool Active => _active;
        public int Placed => _placed;

        // Whether this stroke ever got as far as painting a dab at a surface. It
        // separates the two ways of placing nothing: a click that never found ground
        // to aim at, and one that did and still came back empty. Only the second is
        // worth telling anybody about.
        public bool Attempted => _attempted;

        public void Begin(string undoName)
        {
            _active = true;
            _placed = 0;
            _attempted = false;
            _limitWarned = false;
            _lastPoint = Vector3.positiveInfinity;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(undoName);
            _undoGroup = Undo.GetCurrentGroup();

            // Every dab changes the hierarchy. Held back until the gesture is over
            // so the scene mesh list is rebuilt once instead of once per dab.
            SceneMeshIndex.BeginBatch();
        }

        // A ceiling on one gesture. A wide brush at high density dragged across a
        // scene can spawn thousands of objects before you let go of the button, and
        // undoing that is not the same as never having done it.
        public bool HasRoom(int limit) => limit <= 0 || _placed < limit;

        // How many more this stroke may still place. The sampler is told this rather
        // than the whole ceiling, so a stroke with one place left asks for one
        // candidate instead of asking for the ceiling again and raycasting for
        // hundreds it has no room for.
        public int Remaining(int limit) => limit <= 0 ? int.MaxValue : Mathf.Max(0, limit - _placed);

        public void CountPlaced() => _placed++;

        public void CountAttempt() => _attempted = true;

        // True the first time the ceiling is hit in this stroke, so hitting it
        // reports once instead of once per event for the rest of the drag.
        public bool ShouldReportLimit()
        {
            if (_limitWarned) return false;

            _limitWarned = true;
            return true;
        }

        public void End()
        {
            if (!_active) return;

            _active = false;
            Undo.CollapseUndoOperations(_undoGroup);
            SceneMeshIndex.EndBatch();
        }

        public bool ShouldPlace(Vector3 point, float spacing)
        {
            if (!_active) return false;
            if (float.IsInfinity(_lastPoint.x)) return true;

            return Vector3.Distance(_lastPoint, point) >= spacing;
        }

        public void Mark(Vector3 point) => _lastPoint = point;

        // Where the brush has travelled since the last dab. Zero on the opening dab
        // of a stroke, because one point does not describe a direction yet.
        public Vector3 DirectionTo(Vector3 point)
        {
            if (!_active || float.IsInfinity(_lastPoint.x)) return Vector3.zero;

            return point - _lastPoint;
        }
    }
}
