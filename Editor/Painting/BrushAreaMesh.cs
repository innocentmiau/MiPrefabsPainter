using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Sampling;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Painting
{
    // The brush as the ground actually sees it. A ring drawn on the plane of the face
    // under the cursor is a circle in that plane and nowhere else: over a slope or a
    // rise it cuts through the ground and claims area the brush will never reach, and
    // over a dip it floats above ground the brush will cover. On flat ground the two
    // agree, which is exactly why the difference goes unnoticed until it matters.
    //
    // Built as a fan of radials, each one measured out to its own edge. Sampling the
    // disc on a fixed grid and throwing away whatever missed put the boundary on
    // whichever ring happened to be the last to hit, which is what made a straight
    // edge come out as a sawtooth. Here each radial walks out until it leaves the
    // surface and then halves the gap a few times, so it stops on the edge itself.
    // Between two neighbouring radials the boundary is a straight chord with both
    // ends on the real edge, so a straight edge is drawn straight.
    //
    // Two surfaces come out of it, never one. The fan covers ground. The band from
    // each radial's edge out to the full radius is open space, drawn flat on the
    // plane of the face and only while Spawn Only In Meshes is off, because that is
    // exactly when instances get placed out there. Joined into one mesh, the
    // triangles bridging the two run from the plane to ground far below and stab out
    // through everything between, which is where the spikes came from.
    public static class BrushAreaMesh
    {

        // Rings out from the centre, and segments around. Fewer rings than the
        // boundary work needs radials, because the inside of the patch is drawn over
        // everything anyway and its exact shape does not show. The edge is what shows.
        private const int RINGS = 4;
        private const int MIN_SEGMENTS = 16;
        private const int MAX_SEGMENTS = 48;
        private const float SEGMENTS_PER_METRE = 4f;

        // Halvings of the gap between the last radius that found ground and the first
        // that did not. Six takes the error to a sixtieth of the ring spacing, which
        // is far below anything visible, and costs six raycasts on the radials that
        // cross an edge and none on the ones that do not.
        private const int BISECTIONS = 6;

        private const float SURFACE_ALPHA = .18f;

        // Fainter than the ground, because it is not ground. Instances placed here are
        // standing on nothing, and the highlight should not claim otherwise.
        private const float OPEN_ALPHA = .09f;

        private static readonly List<Vector3> _surfacePoints = new List<Vector3>();
        private static readonly List<int> _surfaceTriangles = new List<int>();
        private static readonly List<Vector3> _openPoints = new List<Vector3>();
        private static readonly List<int> _openTriangles = new List<int>();
        private static readonly List<float> _extents = new List<float>();
        private static readonly List<Vector3> _directions = new List<Vector3>();

        // Where the walk out along one radial found ground, kept so that a radial
        // which never left the surface does not get raycast a second time at the very
        // radii it just tested.
        private static readonly List<Vector3> _walk = new List<Vector3>();
        private static readonly List<Vector3> _rimSegments = new List<Vector3>();

        private static Vector3[] _rimArray = new Vector3[0];

        private static Material _material;
        private static Mesh _surfaceMesh;
        private static Mesh _openMesh;

        private static Vector3 _builtPoint;
        private static Vector3 _builtNormal;
        private static float _builtRadius;
        private static int _builtKey;
        private static int _builtSegments;
        private static bool _hasMesh;

        public static void Draw(SurfaceHit hit, PrefabPainterSettings settings, Color color)
        {
            EnsureBuilt(hit, settings);
            if (!_hasMesh) return;

            Material material = ResolveMaterial();
            bool showOpen = !settings.SpawnOnlyInMeshes;

            DrawSurface(material, _surfaceMesh, _surfaceTriangles.Count, color, SURFACE_ALPHA);

            if (showOpen)
                DrawSurface(material, _openMesh, _openTriangles.Count, color, OPEN_ALPHA);

            DrawRim(hit, color, showOpen);
        }

        private static void DrawSurface(Material material, Mesh mesh, int triangleCount, Color color, float alpha)
        {
            if (triangleCount == 0 || !mesh) return;

            material.SetColor("_Color", new Color(color.r, color.g, color.b, alpha));
            material.SetPass(0);
            Graphics.DrawMeshNow(mesh, Matrix4x4.identity);
        }

        // Where the ground under the brush stops, which after the bisection is a line
        // on the edge rather than a staircase near it. With the open area showing, the
        // full circle is drawn as well, since that is where instances will reach.
        private static void DrawRim(SurfaceHit hit, Color color, bool showOpen)
        {
            _rimSegments.Clear();

            for (int segment = 0; segment < _builtSegments; segment++)
            {
                AddRimSegment(OuterIndex(segment), OuterIndex(segment + 1));

                if (!showOpen) continue;

                _rimSegments.Add(hit.Point + _directions[segment] * _builtRadius);
                _rimSegments.Add(hit.Point + _directions[(segment + 1) % _builtSegments] * _builtRadius);
            }

            if (_rimSegments.Count == 0) return;

            // Matches the fill, which is drawn over everything. A rim that hid behind
            // the hill its own fill was drawn across would be worse than none.
            CompareFunction previous = Handles.zTest;
            Handles.zTest = CompareFunction.Always;
            Handles.color = color;

            _rimArray = SegmentBuffer.Fill(_rimArray, _rimSegments);
            Handles.DrawLines(_rimArray);

            Handles.zTest = previous;
        }

        private static void AddRimSegment(int from, int to)
        {
            _rimSegments.Add(_surfacePoints[from]);
            _rimSegments.Add(_surfacePoints[to]);
        }

        private static void EnsureBuilt(SurfaceHit hit, PrefabPainterSettings settings)
        {
            int key = settings.PreviewStateHash;

            if (_hasMesh && key == _builtKey && hit.Point == _builtPoint && hit.Normal == _builtNormal) return;

            Build(hit, settings);

            _builtKey = key;
            _builtPoint = hit.Point;
            _builtNormal = hit.Normal;
            _hasMesh = true;
        }

        private static void Build(SurfaceHit hit, PrefabPainterSettings settings)
        {
            _surfacePoints.Clear();
            _surfaceTriangles.Clear();
            _openPoints.Clear();
            _openTriangles.Clear();
            _extents.Clear();
            _directions.Clear();

            float radius = settings.BrushRadius;
            _builtRadius = radius;

            if (radius <= 0f)
            {
                // Left at nothing rather than at whatever the last brush was, so the
                // rim cannot be walked over a list that is no longer there.
                _builtSegments = 0;
                Store();
                return;
            }

            _builtSegments = Mathf.Clamp(Mathf.RoundToInt(radius * SEGMENTS_PER_METRE), MIN_SEGMENTS, MAX_SEGMENTS);

            BuildDirections(hit);
            BuildFan(hit, settings, radius);
            BuildOpenBand(hit, radius);
            Store();
        }

        private static void BuildDirections(SurfaceHit hit)
        {
            Vector3 right = Vector3.Normalize(Vector3.Cross(hit.Normal, Mathf.Abs(hit.Normal.y) > .9f ? Vector3.forward : Vector3.up));
            Vector3 forward = Vector3.Cross(right, hit.Normal);

            for (int segment = 0; segment < _builtSegments; segment++)
            {
                float angle = Mathf.PI * 2f * segment / _builtSegments;

                _directions.Add(right * Mathf.Cos(angle) + forward * Mathf.Sin(angle));
            }
        }

        // The centre is the cursor hit itself, so it is on the surface by definition
        // and every radial can start from it.
        private static void BuildFan(SurfaceHit hit, PrefabPainterSettings settings, float radius)
        {
            float height = SurfaceProjection.ResolveHeight(radius);

            _surfacePoints.Add(hit.Point);

            for (int segment = 0; segment < _builtSegments; segment++)
            {
                float extent = ResolveExtent(hit, settings, _directions[segment], radius, height);
                _extents.Add(extent);

                // The radial reached the rim, so the walk already sampled these very
                // radii and found ground at every one of them. Sampling them again
                // would be the same raycasts for the same answers.
                if (extent >= radius && _walk.Count == RINGS)
                {
                    _surfacePoints.AddRange(_walk);
                    continue;
                }

                for (int ring = 1; ring <= RINGS; ring++)
                {
                    Vector3 point = hit.Point + _directions[segment] * (extent * ring / RINGS);

                    // Inside this radial's own extent, so it found ground on the way
                    // out. Should it somehow not, the centre is the safe stand in.
                    _surfacePoints.Add(SurfaceProjection.TryProjectOnSurface(point, hit, settings, height, out SurfaceHit projected) ? projected.Point : hit.Point);
                }
            }

            BuildFanTriangles();
        }

        // Walk out until the ground runs out, then halve the gap. A radial that never
        // leaves the surface costs only the walk, and its points are kept for the fan
        // to reuse, so the usual case is one raycast per ring and nothing more. Only
        // the radials that actually cross an edge pay for the halvings.
        private static float ResolveExtent(SurfaceHit hit, PrefabPainterSettings settings, Vector3 direction, float radius, float height)
        {
            float onSurface = 0f;
            float offSurface = -1f;

            _walk.Clear();

            for (int ring = 1; ring <= RINGS; ring++)
            {
                float distance = radius * ring / RINGS;

                if (SurfaceProjection.TryProjectOnSurface(hit.Point + direction * distance, hit, settings, height, out SurfaceHit projected))
                {
                    onSurface = distance;
                    _walk.Add(projected.Point);
                    continue;
                }

                offSurface = distance;
                break;
            }

            // Never left the surface, so the brush is the extent.
            if (offSurface < 0f) return radius;

            for (int i = 0; i < BISECTIONS; i++)
            {
                float middle = (onSurface + offSurface) * .5f;

                if (FindsGround(hit, settings, direction, middle, height))
                    onSurface = middle;
                else
                    offSurface = middle;
            }

            return onSurface;
        }

        private static bool FindsGround(SurfaceHit hit, PrefabPainterSettings settings, Vector3 direction, float distance, float height) =>
            SurfaceProjection.TryProjectOnSurface(hit.Point + direction * distance, hit, settings, height, out SurfaceHit _);

        private static void BuildFanTriangles()
        {
            for (int segment = 0; segment < _builtSegments; segment++)
            {
                int next = (segment + 1) % _builtSegments;

                AddTriangle(_surfaceTriangles, 0, RingIndex(segment, 1), RingIndex(next, 1));

                for (int ring = 1; ring < RINGS; ring++)
                {
                    AddTriangle(_surfaceTriangles, RingIndex(segment, ring), RingIndex(segment, ring + 1), RingIndex(next, ring + 1));
                    AddTriangle(_surfaceTriangles, RingIndex(segment, ring), RingIndex(next, ring + 1), RingIndex(next, ring));
                }
            }
        }

        // The ground stops before the brush does, and with Spawn Only In Meshes off
        // that leftover band is where instances will stand. Flat on the plane of the
        // face, which is where they would land.
        private static void BuildOpenBand(SurfaceHit hit, float radius)
        {
            for (int segment = 0; segment < _builtSegments; segment++)
            {
                _openPoints.Add(hit.Point + _directions[segment] * _extents[segment]);
                _openPoints.Add(hit.Point + _directions[segment] * radius);
            }

            for (int segment = 0; segment < _builtSegments; segment++)
            {
                int next = (segment + 1) % _builtSegments;

                // A radial that reached the rim has no band to draw.
                if (_extents[segment] >= radius && _extents[next] >= radius) continue;

                int inner = segment * 2;
                int outer = inner + 1;
                int innerNext = next * 2;
                int outerNext = innerNext + 1;

                AddTriangle(_openTriangles, inner, outer, outerNext);
                AddTriangle(_openTriangles, inner, outerNext, innerNext);
            }
        }

        private static void AddTriangle(List<int> target, int a, int b, int c)
        {
            target.Add(a);
            target.Add(b);
            target.Add(c);
        }

        private static int RingIndex(int segment, int ring) => 1 + segment * RINGS + (ring - 1);

        private static int OuterIndex(int segment) => RingIndex(segment % _builtSegments, RINGS);

        private static void Store()
        {
            Fill(ref _surfaceMesh, "Mi Prefabs Painter Brush Area", _surfacePoints, _surfaceTriangles);
            Fill(ref _openMesh, "Mi Prefabs Painter Brush Open Area", _openPoints, _openTriangles);
        }

        private static void Fill(ref Mesh mesh, string name, List<Vector3> points, List<int> triangles)
        {
            if (!mesh)
                mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave, name = name };

            mesh.Clear();

            if (triangles.Count == 0) return;

            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
        }

        // Culling off, since a patch lying on the ground is looked at from above as
        // often as a slope puts it edge on.
        //
        // Depth test off as well, which is what stops the ground poking through it in
        // patches. The patch is a coarse grid of samples joined by flat triangles, so
        // between one sample and the next it cuts under any bump the surface has, and
        // the surface wins the depth test there. Lifting it clear cannot fix that: the
        // lift needed is however far the ground rises between two samples, which is
        // not knowable in advance and would leave the patch hovering everywhere else.
        //
        // Drawing it over everything instead is the usual answer for a brush overlay,
        // and at this alpha whatever it covers still reads through it.
        private static Material ResolveMaterial()
        {
            if (!_material)
                _material = ImmediateMaterial.Create(CullMode.Off, CompareFunction.Always);

            return _material;
        }
    }
}
