using System;
using ProjectNexus.Audio;
using ProjectNexus.Combat;
using UnityEngine;

namespace ProjectNexus.Player
{
    public sealed class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private PlayerDefinition _definition;
        [SerializeField] private AudioService _audio;

        private Health _health;
        private float _graceUntil;

        public Health Health => _health ??= new Health(_definition != null ? _definition.maxHealth : 100f);
        public bool IsAlive => !Health.IsDead;

        /// <summary>Used by tests and the automated smoke run.</summary>
        public bool Invulnerable { get; set; }

        /// <summary>Raised with the world position of the attacker (or the hit point).</summary>
        public event Action<Vector3, float> Damaged;

        public float ApplyDamage(in DamageInfo damage)
        {
            if (Invulnerable || !IsAlive || Time.time < _graceUntil)
                return 0f;

            var applied = Health.Damage(damage.Amount);
            if (applied <= 0f)
                return 0f;

            _graceUntil = Time.time + (_definition != null ? _definition.damageGraceSeconds : 0f);
            if (_audio != null)
                _audio.Play(IsAlive ? SoundId.PlayerHurt : SoundId.PlayerDeath);
            Damaged?.Invoke(damage.Source != null ? damage.Source.transform.position : damage.Point, applied);
            return applied;
        }
    }
}
