using UnityEngine;

namespace MiPrefabsPainter.Indexing
{
    // One instance the painter knows about, paired with the prefab it came from.
    // The source is resolved once when the instance enters the index, because
    // asking Unity for it is far too slow to do inside a spatial query.
    public readonly struct PaintedInstance
    {

        private readonly Transform _instance;
        private readonly GameObject _source;

        public Transform Instance => _instance;
        public GameObject Source => _source;

        public PaintedInstance(Transform instance, GameObject source)
        {
            _instance = instance;
            _source = source;
        }
    }
}
