using System;
using ProjectNexus.Combat;
using UnityEngine;

namespace ProjectNexus.Enemies
{
    public sealed class EnemyHealth : MonoBehaviour, IDamageable
    {
        private Health _health;

        public Health Health => _health ??= new Health(1f);
        public bool IsAlive => gameObject.activeInHierarchy && !Health.IsDead;

        /// <summary>Set while an external mechanic makes the enemy immune.</summary>
        public bool Shielded { get; set; }

        /// <summary>Health fraction damage cannot cross in one hit, so a burst never skips a boss phase.</summary>
        public float FloorFraction { get; set; }

        public float DamageMultiplier { get; set; } = 1f;

        public event Action<DamageInfo, float> Damaged;

        /// <summary>Raised once per life.</summary>
        public event Action<EnemyHealth, DamageInfo> Died;

        public void ResetHealth(float max)
        {
            Shielded = false;
            FloorFraction = 0f;
            DamageMultiplier = 1f;
            Health.Reset(max);
        }

        public float ApplyDamage(in DamageInfo damage)
        {
            if (!IsAlive || Shielded)
                return 0f;

            var amount = damage.Amount * DamageMultiplier;
            if (FloorFraction > 0f)
                amount = Mathf.Min(amount, Mathf.Max(0f, Health.Current - Health.Max * FloorFraction));

            var applied = Health.Damage(amount);
            if (applied <= 0f)
                return 0f;

            Damaged?.Invoke(damage, applied);
            if (Health.IsDead)
                Died?.Invoke(this, damage);
            return applied;
        }
    }
}
