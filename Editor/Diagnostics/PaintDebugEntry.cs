using UnityEngine;
using MiPrefabsPainter.Placement;

namespace MiPrefabsPainter.Diagnostics
{
    // One candidate point and what became of it. Recording the rejections matters
    // as much as the placements: a report full of ALLOWED and empty of
    // BLOCKED_SCENE_NEIGHBOUR means the spacing rule never turned anything down.
    public readonly struct PaintDebugEntry
    {

        private readonly int _dab;
        private readonly Vector3 _point;
        private readonly PlacementOutcome _outcome;
        private readonly string _prefab;

        public int Dab => _dab;
        public Vector3 Point => _point;
        public PlacementOutcome Outcome => _outcome;
        public string Prefab => _prefab;

        public PaintDebugEntry(int dab, Vector3 point, PlacementOutcome outcome, string prefab)
        {
            _dab = dab;
            _point = point;
            _outcome = outcome;
            _prefab = prefab;
        }
    }
}
