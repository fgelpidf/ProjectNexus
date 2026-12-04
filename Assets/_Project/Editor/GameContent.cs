using System;
using ProjectNexus.Audio;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using ProjectNexus.Enemies;
using ProjectNexus.Player;
using ProjectNexus.Waves;
using ProjectNexus.Weapons;
using ProjectNexus.World;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// Creates the balance data. Defaults are written only when an asset does not exist yet, so values tuned in the
    /// Inspector survive regeneration.
    /// </summary>
    public sealed class GameContent
    {
        private const string Data = "Assets/_Project/Data";

        public PlayerDefinition Player;
        public WeaponDefinition[] Weapons;
        public EnemyDefinition Rusher, Gunner, Heavy, Warden;
        public WardenDefinition WardenMechanics;
        public WaveSetDefinition WaveSet;
        public UpgradeDefinition[] Upgrades;
        public PickupDefinition HealthPickup, AmmoPickup;

        public static GameContent Build()
        {
            var content = new GameContent
            {
                Player = Define<PlayerDefinition>("PlayerDefinition", _ => { }),
                Weapons = BuildWeapons(),
            };
            content.BuildEnemies();
            content.BuildWaves();
            content.Upgrades = new[]
            {
                Upgrade("Damage", UpgradeKind.Damage, "Overcharged Rounds", "+10% weapon damage.", 0.1f, 4),
                Upgrade("Reload", UpgradeKind.ReloadSpeed, "Quick Hands", "+15% reload speed.", 0.15f, 3),
                Upgrade("Health", UpgradeKind.MaxHealth, "Plated Weave", "+20 maximum health.", 20f, 3),
                Upgrade("Pickup", UpgradeKind.PickupEfficiency, "Salvager", "+25% from health and ammo caches.", 0.25f, 3),
                Upgrade("Handling", UpgradeKind.Handling, "Gyro Stabiliser", "15% less spread and recoil.", 0.15f, 3),
            };
            content.HealthPickup = Define<PickupDefinition>("Pickups/PK_Health", p =>
            {
                p.kind = PickupKind.Health;
                p.amount = 35f;
                p.respawnSeconds = 25f;
            });
            content.AmmoPickup = Define<PickupDefinition>("Pickups/PK_Ammo", p =>
            {
                p.kind = PickupKind.Ammo;
                p.amount = 0.35f;
                p.respawnSeconds = 20f;
            });
            AssetDatabase.SaveAssets();
            return content;
        }

        private static T Define<T>(string name, Action<T> defaults) where T : ScriptableObject
        {
            var path = $"{Data}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
                return existing;

            var created = AssetUtil.LoadOrCreate<T>(path);
            defaults(created);
            EditorUtility.SetDirty(created);
            return created;
        }

        private static WeaponDefinition[] BuildWeapons()
        {
            return new[]
            {
                Define<WeaponDefinition>("Weapons/WPN_AssaultRifle", w =>
                {
                    w.displayName = "Assault Rifle";
                    w.damage = 14f;
                    w.roundsPerMinute = 600f;
                    w.magazineSize = 30;
                    w.startingReserve = 180;
                    w.maxReserve = 270;
                    w.reloadSeconds = 1.7f;
                    w.baseSpread = 0.5f;
                    w.spreadPerShot = 0.3f;
                    w.maxSpread = 3.2f;
                    w.recoilPitch = 0.45f;
                    w.recoilYaw = 0.22f;
                    w.falloffStart = 35f;
                    w.falloffEnd = 70f;
                    w.falloffMinFraction = 0.6f;
                    w.energyColor = MaterialLibrary.Cyan;
                    w.fireSound = SoundId.RifleFire;
                    w.reloadSound = SoundId.RifleReload;
                }),
                Define<WeaponDefinition>("Weapons/WPN_Shotgun", w =>
                {
                    w.displayName = "Shotgun";
                    w.unlockWave = 3;
                    w.automatic = false;
                    w.damageType = DamageType.Pellet;
                    w.damage = 12f;
                    w.pellets = 9;
                    w.weakPointMultiplier = 1.5f;
                    w.range = 45f;
                    w.falloffStart = 8f;
                    w.falloffEnd = 24f;
                    w.falloffMinFraction = 0.25f;
                    w.roundsPerMinute = 75f;
                    w.magazineSize = 6;
                    w.startingReserve = 30;
                    w.maxReserve = 48;
                    w.reloadSeconds = 2.1f;
                    w.baseSpread = 3.8f;
                    w.spreadPerShot = 0.6f;
                    w.maxSpread = 5f;
                    w.recoilPitch = 3f;
                    w.recoilYaw = 0.8f;
                    w.energyColor = MaterialLibrary.Amber;
                    w.fireSound = SoundId.ShotgunFire;
                    w.reloadSound = SoundId.ShotgunReload;
                }),
                Define<WeaponDefinition>("Weapons/WPN_EnergyRifle", w =>
                {
                    w.displayName = "Energy Rifle";
                    w.unlockWave = 5;
                    w.automatic = false;
                    w.damageType = DamageType.Energy;
                    w.damage = 95f;
                    w.pierce = 2;
                    w.range = 120f;
                    w.falloffStart = 120f;
                    w.falloffEnd = 120f;
                    w.falloffMinFraction = 1f;
                    w.roundsPerMinute = 75f;
                    w.magazineSize = 8;
                    w.startingReserve = 32;
                    w.maxReserve = 48;
                    w.reloadSeconds = 2.3f;
                    w.baseSpread = 0.05f;
                    w.spreadPerShot = 0.6f;
                    w.maxSpread = 2f;
                    w.recoilPitch = 2.2f;
                    w.recoilYaw = 0.3f;
                    w.energyColor = MaterialLibrary.Violet;
                    w.fireSound = SoundId.EnergyFire;
                    w.reloadSound = SoundId.EnergyReload;
                }),
            };
        }

        private void BuildEnemies()
        {
            Rusher = Define<EnemyDefinition>("Enemies/EN_Rusher", e =>
            {
                e.displayName = "Rusher";
                e.role = EnemyRole.Rusher;
                e.maxHealth = 55f;
                e.score = 100;
                e.moveSpeed = 6.2f;
                e.acceleration = 30f;
                e.turnSpeed = 540f;
                e.attack = AttackKind.Melee;
                e.attackDamage = 9f;
                e.attackRange = 2.2f;
                e.windupSeconds = 0.45f;
                e.recoverySeconds = 0.55f;
                e.cooldownSeconds = 0.7f;
            });
            Gunner = Define<EnemyDefinition>("Enemies/EN_Gunner", e =>
            {
                e.displayName = "Gunner";
                e.role = EnemyRole.Gunner;
                e.maxHealth = 80f;
                e.score = 150;
                e.recoveryVulnerability = 1.25f;
                e.moveSpeed = 3.8f;
                e.turnSpeed = 300f;
                e.attack = AttackKind.ProjectileBurst;
                e.attackDamage = 6f;
                e.attackRange = 26f;
                e.windupSeconds = 0.6f;
                e.recoverySeconds = 0.9f;
                e.cooldownSeconds = 1.4f;
                e.burstCount = 3;
                e.burstInterval = 0.16f;
                e.projectileSpeed = 22f;
                e.spreadDegrees = 2f;
                e.preferredMinRange = 9f;
                e.preferredMaxRange = 19f;
                e.coreColor = new Color(1f, 0.42f, 0.16f);
            });
            Heavy = Define<EnemyDefinition>("Enemies/EN_Heavy", e =>
            {
                e.displayName = "Heavy";
                e.role = EnemyRole.Heavy;
                e.maxHealth = 320f;
                e.score = 350;
                e.recoveryVulnerability = 1.6f;
                e.moveSpeed = 2.5f;
                e.acceleration = 12f;
                e.turnSpeed = 160f;
                e.attack = AttackKind.GroundSlam;
                e.attackDamage = 28f;
                e.attackRange = 3.8f;
                e.slamRadius = 5f;
                e.windupSeconds = 1.2f;
                e.recoverySeconds = 1.7f;
                e.cooldownSeconds = 1.5f;
                e.spawnSeconds = 0.9f;
            });
            Warden = Define<EnemyDefinition>("Enemies/EN_Warden", e =>
            {
                e.displayName = "Warden";
                e.role = EnemyRole.Warden;
                e.maxHealth = 2400f;
                e.score = 3000;
                e.recoveryVulnerability = 1.3f;
                e.moveSpeed = 2.8f;
                e.turnSpeed = 200f;
                e.attack = AttackKind.ProjectileBurst;
                e.attackDamage = 8f;
                e.attackRange = 45f;
                e.windupSeconds = 0.9f;
                e.recoverySeconds = 1.4f;
                e.cooldownSeconds = 1.2f;
                e.burstCount = 6;
                e.burstInterval = 0.12f;
                e.projectileSpeed = 24f;
                e.spreadDegrees = 3.5f;
                e.preferredMinRange = 5f;
                e.preferredMaxRange = 20f;
                e.coreColor = new Color(1f, 0.12f, 0.45f);
                e.spawnSeconds = 2f;
            });
            WardenMechanics = Define<WardenDefinition>("Enemies/WardenDefinition", _ => { });
        }

        private void BuildWaves()
        {
            // Rusher, Gunner, Heavy per wave, from Documentation/01_GAME_DESIGN_DOCUMENT.md.
            var table = new[]
            {
                (5, 0, 0), (6, 1, 0), (8, 2, 0), (8, 3, 1), (10, 4, 1),
                (10, 5, 2), (12, 6, 2), (14, 6, 3), (16, 8, 3), (6, 2, 0),
            };
            var waves = new WaveDefinition[table.Length];
            for (var i = 0; i < table.Length; i++)
            {
                var number = i + 1;
                var (rushers, gunners, heavies) = table[i];
                var boss = number == table.Length;
                waves[i] = Define<WaveDefinition>($"Waves/WV_{number:00}", wave =>
                {
                    var groups = new System.Collections.Generic.List<WaveDefinition.Group>();
                    void Group(EnemyDefinition enemy, int count)
                    {
                        if (count > 0)
                            groups.Add(new WaveDefinition.Group { enemy = enemy, count = count });
                    }

                    if (boss)
                        Group(Warden, 1);
                    Group(Rusher, rushers);
                    Group(Gunner, gunners);
                    Group(Heavy, heavies);
                    wave.groups = groups.ToArray();
                    wave.maxAlive = boss ? 8 : Mathf.Min(13, 4 + number);
                    wave.spawnInterval = boss ? 2.5f : Mathf.Lerp(1.5f, 0.75f, i / 8f);
                    wave.healthScale = 1f + 0.03f * i;
                    wave.damageScale = 1f + 0.025f * i;
                    wave.clearBonus = 300 + 100 * number;
                    wave.parSeconds = boss ? 180f : 45f + 10f * number;
                    wave.reinforcement = boss ? Rusher : null;
                });
            }

            WaveSet = Define<WaveSetDefinition>("Waves/WaveSet_SectorA", set => set.waves = waves);
        }

        private static UpgradeDefinition Upgrade(string name, UpgradeKind kind, string title, string description,
            float amount, int stacks)
        {
            return Define<UpgradeDefinition>($"Upgrades/UP_{name}", u =>
            {
                u.kind = kind;
                u.title = title;
                u.description = description;
                u.amount = amount;
                u.maxStacks = stacks;
            });
        }
    }
}
