using System;
using ProjectNexus.Combat;
using UnityEngine;

namespace ProjectNexus.Enemies
{
    /// <summary>A destructible emitter that powers the Warden's shield.</summary>
    public sealed class ShieldNode : MonoBehaviour, IDamageable
    {
        private Health _health;

        public Health Health => _health ??= new Health(1f);
        public bool IsAlive => gameObject.activeInHierarchy && !Health.IsDead;

        public event Action<ShieldNode> Destroyed;

        public void Activate(Vector3 position, float health)
        {
            transform.position = position;
            Health.Reset(health);
            gameObject.SetActive(true);
        }

        public float ApplyDamage(in DamageInfo damage)
        {
            if (!IsAlive)
                return 0f;

            var applied = Health.Damage(damage.Amount);
            if (Health.IsDead)
            {
                gameObject.SetActive(false);
                Destroyed?.Invoke(this);
            }

            return applied;
        }
    }
}
