using ProjectNexus.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>One upgrade on offer: shortcut number, icon, title, description and stacks.</summary>
    public sealed class UpgradeCard : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _description;
        [SerializeField] private TMP_Text _stacks;
        [SerializeField] private UiSegmentedBar _stackBar;
        [SerializeField] private Image _icon;

        public string Title => _title.text;
        public string Stacks => _stacks.text;

        public void Show(UpgradeDefinition upgrade, int stacks)
        {
            _title.text = upgrade.title.ToUpperInvariant();
            _description.text = upgrade.description;
            _stacks.text = $"STACKS {stacks} / {upgrade.maxStacks}";
            _stackBar.Segments = upgrade.maxStacks;
            _stackBar.Set((float)stacks / Mathf.Max(1, upgrade.maxStacks));
            _icon.sprite = Symbol(upgrade.kind);
        }

        private Sprite Symbol(UpgradeKind kind)
        {
            var s = _theme.sprites;
            switch (kind)
            {
                case UpgradeKind.Damage: return s.warning;
                case UpgradeKind.ReloadSpeed: return s.chevron;
                case UpgradeKind.MaxHealth: return s.health;
                case UpgradeKind.PickupEfficiency: return s.hexagon;
                default: return s.diamondLine;
            }
        }
    }
}
