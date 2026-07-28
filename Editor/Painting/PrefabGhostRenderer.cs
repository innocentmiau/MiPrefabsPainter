using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Placement;
using MiPrefabsPainter.Sampling;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Painting
{
    // Draws the prefab that is about to be painted as a translucent silhouette
    // under the cursor, placed with the same deterministic rotation the real
    // instance will get. A flat colour rather than the prefab's own materials, so
    // the ghost never reads as something already in the scene.
    [InitializeOnLoad]
    public static class PrefabGhostRenderer
    {

        // A fixed seed rather than a fresh roll each frame. The preview then shows a
        // real, representative outcome of the brush, spread and variation and all,
        // that holds still instead of shimmering under the cursor.
        private const int PREVIEW_SEED = 20260727;

        // Points are drawn as a small box, sized off the brush so a marker stays
        // visible whether the brush is a centimetre or a hundred metres across, with
        // a floor for the single instance brush where the radius is zero.
        private const float POINT_SIZE_FRACTION = .04f;
        private const float MIN_POINT_SIZE = .05f;

        private static readonly Color GHOST_COLOR = new Color(.3f, 1f, .45f, .25f);
        private static readonly Dictionary<GameObject, List<GhostMesh>> _pieces = new Dictionary<GameObject, List<GhostMesh>>();
        private static readonly Dictionary<GameObject, Bounds> _localBounds = new Dictionary<GameObject, Bounds>();
        private static readonly PlacementRegistry _registry = new PlacementRegistry();
        private static readonly List<SurfaceHit> _samples = new List<SurfaceHit>();
        private static readonly List<GhostPlacement> _resolved = new List<GhostPlacement>();

        private static Material _material;
        private static Mesh _cubeMesh;
        private static Vector3 _cachedPoint;
        private static Vector3 _cachedNormal;
        private static Vector3 _cachedDirection;
        private static int _cachedKey;
        private static bool _hasCache;

        static PrefabGhostRenderer()
        {
            EditorApplication.projectChanged += Invalidate;
        }

        // Editing a prefab changes the meshes a ghost is built from and the bounds
        // a seated one is offset by, so both caches go.
        public static void Invalidate()
        {
            _pieces.Clear();
            _localBounds.Clear();
            _hasCache = false;
        }

        public static void Draw(SurfaceHit hit, PrefabPainterSettings settings, Vector3 strokeDirection)
        {
            // DrawMeshNow only draws during a repaint, and everything below would
            // be wasted work on every other event.
            if (Event.current.type != EventType.Repaint || !settings.HasAnyPrefab) return;

            EnsureResolved(hit, settings, strokeDirection);
            DrawResolved();
        }

        // Resolving a dab means sampling the brush, raycasting every sample against
        // the surface and solving a pose for each, up to Max Ghosts of them. None of
        // that changes while the cursor, the options and the painted instances under
        // it all hold still, but the scene view repaints for its own reasons many
        // times over while they do. So the resolved dab is kept and redrawn, and the
        // work only happens again when one of its inputs actually moves.
        private static void EnsureResolved(SurfaceHit hit, PrefabPainterSettings settings, Vector3 strokeDirection)
        {
            int key = ResolveKey(settings);

            if (_hasCache && key == _cachedKey && hit.Point == _cachedPoint && hit.Normal == _cachedNormal && strokeDirection == _cachedDirection)
                return;

            // The preview drives the same sampler, filter and solver the real dab
            // does, so it has to borrow the random sequence. Saving and restoring
            // leaves the sequence the actual placement will use untouched.
            Random.State sequence = Random.state;

            // With a stroke seed set, the preview rolls from that same seed, so the
            // ghosts on screen are the instances the click is about to make rather
            // than a representative sample of them.
            Random.InitState(settings.UseStrokeSeed ? settings.StrokeSeed : PREVIEW_SEED);

            _resolved.Clear();
            ResolveDab(hit, settings, strokeDirection);

            Random.state = sequence;

            _cachedKey = key;
            _cachedPoint = hit.Point;
            _cachedNormal = hit.Normal;
            _cachedDirection = strokeDirection;
            _hasCache = true;
        }

        // Everything outside the cursor pose that decides what the dab looks like.
        // The options come as one hash from the settings themselves, the painted
        // instances as the index version, since filling previews the shortfall and
        // the shortfall changes the moment anything is painted or erased.
        private static int ResolveKey(PrefabPainterSettings settings)
        {
            // Qualified: a bare using System here would make Random ambiguous with
            // UnityEngine.Random, which this file leans on heavily.
            System.HashCode hash = new System.HashCode();

            hash.Add(settings.PreviewStateHash);
            hash.Add(PaintedInstanceIndex.Version);

            // Turning or moving the target swings every ghost that is looking at it.
            if (settings.YawMode == YawMode.FACE_TARGET)
                hash.Add(settings.FaceTarget?.position ?? Vector3.zero);

            // An aligned lattice is anchored to the Scope Root, so moving or turning
            // that root moves every cell and every ghost standing in one.
            if (settings.GridAlignment == GridAlignment.SCOPE_ROOT)
            {
                hash.Add(settings.ScopeRoot?.position ?? Vector3.zero);
                hash.Add(settings.ScopeRoot?.rotation ?? Quaternion.identity);
            }

            return hash.ToHashCode();
        }

        // One dab, as the click would make it: every scattered point the brush
        // would fill, minus the ones the slope range and Min Distance would reject,
        // each with whichever prefab the pick order would reach for.
        //
        // Under foliage filling that count is the shortfall, so ground that is
        // already at its target density draws no ghosts at all. That absence is
        // the feature: sweeping the brush shows you exactly where there is still
        // work to do.
        private static void ResolveDab(SurfaceHit hit, PrefabPainterSettings settings, Vector3 strokeDirection)
        {
            // Filling previews coverage, so it takes the whole allowance and thins
            // evenly across the brush past it. Additive dabs are only ever as many
            // as the brush density asks for.
            int budget = PaintSampler.UsesGrid(settings) ? settings.MaxGhosts : Mathf.Min(FoliageBudget.Resolve(hit, settings), settings.MaxGhosts);
            if (budget <= 0) return;

            PaintSampler.Sample(hit, settings, budget, _samples);
            if (_samples.Count == 0) return;

            _registry.Clear();

            foreach (SurfaceHit sample in _samples)
            {
                if (!PlacementFilter.Accepts(sample, settings, _registry)) continue;

                GameObject prefab = PrefabPicker.PeekAt(settings, _resolved.Count);
                if (!TryResolveGhost(prefab, sample, settings, strokeDirection)) continue;

                _registry.Add(sample.Point);
            }
        }

        private static bool TryResolveGhost(GameObject prefab, SurfaceHit hit, PrefabPainterSettings settings, Vector3 strokeDirection)
        {
            if (!prefab) return false;

            List<GhostMesh> pieces = GetPieces(prefab);
            if (pieces.Count == 0) return false;

            PlacementPose pose = SurfaceOrientation.Solve(prefab.transform.rotation, prefab.transform.localScale, hit, settings, strokeDirection);

            // A point marks where the instance lands, so it belongs at the pose the
            // solver produced. Seating it would push the marker off the surface by
            // the height of geometry the marker is not drawing.
            if (settings.GhostDetail == GhostDetail.POINTS)
            {
                _resolved.Add(new GhostPlacement(GetCubeMesh(), Matrix4x4.TRS(pose.Position, pose.Rotation, Vector3.one * PointSize(settings))));
                return true;
            }

            Vector3 position = pose.Position;

            if (settings.SitOnSurface)
                position -= pose.Up * LowestAlong(pieces, pose.ToOrientationMatrix(), pose.Up);

            Matrix4x4 placement = Matrix4x4.TRS(position, pose.Rotation, pose.Scale);

            if (settings.GhostDetail == GhostDetail.BOUNDS)
            {
                Bounds bounds = GetLocalBounds(prefab, pieces);
                _resolved.Add(new GhostPlacement(GetCubeMesh(), placement * Matrix4x4.TRS(bounds.center, Quaternion.identity, bounds.size)));
                return true;
            }

            // Multiplied out now rather than on every repaint. Each piece carries
            // its own finished matrix, so drawing has no arithmetic left to do.
            foreach (GhostMesh piece in pieces)
                _resolved.Add(new GhostPlacement(piece.Mesh, placement * piece.RootToPiece));

            return true;
        }

        private static float PointSize(PrefabPainterSettings settings) =>
            Mathf.Max(MIN_POINT_SIZE, settings.BrushRadius * POINT_SIZE_FRACTION);

        // The prefab's whole extent in its own root space, so one box stands in for
        // however many meshes it carries. Cached with the pieces and thrown away with
        // them, since editing the prefab is what changes both.
        private static Bounds GetLocalBounds(GameObject prefab, List<GhostMesh> pieces)
        {
            if (_localBounds.TryGetValue(prefab, out Bounds cached)) return cached;

            Bounds bounds = new Bounds();
            bool started = false;

            foreach (GhostMesh piece in pieces)
            {
                Bounds pieceBounds = BoundsCorners.Transformed(piece.Mesh.bounds, piece.RootToPiece);

                if (!started)
                {
                    bounds = pieceBounds;
                    started = true;
                    continue;
                }

                bounds.Encapsulate(pieceBounds);
            }

            _localBounds[prefab] = bounds;
            return bounds;
        }

        // Unity's own cube, so nothing has to be built or owned here. A unit cube
        // centred on the origin, which is exactly what a matrix scaled to a bounds
        // size turns into that bounds.
        private static Mesh GetCubeMesh()
        {
            if (_cubeMesh) return _cubeMesh;

            _cubeMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            return _cubeMesh;
        }

        // One pass setup for the whole preview instead of one per submesh per ghost.
        // Setting the pass is the expensive half of an immediate mode draw, and every
        // ghost is drawn flat in the same colour, so there is only ever one state to
        // set. At Max Ghosts this is the difference between a few hundred state
        // changes per repaint and one.
        //
        // Not instanced: Hidden/Internal-Colored has no instancing variant, and
        // DrawMeshInstanced queues for the next camera render rather than drawing
        // now, which is not something an immediate mode scene view overlay can use.
        private static void DrawResolved()
        {
            if (_resolved.Count == 0) return;

            Material material = GetMaterial();
            material.SetColor("_Color", GHOST_COLOR);
            material.SetPass(0);

            foreach (GhostPlacement ghost in _resolved)
            {
                for (int submesh = 0; submesh < ghost.Mesh.subMeshCount; submesh++)
                    Graphics.DrawMeshNow(ghost.Mesh, ghost.Matrix, submesh);
            }
        }

        // Same measurement the real placement makes, on the same oriented boxes,
        // so a seated ghost sits exactly where the seated instance will.
        private static float LowestAlong(List<GhostMesh> pieces, Matrix4x4 oriented, Vector3 up)
        {
            float lowest = float.MaxValue;

            foreach (GhostMesh piece in pieces)
                lowest = Mathf.Min(lowest, BoundsCorners.LowestAlong(piece.Mesh.bounds, oriented * piece.RootToPiece, up));

            return lowest;
        }

        private static List<GhostMesh> GetPieces(GameObject prefab)
        {
            if (_pieces.TryGetValue(prefab, out List<GhostMesh> cached)) return cached;

            List<GhostMesh> pieces = new List<GhostMesh>();
            Matrix4x4 worldToRoot = prefab.transform.worldToLocalMatrix;

            foreach (MeshFilter meshFilter in prefab.GetComponentsInChildren<MeshFilter>())
                Add(pieces, meshFilter.sharedMesh, meshFilter.transform, worldToRoot);

            // Characters and anything else rigged carry their geometry on a skinned
            // renderer instead, and a crowd is exactly what you want to preview.
            foreach (SkinnedMeshRenderer skinned in prefab.GetComponentsInChildren<SkinnedMeshRenderer>())
                Add(pieces, skinned.sharedMesh, skinned.transform, worldToRoot);

            _pieces[prefab] = pieces;
            return pieces;
        }

        private static void Add(List<GhostMesh> pieces, Mesh mesh, Transform pieceTransform, Matrix4x4 worldToRoot)
        {
            if (!mesh) return;

            pieces.Add(new GhostMesh(mesh, worldToRoot * pieceTransform.localToWorldMatrix));
        }

        // Back faces culled: a ghost is a solid prefab and showing the inside of it
        // through the front would only muddle the silhouette.
        private static Material GetMaterial()
        {
            if (!_material)
                _material = ImmediateMaterial.Create(CullMode.Back);

            return _material;
        }
    }
}
