using UnityEngine;

namespace ProjectNexus.Core
{
    public enum UpgradeKind
    {
        Damage, ReloadSpeed, MaxHealth, PickupEfficiency, Handling,
    }

    [CreateAssetMenu(menuName = "Project Nexus/Upgrade", fileName = "UP_New")]
    public sealed class UpgradeDefinition : ScriptableObject
    {
        public UpgradeKind kind;
        public string title = "Upgrade";
        [TextArea] public string description = "";

        [Tooltip("Fraction for multipliers (0.1 = 10%), points for max health.")]
        [Min(0f)] public float amount = 0.1f;

        [Min(1)] public int maxStacks = 3;
    }
}
