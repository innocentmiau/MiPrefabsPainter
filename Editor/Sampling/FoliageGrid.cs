using UnityEngine;

namespace MiPrefabsPainter.Sampling
{
    // The lattice foliage fills. One instance per cell of side 1/sqrt(density)
    // gives exactly that density per square metre, and because the lattice is
    // anchored to world space rather than to the brush, the same cells come up
    // again wherever the brush is moved to. That is what stops a second pass over
    // ground that is already planted from finding room in it.
    public static class FoliageGrid
    {

        // How far off the face an instance may be and still count as standing on
        // the same ground. Measured as a distance rather than quantised into
        // levels: quantising put a hard boundary at every multiple of the level
        // size, and ground sitting exactly on one of them, y = 0 being the obvious
        // case, landed on either side of it by a rounding error.
        //
        // Generous enough that a slope inside the brush stays one surface, tight
        // enough that a storey above is a different one.
        public static float SurfaceBand(float cellSize, float brushRadius) => Mathf.Max(cellSize * 2f, brushRadius * .75f);

        // The lattice lies in the two world axes the face is most parallel to, so
        // ground uses X and Z and a wall uses the two axes in its own plane. Either
        // way the axes are world axes, which is what keeps it anchored.
        public static void ResolveAxes(Vector3 normal, out int axisA, out int axisB, out int axisUp)
        {
            Vector3 magnitude = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));

            if (magnitude.y >= magnitude.x && magnitude.y >= magnitude.z)
            {
                axisA = 0;
                axisB = 2;
                axisUp = 1;
                return;
            }

            if (magnitude.x >= magnitude.z)
            {
                axisA = 1;
                axisB = 2;
                axisUp = 0;
                return;
            }

            axisA = 0;
            axisB = 1;
            axisUp = 2;
        }

        public static int CellIndex(float coordinate, float cellSize) => Mathf.FloorToInt(coordinate / cellSize);

        public static float CellCenter(int index, float cellSize) => (index + .5f) * cellSize;

        // Membership is decided by the cell's own centre, never by the jittered
        // point inside it. Deciding it from the jitter made an edge cell come and
        // go with the dice, and meant the ring drawn on screen was not the set of
        // cells that would actually be filled. One test, used by both.
        public static bool CellInBrush(int a, int b, Vector3 center, float cellSize, float radius, int axisA, int axisB)
        {
            float offsetA = CellCenter(a, cellSize) - center[axisA];
            float offsetB = CellCenter(b, cellSize) - center[axisB];

            return offsetA * offsetA + offsetB * offsetB <= radius * radius;
        }

        public static void CellRange(Vector3 center, float cellSize, float radius, int axis, out int first, out int last)
        {
            first = CellIndex(center[axis] - radius, cellSize);
            last = CellIndex(center[axis] + radius, cellSize);
        }
    }
}
