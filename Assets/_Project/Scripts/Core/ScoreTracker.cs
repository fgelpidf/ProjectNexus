using System;

namespace ProjectNexus.Core
{
    /// <summary>Score, combo and run statistics. The combo decays visibly after a quiet window.</summary>
    public sealed class ScoreTracker
    {
        public const float ComboWindowSeconds = 4f;
        public const float ComboStep = 0.1f;
        public const float MaxMultiplier = 2f;
        public const float WeakPointBonus = 0.25f;

        private int _combo;
        private float _comboRemaining;

        public int Score { get; private set; }
        public int Kills { get; private set; }
        public int ShotsFired { get; private set; }
        public int ShotsHit { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public float ComboFraction => _comboRemaining / ComboWindowSeconds;
        public float Multiplier => Math.Min(MaxMultiplier, 1f + ComboStep * Math.Max(0, _combo - 1));
        public float Accuracy => ShotsFired > 0 ? (float)ShotsHit / ShotsFired : 0f;

        public event Action Changed;

        public void Tick(float deltaTime)
        {
            ElapsedSeconds += deltaTime;
            if (_comboRemaining <= 0f)
                return;

            _comboRemaining -= deltaTime;
            if (_comboRemaining <= 0f)
            {
                _comboRemaining = 0f;
                _combo = 0;
                Changed?.Invoke();
            }
        }

        public int RegisterKill(int baseScore, bool weakPoint)
        {
            Kills++;
            _combo++;
            _comboRemaining = ComboWindowSeconds;
            var points = baseScore * Multiplier * (weakPoint ? 1f + WeakPointBonus : 1f);
            var awarded = (int)Math.Round(points);
            Score += awarded;
            Changed?.Invoke();
            return awarded;
        }

        /// <summary>Clear bonus plus a speed bonus that vanishes once the wave takes longer than par.</summary>
        public int RegisterWaveClear(int clearBonus, float waveSeconds, float parSeconds)
        {
            var speed = parSeconds > 0f ? Math.Max(0f, 1f - waveSeconds / parSeconds) : 0f;
            var awarded = clearBonus + (int)Math.Round(clearBonus * speed);
            Score += awarded;
            Changed?.Invoke();
            return awarded;
        }

        public void RegisterShot(bool hit)
        {
            ShotsFired++;
            if (hit)
                ShotsHit++;
        }
    }
}
