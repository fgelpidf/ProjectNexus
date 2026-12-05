using ProjectNexus.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Current weapon: name, silhouette, magazine and reserve, fire mode and the three slots.</summary>
    public sealed class WeaponHudController : HudModule
    {
        [SerializeField] private TMP_Text _name;
        [SerializeField] private TMP_Text _mode;
        [SerializeField] private Image _silhouette;
        [Tooltip("One per loadout slot.")]
        [SerializeField] private Sprite[] _silhouettes;
        [SerializeField] private TMP_Text _ammo;
        [Tooltip("Graphics tinted with the weapon energy colour.")]
        [SerializeField] private Graphic[] _accents;
        [SerializeField] private Image[] _slotFills;
        [SerializeField] private Image[] _slotLines;
        [SerializeField] private TMP_Text[] _slotLabels;
        [SerializeField] private GameObject[] _slotLocks;

        private int _shownWeapon = -1;
        private int _shownMagazine = -1;
        private int _shownReserve = -1;

        public string AmmoText => _ammo.text;
        public string ModeText => _mode.text;
        public string SlotText(int index) => _slotLabels[index].text;

        private void OnEnable()
        {
            _run.Weapons.StateChanged += Invalidate;
            Invalidate();
        }

        private void OnDisable() => _run.Weapons.StateChanged -= Invalidate;

        private void Invalidate() => _shownWeapon = _shownMagazine = _shownReserve = -1;

        private void LateUpdate()
        {
            var weapons = _run.Weapons;
            var current = weapons.Current;
            if (weapons.CurrentIndex != _shownWeapon)
            {
                _shownWeapon = weapons.CurrentIndex;
                ShowWeapon(weapons, current);
            }

            if (current.Ammo.Magazine == _shownMagazine && current.Ammo.Reserve == _shownReserve)
                return;

            _shownMagazine = current.Ammo.Magazine;
            _shownReserve = current.Ammo.Reserve;
            _ammo.text = $"{_shownMagazine} <size=52%>/ {_shownReserve}</size>";
            var c = _theme.colors;
            _ammo.color = _shownMagazine == 0 ? c.danger : _shownMagazine <= current.Ammo.MagazineSize / 4 ? c.warning : c.text;
        }

        private void ShowWeapon(WeaponController weapons, WeaponRuntime current)
        {
            var definition = current.Definition;
            var accent = definition.energyColor;
            accent.a = 1f;
            _name.text = definition.displayName.ToUpperInvariant();
            _mode.text = definition.automatic ? "AUTO" : "SEMI";
            if (_shownWeapon < _silhouettes.Length)
                _silhouette.sprite = _silhouettes[_shownWeapon];
            foreach (var graphic in _accents)
                graphic.color = new Color(accent.r, accent.g, accent.b, graphic.color.a);

            var c = _theme.colors;
            for (var i = 0; i < _slotLabels.Length; i++)
            {
                var exists = i < weapons.Weapons.Count;
                var unlocked = exists && weapons.IsUnlocked(i);
                var selected = i == _shownWeapon;
                _slotLabels[i].text = unlocked ? $"{i + 1}  {ShortName(weapons.Weapons[i].Definition)}" : $"{i + 1}  LOCKED";
                _slotLabels[i].color = selected ? c.text : unlocked ? c.textDim : UiTheme.WithAlpha(c.textDim, 0.55f);
                _slotLocks[i].SetActive(!unlocked);
                _slotFills[i].color = selected ? UiTheme.WithAlpha(accent, 0.35f) : _theme.PanelFill;
                _slotLines[i].color = selected ? accent : UiTheme.WithAlpha(c.textDim, 0.35f);
            }
        }

        private static string ShortName(WeaponDefinition definition)
        {
            var name = definition.displayName;
            var space = name.IndexOf(' ');
            return (space > 0 ? name.Substring(0, space) : name).ToUpperInvariant();
        }
    }
}
