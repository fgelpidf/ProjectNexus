using System.Collections.Generic;

namespace ProjectNexus.UI
{
    public enum NotificationKind
    {
        Info, Kill, Combo, Pickup, Objective, Wave, Unlock, Alert,
    }

    public sealed class Notification
    {
        public string Title { get; internal set; }
        public string Detail { get; internal set; }
        public NotificationKind Kind { get; internal set; }
        public int Priority { get; internal set; }
        public float Duration { get; internal set; }
        public float Remaining { get; internal set; }
        public float Age { get; internal set; }

        /// <summary>Messages with the same key replace each other instead of piling up.</summary>
        public string Key { get; internal set; }
    }

    /// <summary>
    /// A priority queue with a fixed number of visible slots. A more important message takes the place of a lesser
    /// one, which waits and comes back; messages therefore never overlap.
    /// </summary>
    public sealed class NotificationQueue
    {
        private const int MaxPending = 8;

        private readonly List<Notification> _visible = new List<Notification>();
        private readonly List<Notification> _pending = new List<Notification>();
        private readonly int _capacity;

        public NotificationQueue(int capacity) => _capacity = capacity < 1 ? 1 : capacity;

        /// <summary>Messages on screen, oldest first.</summary>
        public IReadOnlyList<Notification> Visible => _visible;

        /// <summary>Grows whenever the visible set or one of its texts changes.</summary>
        public int Version { get; private set; }

        public void Push(string title, NotificationKind kind, int priority, float duration, string key = null, string detail = "")
        {
            if (key != null)
            {
                var same = _visible.Find(n => n.Key == key) ?? _pending.Find(n => n.Key == key);
                if (same != null)
                {
                    same.Title = title;
                    same.Detail = detail;
                    same.Duration = same.Remaining = duration;
                    Version++;
                    return;
                }
            }

            _pending.Add(new Notification
            {
                Title = title, Detail = detail, Kind = kind, Priority = priority, Duration = duration, Remaining = duration, Key = key,
            });
            Promote();
            if (_pending.Count > MaxPending)
                _pending.RemoveAt(Lowest(_pending));
        }

        public void Tick(float deltaTime)
        {
            for (var i = _visible.Count - 1; i >= 0; i--)
            {
                var item = _visible[i];
                item.Age += deltaTime;
                item.Remaining -= deltaTime;
                if (item.Remaining > 0f)
                    continue;

                _visible.RemoveAt(i);
                Version++;
            }

            Promote();
        }

        public void Clear()
        {
            _visible.Clear();
            _pending.Clear();
            Version++;
        }

        private void Promote()
        {
            while (_pending.Count > 0)
            {
                var best = Highest(_pending);
                var next = _pending[best];
                if (_visible.Count >= _capacity)
                {
                    var weakest = Lowest(_visible);
                    var displaced = _visible[weakest];
                    if (next.Priority <= displaced.Priority)
                        return;

                    _visible.RemoveAt(weakest);
                    // A message barely seen is worth repeating; one mostly read is not.
                    if (displaced.Remaining > displaced.Duration * 0.5f)
                    {
                        displaced.Remaining = displaced.Duration;
                        _pending.Add(displaced);
                    }
                }

                _pending.RemoveAt(best);
                next.Age = 0f;
                _visible.Add(next);
                Version++;
            }
        }

        // The earliest of the highest priority.
        private static int Highest(List<Notification> items)
        {
            var found = 0;
            for (var i = 1; i < items.Count; i++)
            {
                if (items[i].Priority > items[found].Priority)
                    found = i;
            }

            return found;
        }

        // The earliest of the lowest priority.
        private static int Lowest(List<Notification> items)
        {
            var found = 0;
            for (var i = 1; i < items.Count; i++)
            {
                if (items[i].Priority < items[found].Priority)
                    found = i;
            }

            return found;
        }
    }
}
