using UnityEditor;
using UnityEngine;

namespace MiPrefabsPainter.UI
{
    // EditorGUILayout has no LayerMask field that round trips a real LayerMask,
    // so the 32 layer names are built by hand and fed to a MaskField.
    public static class EditorLayerMaskField
    {

        private const int LAYER_COUNT = 32;

        public static LayerMask Draw(GUIContent label, LayerMask mask)
        {
            string[] names = new string[LAYER_COUNT];

            for (int i = 0; i < LAYER_COUNT; i++)
            {
                string layerName = LayerMask.LayerToName(i);
                names[i] = string.IsNullOrEmpty(layerName) ? $"Layer {i}" : layerName;
            }

            mask.value = EditorGUILayout.MaskField(label, mask.value, names);
            return mask;
        }
    }
}
