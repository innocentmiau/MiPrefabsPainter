using System.Collections.Generic;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Indexing
{
    // Gathers the prefab roots under the brush. The eraser and the replacer both
    // act on exactly the same set, they only differ in what they then do with it.
    public static class PaintedRootCollector
    {

        private static readonly HashSet<GameObject> _indexed = new HashSet<GameObject>();

        public static void Collect(SurfaceHit hit, PrefabPainterSettings settings, bool requirePalette, HashSet<GameObject> results)
        {
            results.Clear();

            if (settings.BrushRadius > 0f)
                CollectInRadius(hit, settings, requirePalette, results);

            CollectOne(hit.Transform, settings, requirePalette, results);
        }

        // Physics finds anything with a collider inside the sphere, the index finds
        // the painted instances that have none. Without the second pass a radius
        // sweep silently skipped every collider free prop it passed over.
        private static void CollectInRadius(SurfaceHit hit, PrefabPainterSettings settings, bool requirePalette, HashSet<GameObject> results)
        {
            Collider[] overlapped = Physics.OverlapSphere(hit.Point, settings.BrushRadius, settings.PaintLayers, QueryTriggerInteraction.Ignore);

            foreach (Collider collider in overlapped)
                CollectOne(collider.transform, settings, requirePalette, results);

            _indexed.Clear();
            PaintedInstanceIndex.CollectWithin(hit.Point, settings.BrushRadius, settings, _indexed);

            foreach (GameObject candidate in _indexed)
                CollectOne(candidate.transform, settings, requirePalette, results);

            _indexed.Clear();
        }

        private static void CollectOne(Transform candidate, PrefabPainterSettings settings, bool requirePalette, HashSet<GameObject> results)
        {
            if (!candidate) return;

            GameObject root = PaintedInstanceLookup.GetRoot(candidate.gameObject, settings, requirePalette);

            if (root)
                results.Add(root);
        }
    }
}
