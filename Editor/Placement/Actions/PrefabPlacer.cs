using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using MiPrefabsPainter.Configuration;
using MiPrefabsPainter.Indexing;
using MiPrefabsPainter.Surfaces;

namespace MiPrefabsPainter.Placement
{
    // Spawns one prefab instance on a surface hit, wired into undo and into the
    // stage that is currently open so painting works inside prefab mode too.
    public static class PrefabPlacer
    {

        public const string UNDO_LABEL = "Paint Prefab";

        public static GameObject Place(GameObject prefab, SurfaceHit hit, PrefabPainterSettings settings, Vector3 strokeDirection)
        {
            if (!prefab) return null;

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (!instance) return null;

            StageUtility.PlaceGameObjectInCurrentStage(instance);
            Undo.RegisterCreatedObjectUndo(instance, UNDO_LABEL);

            Transform parent = settings.SpawnParent;
            if (parent && !EditorUtility.IsPersistent(parent))
                Undo.SetTransformParent(instance.transform, parent, UNDO_LABEL);

            SurfaceOrientation.Apply(instance.transform, hit, settings, strokeDirection);

            // So the eraser and the minimum distance check can find it later even
            // when it carries no collider, and so the mesh fallback can treat it
            // as a surface without waiting for the stroke to end.
            PaintedInstanceIndex.Register(instance.transform);
            SceneMeshIndex.Register(instance);
            return instance;
        }
    }
}
