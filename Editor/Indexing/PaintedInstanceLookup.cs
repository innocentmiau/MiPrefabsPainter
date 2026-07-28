using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Placement;

namespace MiPrefabsPainter.Indexing
{
    // Answers "is this thing something the painter put here". Both the eraser and
    // the minimum distance check need it, so the prefab root resolution and the
    // palette membership test live in one place.
    public static class PaintedInstanceLookup
    {

        private const int OVERLAP_BUFFER_SIZE = 64;

        private static readonly Collider[] _overlapBuffer = new Collider[OVERLAP_BUFFER_SIZE];

        // Returns the outermost prefab root the object belongs to, or null when it
        // is not a prefab instance at all, or when the palette is required and this
        // prefab is not in it.
        public static GameObject GetRoot(GameObject candidate, PrefabPainterSettings settings, bool requirePalette)
        {
            if (!candidate) return null;

            GameObject root = PrefabUtility.GetOutermostPrefabInstanceRoot(candidate);
            if (!root) return null;

            if (!requirePalette) return root;

            GameObject source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(root);
            return source && settings.IsInAnyPalette(source) ? root : null;
        }

        // Physics is exact but blind to instances without a collider, and the index
        // covers those, so both are asked. Instances placed earlier in the same
        // stroke are handled by PlacementRegistry, which needs neither.
        //
        // The ghost preview runs this once per scattered sample per repaint, so it
        // uses a shared buffer rather than allocating a collider array each time.
        // A saturated buffer is harmless here: the answer is only ever "is there at
        // least one", and a full buffer already means there is.
        public static bool AnyWithin(Vector3 point, float radius, PrefabPainterSettings settings)
        {
            if (radius <= 0f) return false;

            int count = Physics.OverlapSphereNonAlloc(point, radius, _overlapBuffer, settings.PaintLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (GetRoot(_overlapBuffer[i].gameObject, settings, true)) return true;
            }

            return PaintedInstanceIndex.AnyWithin(point, radius, settings);
        }
    }
}
