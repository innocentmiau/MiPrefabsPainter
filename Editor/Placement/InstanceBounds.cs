using System.Collections.Generic;
using UnityEngine;

namespace MiPrefabsPainter.Placement
{
    // Measures where the bottom of a painted instance actually is, so props can be
    // seated on the surface by their geometry instead of by wherever the artist
    // happened to leave the pivot.
    public static class InstanceBounds
    {

        // Reused across placements, this runs once per painted instance and the
        // array overload would allocate a fresh one every time.
        private static readonly List<Renderer> _renderers = new List<Renderer>();

        // Distance from the pivot down to the lowest point of the renderers, along
        // the given up axis. Positive when the geometry hangs below the pivot,
        // which is the usual case, and 0 when there is nothing to measure.
        public static float PivotToBase(Transform instance, Vector3 up)
        {
            float lowest = float.MaxValue;
            bool measured = false;

            instance.GetComponentsInChildren(_renderers);

            foreach (Renderer renderer in _renderers)
            {
                if (!renderer.enabled) continue;

                // localBounds with the renderer's own matrix keeps the box oriented
                // with the object, which world space bounds would have flattened
                // into a larger axis aligned box.
                lowest = Mathf.Min(lowest, BoundsCorners.LowestAlong(renderer.localBounds, renderer.transform.localToWorldMatrix, up));
                measured = true;
            }

            if (!measured) return 0f;

            return Vector3.Dot(instance.position, up) - lowest;
        }
    }
}
