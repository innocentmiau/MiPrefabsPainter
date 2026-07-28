using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.UI
{
    // Turns whatever was dropped or selected into prefabs, so a whole folder can
    // be dragged into the palette in one go.
    public static class PaletteAssetCollector
    {

        public static int Collect(IEnumerable<Object> assets, PrefabPainterSettings settings)
        {
            int before = settings.ActivePalette.Entries.Count;

            foreach (Object asset in assets)
                CollectAsset(asset, settings);

            return settings.ActivePalette.Entries.Count - before;
        }

        private static void CollectAsset(Object asset, PrefabPainterSettings settings)
        {
            string path = AssetDatabase.GetAssetPath(asset);
            if (string.IsNullOrEmpty(path)) return;

            if (AssetDatabase.IsValidFolder(path))
            {
                CollectFolder(path, settings);
                return;
            }

            GameObject prefab = asset as GameObject;
            if (prefab && PrefabUtility.GetPrefabAssetType(prefab) != PrefabAssetType.NotAPrefab)
                settings.AddToPalette(prefab);
        }

        private static void CollectFolder(string folderPath, PrefabPainterSettings settings)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });

            foreach (string guid in guids)
                settings.AddToPalette(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));
        }
    }
}
