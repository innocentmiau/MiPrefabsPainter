using UnityEngine;

namespace MiPrefabsPainter.Placement
{
    // Projects the eight corners of a box onto an axis. Both the real placement and
    // the ghost seat objects with this, on the oriented box rather than a world
    // axis aligned one, so a rotated prop is measured by its actual extent.
    public static class BoundsCorners
    {

        private static readonly Vector3[] SIGNS =
        {
            new Vector3(-1f, -1f, -1f), new Vector3(1f, -1f, -1f),
            new Vector3(-1f, 1f, -1f), new Vector3(1f, 1f, -1f),
            new Vector3(-1f, -1f, 1f), new Vector3(1f, -1f, 1f),
            new Vector3(-1f, 1f, 1f), new Vector3(1f, 1f, 1f)
        };

        // The axis aligned box that contains a transformed box. Folding these over
        // every mesh of a prefab is how the preview reduces it to a single box.
        public static Bounds Transformed(Bounds bounds, Matrix4x4 matrix)
        {
            Bounds result = new Bounds(Corner(bounds, matrix, 0), Vector3.zero);

            for (int i = 1; i < SIGNS.Length; i++)
                result.Encapsulate(Corner(bounds, matrix, i));

            return result;
        }

        private static Vector3 Corner(Bounds bounds, Matrix4x4 matrix, int index) =>
            matrix.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, SIGNS[index]));

        public static float LowestAlong(Bounds bounds, Matrix4x4 matrix, Vector3 axis)
        {
            float lowest = float.MaxValue;

            foreach (Vector3 sign in SIGNS)
            {
                Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, sign);
                lowest = Mathf.Min(lowest, Vector3.Dot(matrix.MultiplyPoint3x4(corner), axis));
            }

            return lowest;
        }
    }
}
