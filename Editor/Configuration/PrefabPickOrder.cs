namespace MiPrefabsPainter.Configuration
{
    // How the brush walks a multi prefab selection. SEQUENTIAL cycles the
    // selection in palette order, which spreads them perfectly evenly and suits
    // fences and paths. RANDOM is even on average but clumps, which suits scatter.
    // WEIGHTED rolls against the per prefab weights set in the palette.
    public enum PrefabPickOrder
    {
        SEQUENTIAL, RANDOM, WEIGHTED
    }
}
