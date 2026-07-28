namespace MiPrefabsPainter.Configuration
{
    // What a click does. PAINT and ERASE add and remove, SELECT reaches into the
    // hierarchy without leaving the brush, and REPLACE swaps an instance for
    // another prefab while it keeps standing exactly where it was.
    public enum PaintMode
    {
        PAINT, ERASE, SELECT, REPLACE
    }
}
