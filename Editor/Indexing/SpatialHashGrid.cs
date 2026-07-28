using System.Collections.Generic;
using UnityEngine;

namespace MiPrefabsPainter.Indexing
{
    // A uniform grid of instances, so "what is near this point" costs a handful of
    // cell lookups instead of a walk over every painted object in the scene.
    //
    // Foliage filling asks that question on every dab and on every repaint of the
    // ghost, which is what makes the linear scan it replaces untenable.
    public class SpatialHashGrid
    {

        public const float MIN_CELL_SIZE = .5f;

        private readonly Dictionary<Vector3Int, List<PaintedInstance>> _cells = new Dictionary<Vector3Int, List<PaintedInstance>>();
        private readonly List<Vector3Int> _emptied = new List<Vector3Int>();

        private float _cellSize = 4f;

        public float CellSize => _cellSize;

        public void Clear() => _cells.Clear();

        // Cells about the size of the queries keeps the sweep to a few lookups
        // without piling everything into one bucket.
        public void SetCellSize(float size)
        {
            _cellSize = Mathf.Max(MIN_CELL_SIZE, size);
            _cells.Clear();
        }

        public void Add(PaintedInstance instance)
        {
            if (!instance.Instance) return;

            Vector3Int key = ToCell(instance.Instance.position);

            if (!_cells.TryGetValue(key, out List<PaintedInstance> cell))
            {
                cell = new List<PaintedInstance>();
                _cells[key] = cell;
            }

            cell.Add(instance);
        }

        // Appends every live instance inside the sphere. Entries whose object has
        // been destroyed are dropped as they are met, so an erased or undone
        // instance costs one null check and then leaves the grid for good.
        public void CollectWithin(Vector3 point, float radius, List<PaintedInstance> results)
        {
            Vector3Int min = ToCell(point - Vector3.one * radius);
            Vector3Int max = ToCell(point + Vector3.one * radius);
            float squaredRadius = radius * radius;

            for (int x = min.x; x <= max.x; x++)
            {
                for (int y = min.y; y <= max.y; y++)
                {
                    for (int z = min.z; z <= max.z; z++)
                        CollectCell(new Vector3Int(x, y, z), point, squaredRadius, results);
                }
            }
        }

        private void CollectCell(Vector3Int key, Vector3 point, float squaredRadius, List<PaintedInstance> results)
        {
            if (!_cells.TryGetValue(key, out List<PaintedInstance> cell)) return;

            for (int i = cell.Count - 1; i >= 0; i--)
            {
                PaintedInstance entry = cell[i];

                if (!entry.Instance)
                {
                    cell.RemoveAt(i);
                    continue;
                }

                if ((entry.Instance.position - point).sqrMagnitude <= squaredRadius)
                    results.Add(entry);
            }
        }

        // A query drops the dead entries in the cells it happens to sweep, which is
        // enough for ground the brush keeps coming back to. Ground it passed over
        // once keeps its dead entries for the rest of the session, and that is what
        // makes the grid grow without bound. This walks every cell instead, so the
        // whole of it gets bounded rather than only the parts still in use.
        //
        // Emptied cells go too. A long session over a wide terrain leaves far more
        // of those than it leaves entries.
        public int Compact()
        {
            int removed = 0;
            _emptied.Clear();

            foreach (KeyValuePair<Vector3Int, List<PaintedInstance>> pair in _cells)
            {
                List<PaintedInstance> cell = pair.Value;

                for (int i = cell.Count - 1; i >= 0; i--)
                {
                    if (cell[i].Instance) continue;

                    cell.RemoveAt(i);
                    removed++;
                }

                if (cell.Count == 0)
                    _emptied.Add(pair.Key);
            }

            // Held back rather than removed in the walk above, a dictionary cannot
            // be written to while it is being enumerated.
            foreach (Vector3Int key in _emptied)
                _cells.Remove(key);

            _emptied.Clear();
            return removed;
        }

        private Vector3Int ToCell(Vector3 position) => new Vector3Int(
            Mathf.FloorToInt(position.x / _cellSize),
            Mathf.FloorToInt(position.y / _cellSize),
            Mathf.FloorToInt(position.z / _cellSize));
    }
}
