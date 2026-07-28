using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiPrefabsPainter.Configuration
{
    // A named set of prefabs with their weights and their selection. Everything the
    // brush needs to know about what it is painting lives here, so switching
    // palettes switches the whole brush in one step.
    [Serializable]
    public class PrefabPalette
    {

        [SerializeField] private string name = "Palette";
        [SerializeField] private List<PaletteEntry> entries = new List<PaletteEntry>();
        [SerializeField] private PalettePlacement placement = new PalettePlacement();

        public string Name { get => name; set => name = string.IsNullOrWhiteSpace(value) ? "Palette" : value; }
        public List<PaletteEntry> Entries => entries;

        // This palette's own brush setup. Only in force while it says it is, so the
        // global setup stays the default and a palette opts in.
        //
        // Filled in on demand: a settings file written before this existed has no
        // entry for it, and what comes back from that file is a palette with nothing
        // here. Everything reads through this property so that case never escapes.
        public PalettePlacement Placement => placement ??= new PalettePlacement();

        public PrefabPalette(string name)
        {
            this.name = name;
        }

        public int SelectedCount
        {
            get
            {
                int count = 0;

                foreach (PaletteEntry entry in entries)
                {
                    if (entry.Selected)
                        count++;
                }

                return count;
            }
        }

        // Total of the selected weights, which is what a weighted pick rolls against.
        public float SelectedWeight
        {
            get
            {
                float total = 0f;

                foreach (PaletteEntry entry in entries)
                {
                    if (entry.Selected)
                        total += entry.Weight;
                }

                return total;
            }
        }

        // Everything about the palette that changes what a dab would produce: which
        // prefabs are in it, which are selected, and the weights a weighted pick
        // rolls against. Folded into one number so the preview can tell in one
        // comparison whether the brush it cached is still the brush in force.
        public int SelectionHash
        {
            get
            {
                HashCode hash = new HashCode();

                hash.Add(Placement.Hash);

                foreach (PaletteEntry entry in entries)
                {
                    hash.Add(entry.Prefab ? entry.Prefab.GetInstanceID() : 0);
                    hash.Add(entry.Selected);
                    hash.Add(entry.Weight);
                }

                return hash.ToHashCode();
            }
        }

        public PaletteEntry Find(GameObject prefab)
        {
            foreach (PaletteEntry entry in entries)
            {
                if (entry.Prefab == prefab) return entry;
            }

            return null;
        }

        public bool Contains(GameObject prefab) => Find(prefab) != null;

        public bool IsSelected(GameObject prefab) => Find(prefab)?.Selected ?? false;

        public void Add(GameObject prefab)
        {
            if (!prefab || Contains(prefab)) return;

            PaletteEntry entry = new PaletteEntry(prefab);

            // A palette nobody has picked from yet paints the first thing added,
            // so a fresh drag and drop is immediately usable.
            entry.Selected = SelectedCount == 0;
            entries.Add(entry);
        }

        public void Remove(GameObject prefab) => entries.RemoveAll(entry => entry.Prefab == prefab);

        public void Clear() => entries.Clear();

        public void SelectOnly(GameObject prefab)
        {
            foreach (PaletteEntry entry in entries)
                entry.Selected = entry.Prefab == prefab;
        }

        public void ToggleSelection(GameObject prefab) => Find(prefab)?.ToggleSelected();

        public void SelectRange(int fromIndex, int toIndex)
        {
            int first = Mathf.Max(0, Mathf.Min(fromIndex, toIndex));
            int last = Mathf.Min(entries.Count - 1, Mathf.Max(fromIndex, toIndex));

            for (int i = first; i <= last; i++)
                entries[i].Selected = true;
        }

        public void SelectAll()
        {
            foreach (PaletteEntry entry in entries)
                entry.Selected = true;
        }

        public void ClearSelection()
        {
            foreach (PaletteEntry entry in entries)
                entry.Selected = false;
        }

        public void ResetWeights()
        {
            foreach (PaletteEntry entry in entries)
                entry.Weight = PaletteEntry.DEFAULT_WEIGHT;
        }

        // Prefabs deleted from the project leave null holes behind, drop them
        // before anything tries to paint or preview them.
        public bool Prune()
        {
            int before = entries.Count;
            entries.RemoveAll(entry => !entry.Prefab);
            return entries.Count != before;
        }

        public PrefabPalette Duplicate(string duplicateName)
        {
            PrefabPalette copy = new PrefabPalette(duplicateName);
            copy.placement = Placement.Duplicate();

            foreach (PaletteEntry entry in entries)
            {
                copy.Add(entry.Prefab);
                PaletteEntry copied = copy.Find(entry.Prefab);
                copied.Weight = entry.Weight;
                copied.Selected = entry.Selected;
            }

            return copy;
        }
    }
}
