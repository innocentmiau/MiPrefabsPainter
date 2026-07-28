using System.Collections.Generic;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Sampling
{
    // Produces one candidate per empty lattice cell under the brush, jittered
    // inside its own cell rather than thrown anywhere in the brush.
    //
    // Scattering uniformly across the whole brush is what let a second pass pile
    // instances onto ground that was already planted: the shortfall was worked out
    // over the whole area, then spent wherever the dice fell, including on the part
    // that was already full. Cells cannot do that. A cell either holds something or
    // it does not, and one that does is skipped.
    public static class FoliageGridSampler
    {

        // A hair under half a cell, so a fully jittered instance still lands inside
        // the cell that offered it and is found there again next time.
        private const float JITTER_LIMIT = .49f;

        // How many times more cells than samples before listing them all stops being
        // worth it. Below this the list is short and knowing every free cell is worth
        // having, above it the list is mostly cells that will never be looked at.
        private const int ENUMERATION_LIMIT = 4;

        // Draws allowed per sample wanted. A quarter of the range falls outside the
        // brush, and occupied cells cost a draw as well, so there has to be slack. A
        // ceiling rather than a promise: ground that is already full would otherwise
        // draw forever looking for a cell that is not there.
        private const int ATTEMPTS_PER_SAMPLE = 8;

        private static readonly List<GameObject> _existing = new List<GameObject>();
        private static readonly List<Vector2Int> _free = new List<Vector2Int>();
        private static readonly HashSet<Vector2Int> _occupied = new HashSet<Vector2Int>();

        public static void Sample(SurfaceHit center, PrefabPainterSettings settings, int maxSamples, List<SurfaceHit> results)
        {
            results.Clear();
            if (maxSamples <= 0 || settings.BrushRadius <= 0f) return;

            float cellSize = settings.FoliageCellSize;

            // Everything below works in the lattice frame. In the world frame that
            // is the same space it always was, so nothing changes for it.
            LatticeFrame frame = LatticeFrame.Resolve(settings);
            Vector3 latticeCenter = frame.ToLattice(center.Point);
            FoliageGrid.ResolveAxes(frame.DirectionToLattice(center.Normal), out int axisA, out int axisB, out int axisUp);

            BuildOccupancy(center, settings, frame, cellSize, axisA, axisB);
            Fill(center, latticeCenter, settings, frame, cellSize, axisA, axisB, maxSamples, results);

            _occupied.Clear();
            _existing.Clear();
            _free.Clear();
        }

        // Everything already standing on this ground claims its cell before a single
        // candidate is generated.
        private static void BuildOccupancy(SurfaceHit center, PrefabPainterSettings settings, LatticeFrame frame, float cellSize, int axisA, int axisB)
        {
            _occupied.Clear();
            float band = FoliageGrid.SurfaceBand(cellSize, settings.BrushRadius);

            // A margin of one cell, so an instance just outside the brush still
            // claims the cell it shares with the edge of it.
            PaintedInstanceIndex.CollectSelectedWithin(center.Point, settings.BrushRadius + cellSize, settings, _existing);

            foreach (GameObject instance in _existing)
            {
                Vector3 position = instance.transform.position;

                // Distance from the face rather than a quantised height, so ground
                // sitting exactly on a boundary cannot fall to either side of it.
                // Measured in world space, where the face and the band both live.
                if (Mathf.Abs(Vector3.Dot(position - center.Point, center.Normal)) > band) continue;

                Vector3 latticePosition = frame.ToLattice(position);

                _occupied.Add(new Vector2Int(FoliageGrid.CellIndex(latticePosition[axisA], cellSize), FoliageGrid.CellIndex(latticePosition[axisB], cellSize)));
            }
        }

        private static void Fill(SurfaceHit center, Vector3 latticeCenter, PrefabPainterSettings settings, LatticeFrame frame, float cellSize, int axisA, int axisB, int maxSamples, List<SurfaceHit> results)
        {
            if (maxSamples <= 0) return;

            float radius = settings.BrushRadius;

            FoliageGrid.CellRange(latticeCenter, cellSize, radius, axisA, out int firstA, out int lastA);
            FoliageGrid.CellRange(latticeCenter, cellSize, radius, axisB, out int firstB, out int lastB);

            FillContext fill = new FillContext(center, latticeCenter, settings, frame, cellSize, axisA, axisB);

            // Cells go up with the density, the number of instances that can come out
            // of one dab does not. A cell is a tenth of a metre across at a density of
            // a hundred, so a fifty metre brush covers a million of them, and walking
            // all of them to pick two hundred and fifty was the whole of the cost of
            // raising the density. The visible result never changed, which is exactly
            // how it went unnoticed.
            //
            // So past a point the cells are drawn at random instead of enumerated. The
            // enumeration is kept for when there are few enough cells that drawing
            // would keep landing on the same ones, and for when nearly all of them are
            // wanted anyway.
            long cellCount = (long)(lastA - firstA + 1) * (lastB - firstB + 1);

            if (cellCount > (long)maxSamples * ENUMERATION_LIMIT)
            {
                DrawCells(fill, firstA, lastA, firstB, lastB, maxSamples, results);
                return;
            }

            CollectFreeCells(latticeCenter, settings, cellSize, axisA, axisB);
            ShuffleCells(fill, maxSamples, results);
        }

        // Every free cell is known, so the ones used are drawn from that list without
        // replacement. Fisher Yates a step at a time, so whatever number of cells ends
        // up being used is a uniform sample of the free ones, and a cell skipped for
        // having no ground under it costs the next draw nothing.
        //
        // A regular step through the list would be cheaper and is what this used to
        // do. It is not a sample: the list is built column by column, so evenly spaced
        // indices into it lay the survivors out in diagonal chains across the brush,
        // and no amount of cell jitter hides that.
        private static void ShuffleCells(in FillContext fill, int maxSamples, List<SurfaceHit> results)
        {
            for (int i = 0; i < _free.Count && results.Count < maxSamples; i++)
            {
                int pick = Random.Range(i, _free.Count);
                Vector2Int cell = _free[pick];

                _free[pick] = _free[i];
                _free[i] = cell;

                TryPlace(fill, cell, results);
            }
        }

        // Far more cells than can be used, so they are picked out of the range rather
        // than listed first. Uniform over the range and then tested against the brush,
        // which rejects the corners of the square the range describes and leaves the
        // draw uniform over the circle.
        private static void DrawCells(in FillContext fill, int firstA, int lastA, int firstB, int lastB, int maxSamples, List<SurfaceHit> results)
        {
            long attempts = (long)maxSamples * ATTEMPTS_PER_SAMPLE;

            for (long attempt = 0; attempt < attempts && results.Count < maxSamples; attempt++)
            {
                Vector2Int cell = new Vector2Int(Random.Range(firstA, lastA + 1), Random.Range(firstB, lastB + 1));

                // Already holding something, or already drawn this dab. Placing marks
                // the cell, so the same one cannot come up twice.
                if (_occupied.Contains(cell)) continue;
                if (!FoliageGrid.CellInBrush(cell.x, cell.y, fill.LatticeCenter, fill.CellSize, fill.Settings.BrushRadius, fill.AxisA, fill.AxisB)) continue;

                TryPlace(fill, cell, results);
            }
        }

        // Everything one fill needs that does not change from cell to cell. Passed
        // along rather than kept in fields, so nothing survives a call by accident.
        private readonly struct FillContext
        {

            public readonly SurfaceHit Center;
            public readonly Vector3 LatticeCenter;
            public readonly PrefabPainterSettings Settings;
            public readonly LatticeFrame Frame;
            public readonly float CellSize;
            public readonly float Jitter;
            public readonly float Height;
            public readonly int AxisA;
            public readonly int AxisB;

            public FillContext(SurfaceHit center, Vector3 latticeCenter, PrefabPainterSettings settings, LatticeFrame frame, float cellSize, int axisA, int axisB)
            {
                Center = center;
                LatticeCenter = latticeCenter;
                Settings = settings;
                Frame = frame;
                CellSize = cellSize;
                AxisA = axisA;
                AxisB = axisB;
                Jitter = settings.FoliageJitter * cellSize * JITTER_LIMIT;
                Height = SurfaceProjection.ResolveHeight(settings.BrushRadius);
            }
        }

        // A cell with no ground under it simply produces nothing. Both callers count
        // what came back rather than what was tried, so there is no answer to return.
        private static void TryPlace(in FillContext fill, Vector2Int cell, List<SurfaceHit> results)
        {
            Vector3 candidate = fill.LatticeCenter;
            candidate[fill.AxisA] = FoliageGrid.CellCenter(cell.x, fill.CellSize) + Random.Range(-fill.Jitter, fill.Jitter);
            candidate[fill.AxisB] = FoliageGrid.CellCenter(cell.y, fill.CellSize) + Random.Range(-fill.Jitter, fill.Jitter);

            if (!SurfaceProjection.TryProject(fill.Frame.ToWorld(candidate), fill.Center, fill.Settings, fill.Height, out SurfaceHit hit)) return;

            _occupied.Add(cell);
            results.Add(hit);
        }

        // No raycasts here, so listing the free cells is cheap per cell. It is only
        // cheap overall while there are not many of them, which is why the caller
        // stops asking for this once the density puts the count out of proportion to
        // what a dab can use.
        private static void CollectFreeCells(Vector3 latticeCenter, PrefabPainterSettings settings, float cellSize, int axisA, int axisB)
        {
            _free.Clear();
            float radius = settings.BrushRadius;

            FoliageGrid.CellRange(latticeCenter, cellSize, radius, axisA, out int firstA, out int lastA);
            FoliageGrid.CellRange(latticeCenter, cellSize, radius, axisB, out int firstB, out int lastB);

            for (int a = firstA; a <= lastA; a++)
            {
                for (int b = firstB; b <= lastB; b++)
                {
                    Vector2Int cell = new Vector2Int(a, b);

                    if (_occupied.Contains(cell)) continue;
                    if (!FoliageGrid.CellInBrush(a, b, latticeCenter, cellSize, radius, axisA, axisB)) continue;

                    _free.Add(cell);
                }
            }
        }

    }
}
