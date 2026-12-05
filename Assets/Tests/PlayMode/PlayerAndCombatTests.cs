using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectNexus.Core;
using ProjectNexus.Enemies;
using ProjectNexus.Save;
using ProjectNexus.World;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.TestTools;

namespace ProjectNexus.Tests.PlayMode
{
    public sealed class PlayerTests : ArenaTestBase
    {
        private static readonly Vector3 Open = new Vector3(-8f, 0.05f, -24f);

        private IEnumerator Place(Vector3 position, float yaw)
        {
            IsolateFromWaves();
            Player.Teleport(position);
            Player.SetLook(yaw, 0f);
            yield return Seconds(0.3f);
        }

        private IEnumerator Walk(Vector2 move, float seconds, bool sprint = false)
        {
            Input.Move = move;
            Input.SprintHeld = sprint;
            yield return Seconds(seconds);
            Input.Move = Vector2.zero;
            Input.SprintHeld = false;
            yield return Seconds(0.3f);
        }

        private static ViewModelPass WeaponPass() =>
            Find<CustomPassVolume>().customPasses.OfType<ViewModelPass>().Single();

        [UnityTest]
        public IEnumerator ViewModel_IsDrawnByCustomPass_WithoutSecondCamera()
        {
            yield return null;
            Assert.AreEqual(1, Camera.allCamerasCount);
            Assert.AreEqual(1 << 12, WeaponPass().layer.value);
        }

        [UnityTest]
        public IEnumerator ViewModel_FieldOfView_IsIndependentFromOptionsFov()
        {
            var settings = new GameSettings { fieldOfView = 100f };
            Player.ApplySettings(settings);
            yield return null;
            Assert.AreEqual(55f, WeaponPass().fieldOfView);
            Assert.AreEqual(55f, WeaponPass().view.fieldOfView, 0.01f);
        }

        [UnityTest]
        public IEnumerator Wasd_MovesRelativeToTheView_AndSprintIsFaster()
        {
            yield return Place(Open, 90f);
            var start = Player.transform.position;
            yield return Walk(Vector2.up, 1f);
            var walked = Player.transform.position - start;
            Assert.Greater(walked.x, 4.5f, "Forward at yaw 90 is +X");
            Assert.Less(Mathf.Abs(walked.z), 0.3f);

            yield return Place(Open, 90f);
            yield return Walk(Vector2.up, 1f, true);
            Assert.Greater(Player.transform.position.x - Open.x, walked.x + 1.5f);

            yield return Place(Open, 0f);
            yield return Walk(Vector2.right, 0.5f);
            Assert.Greater(Player.transform.position.x - Open.x, 2f, "Strafe right at yaw 0 is +X");
        }

        [UnityTest]
        public IEnumerator Jump_ReachesDesignHeight_AndCannotRepeatInTheAir()
        {
            yield return Place(Open, 0f);
            Assert.IsTrue(Player.IsGrounded);
            var ground = Player.transform.position.y;
            Input.PressJump();
            var highest = ground;
            for (var i = 0; i < 60; i++)
            {
                if (i % 5 == 4)
                    Input.PressJump();
                yield return null;
                if (i < 25)
                    highest = Mathf.Max(highest, Player.transform.position.y);
                else if (i == 25)
                    break;
            }

            Assert.That(highest - ground, Is.InRange(0.95f, 1.4f));
            yield return Seconds(1.5f);
            Assert.IsTrue(Player.IsGrounded);
        }

        [UnityTest]
        public IEnumerator WallsAndCover_BlockThePlayer()
        {
            yield return Place(new Vector3(-8f, 0.05f, 28f), 0f);
            yield return Walk(Vector2.up, 3f, true);
            Assert.Less(Player.transform.position.z, 31.7f);
            for (var i = 0; i < 5; i++)
            {
                Input.PressJump();
                yield return Walk(Vector2.up, 0.8f, true);
            }

            Assert.Less(Player.transform.position.z, 31.7f);
            Assert.Greater(Player.transform.position.y, -0.5f);

            yield return Place(new Vector3(0f, 0.05f, -23f), 0f);
            yield return Walk(Vector2.up, 1.5f);
            Assert.Less(Player.transform.position.z, -19.9f, "Cover south blocks");
        }

        [UnityTest]
        public IEnumerator Stairs_LeadOntoTheEastPlatform()
        {
            yield return Place(new Vector3(26f, 0.05f, 11f), 180f);
            yield return Walk(Vector2.up, 1.1f);
            Assert.Greater(Player.transform.position.y, 1.1f);
        }

        [UnityTest]
        public IEnumerator MouseLook_ClampsPitch()
        {
            IsolateFromWaves();
            Input.Look = new Vector2(0f, 5000f);
            yield return Seconds(0.1f);
            Input.Look = Vector2.zero;
            Assert.AreEqual(-Player.Definition.maxPitch, Player.Pitch, 0.01f);
        }
    }

    public sealed class CombatTests : ArenaTestBase
    {
        private EnemyBrain _target;

        private IEnumerator Stage(EnemyRole role, float distance = 8f)
        {
            IsolateFromWaves();
            Player.Teleport(new Vector3(-8f, 0.05f, -24f));
            var position = new Vector3(-8f, 0f, -24f + distance);
            _target = Run.Factory.Spawn(Enemy(role), position, Quaternion.Euler(0f, 180f, 0f));
            // A frozen dummy keeps the shooting test about the weapon.
            yield return Seconds(0.1f);
            _target.enabled = false;
            _target.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            _target.Visuals.SetPresence(1f);
            yield return Seconds(0.2f);
        }

        [UnityTest]
        public IEnumerator Rifle_ConsumesAmmo_Damages_AndReloadsWithoutLoss()
        {
            yield return Stage(EnemyRole.Heavy);
            AimAt(_target.transform.position + new Vector3(0.7f, 0.9f, 0f));
            var rifle = Run.Weapons.Current;
            var before = _target.Health.Health.Current;
            var total = rifle.Ammo.Magazine + rifle.Ammo.Reserve;

            var shotsOnTarget = 0;
            Run.Weapons.ShotResolved += hit => shotsOnTarget += hit ? 1 : 0;
            Input.PressFire();
            Input.FireHeld = true;
            yield return Seconds(0.5f);
            Input.FireHeld = false;
            yield return Seconds(0.1f);

            var fired = total - rifle.Ammo.Magazine - rifle.Ammo.Reserve;
            Assert.That(fired, Is.InRange(4, 7));
            Assert.Less(_target.Health.Health.Current, before);
            Assert.Greater(shotsOnTarget, 0);

            Input.PressReload();
            yield return Seconds(2f);
            Assert.AreEqual(rifle.Ammo.MagazineSize, rifle.Ammo.Magazine);
            Assert.AreEqual(total - fired, rifle.Ammo.Magazine + rifle.Ammo.Reserve);
        }

        [UnityTest]
        public IEnumerator WeakPoint_DoesMoreDamage_AndKillIsCountedOnce()
        {
            yield return Stage(EnemyRole.Heavy);
            var health = _target.Health.Health;

            AimAt(_target.transform.position + new Vector3(0.75f, 0.9f, 0f));
            Input.PressFire();
            Input.FireHeld = true;
            yield return null;
            yield return null;
            Input.FireHeld = false;
            var body = health.Max - health.Current;
            yield return Seconds(1f);

            var previous = health.Current;
            // The marked core: its height depends on the body the enemy wears.
            AimAt(_target.GetComponentsInChildren<SphereCollider>().First(c => c.name == "Hitbox_WeakPoint").transform.position);
            Input.PressFire();
            Input.FireHeld = true;
            yield return null;
            yield return null;
            Input.FireHeld = false;
            var weak = previous - health.Current;
            Assert.Greater(body, 0f);
            Assert.Greater(weak, body * 1.5f);

            var kills = 0;
            Run.Factory.Killed += (_, __) => kills++;
            _target.enabled = true;
            var lethal = new ProjectNexus.Combat.DamageInfo(9999f, null, ProjectNexus.Combat.DamageType.Ballistic, Vector3.zero);
            _target.Health.ApplyDamage(lethal);
            _target.Health.ApplyDamage(lethal);
            Assert.AreEqual(1, kills);
            Assert.AreEqual(EnemyState.Dead, _target.State);
            yield return Seconds(1f);
            Assert.AreEqual(1, Run.Factory.PooledCount);
        }

        [UnityTest]
        public IEnumerator Cover_BlocksPlayerShots()
        {
            IsolateFromWaves();
            Player.Teleport(new Vector3(-20f, 0.05f, -10f));
            _target = Run.Factory.Spawn(Enemy(EnemyRole.Rusher), new Vector3(-20f, 0f, 8f), Quaternion.identity);
            _target.enabled = false;
            yield return Seconds(0.3f);
            AimAt(_target.transform.position + Vector3.up * 0.7f);
            Input.PressFire();
            Input.FireHeld = true;
            yield return Seconds(0.4f);
            Assert.AreEqual(_target.Health.Health.Max, _target.Health.Health.Current, "The west pillar is in the way");
        }

        [UnityTest]
        public IEnumerator Autopilot_KeepsShooting_AfterSwitchingToTheAutomaticRifle()
        {
            IsolateFromWaves();
            Player.Teleport(new Vector3(-8f, 0.05f, -24f));
            Run.PlayerHealth.Invulnerable = true;
            _target = Run.Factory.Spawn(Enemy(EnemyRole.Gunner), new Vector3(-8f, 0f, -12f), Quaternion.Euler(0f, 180f, 0f));
            // The pilot ignores enemies that are still materialising: freeze the dummy only once it is up.
            for (var i = 0; i < 600 && _target.State == EnemyState.Spawning; i++)
                yield return null;
            _target.enabled = false;
            _target.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            Run.Weapons.UnlockForWave(10);
            Assert.IsTrue(Run.Weapons.Select(1));
            yield return Seconds(1f);

            var rifle = Run.Weapons.Weapons[0].Ammo;
            var before = rifle.Magazine + rifle.Reserve;
            var pilot = new ProjectNexus.Diagnostics.SmokeAutopilot(Run);
            Player.Input = pilot;
            var until = Time.time + 2f;
            while (Time.time < until)
            {
                pilot.Think();
                yield return null;
            }

            Assert.AreEqual(0, Run.Weapons.CurrentIndex, "At 12 m the pilot picks the rifle");
            Assert.Less(rifle.Magazine + rifle.Reserve, before, "The pilot must release and pull the trigger again");
        }

        [UnityTest]
        public IEnumerator Weapons_LockedUntilTheirWave_ThenFire()
        {
            yield return Stage(EnemyRole.Heavy, 6f);
            Assert.IsFalse(Run.Weapons.Select(1));
            Run.Weapons.UnlockForWave(5);
            for (var slot = 1; slot <= 2; slot++)
            {
                Input.PressSlot(slot);
                yield return Seconds(1f);
                Assert.AreEqual(slot, Run.Weapons.CurrentIndex);
                AimAt(_target.transform.position + new Vector3(0.4f, 1.4f, 0f));
                var before = _target.Health.Health.Current;
                Input.PressFire();
                Input.FireHeld = true;
                yield return Seconds(0.1f);
                Input.FireHeld = false;
                Assert.Less(_target.Health.Health.Current, before - 40f, Run.Weapons.Current.Definition.displayName);
            }
        }
    }
}
