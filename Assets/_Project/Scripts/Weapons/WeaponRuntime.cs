using System;

namespace ProjectNexus.Weapons
{
    public enum FireResult
    {
        Fired,
        CoolingDown,
        Reloading,
        Empty,
    }

    /// <summary>Per-run state of one weapon: cooldown, reload and spread. Independent from scene objects.</summary>
    public sealed class WeaponRuntime
    {
        private float _cooldown;
        private float _reloadRemaining;
        private float _reloadDuration;

        public WeaponRuntime(WeaponDefinition definition)
        {
            Definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            Ammo = new AmmoState(definition.magazineSize, definition.startingReserve, definition.maxReserve);
            Spread = definition.baseSpread;
        }

        public WeaponDefinition Definition { get; }
        public AmmoState Ammo { get; }
        public float Spread { get; private set; }
        public bool IsReloading => _reloadRemaining > 0f;
        public float ReloadProgress => IsReloading ? 1f - _reloadRemaining / _reloadDuration : 0f;

        public FireResult TryFire()
        {
            if (IsReloading)
                return FireResult.Reloading;
            if (_cooldown > 0f)
                return FireResult.CoolingDown;
            if (!Ammo.TryConsume())
                return FireResult.Empty;

            // Carry the overshoot of the previous frame so the real rate matches the configured RPM.
            _cooldown += Definition.SecondsPerShot;
            return FireResult.Fired;
        }

        /// <summary>Adds the bloom of one shot; handling upgrades shrink it.</summary>
        public void AddBloom(float handlingMultiplier)
        {
            Spread = Math.Min(Definition.maxSpread, Spread + Definition.spreadPerShot * handlingMultiplier);
        }

        public bool TryStartReload(float reloadSpeedMultiplier = 1f)
        {
            if (IsReloading || !Ammo.CanReload)
                return false;

            _reloadDuration = Definition.reloadSeconds / Math.Max(0.1f, reloadSpeedMultiplier);
            _reloadRemaining = _reloadDuration;
            return true;
        }

        /// <summary>Cancelling keeps magazine and reserve untouched.</summary>
        public void CancelReload() => _reloadRemaining = 0f;

        /// <summary>Advances timers. Returns true on the frame a reload completes.</summary>
        public bool Tick(float deltaTime, bool triggerHeld = false)
        {
            if (_cooldown > 0f)
                _cooldown -= deltaTime;
            if (_cooldown < 0f && !triggerHeld)
                _cooldown = 0f;
            else if (_cooldown < -deltaTime)
                _cooldown = 0f;

            Spread = Math.Max(Definition.baseSpread, Spread - Definition.spreadRecovery * deltaTime);

            if (_reloadRemaining <= 0f)
                return false;

            _reloadRemaining -= deltaTime;
            if (_reloadRemaining > 0f)
                return false;

            _reloadRemaining = 0f;
            Ammo.Reload();
            return true;
        }
    }
}
