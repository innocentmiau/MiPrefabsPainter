using UnityEngine;

namespace MiPrefabsPainter.Configuration
{
    // The clamps a placement value has to survive, in one place. The global setup and
    // a palette's own setup hold the same values and have to clamp them the same way,
    // and two copies of the same Mathf.Max is exactly how they would drift apart.
    public static class PlacementLimits
    {

        public static Vector3 ClampFloor(Vector3 value, float floor) =>
            new Vector3(Mathf.Max(floor, value.x), Mathf.Max(floor, value.y), Mathf.Max(floor, value.z));

        public static Vector3 Max(Vector3 value, Vector3 floor) =>
            new Vector3(Mathf.Max(floor.x, value.x), Mathf.Max(floor.y, value.y), Mathf.Max(floor.z, value.z));
    }
}
