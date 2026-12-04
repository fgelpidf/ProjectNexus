using System.Collections.Generic;

namespace ProjectNexus.Waves
{
    /// <summary>
    /// Pure bookkeeping of one wave: pending spawns, enemies in play and the simultaneous cap.
    /// <typeparamref name="T"/> identifies what to spawn.
    /// </summary>
    public sealed class WaveProgress<T>
    {
        private readonly List<T> _pending;
        private readonly int _maxAlive;
        private readonly float _interval;
        private float _timer;

        public WaveProgress(IEnumerable<T> spawnOrder, int maxAlive, float interval)
        {
            _pending = new List<T>(spawnOrder);
            _maxAlive = maxAlive < 1 ? 1 : maxAlive;
            _interval = interval;
        }

        public int Pending => _pending.Count;
        public int Alive { get; private set; }
        public int Remaining => Pending + Alive;
        public bool IsCleared => Remaining == 0;

        /// <summary>Advances the pacing timer; when it returns true the caller must spawn <paramref name="next"/>.</summary>
        public bool TryTakeSpawn(float deltaTime, out T next)
        {
            _timer -= deltaTime;
            next = default;
            if (_pending.Count == 0 || Alive >= _maxAlive || _timer > 0f)
                return false;

            next = _pending[0];
            _pending.RemoveAt(0);
            Alive++;
            _timer = _interval;
            return true;
        }

        /// <summary>Puts back a spawn that could not be placed.</summary>
        public void ReturnSpawn(T item)
        {
            if (Alive > 0)
                Alive--;
            _pending.Insert(0, item);
        }

        public void NotifyDeath()
        {
            if (Alive > 0)
                Alive--;
        }

        public void AddReinforcements(T item, int count)
        {
            // Supports jump the queue so they arrive with the phase that called them.
            for (var i = 0; i < count; i++)
                _pending.Insert(0, item);
        }
    }

    public static class WaveComposer
    {
        /// <summary>Spreads every group evenly over the wave instead of spawning it as one block.</summary>
        public static List<T> Interleave<T>(IReadOnlyList<(T item, int count)> groups)
        {
            var ordered = new List<(float key, int group, T item)>();
            for (var g = 0; g < groups.Count; g++)
            {
                for (var i = 0; i < groups[g].count; i++)
                    ordered.Add(((i + 0.5f) / groups[g].count, g, groups[g].item));
            }

            ordered.Sort((a, b) => a.key != b.key ? a.key.CompareTo(b.key) : a.group.CompareTo(b.group));
            var result = new List<T>(ordered.Count);
            foreach (var entry in ordered)
                result.Add(entry.item);
            return result;
        }
    }
}
