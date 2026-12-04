using ProjectNexus.Audio;
using ProjectNexus.Combat;
using UnityEngine;

namespace ProjectNexus.Weapons
{
    /// <summary>Tunable data of a weapon. Never mutated at runtime.</summary>
    [CreateAssetMenu(menuName = "Project Nexus/Weapon", fileName = "WPN_New")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        public string displayName = "Weapon";
        [Min(1)] public int unlockWave = 1;
        public bool automatic = true;
        public DamageType damageType = DamageType.Ballistic;

        [Header("Damage")]
        [Min(0f)] public float damage = 14f;
        [Min(1)] public int pellets = 1;
        [Min(1f)] public float weakPointMultiplier = 2f;
        [Min(1f)] public float range = 100f;
        [Min(0f)] public float falloffStart = 40f;
        [Min(0f)] public float falloffEnd = 80f;
        [Range(0f, 1f)] public float falloffMinFraction = 0.5f;
        [Tooltip("Additional enemies a single ray passes through.")]
        [Min(0)] public int pierce;

        [Header("Rate and ammo")]
        [Min(1f)] public float roundsPerMinute = 600f;
        [Min(1)] public int magazineSize = 30;
        [Min(0)] public int startingReserve = 150;
        [Min(0)] public int maxReserve = 240;
        [Min(0.05f)] public float reloadSeconds = 1.8f;

        [Header("Handling")]
        [Min(0f)] public float baseSpread = 0.6f;
        [Min(0f)] public float spreadPerShot = 0.35f;
        [Min(0f)] public float maxSpread = 3.5f;
        [Min(0f)] public float spreadRecovery = 9f;
        [Min(0f)] public float recoilPitch = 0.55f;
        [Min(0f)] public float recoilYaw = 0.25f;

        [Header("Presentation")]
        public Color energyColor = Color.cyan;
        public SoundId fireSound = SoundId.RifleFire;
        public SoundId reloadSound = SoundId.RifleReload;

        public float SecondsPerShot => 60f / Mathf.Max(1f, roundsPerMinute);
    }
}
