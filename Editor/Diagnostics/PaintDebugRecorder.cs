using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Placement;
using MiPrefabsPainter.Sampling;

namespace MiPrefabsPainter.Diagnostics
{
    // Records a painting session to a text file: the settings it ran under, every
    // dab and the three counts behind it, every candidate point and why it was
    // taken or turned down, and finally which of the placed instances ended up
    // closer together than the spacing rule should have allowed.
    //
    // Nothing here runs unless recording is on.
    public static class PaintDebugRecorder
    {

        private const int MAX_OVERLAP_SAMPLES = 4000;
        private const int MAX_REPORTED_OVERLAPS = 40;

        private static readonly List<PaintDebugDab> _dabs = new List<PaintDebugDab>();
        private static readonly List<PaintDebugEntry> _entries = new List<PaintDebugEntry>();

        private static bool _recording;
        private static string _startedAt;
        private static string _settingsSnapshot;

        public static bool Recording => _recording;

        public static void Start(PrefabPainterSettings settings)
        {
            _dabs.Clear();
            _entries.Clear();
            _recording = true;
            _startedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            _settingsSnapshot = BuildSettingsSnapshot(settings);

            Debug.Log("Mi Prefabs Painter debug recording started. Paint what goes wrong, then press Stop Recording.");
        }

        public static string Stop(PrefabPainterSettings settings)
        {
            if (!_recording) return null;

            _recording = false;
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, $"MiPrefabsPainter-Debug-{DateTime.Now:yyyyMMdd-HHmmss}.txt");

            File.WriteAllText(path, BuildReport(settings));
            Debug.Log($"Mi Prefabs Painter debug report written to {path}");

            _dabs.Clear();
            _entries.Clear();
            return path;
        }

        public static void BeginDab(Vector3 center, PrefabPainterSettings settings, int requested)
        {
            if (!_recording) return;

            int target = settings.FoliageFill ? FoliageBudget.TargetCount(settings) : settings.BrushDensity;
            int existing = settings.FoliageFill && settings.BrushRadius > 0f ? PaintedInstanceIndex.CountSelectedWithin(center, settings.BrushRadius, settings) : 0;

            _dabs.Add(new PaintDebugDab(center, settings.BrushRadius, target, existing, requested));
        }

        public static void Record(Vector3 point, PlacementOutcome outcome, string prefab)
        {
            if (!_recording) return;

            _entries.Add(new PaintDebugEntry(_dabs.Count - 1, point, outcome, prefab));
        }

        private static string BuildReport(PrefabPainterSettings settings)
        {
            StringBuilder report = new StringBuilder();

            report.AppendLine("Mi Prefabs Painter debug report");
            report.AppendLine($"Started {_startedAt}, stopped {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine();
            report.AppendLine("SETTINGS AT START");
            report.AppendLine(_settingsSnapshot);
            report.AppendLine("SETTINGS AT STOP");
            report.AppendLine(BuildSettingsSnapshot(settings));

            AppendTally(report);
            AppendDabs(report);
            AppendOverlaps(report, settings);

            return report.ToString();
        }

        private static string BuildSettingsSnapshot(PrefabPainterSettings settings)
        {
            StringBuilder snapshot = new StringBuilder();

            snapshot.AppendLine($"  Foliage fill      : {settings.FoliageFill}");
            snapshot.AppendLine($"  Foliage density   : {settings.FoliageDensity} per m2");
            snapshot.AppendLine($"  Erase density     : {settings.FoliageEraseDensity} per m2");
            snapshot.AppendLine($"  Auto spacing      : {settings.FoliageAutoSpacing}");
            snapshot.AppendLine($"  Grid cell size    : {settings.FoliageCellSize} m ({(PaintSampler.UsesGrid(settings) ? "grid scatter" : "uniform scatter")})");
            snapshot.AppendLine($"  Cell jitter       : {settings.FoliageJitter}");
            snapshot.AppendLine($"  Min distance      : {settings.MinDistance}");
            snapshot.AppendLine($"  EFFECTIVE spacing : {settings.EffectiveMinDistance}");
            snapshot.AppendLine($"  Brush radius      : {settings.BrushRadius}");
            snapshot.AppendLine($"  Brush density     : {settings.BrushDensity}");
            snapshot.AppendLine($"  Max per stroke    : {settings.MaxInstancesPerStroke}");
            snapshot.AppendLine($"  Slope range       : {settings.MinSlope} to {settings.MaxSlope}");
            snapshot.AppendLine($"  Selected prefabs  : {settings.ActivePalette.SelectedCount} of {settings.ActivePalette.Entries.Count} in {settings.ActivePalette.Name}");
            snapshot.AppendLine($"  Scope root        : {(settings.ScopeRoot ? settings.ScopeRoot.name : "none, whole scene is scanned")}");
            snapshot.AppendLine($"  Mesh fallback     : {settings.UseMeshFallback}");
            snapshot.AppendLine($"  Spawn in meshes   : {settings.SpawnOnlyInMeshes}");
            snapshot.AppendLine($"  Grid alignment    : {settings.GridAlignment}");
            snapshot.AppendLine($"  Erase on lattice  : {settings.FoliageLatticeErase}");
            snapshot.AppendLine($"  Per palette setup : {settings.ActivePalette.Placement.Enabled}");

            // The one line that decides whether a report can be replayed at all.
            snapshot.AppendLine($"  Stroke seed       : {(settings.UseStrokeSeed ? settings.StrokeSeed.ToString() : "none, every stroke rolls fresh")}");

            return snapshot.ToString();
        }

        private static void AppendTally(StringBuilder report)
        {
            int allowed = 0;
            int slope = 0;
            int strokeNeighbour = 0;
            int sceneNeighbour = 0;

            foreach (PaintDebugEntry entry in _entries)
            {
                if (entry.Outcome == PlacementOutcome.ALLOWED) allowed++;
                else if (entry.Outcome == PlacementOutcome.BLOCKED_SLOPE) slope++;
                else if (entry.Outcome == PlacementOutcome.BLOCKED_STROKE_NEIGHBOUR) strokeNeighbour++;
                else sceneNeighbour++;
            }

            report.AppendLine("TOTALS");
            report.AppendLine($"  Dabs                            : {_dabs.Count}");
            report.AppendLine($"  Candidates                      : {_entries.Count}");
            report.AppendLine($"  Placed                          : {allowed}");
            report.AppendLine($"  Blocked, outside slope range    : {slope}");
            report.AppendLine($"  Blocked, too close to this dab  : {strokeNeighbour}");
            report.AppendLine($"  Blocked, too close to the scene : {sceneNeighbour}");
            report.AppendLine();
        }

        private static void AppendDabs(StringBuilder report)
        {
            report.AppendLine("DABS");
            report.AppendLine("  index  centre                          radius  target  existing  asked  placed");

            for (int i = 0; i < _dabs.Count; i++)
            {
                PaintDebugDab dab = _dabs[i];
                report.AppendLine($"  {i,5}  {Format(dab.Center),-30}  {dab.Radius,6:0.00}  {dab.Target,6}  {dab.Existing,8}  {dab.Requested,5}  {CountPlaced(i),6}");
            }

            report.AppendLine();
        }

        // The heart of it. Every pair of instances placed this session that ended up
        // closer than the spacing should have permitted, worst first.
        private static void AppendOverlaps(StringBuilder report, PrefabPainterSettings settings)
        {
            List<PaintDebugEntry> placed = new List<PaintDebugEntry>();

            foreach (PaintDebugEntry entry in _entries)
            {
                if (entry.Outcome == PlacementOutcome.ALLOWED && placed.Count < MAX_OVERLAP_SAMPLES)
                    placed.Add(entry);
            }

            float spacing = settings.EffectiveMinDistance;
            List<string> offenders = new List<string>();
            float closest = float.MaxValue;

            for (int i = 0; i < placed.Count; i++)
            {
                for (int j = i + 1; j < placed.Count; j++)
                {
                    float distance = Vector3.Distance(placed[i].Point, placed[j].Point);
                    closest = Mathf.Min(closest, distance);

                    if (distance >= spacing || offenders.Count >= MAX_REPORTED_OVERLAPS) continue;

                    offenders.Add($"  {distance,7:0.000}  dab {placed[i].Dab} {Format(placed[i].Point)}  vs  dab {placed[j].Dab} {Format(placed[j].Point)}");
                }
            }

            AppendCellOccupancy(report, settings, placed);

            report.AppendLine("OVERLAPS");
            report.AppendLine($"  Spacing that should have been enforced : {spacing:0.000}");
            report.AppendLine($"  Closest pair actually placed           : {(placed.Count > 1 ? closest.ToString("0.000", CultureInfo.InvariantCulture) : "n/a")}");
            report.AppendLine($"  Pairs closer than the spacing          : {offenders.Count}{(offenders.Count >= MAX_REPORTED_OVERLAPS ? " (capped)" : string.Empty)}");
            report.AppendLine();

            foreach (string offender in offenders)
                report.AppendLine(offender);
        }

        // Instances per lattice cell. This is the check that catches filling gone
        // wrong: one per cell is the whole contract, so anything above 1.0 here
        // means cells were filled more than once, however far apart the pairs
        // happened to land and however clean the overlap list looks.
        private static void AppendCellOccupancy(StringBuilder report, PrefabPainterSettings settings, List<PaintDebugEntry> placed)
        {
            if (!PaintSampler.UsesGrid(settings) || placed.Count == 0) return;

            float cellSize = settings.FoliageCellSize;
            HashSet<Vector2Int> cells = new HashSet<Vector2Int>();

            foreach (PaintDebugEntry entry in placed)
                cells.Add(new Vector2Int(FoliageGrid.CellIndex(entry.Point.x, cellSize), FoliageGrid.CellIndex(entry.Point.z, cellSize)));

            report.AppendLine("CELL OCCUPANCY");
            report.AppendLine($"  Cell size                : {cellSize:0.000} m");
            report.AppendLine($"  Instances placed         : {placed.Count}");
            report.AppendLine($"  Distinct cells used      : {cells.Count}");
            report.AppendLine($"  Instances per cell       : {(float)placed.Count / cells.Count:0.00} (1.00 is correct)");
            report.AppendLine();
        }

        private static int CountPlaced(int dab)
        {
            int placed = 0;

            foreach (PaintDebugEntry entry in _entries)
            {
                if (entry.Dab == dab && entry.Outcome == PlacementOutcome.ALLOWED)
                    placed++;
            }

            return placed;
        }

        private static string Format(Vector3 point) => $"({point.x,8:0.00},{point.y,8:0.00},{point.z,8:0.00})";
    }
}
