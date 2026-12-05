using TMPro;
using UnityEngine;

namespace ProjectNexus.UI
{
    /// <summary>Compact chips for the run modifiers granted by upgrades.</summary>
    public sealed class UpgradeChipsController : HudModule
    {
        [Tooltip("Damage, reload, handling, pickups.")]
        [SerializeField] private RectTransform[] _chips;
        [SerializeField] private TMP_Text[] _labels;
        [SerializeField] private float _spacing = 6f;

        private void OnEnable()
        {
            _run.IntermissionChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => _run.IntermissionChanged -= Refresh;

        private void Start() => Refresh();

        private void Refresh()
        {
            var m = _run.Modifiers;
            var x = 0f;
            Show(0, m != null && m.Damage > 1f, m != null ? $"DMG +{(m.Damage - 1f) * 100f:0}%" : "", ref x);
            Show(1, m != null && m.ReloadSpeed > 1f, m != null ? $"RLD +{(m.ReloadSpeed - 1f) * 100f:0}%" : "", ref x);
            Show(2, m != null && m.Handling < 1f, m != null ? $"HND +{(1f - m.Handling) * 100f:0}%" : "", ref x);
            Show(3, m != null && m.PickupEfficiency > 1f, m != null ? $"PICK +{(m.PickupEfficiency - 1f) * 100f:0}%" : "", ref x);
        }

        private void Show(int index, bool visible, string text, ref float x)
        {
            _chips[index].gameObject.SetActive(visible);
            if (!visible)
                return;

            _labels[index].text = text;
            _chips[index].anchoredPosition = new Vector2(x, 0f);
            x += _chips[index].rect.width + _spacing;
        }
    }
}
