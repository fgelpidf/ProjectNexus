using NUnit.Framework;
using ProjectNexus.Combat;
using ProjectNexus.Player;
using ProjectNexus.Weapons;
using UnityEngine;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class CombatRulesTests
    {
        private static WeaponDefinition Weapon(int magazine = 5, int reserve = 12, float rpm = 600f, float reload = 1f)
        {
            var definition = ScriptableObject.CreateInstance<WeaponDefinition>();
            definition.magazineSize = magazine;
            definition.startingReserve = reserve;
            definition.maxReserve = 20;
            definition.roundsPerMinute = rpm;
            definition.reloadSeconds = reload;
            return definition;
        }

        [Test]
        public void Health_DiesExactlyOnce_AndNeverRevivesByHealing()
        {
            var health = new Health(100f);
            var deaths = 0;
            health.Died += () => deaths++;

            Assert.AreEqual(60f, health.Damage(60f));
            Assert.AreEqual(40f, health.Damage(500f));
            Assert.AreEqual(0f, health.Damage(10f));
            Assert.AreEqual(0f, health.Heal(50f));
            Assert.AreEqual(1, deaths);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void Health_IgnoresNegativeAndNaN_AndCapsHealing()
        {
            var health = new Health(100f);
            Assert.AreEqual(0f, health.Damage(-5f));
            Assert.AreEqual(0f, health.Damage(float.NaN));
            health.Damage(10f);
            Assert.AreEqual(10f, health.Heal(999f));
            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void Reload_NeverCreatesOrLosesRounds()
        {
            var ammo = new AmmoState(5, 3, 20);
            for (var i = 0; i < 5; i++)
                Assert.IsTrue(ammo.TryConsume());
            Assert.IsFalse(ammo.TryConsume());

            Assert.AreEqual(3, ammo.Reload());
            Assert.AreEqual(3, ammo.Magazine);
            Assert.AreEqual(0, ammo.Reserve);
            Assert.IsFalse(ammo.CanReload);
            Assert.AreEqual(20, ammo.AddReserve(100));
        }

        [Test]
        public void Weapon_RespectsCooldownReloadAndEmpty()
        {
            var weapon = new WeaponRuntime(Weapon(magazine: 2, reserve: 0));
            Assert.AreEqual(FireResult.Fired, weapon.TryFire());
            Assert.AreEqual(FireResult.CoolingDown, weapon.TryFire());
            weapon.Tick(0.2f);
            Assert.AreEqual(FireResult.Fired, weapon.TryFire());
            weapon.Tick(0.2f);
            Assert.AreEqual(FireResult.Empty, weapon.TryFire());
            Assert.IsFalse(weapon.TryStartReload());
        }

        [Test]
        public void Weapon_CannotFireWhileReloading_AndCancelKeepsAmmo()
        {
            var weapon = new WeaponRuntime(Weapon());
            weapon.TryFire();
            weapon.Tick(0.2f);
            Assert.IsTrue(weapon.TryStartReload());
            Assert.AreEqual(FireResult.Reloading, weapon.TryFire());
            weapon.CancelReload();
            Assert.AreEqual(4, weapon.Ammo.Magazine);
            Assert.AreEqual(12, weapon.Ammo.Reserve);

            weapon.TryStartReload(2f);
            Assert.IsFalse(weapon.Tick(0.4f));
            Assert.IsTrue(weapon.Tick(0.2f), "A reload speed of 2 halves the duration.");
            Assert.AreEqual(5, weapon.Ammo.Magazine);
            Assert.AreEqual(11, weapon.Ammo.Reserve);
        }

        [TestCase(0.016f)]
        [TestCase(0.033f)]
        public void Weapon_HeldTrigger_KeepsConfiguredRate(float frame)
        {
            var weapon = new WeaponRuntime(Weapon(magazine: 500, rpm: 600f));
            var shots = 0;
            for (var time = 0f; time < 5f; time += frame)
            {
                weapon.Tick(frame, true);
                if (weapon.TryFire() == FireResult.Fired)
                    shots++;
            }

            Assert.That(shots, Is.InRange(49, 52));
        }

        [Test]
        public void Falloff_AndSpread()
        {
            Assert.AreEqual(1f, BallisticsMath.Falloff(5f, 10f, 20f, 0.5f));
            Assert.AreEqual(0.75f, BallisticsMath.Falloff(15f, 10f, 20f, 0.5f), 0.001f);
            Assert.AreEqual(0.5f, BallisticsMath.Falloff(99f, 10f, 20f, 0.5f), 0.001f);

            var direction = BallisticsMath.Spread(Vector3.forward, 5f, new Vector2(1f, 0f));
            Assert.AreEqual(5f, Vector3.Angle(Vector3.forward, direction), 0.01f);
        }

        [Test]
        public void Movement_SprintJumpAndDiagonal()
        {
            Assert.IsTrue(MovementMath.CanSprint(new Vector2(0f, 1f), true, false));
            Assert.IsFalse(MovementMath.CanSprint(new Vector2(1f, 0f), true, false));
            Assert.IsFalse(MovementMath.CanSprint(new Vector2(0f, -1f), true, false));
            Assert.IsFalse(MovementMath.CanSprint(new Vector2(0f, 1f), true, true));
            Assert.AreEqual(6f, MovementMath.WishVelocity(new Vector2(1f, 1f), Quaternion.identity, 6f).magnitude, 0.001f);
            var speed = MovementMath.JumpVelocity(1.2f, 20f);
            Assert.AreEqual(1.2f, speed * speed / 40f, 0.001f);
        }
    }
}
