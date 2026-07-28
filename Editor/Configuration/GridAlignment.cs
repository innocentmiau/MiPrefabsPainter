namespace MiPrefabsPainter.Configuration
{
    // What the foliage lattice is anchored to. WORLD lays it out on the world axes,
    // which is what makes the same cells come up again wherever the brush is moved
    // to. SCOPE_ROOT lays it out on the Scope Root's own axes instead, so a terrain
    // that has been rotated gets a lattice that follows it rather than one cutting
    // across it at an angle.
    public enum GridAlignment
    {
        WORLD, SCOPE_ROOT
    }
}
