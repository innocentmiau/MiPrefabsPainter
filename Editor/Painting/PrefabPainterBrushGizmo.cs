using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Placement;
using MiPrefabsPainter.Sampling;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Painting
{
    // Scene view feedback for the brush, the ring shows where instances land and
    // the pin shows which way up they will be placed on the face under the cursor.
    public static class PrefabPainterBrushGizmo
    {

        private const float POINT_RADIUS = .12f;
        private const float PIN_LENGTH = .6f;
        private const float HINT_HEIGHT = 24f;
        private const float HINT_WIDTH = 460f;
        private const float MAX_GRID_LINES = 64f;

        private static readonly Color PAINT_COLOR = new Color(.3f, 1f, .45f, .9f);
        private static readonly Color ERASE_COLOR = new Color(1f, .35f, .3f, .9f);
        private static readonly Color BLOCKED_COLOR = new Color(.55f, .55f, .55f, .7f);
        private static readonly Color SELECT_COLOR = new Color(.35f, .65f, 1f, .9f);
        private static readonly Color REPLACE_COLOR = new Color(1f, .8f, .3f, .9f);
        private static readonly Color GRID_COLOR = new Color(.3f, 1f, .45f, .16f);
        private static readonly Color GRID_RIM_COLOR = new Color(.3f, 1f, .45f, .95f);

        private static readonly List<Vector3> _interiorPoints = new List<Vector3>();
        private static readonly List<Vector3> _rimPoints = new List<Vector3>();

        private static Vector3[] _interior = new Vector3[0];
        private static Vector3[] _rim = new Vector3[0];

        // The run of cells the brush covers in each row and in each column. Two of
        // these describe the whole outline, because a circle crosses any row of the
        // lattice in one unbroken stretch.
        private static int[] _rowLo = new int[0];
        private static int[] _rowHi = new int[0];
        private static int[] _columnLo = new int[0];
        private static int[] _columnHi = new int[0];


        private static Vector3 _gridPoint;
        private static Vector3 _gridNormal;
        private static int _gridKey;
        private static bool _hasGrid;

        public static void DrawBrush(SurfaceHit hit, PrefabPainterSettings settings, PaintMode mode, bool allowed)
        {
            float handleSize = HandleUtility.GetHandleSize(hit.Point);
            float radius = settings.BrushRadius > 0f ? settings.BrushRadius : POINT_RADIUS * handleSize;
            Vector3 up = SurfaceOrientation.ResolveUp(hit.Normal, settings);
            Color color = ResolveColor(mode, allowed);

            Handles.color = color;

            // While filling, the stepped rim of the cells is the brush, and a smooth
            // ring over the top of it would only claim ground the cells do not cover.
            if (!PaintSampler.UsesGrid(settings) || mode != PaintMode.PAINT)
                DrawExtent(hit, settings, radius, color);

            Handles.DrawLine(hit.Point, hit.Point + up * (PIN_LENGTH * handleSize));

            // A second ring at the minimum distance shows how far apart the brush
            // is about to keep the instances it drops.
            if (settings.EffectiveMinDistance > 0f && mode == PaintMode.PAINT && !PaintSampler.UsesGrid(settings))
                Handles.DrawWireDisc(hit.Point, hit.Normal, settings.EffectiveMinDistance);
        }

        // The ring is a circle on the plane of the face and nowhere else, which over
        // any real ground is a claim about area that is not true. Realistic Area drops
        // the disc onto the surface instead and highlights what it lands on.
        //
        // A brush with no radius is a single point, and there is no area to project,
        // so that keeps the ring whatever the option says.
        private static void DrawExtent(SurfaceHit hit, PrefabPainterSettings settings, float radius, Color color)
        {
            if (settings.RealisticArea && settings.BrushRadius > 0f)
            {
                BrushAreaMesh.Draw(hit, settings, color);
                return;
            }

            Handles.DrawWireDisc(hit.Point, hit.Normal, radius);
        }

        // Only painting cares about the slope range, so grey only ever means "this
        // face is outside the slope range and painting here would do nothing".
        private static Color ResolveColor(PaintMode mode, bool allowed)
        {
            if (mode == PaintMode.ERASE) return ERASE_COLOR;
            if (mode == PaintMode.SELECT) return SELECT_COLOR;
            if (mode == PaintMode.REPLACE) return REPLACE_COLOR;

            return allowed ? PAINT_COLOR : BLOCKED_COLOR;
        }

        // The lattice foliage fills, drawn on the plane of the face under the
        // cursor. Every cell that will be filled is outlined, so the brush reads as
        // the stepped shape it actually is rather than as a smooth circle that
        // happens to be sampled on a grid.
        //
        // Two draw calls for the whole lattice, whatever size it is. It used to be
        // four Handles.DrawLine per cell, with every interior edge drawn twice over,
        // once from the cell on each side, which on a wide brush at a fine density
        // ran to tens of thousands of immediate mode calls per repaint. That is what
        // made the scene view crawl while the cursor moved.
        //
        // What replaces it: a circle crosses any row of the lattice in one unbroken
        // run, so a whole row of cell edges is one line, split at most three ways
        // into the stretch it shares with the row beside it and a rim piece at each
        // end. A hundred cell brush went from tens of thousands of segments to a few
        // hundred, and they go down in two batched calls rather than one at a time.
        public static void DrawFoliageGrid(SurfaceHit hit, PrefabPainterSettings settings)
        {
            EnsureGridResolved(hit, settings);

            if (_interior.Length > 0)
            {
                Handles.color = GRID_COLOR;
                Handles.DrawLines(_interior);
            }

            if (_rim.Length > 0)
            {
                Handles.color = GRID_RIM_COLOR;
                Handles.DrawLines(_rim);
            }
        }

        // The outline only changes when the cursor moves onto different ground or an
        // option that shapes the lattice changes. Everything else the scene view
        // repaints for leaves it exactly as it was, so it is worked out once and then
        // redrawn from the two arrays.
        private static void EnsureGridResolved(SurfaceHit hit, PrefabPainterSettings settings)
        {
            int key = ResolveGridKey(settings);

            if (_hasGrid && key == _gridKey && hit.Point == _gridPoint && hit.Normal == _gridNormal) return;

            BuildGrid(hit, settings);

            _gridKey = key;
            _gridPoint = hit.Point;
            _gridNormal = hit.Normal;
            _hasGrid = true;
        }

        private static int ResolveGridKey(PrefabPainterSettings settings)
        {
            System.HashCode hash = new System.HashCode();

            hash.Add(settings.PreviewStateHash);

            // An aligned lattice hangs off the Scope Root, so turning that root turns
            // every cell drawn here.
            if (settings.GridAlignment == GridAlignment.SCOPE_ROOT)
            {
                hash.Add(settings.ScopeRoot?.position ?? Vector3.zero);
                hash.Add(settings.ScopeRoot?.rotation ?? Quaternion.identity);
            }

            return hash.ToHashCode();
        }

        private static void BuildGrid(SurfaceHit hit, PrefabPainterSettings settings)
        {
            float cellSize = settings.FoliageCellSize;
            float radius = settings.BrushRadius;

            // Past this the cells are closer together than they are readable, and
            // drawing them is just cost.
            if (radius / cellSize > MAX_GRID_LINES)
            {
                _interiorPoints.Clear();
                _rimPoints.Clear();
                Store();
                return;
            }

            // Drawn from the same frame the sampler fills in, so an aligned lattice
            // is drawn aligned. The whole point of outlining the cells is that the
            // outline is where the instances will go.
            LatticeFrame frame = LatticeFrame.Resolve(settings);
            Vector3 center = frame.ToLattice(hit.Point);

            FoliageGrid.ResolveAxes(frame.DirectionToLattice(hit.Normal), out int axisA, out int axisB, out int axisUp);
            FoliageGrid.CellRange(center, cellSize, radius, axisA, out int firstA, out int lastA);
            FoliageGrid.CellRange(center, cellSize, radius, axisB, out int firstB, out int lastB);

            // The lattice is anchored to the world, so the circle slides over a grid
            // that stays put and the stepped rim genuinely re-forms as the cursor
            // moves. Holding on to the previous runs and rebuilding only when they
            // move was tried and measured: at a brush thirty cells across it skipped
            // one frame in a hundred, because across that many rows some row's run
            // always flips. The outline is worked out afresh each time it is asked
            // for, and it is cheap enough to be.
            ResolveRuns(center, cellSize, radius, axisA, axisB, firstB, lastB, true, ref _rowLo, ref _rowHi);
            ResolveRuns(center, cellSize, radius, axisA, axisB, firstA, lastA, false, ref _columnLo, ref _columnHi);

            _interiorPoints.Clear();
            _rimPoints.Clear();

            // Lines running along A sit on the boundaries between rows, and lines
            // running along B on the boundaries between columns. One pass each.
            BuildLines(center, frame, cellSize, axisA, axisB, firstB, lastB, _rowLo, _rowHi);
            BuildLines(center, frame, cellSize, axisB, axisA, firstA, lastA, _columnLo, _columnHi);

            Store();
        }

        // Where the brush starts and stops in each row, worked out from the circle
        // instead of by testing every cell in it. A row of a circle is one unbroken
        // run, so its two ends are the whole answer, and finding them is a square root
        // rather than a walk.
        private static void ResolveRuns(Vector3 center, float cellSize, float radius, int axisA, int axisB, int first, int last, bool alongA, ref int[] lows, ref int[] highs)
        {
            int count = last - first + 1;

            if (lows.Length < count)
            {
                lows = new int[count];
                highs = new int[count];
            }

            float centerAlong = center[alongA ? axisA : axisB];
            float centerAcross = center[alongA ? axisB : axisA];

            for (int i = 0; i < count; i++)
            {
                int across = first + i;
                float offset = FoliageGrid.CellCenter(across, cellSize) - centerAcross;
                float squared = radius * radius - offset * offset;

                if (squared < 0f)
                {
                    lows[i] = 0;
                    highs[i] = -1;
                    continue;
                }

                float half = Mathf.Sqrt(squared);
                int lo = Mathf.CeilToInt((centerAlong - half) / cellSize - .5f);
                int hi = Mathf.FloorToInt((centerAlong + half) / cellSize - .5f);

                // The outline has to be the cells that will actually be filled, and
                // rounding at the rim can land a cell either side of the test the
                // sampler uses. Both ends are nudged until they agree with it, which
                // is a comparison or two, not a scan.
                while (lo <= hi && !CellIn(lo, across, alongA, center, cellSize, radius, axisA, axisB)) lo++;
                while (hi >= lo && !CellIn(hi, across, alongA, center, cellSize, radius, axisA, axisB)) hi--;
                while (CellIn(lo - 1, across, alongA, center, cellSize, radius, axisA, axisB)) lo--;
                while (CellIn(hi + 1, across, alongA, center, cellSize, radius, axisA, axisB)) hi++;

                lows[i] = lo;
                highs[i] = hi;
            }
        }

        private static bool CellIn(int along, int across, bool alongA, Vector3 center, float cellSize, float radius, int axisA, int axisB) =>
            alongA
                ? FoliageGrid.CellInBrush(along, across, center, cellSize, radius, axisA, axisB)
                : FoliageGrid.CellInBrush(across, along, center, cellSize, radius, axisA, axisB);

        // One line per lattice boundary rather than one edge per cell. A row of a
        // hundred cells used to be a hundred separate segments along each of its two
        // edges, and every one of them was drawn twice, once from the cell on each
        // side. It is at most three segments now: the stretch the two neighbouring
        // rows share, and a rim piece at either end where only one of them reaches.
        private static void BuildLines(Vector3 center, LatticeFrame frame, float cellSize, int along, int across, int first, int last, int[] lows, int[] highs)
        {
            // One more boundary than there are rows, since the last row has an outer
            // edge of its own.
            for (int i = 0; i <= last - first + 1; i++)
            {
                int lowLo = i > 0 ? lows[i - 1] : 0;
                int lowHi = i > 0 ? highs[i - 1] : -1;
                int highLo = i <= last - first ? lows[i] : 0;
                int highHi = i <= last - first ? highs[i] : -1;

                AddBoundary(center, frame, along, across, (first + i) * cellSize, cellSize, lowLo, lowHi, highLo, highHi);
            }
        }

        // The stretch both sides of a boundary cover is interior and drawn faintly.
        // What only one side covers faces out of the brush and is drawn brightly,
        // which is what makes the stepped rim.
        private static void AddBoundary(Vector3 center, LatticeFrame frame, int along, int across, float acrossCoord, float cellSize, int lowLo, int lowHi, int highLo, int highHi)
        {
            bool hasLow = lowLo <= lowHi;
            bool hasHigh = highLo <= highHi;

            if (!hasLow && !hasHigh) return;

            if (!hasLow)
            {
                AddSpan(center, frame, along, across, acrossCoord, cellSize, highLo, highHi, false);
                return;
            }

            if (!hasHigh)
            {
                AddSpan(center, frame, along, across, acrossCoord, cellSize, lowLo, lowHi, false);
                return;
            }

            int sharedLo = Mathf.Max(lowLo, highLo);
            int sharedHi = Mathf.Min(lowHi, highHi);

            // Two runs that do not meet, which a brush barely wider than a cell can
            // produce. Neither shares anything with the other, so both are rim.
            if (sharedLo > sharedHi)
            {
                AddSpan(center, frame, along, across, acrossCoord, cellSize, lowLo, lowHi, false);
                AddSpan(center, frame, along, across, acrossCoord, cellSize, highLo, highHi, false);
                return;
            }

            int unionLo = Mathf.Min(lowLo, highLo);
            int unionHi = Mathf.Max(lowHi, highHi);

            if (unionLo < sharedLo)
                AddSpan(center, frame, along, across, acrossCoord, cellSize, unionLo, sharedLo - 1, false);

            AddSpan(center, frame, along, across, acrossCoord, cellSize, sharedLo, sharedHi, true);

            if (sharedHi < unionHi)
                AddSpan(center, frame, along, across, acrossCoord, cellSize, sharedHi + 1, unionHi, false);
        }

        private static void AddSpan(Vector3 center, LatticeFrame frame, int along, int across, float acrossCoord, float cellSize, int fromCell, int toCell, bool shared)
        {
            Vector3 start = center;
            Vector3 end = center;

            start[across] = acrossCoord;
            end[across] = acrossCoord;
            start[along] = fromCell * cellSize;
            end[along] = (toCell + 1) * cellSize;

            List<Vector3> target = shared ? _interiorPoints : _rimPoints;

            target.Add(frame.ToWorld(start));
            target.Add(frame.ToWorld(end));
        }

        private static void Store()
        {
            _interior = SegmentBuffer.Fill(_interior, _interiorPoints);
            _rim = SegmentBuffer.Fill(_rim, _rimPoints);
        }

        public static void DrawHint(SceneView sceneView, PrefabPainterSettings settings, PaintMode mode, int strokePlaced)
        {
            Handles.BeginGUI();
            GUILayout.BeginArea(new Rect(8f, sceneView.position.height - 46f, HINT_WIDTH, HINT_HEIGHT));
            GUILayout.Label(BuildHint(settings, mode, strokePlaced), EditorStyles.helpBox);
            GUILayout.EndArea();
            Handles.EndGUI();
        }

        private static string BuildHint(PrefabPainterSettings settings, PaintMode mode, int strokePlaced)
        {
            if (mode == PaintMode.ERASE) return $"Mi Prefabs Painter - {DescribeErase(settings)} (hold Ctrl to paint)";
            if (mode == PaintMode.SELECT) return "Mi Prefabs Painter - SELECT, click to select, drag or hold Ctrl to add";
            if (mode == PaintMode.REPLACE) return $"Mi Prefabs Painter - REPLACE with {DescribeSelection(settings)} (hold Ctrl to erase)";

            // Mid stroke the running count matters more than the reminder, and it
            // is the only warning before the ceiling stops the drag.
            if (strokePlaced > 0) return $"Mi Prefabs Painter - PAINT {DescribeSelection(settings)}, {DescribeCount(settings, strokePlaced)}";

            return $"Mi Prefabs Painter - PAINT {DescribeSelection(settings)}, click or drag to place (hold Ctrl to erase)";
        }

        // Thinning and clearing look identical at the cursor, so the hint is the
        // only thing telling you which one the eraser is about to do.
        private static string DescribeErase(PrefabPainterSettings settings)
        {
            if (!settings.FoliageFill || settings.BrushRadius <= 0f) return "ERASE, click or drag to remove";
            if (settings.FoliageEraseDensity <= 0f) return "ERASE, click or drag to clear the brush";

            return $"ERASE, thinning down to {FoliageBudget.EraseTargetCount(settings)} per brush";
        }

        private static string DescribeCount(PrefabPainterSettings settings, int strokePlaced)
        {
            if (settings.MaxInstancesPerStroke <= 0) return $"{strokePlaced} placed";

            return $"{strokePlaced} / {settings.MaxInstancesPerStroke} placed";
        }

        private static string DescribeSelection(PrefabPainterSettings settings)
        {
            PrefabPalette palette = settings.ActivePalette;
            int count = palette.SelectedCount;

            if (count == 0) return "no prefab selected";
            if (count == 1) return FirstSelectedName(palette);

            return $"{count} prefabs from {palette.Name}, {DescribeOrder(settings.PickOrder)}";
        }

        private static string DescribeOrder(PrefabPickOrder order)
        {
            if (order == PrefabPickOrder.SEQUENTIAL) return "in order";
            if (order == PrefabPickOrder.WEIGHTED) return "by weight";

            return "random";
        }

        private static string FirstSelectedName(PrefabPalette palette)
        {
            foreach (PaletteEntry entry in palette.Entries)
            {
                if (entry.Selected) return entry.Prefab.name;
            }

            return "no prefab selected";
        }
    }
}
