using System.Collections.Generic;
using UnityEngine;

namespace MiPrefabsPainter.Placement
{
    // Remembers where the current stroke already dropped instances. The scene
    // probe only sees instances that have a collider, this sees every one of them,
    // which is what keeps a dense scatter from stacking on itself.
    public class PlacementRegistry
    {

        private readonly List<Vector3> _points = new List<Vector3>();

        public void Clear() => _points.Clear();

        public void Add(Vector3 point) => _points.Add(point);

        public bool IsTooClose(Vector3 point, float minDistance)
        {
            if (minDistance <= 0f) return false;

            float squaredMinimum = minDistance * minDistance;

            foreach (Vector3 placed in _points)
            {
                if ((placed - point).sqrMagnitude < squaredMinimum) return true;
            }

            return false;
        }
    }
}
