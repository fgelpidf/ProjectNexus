using System.Linq;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using ProjectNexus.Enemies;
using ProjectNexus.Player;
using ProjectNexus.World;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNexus.Diagnostics
{
    /// <summary>
    /// A simple bot that plays through the real input interface: it aims, fires, reloads, switches weapons and walks
    /// the NavMesh. Used only by the automated smoke run.
    /// </summary>
    public sealed class SmokeAutopilot : IPlayerInput
    {
        private readonly RunController _run;
        private readonly PlayerController _player;
        private readonly NavMeshPath _path = new NavMeshPath();
        private int _firePressFrame = -10;
        private int _reloadFrame = -10;
        private int _slotFrame = -10;
        private int _slot;
        private float _nextSwitch;
        private float _strafe = 1f;
        private float _strafeTimer;
        private const float DryTriggerLimit = 0.5f;
        private int _lastMagazine;
        private float _dryTrigger;

        public SmokeAutopilot(RunController run)
        {
            _run = run;
            _player = run.Player;
        }

        public Vector2 Move { get; private set; }
        public Vector2 Look => Vector2.zero;
        public bool SprintHeld { get; private set; }
        public bool JumpPressed => false;
        public bool FireHeld { get; private set; }
        public bool FirePressed => Time.frameCount == _firePressFrame;
        public bool ReloadPressed => Time.frameCount == _reloadFrame;
        public int WeaponSlotPressed => Time.frameCount == _slotFrame ? _slot : -1;
        public int WeaponCycle => 0;
        public bool PausePressed => false;

        /// <summary>Plans the input of the next frame.</summary>
        public void Think()
        {
            Move = Vector2.zero;
            SprintHeld = false;
            var wasFiring = FireHeld;
            FireHeld = false;
            if (!_player.ControlsEnabled)
                return;

            var eye = _player.Camera.transform.position;
            if (!TryFindTarget(eye, out var aim, out var visible, out var tough))
            {
                SeekPickup();
                return;
            }

            var distance = Vector3.Distance(eye, aim);
            ChooseWeapon(distance, tough);
            var weapon = _run.Weapons.Current;
            var empty = weapon.Ammo.Magazine == 0 && weapon.Ammo.Reserve == 0;
            if (weapon.Ammo.Magazine == 0 && !weapon.IsReloading && weapon.Ammo.CanReload)
                _reloadFrame = Time.frameCount + 1;

            _strafeTimer -= Time.deltaTime;
            if (_strafeTimer <= 0f)
            {
                _strafe = -_strafe;
                _strafeTimer = Random.Range(0.8f, 2f);
            }

            var health = _run.PlayerHealth.Health.Fraction;
            if ((health < 0.45f && TryPickup(PickupKind.Health, out var cache)) || (OutOfAmmo() && TryPickup(PickupKind.Ammo, out cache)))
            {
                WalkTo(cache, visible ? aim : (Vector3?)null);
            }
            else if (!visible)
            {
                WalkTo(aim, null);
                return;
            }
            else
            {
                Face(aim);
                Move = new Vector2(_strafe * 0.8f, distance < 9f ? -1f : distance > 18f ? 1f : 0f);
            }

            if (!visible || empty)
                return;

            // A trigger that stays held while nothing comes out is waiting to be released, as after a weapon switch.
            var quiet = wasFiring && !weapon.IsReloading && weapon.Ammo.Magazine == _lastMagazine;
            _dryTrigger = quiet ? _dryTrigger + Time.deltaTime : 0f;
            _lastMagazine = weapon.Ammo.Magazine;
            if (_dryTrigger > DryTriggerLimit)
            {
                _dryTrigger = 0f;
                return;
            }

            var automatic = weapon.Definition.automatic;
            FireHeld = automatic || !wasFiring;
            if (FireHeld && !wasFiring)
                _firePressFrame = Time.frameCount + 1;
        }

        private bool TryFindTarget(Vector3 eye, out Vector3 aim, out bool visible, out bool tough)
        {
            aim = default;
            visible = tough = false;
            var best = float.MaxValue;
            foreach (var enemy in _run.Factory.Active)
            {
                if (enemy.State == EnemyState.Spawning)
                    continue;

                if (enemy.TryGetComponent(out WardenController warden) && warden.Shielded)
                {
                    foreach (var node in warden.Nodes)
                    {
                        if (node.IsAlive)
                            Consider(eye, node.transform.position, false, 0.5f, ref best, ref aim, ref visible, ref tough);
                    }

                    continue;
                }

                var point = enemy.transform.position + Vector3.up;
                foreach (var hitbox in enemy.GetComponentsInChildren<Hitbox>())
                {
                    if (!hitbox.WeakPoint)
                        continue;
                    point = hitbox.transform.position;
                    break;
                }

                var heavy = enemy.Definition.role == EnemyRole.Heavy || enemy.Definition.role == EnemyRole.Warden;
                Consider(eye, point, heavy, 1f, ref best, ref aim, ref visible, ref tough);
            }

            return best < float.MaxValue;
        }

        private static void Consider(Vector3 eye, Vector3 point, bool heavy, float weight,
            ref float best, ref Vector3 aim, ref bool visible, ref bool tough)
        {
            var seen = !Physics.Linecast(eye, point, GameLayers.EnvironmentMask, QueryTriggerInteraction.Ignore);
            var score = Vector3.Distance(eye, point) * weight + (seen ? 0f : 1000f);
            if (score >= best)
                return;

            best = score;
            aim = point;
            visible = seen;
            tough = heavy;
        }

        private void ChooseWeapon(float distance, bool tough)
        {
            if (Time.time < _nextSwitch || _run.Weapons.IsSwitching)
                return;

            var order = tough ? new[] { 2, 1, 0 } : distance < 8f ? new[] { 1, 0, 2 } : new[] { 0, 2, 1 };
            foreach (var index in order)
            {
                var ammo = _run.Weapons.Weapons[index].Ammo;
                if (!_run.Weapons.IsUnlocked(index) || ammo.Magazine + ammo.Reserve == 0)
                    continue;
                if (index != _run.Weapons.CurrentIndex)
                {
                    _slot = index;
                    _slotFrame = Time.frameCount + 1;
                    _nextSwitch = Time.time + 2.5f;
                }

                return;
            }
        }

        private bool OutOfAmmo() => _run.Weapons.Weapons.Select((w, i) => (w, i))
            .Where(p => _run.Weapons.IsUnlocked(p.i))
            .Sum(p => (float)(p.w.Ammo.Magazine + p.w.Ammo.Reserve) / (p.w.Ammo.MagazineSize + p.w.Ammo.MaxReserve)) < 0.4f;

        private bool TryPickup(PickupKind kind, out Vector3 position)
        {
            var pickup = _run.Pickups
                .Where(p => p.IsAvailable && p.Definition.kind == kind)
                .OrderBy(p => (p.transform.position - _player.transform.position).sqrMagnitude)
                .FirstOrDefault();
            position = pickup != null ? pickup.transform.position : default;
            return pickup != null;
        }

        private void SeekPickup()
        {
            if (_run.PlayerHealth.Health.Fraction < 0.95f && TryPickup(PickupKind.Health, out var health))
                WalkTo(health, null);
            else if (_run.Weapons.Weapons.Any(w => !w.Ammo.IsReserveFull) && TryPickup(PickupKind.Ammo, out var ammo))
                WalkTo(ammo, null);
        }

        /// <summary>Walks the NavMesh toward a point, optionally keeping the view on a target.</summary>
        private void WalkTo(Vector3 destination, Vector3? lookAt)
        {
            var from = _player.transform.position;
            var waypoint = destination;
            if (NavMesh.SamplePosition(from, out var start, 3f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(destination, out var end, 6f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, _path) && _path.corners.Length > 1)
            {
                waypoint = _path.corners[1];
                if (_path.corners.Length > 2 && Vector3.Distance(from, waypoint) < 0.8f)
                    waypoint = _path.corners[2];
            }

            var direction = waypoint - from;
            direction.y = 0f;
            Face(lookAt ?? waypoint + Vector3.up * 1.5f);
            var local = Quaternion.Inverse(_player.transform.rotation) * direction.normalized;
            Move = new Vector2(local.x, local.z);
            SprintHeld = lookAt == null;
        }

        private void Face(Vector3 point)
        {
            var direction = point - _player.Camera.transform.position;
            var yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            var pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            _player.SetLook(yaw, pitch);
        }
    }
}
