using System;
using System.Collections.Generic;
using ProjectNexus.Combat;

namespace ProjectNexus.Core
{
    /// <summary>Which upgrades were taken this run, with stack caps.</summary>
    public sealed class UpgradeState
    {
        private readonly Dictionary<UpgradeDefinition, int> _stacks = new Dictionary<UpgradeDefinition, int>();
        private readonly RunModifiers _modifiers;
        private readonly Health _playerHealth;

        public UpgradeState(RunModifiers modifiers, Health playerHealth)
        {
            _modifiers = modifiers;
            _playerHealth = playerHealth;
        }

        public int Stacks(UpgradeDefinition upgrade) => _stacks.TryGetValue(upgrade, out var count) ? count : 0;

        public bool CanTake(UpgradeDefinition upgrade) => upgrade != null && Stacks(upgrade) < upgrade.maxStacks;

        /// <summary>Up to <paramref name="count"/> distinct upgrades that still have stacks left.</summary>
        public List<UpgradeDefinition> Offer(IReadOnlyList<UpgradeDefinition> pool, int count, Random random)
        {
            var available = new List<UpgradeDefinition>();
            foreach (var upgrade in pool)
            {
                if (CanTake(upgrade))
                    available.Add(upgrade);
            }

            while (available.Count > count)
                available.RemoveAt(random.Next(available.Count));
            return available;
        }

        public bool Take(UpgradeDefinition upgrade)
        {
            if (!CanTake(upgrade))
                return false;

            _stacks[upgrade] = Stacks(upgrade) + 1;
            switch (upgrade.kind)
            {
                case UpgradeKind.Damage: _modifiers.Damage += upgrade.amount; break;
                case UpgradeKind.ReloadSpeed: _modifiers.ReloadSpeed += upgrade.amount; break;
                case UpgradeKind.PickupEfficiency: _modifiers.PickupEfficiency += upgrade.amount; break;
                case UpgradeKind.Handling: _modifiers.Handling = Math.Max(0.4f, _modifiers.Handling - upgrade.amount); break;
                case UpgradeKind.MaxHealth: _playerHealth.IncreaseMax(upgrade.amount); break;
            }

            return true;
        }
    }
}
