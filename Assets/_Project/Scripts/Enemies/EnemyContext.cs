using ProjectNexus.Audio;
using ProjectNexus.Combat;
using ProjectNexus.World;
using UnityEngine;

namespace ProjectNexus.Enemies
{
    /// <summary>What a spawned enemy needs from the arena. Passed in explicitly instead of looked up.</summary>
    public sealed class EnemyContext
    {
        public Transform Target;
        public Transform TargetAim;
        public IDamageable TargetHealth;
        public ProjectileSystem Projectiles;
        public EffectsService Effects;
        public AudioService Audio;
        public Transform[] ShieldNodeAnchors;
    }
}
