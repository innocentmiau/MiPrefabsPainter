using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Placement
{
    // Reaches into the hierarchy without disarming the brush. Painting claims the
    // default control so ordinary clicks cannot change the selection, which is what
    // makes a dedicated mode for it necessary.
    public static class PrefabSelector
    {

        private static readonly List<Object> _selection = new List<Object>();

        public static bool Select(SurfaceHit hit, bool additive)
        {
            if (!hit.Transform) return false;

            // Clicking a painted prop should select the prop, not the mesh child of
            // it the ray happened to land on. Anything that is not a prefab
            // instance is selected as it is.
            GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(hit.Transform.gameObject);
            GameObject target = root ? root : hit.Transform.gameObject;

            return additive ? Toggle(target) : SelectOnly(target);
        }

        private static bool SelectOnly(GameObject target)
        {
            if (Selection.activeGameObject == target && Selection.objects.Length == 1) return false;

            Selection.activeGameObject = target;
            return true;
        }

        // Dragging across a row of props sweeps them all into the selection, and
        // the same drag back over one takes it out again.
        private static bool Toggle(GameObject target)
        {
            _selection.Clear();
            _selection.AddRange(Selection.objects);

            if (!_selection.Remove(target))
                _selection.Add(target);

            Selection.objects = _selection.ToArray();
            _selection.Clear();
            return true;
        }
    }
}
