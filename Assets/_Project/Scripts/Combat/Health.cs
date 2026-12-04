using System;

namespace ProjectNexus.Combat
{
    /// <summary>Pure health pool. Death is reported exactly once until <see cref="Reset"/>.</summary>
    public sealed class Health
    {
        public Health(float max) => Reset(max);

        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsDead { get; private set; }
        public float Fraction => Max > 0f ? Current / Max : 0f;

        public event Action Changed;
        public event Action Died;

        public void Reset(float max)
        {
            Max = Math.Max(1f, max);
            Current = Max;
            IsDead = false;
            Changed?.Invoke();
        }

        /// <summary>Returns the amount of health actually removed.</summary>
        public float Damage(float amount)
        {
            if (IsDead || !(amount > 0f))
                return 0f;

            var applied = Math.Min(amount, Current);
            Current -= applied;
            if (Current <= 0f)
            {
                Current = 0f;
                IsDead = true;
            }

            Changed?.Invoke();
            if (IsDead)
                Died?.Invoke();
            return applied;
        }

        /// <summary>Returns the amount restored; never exceeds <see cref="Max"/> and never revives.</summary>
        public float Heal(float amount)
        {
            if (IsDead || !(amount > 0f))
                return 0f;

            var applied = Math.Min(amount, Max - Current);
            if (applied <= 0f)
                return 0f;

            Current += applied;
            Changed?.Invoke();
            return applied;
        }

        /// <summary>Raises the maximum and grants the same amount of current health.</summary>
        public void IncreaseMax(float amount)
        {
            if (IsDead || !(amount > 0f))
                return;

            Max += amount;
            Current += amount;
            Changed?.Invoke();
        }
    }
}
