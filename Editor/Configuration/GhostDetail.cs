namespace MiPrefabsPainter.Configuration
{
    // How much of each instance the preview draws. FULL is every mesh the prefab
    // carries, which is the honest preview and the expensive one. BOUNDS is one box
    // per instance, so a prefab too heavy to preview at full detail can still be
    // previewed across the whole brush. POINTS is a marker where each instance would
    // land, which keeps a wide foliage brush previewable at any density.
    public enum GhostDetail
    {
        FULL, BOUNDS, POINTS
    }
}
