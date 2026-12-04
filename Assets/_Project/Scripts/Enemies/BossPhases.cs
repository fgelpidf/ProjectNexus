namespace ProjectNexus.Enemies
{
    /// <summary>Tracks the health thresholds of a boss. Each threshold triggers exactly once.</summary>
    public sealed class BossPhases
    {
        private readonly float[] _thresholds;
        private int _next;

        /// <param name="thresholds">Health fractions in descending order.</param>
        public BossPhases(params float[] thresholds) => _thresholds = (float[])thresholds.Clone();

        /// <summary>1 before the first threshold.</summary>
        public int Phase => _next + 1;

        /// <summary>The fraction damage must stop at, or 0 when no threshold is left.</summary>
        public float NextFloor => _next < _thresholds.Length ? _thresholds[_next] : 0f;

        public bool TryAdvance(float healthFraction)
        {
            if (_next >= _thresholds.Length || healthFraction > _thresholds[_next] + 0.0001f)
                return false;

            _next++;
            return true;
        }
    }
}
