using UnityEngine;

namespace ProjectNexus.World
{
    public enum PickupKind
    {
        Health, Ammo,
    }

    [CreateAssetMenu(menuName = "Project Nexus/Pickup", fileName = "PK_New")]
    public sealed class PickupDefinition : ScriptableObject
    {
        public PickupKind kind;

        [Tooltip("Health points, or fraction of every weapon's maximum reserve.")]
        [Min(0f)] public float amount = 35f;

        [Min(1f)] public float respawnSeconds = 25f;
    }
}
