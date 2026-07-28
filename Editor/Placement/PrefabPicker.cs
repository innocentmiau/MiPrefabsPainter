using UnityEngine;
using MiPrefabsPainter.Configuration;

namespace MiPrefabsPainter.Placement
{
    // Chooses which prefab the next instance uses. One selected prefab paints that
    // prefab, several share the brush in order, at equal odds, or by weight.
    public static class PrefabPicker
    {

        private static int _sequentialIndex;

        // Called when a stroke starts so a cycle always opens on the first selected
        // prefab, which is what makes a fence or a path come out predictable.
        public static void ResetSequence() => _sequentialIndex = 0;

        public static GameObject Next(PrefabPainterSettings settings)
        {
            PrefabPalette palette = settings.ActivePalette;
            int selectedCount = palette.SelectedCount;

            if (selectedCount == 0) return null;
            if (selectedCount == 1) return PickAt(palette, 0);

            if (settings.PickOrder == PrefabPickOrder.SEQUENTIAL) return PickSequential(palette, selectedCount);
            if (settings.PickOrder == PrefabPickOrder.WEIGHTED) return PickWeighted(palette, selectedCount);

            return PickAt(palette, Random.Range(0, selectedCount));
        }

        // What Next would return this many picks ahead, without advancing anything.
        // The ghost walks offsets 0, 1, 2 to preview a whole dab, so a mixed
        // selection previews as the mix it will actually paint.
        public static GameObject PeekAt(PrefabPainterSettings settings, int offset)
        {
            PrefabPalette palette = settings.ActivePalette;
            int selectedCount = palette.SelectedCount;

            if (selectedCount == 0) return null;
            if (selectedCount == 1) return PickAt(palette, 0);

            if (settings.PickOrder == PrefabPickOrder.SEQUENTIAL) return PickAt(palette, (_sequentialIndex + offset) % selectedCount);
            if (settings.PickOrder == PrefabPickOrder.WEIGHTED) return PickWeighted(palette, selectedCount);

            return PickAt(palette, Random.Range(0, selectedCount));
        }

        private static GameObject PickSequential(PrefabPalette palette, int selectedCount)
        {
            int target = _sequentialIndex % selectedCount;

            // Wrapping on the live count keeps the cycle valid when the selection
            // shrinks between two dabs.
            _sequentialIndex = (_sequentialIndex + 1) % selectedCount;
            return PickAt(palette, target);
        }

        // Roulette wheel over the selected weights. Weights that are all zero carry
        // no information, so that case falls back to equal odds.
        private static GameObject PickWeighted(PrefabPalette palette, int selectedCount)
        {
            float total = palette.SelectedWeight;
            if (total <= 0f) return PickAt(palette, Random.Range(0, selectedCount));

            float roll = Random.Range(0f, total);
            GameObject last = null;

            foreach (PaletteEntry entry in palette.Entries)
            {
                if (!entry.Selected) continue;

                last = entry.Prefab;
                roll -= entry.Weight;

                if (roll <= 0f) return entry.Prefab;
            }

            // Only reachable through floating point drift on the final entry.
            return last;
        }

        private static GameObject PickAt(PrefabPalette palette, int selectedIndex)
        {
            int seen = 0;

            foreach (PaletteEntry entry in palette.Entries)
            {
                if (!entry.Selected) continue;
                if (seen == selectedIndex) return entry.Prefab;

                seen++;
            }

            return null;
        }
    }
}
