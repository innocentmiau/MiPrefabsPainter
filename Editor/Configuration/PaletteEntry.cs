using System;
using UnityEngine;

namespace MiPrefabsPainter.Configuration
{
    // One prefab inside a palette, together with how often the brush should reach
    // for it and whether it is currently part of the selection.
    [Serializable]
    public class PaletteEntry
    {

        public const float DEFAULT_WEIGHT = 1f;

        [SerializeField] private GameObject prefab = null;
        [SerializeField] private float weight = DEFAULT_WEIGHT;
        [SerializeField] private bool selected = false;

        public GameObject Prefab => prefab;
        public float Weight { get => weight; set => weight = Mathf.Max(0f, value); }
        public bool Selected { get => selected; set => selected = value; }

        public PaletteEntry(GameObject prefab)
        {
            this.prefab = prefab;
        }

        public void ToggleSelected() => selected = !selected;
    }
}
