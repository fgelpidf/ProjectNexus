using UnityEngine;

namespace ProjectNexus.Combat
{
    public enum DamageType
    {
        Ballistic,
        Pellet,
        Energy,
        Melee,
        Explosive,
    }

    public readonly struct DamageInfo
    {
        public DamageInfo(float amount, GameObject source, DamageType type, Vector3 point, bool weakPoint = false)
        {
            Amount = amount;
            Source = source;
            Type = type;
            Point = point;
            WeakPoint = weakPoint;
        }

        public float Amount { get; }
        public GameObject Source { get; }
        public DamageType Type { get; }
        public Vector3 Point { get; }
        public bool WeakPoint { get; }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }

        /// <summary>Returns the damage actually applied (0 when dead, shielded or invulnerable).</summary>
        float ApplyDamage(in DamageInfo damage);
    }
}
