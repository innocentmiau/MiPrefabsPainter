using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Placement
{
    // Swaps painted instances for whichever prefab the brush would paint, leaving
    // them exactly where they stand. Placement settings are deliberately not
    // reapplied: the point of replacing is to keep the arrangement you already
    // built and change only what is standing in it.
    public static class PrefabReplacer
    {

        public const string UNDO_LABEL = "Replace Prefab";

        private static readonly HashSet<GameObject> _roots = new HashSet<GameObject>();

        public static int Replace(SurfaceHit hit, PrefabPainterSettings settings)
        {
            // Always palette only. Replacing something the tool never painted would
            // be a much bigger surprise than failing to.
            PaintedRootCollector.Collect(hit, settings, true, _roots);

            int replaced = 0;

            foreach (GameObject root in _roots)
            {
                if (ReplaceOne(root, settings))
                    replaced++;
            }

            _roots.Clear();
            return replaced;
        }

        private static bool ReplaceOne(GameObject target, PrefabPainterSettings settings)
        {
            GameObject prefab = PrefabPicker.Next(settings);
            if (!prefab || !target) return false;

            // Holding the brush over a prop that already is the replacement would
            // otherwise rebuild it on every event of the drag.
            if (PrefabUtility.GetCorrespondingObjectFromOriginalSource(target) == prefab) return false;

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (!instance) return false;

            StageUtility.PlaceGameObjectInCurrentStage(instance);
            Undo.RegisterCreatedObjectUndo(instance, UNDO_LABEL);

            AdoptTransform(instance.transform, target.transform);

            PaintedInstanceIndex.Register(instance.transform);
            SceneMeshIndex.Register(instance);

            Undo.DestroyObjectImmediate(target);
            return true;
        }

        private static void AdoptTransform(Transform instance, Transform target)
        {
            // Parent first: local scale and sibling index only mean anything once
            // the instance is sitting in the same place in the hierarchy.
            if (target.parent)
                Undo.SetTransformParent(instance, target.parent, UNDO_LABEL);

            instance.SetPositionAndRotation(target.position, target.rotation);
            instance.localScale = target.localScale;
            instance.SetSiblingIndex(target.GetSiblingIndex());
        }
    }
}
