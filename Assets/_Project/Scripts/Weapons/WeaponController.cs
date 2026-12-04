using System;
using System.Collections.Generic;
using ProjectNexus.Audio;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using ProjectNexus.Player;
using ProjectNexus.World;
using UnityEngine;

namespace ProjectNexus.Weapons
{
    /// <summary>Owns the player's weapons: input, switching, hitscan and damage. Presentation listens to its events.</summary>
    public sealed class WeaponController : MonoBehaviour
    {
        [SerializeField] private PlayerController _player;
        [SerializeField] private WeaponDefinition[] _loadout;
        [SerializeField] private WeaponView[] _views;
        [SerializeField] private AudioService _audio;
        [SerializeField] private EffectsService _effects;
        [SerializeField, Min(0f)] private float _switchSeconds = 0.3f;

        private const int MaxRayHits = 16;
        private static readonly IComparer<RaycastHit> ByDistance =
            Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

        private readonly RaycastHit[] _hits = new RaycastHit[MaxRayHits];
        private readonly List<IDamageable> _struck = new List<IDamageable>(4);
        private WeaponRuntime[] _weapons;
        private bool[] _unlocked;
        private float _switchRemaining;
        private bool _waitForTriggerRelease;
        private bool _wasEnabled = true;

        public RunModifiers Modifiers { get; set; } = new RunModifiers();
        public int CurrentIndex { get; private set; }
        public WeaponRuntime Current => _weapons[CurrentIndex];
        public IReadOnlyList<WeaponRuntime> Weapons => _weapons;
        public bool IsSwitching => _switchRemaining > 0f;
        public bool IsUnlocked(int index) => _unlocked[index];

        /// <summary>One event per trigger pull: whether at least one ray struck an enemy.</summary>
        public event Action<bool> ShotResolved;

        /// <summary>Hit confirmation: weak point, kill.</summary>
        public event Action<bool, bool> HitConfirmed;

        public event Action StateChanged;
        public event Action<WeaponDefinition> Unlocked;

        private void Awake() => EnsureInitialized();

        private void EnsureInitialized()
        {
            if (_weapons != null)
                return;

            if (_player == null || _loadout == null || _loadout.Length == 0)
            {
                Debug.LogError("WeaponController: player and loadout are required.", this);
                enabled = false;
                return;
            }

            _weapons = new WeaponRuntime[_loadout.Length];
            _unlocked = new bool[_loadout.Length];
            for (var i = 0; i < _loadout.Length; i++)
            {
                _weapons[i] = new WeaponRuntime(_loadout[i]);
                _unlocked[i] = _loadout[i].unlockWave <= 1;
            }

            ShowView();
        }

        public void UnlockForWave(int wave)
        {
            EnsureInitialized();
            for (var i = 0; i < _weapons.Length; i++)
            {
                if (_unlocked[i] || _weapons[i].Definition.unlockWave > wave)
                    continue;

                _unlocked[i] = true;
                Unlocked?.Invoke(_weapons[i].Definition);
            }

            StateChanged?.Invoke();
        }

        /// <summary>Adds a fraction of each weapon's maximum reserve. Returns false when everything was already full.</summary>
        public bool RefillReserves(float fraction)
        {
            var added = 0;
            foreach (var weapon in _weapons)
                added += weapon.Ammo.AddReserve(Mathf.CeilToInt(weapon.Ammo.MaxReserve * fraction));
            if (added > 0)
                StateChanged?.Invoke();
            return added > 0;
        }

        public bool Select(int index)
        {
            if (index < 0 || index >= _weapons.Length || index == CurrentIndex || !_unlocked[index])
                return false;

            Current.CancelReload();
            CurrentIndex = index;
            _switchRemaining = _switchSeconds;
            _waitForTriggerRelease = true;
            ShowView();
            Play(SoundId.WeaponSwitch);
            StateChanged?.Invoke();
            return true;
        }

        public bool Reload()
        {
            if (IsSwitching || !Current.TryStartReload(Modifiers.ReloadSpeed))
                return false;

            Play(Current.Definition.reloadSound);
            StateChanged?.Invoke();
            return true;
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            var input = _player.Input;
            var enabledNow = _player.ControlsEnabled;
            // A click that closed a menu must not become a shot.
            if (enabledNow && !_wasEnabled)
                _waitForTriggerRelease = true;
            _wasEnabled = enabledNow;
            if (!input.FireHeld)
                _waitForTriggerRelease = false;

            _switchRemaining = Mathf.Max(0f, _switchRemaining - deltaTime);
            var held = enabledNow && input.FireHeld && !_waitForTriggerRelease;
            if (Current.Tick(deltaTime, held && Current.Definition.automatic))
                StateChanged?.Invoke();

            var view = CurrentView;
            if (view != null)
                view.SetState(Current.IsReloading ? Current.ReloadProgress : 0f,
                    _switchSeconds > 0f ? _switchRemaining / _switchSeconds : 0f, _player.PlanarSpeed);

            if (!enabledNow)
                return;

            var slot = input.WeaponSlotPressed;
            if (slot >= 0)
                Select(slot);
            else if (input.WeaponCycle != 0)
                Cycle(input.WeaponCycle);

            if (input.ReloadPressed)
                Reload();

            var wantsFire = held && (Current.Definition.automatic || input.FirePressed);
            if (wantsFire && !IsSwitching)
                PullTrigger(input.FirePressed);
        }

        private void Cycle(int direction)
        {
            for (var step = 1; step < _weapons.Length; step++)
            {
                var index = (CurrentIndex + direction * step + _weapons.Length * 2) % _weapons.Length;
                if (Select(index))
                    return;
            }
        }

        private void PullTrigger(bool freshPress)
        {
            switch (Current.TryFire())
            {
                case FireResult.Fired:
                    Shoot();
                    if (Current.Ammo.Magazine == 0)
                        Reload();
                    StateChanged?.Invoke();
                    break;
                case FireResult.Empty:
                    if (!Reload() && freshPress)
                        Play(SoundId.DryFire);
                    break;
            }
        }

        private void Shoot()
        {
            var definition = Current.Definition;
            var camera = _player.Camera.transform;
            var view = CurrentView;
            var muzzle = view != null ? view.Muzzle.position : camera.position;
            var spread = Current.Spread * Modifiers.Handling;
            var hitEnemy = false;
            var weak = false;
            var killed = false;

            for (var pellet = 0; pellet < definition.pellets; pellet++)
            {
                var direction = BallisticsMath.Spread(camera.forward, spread, UnityEngine.Random.insideUnitCircle);
                var end = Trace(camera.position, direction, definition, ref hitEnemy, ref weak, ref killed);
                if (_effects != null)
                    _effects.Tracer(muzzle, end, definition.energyColor, definition.pierce > 0 ? 0.09f : 0.025f);
            }

            Current.AddBloom(Modifiers.Handling);
            _player.AddRecoil(definition.recoilPitch * Modifiers.Handling,
                UnityEngine.Random.Range(-definition.recoilYaw, definition.recoilYaw) * Modifiers.Handling);
            if (view != null)
                view.Kick();
            Play(definition.fireSound);
            ShotResolved?.Invoke(hitEnemy);
            if (hitEnemy)
            {
                Play(killed ? SoundId.KillConfirm : weak ? SoundId.WeakHit : SoundId.Hit);
                HitConfirmed?.Invoke(weak, killed);
            }
        }

        private Vector3 Trace(Vector3 origin, Vector3 direction, WeaponDefinition definition,
            ref bool hitEnemy, ref bool weak, ref bool killed)
        {
            var count = Physics.RaycastNonAlloc(origin, direction, _hits, definition.range,
                GameLayers.PlayerShotMask, QueryTriggerInteraction.Ignore);
            Array.Sort(_hits, 0, count, ByDistance);
            _struck.Clear();

            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (!Hitbox.TryResolve(hit.collider, out var target, out var weakPoint))
                {
                    if (_effects != null)
                        _effects.Impact(hit.point, hit.normal, definition.energyColor);
                    return hit.point;
                }

                if (!target.IsAlive || _struck.Contains(target))
                    continue;

                _struck.Add(target);
                var amount = definition.damage * Modifiers.Damage *
                             BallisticsMath.Falloff(hit.distance, definition.falloffStart, definition.falloffEnd, definition.falloffMinFraction) *
                             (weakPoint ? definition.weakPointMultiplier : 1f);
                var applied = target.ApplyDamage(new DamageInfo(amount, _player.gameObject, definition.damageType, hit.point, weakPoint));
                if (applied > 0f)
                {
                    hitEnemy = true;
                    weak |= weakPoint;
                    killed |= !target.IsAlive;
                }

                if (_effects != null)
                    _effects.Impact(hit.point, hit.normal, applied > 0f ? Color.white : Color.gray);
                if (_struck.Count > definition.pierce)
                    return hit.point;
            }

            return origin + direction * definition.range;
        }

        private WeaponView CurrentView => _views != null && CurrentIndex < _views.Length ? _views[CurrentIndex] : null;

        private void ShowView()
        {
            if (_views == null)
                return;

            for (var i = 0; i < _views.Length; i++)
            {
                if (_views[i] != null)
                    _views[i].gameObject.SetActive(i == CurrentIndex);
            }
        }

        private void Play(SoundId sound)
        {
            if (_audio != null)
                _audio.Play(sound);
        }
    }
}
