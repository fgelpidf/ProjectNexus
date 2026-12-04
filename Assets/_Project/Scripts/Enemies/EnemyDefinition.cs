using UnityEngine;

namespace ProjectNexus.Enemies
{
    public enum EnemyRole
    {
        Rusher, Gunner, Heavy, Warden,
    }

    public enum AttackKind
    {
        Melee, ProjectileBurst, GroundSlam,
    }

    /// <summary>Tunable data of an enemy archetype. Never mutated at runtime.</summary>
    [CreateAssetMenu(menuName = "Project Nexus/Enemy", fileName = "EN_New")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public string displayName = "Enemy";
        public EnemyRole role;
        public EnemyBrain prefab;

        [Header("Body")]
        [Min(1f)] public float maxHealth = 60f;
        [Min(0)] public int score = 100;
        [Tooltip("Damage multiplier while recovering from an attack: the vulnerability window.")]
        [Min(1f)] public float recoveryVulnerability = 1f;

        [Header("Movement")]
        [Min(0f)] public float moveSpeed = 5f;
        [Min(0f)] public float acceleration = 24f;
        [Min(0f)] public float turnSpeed = 360f;

        [Header("Attack")]
        public AttackKind attack = AttackKind.Melee;
        [Min(0f)] public float attackDamage = 10f;
        [Tooltip("Distance at which the attack may start.")]
        [Min(0.1f)] public float attackRange = 2.2f;
        [Tooltip("Radius of a ground slam.")]
        [Min(0f)] public float slamRadius = 5f;
        [Min(0.05f)] public float windupSeconds = 0.45f;
        [Min(0f)] public float recoverySeconds = 0.6f;
        [Min(0f)] public float cooldownSeconds = 0.8f;

        [Header("Ranged")]
        [Min(1)] public int burstCount = 1;
        [Min(0.02f)] public float burstInterval = 0.15f;
        [Min(1f)] public float projectileSpeed = 24f;
        [Min(0f)] public float spreadDegrees = 2f;
        [Min(0f)] public float preferredMinRange;
        [Min(0f)] public float preferredMaxRange;

        [Header("Presentation")]
        public Color coreColor = new Color(1f, 0.24f, 0.3f);
        [Min(0f)] public float spawnSeconds = 0.6f;
    }
}
