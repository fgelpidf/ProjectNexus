using UnityEngine;

namespace ProjectNexus.Enemies
{
    /// <summary>The boss mechanics on top of the Warden's EnemyDefinition.</summary>
    [CreateAssetMenu(menuName = "Project Nexus/Warden", fileName = "WardenDefinition")]
    public sealed class WardenDefinition : ScriptableObject
    {
        [Tooltip("Health fractions, descending, at which the shield rises.")]
        public float[] shieldThresholds = { 0.66f, 0.33f };

        [Min(1)] public int shieldNodes = 3;
        [Min(1f)] public float nodeHealth = 90f;
        [Min(0)] public int reinforcementsPerPhase = 4;

        [Header("Overcharge nova (from phase 2)")]
        [Min(1f)] public float novaInterval = 7f;
        [Min(0.1f)] public float novaWindup = 1.3f;
        [Min(3)] public int novaProjectiles = 20;
        [Min(1f)] public float novaSpeed = 11f;
        [Min(0f)] public float novaDamage = 12f;

        [Header("Close range slam")]
        [Min(0f)] public float slamTriggerRange = 6f;
        [Min(0f)] public float slamRadius = 7f;
        [Min(0.1f)] public float slamWindup = 1.1f;
        [Min(0f)] public float slamDamage = 30f;
        [Min(0f)] public float slamCooldown = 5f;
    }
}
