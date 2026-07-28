namespace MiPrefabsPainter.Placement
{
    // Why a candidate point did or did not receive an instance. Kept apart from a
    // plain bool so the debug recorder can say which rule turned a point down,
    // which is the difference between "spacing rejected it" and "spacing never ran".
    public enum PlacementOutcome
    {
        ALLOWED, BLOCKED_SLOPE, BLOCKED_STROKE_NEIGHBOUR, BLOCKED_SCENE_NEIGHBOUR
    }
}
