using System;
using ProjectNexus.Audio;
using ProjectNexus.Core;
using ProjectNexus.Player;
using ProjectNexus.Weapons;
using UnityEngine;

namespace ProjectNexus.World
{
    /// <summary>A respawning health or ammo station. It is only consumed when it would actually help.</summary>
    public sealed class Pickup : MonoBehaviour
    {
        [SerializeField] private PickupDefinition _definition;
        [SerializeField] private Transform _model;
        [SerializeField] private PlayerHealth _health;
        [SerializeField] private WeaponController _weapons;
        [SerializeField] private AudioService _audio;
        [SerializeField, Min(0.1f)] private float _radius = 1.2f;

        private float _respawn;
        private float _spin;

        public RunModifiers Modifiers { get; set; } = new RunModifiers();
        public PickupDefinition Definition => _definition;
        public bool IsAvailable => _respawn <= 0f;

        public event Action<PickupKind> Collected;

        public void Restore()
        {
            _respawn = 0f;
            if (_model != null)
                _model.gameObject.SetActive(true);
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            if (_respawn > 0f)
            {
                _respawn -= deltaTime;
                if (_respawn <= 0f)
                    Restore();
                return;
            }

            _spin += deltaTime;
            if (_model != null)
            {
                _model.localRotation = Quaternion.Euler(0f, _spin * 80f, 0f);
                _model.localPosition = new Vector3(0f, 0.9f + Mathf.Sin(_spin * 2f) * 0.12f, 0f);
            }

            TryCollect();
        }

        private void TryCollect()
        {
            if (_health == null || !_health.IsAlive)
                return;

            var offset = _health.transform.position - transform.position;
            if (new Vector2(offset.x, offset.z).sqrMagnitude > _radius * _radius || Mathf.Abs(offset.y) > 2f)
                return;

            var amount = _definition.amount * Modifiers.PickupEfficiency;
            var used = _definition.kind == PickupKind.Health
                ? _health.Health.Heal(amount) > 0f
                : _weapons != null && _weapons.RefillReserves(amount);
            if (!used)
                return;

            _respawn = _definition.respawnSeconds;
            if (_model != null)
                _model.gameObject.SetActive(false);
            if (_audio != null)
                _audio.Play(SoundId.Pickup);
            Collected?.Invoke(_definition.kind);
        }
    }
}
