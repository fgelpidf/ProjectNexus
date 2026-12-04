using UnityEngine;

namespace ProjectNexus.Combat
{
    /// <summary>A collider that forwards hits to a damageable root, optionally as a weak point.</summary>
    public sealed class Hitbox : MonoBehaviour
    {
        [SerializeField] private bool _weakPoint;

        private IDamageable _owner;

        public bool WeakPoint => _weakPoint;

        public IDamageable Owner => _owner ??= GetComponentInParent<IDamageable>(true);

        /// <summary>Finds what a ray hit can damage, with or without an explicit hitbox.</summary>
        public static bool TryResolve(Collider collider, out IDamageable target, out bool weakPoint)
        {
            if (collider.TryGetComponent(out Hitbox hitbox))
            {
                target = hitbox.Owner;
                weakPoint = hitbox.WeakPoint;
                return target != null;
            }

            target = collider.GetComponentInParent<IDamageable>();
            weakPoint = false;
            return target != null;
        }
    }
}
