using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>
    /// Health with segmented bar, damage flash, trail on the value lost and a critical state that adds words and an
    /// icon to the colour. A shield row exists for a future system and stays hidden: the game has no shield.
    /// </summary>
    public sealed class HealthShieldController : HudModule
    {
        [Header("Health")]
        [SerializeField] private UiSegmentedBar _bar;
        [SerializeField] private TMP_Text _value;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Image _icon;
        [SerializeField] private GameObject _warning;
        [SerializeField] private CanvasGroup _flash;

        [Header("Shield")]
        [SerializeField] private GameObject _shieldRow;
        [SerializeField] private UiSegmentedBar _shieldBar;
        [SerializeField] private TMP_Text _shieldValue;
        [Tooltip("Moved up while the shield row is visible.")]
        [SerializeField] private RectTransform _above;

        private const float TrailDelay = 0.35f;
        private const float TrailSpeed = 0.6f;

        private float _trail = 1f;
        private float _fraction = 1f;
        private float _hold;
        private float _flashStrength;
        private int _shown = -1;
        private bool? _critical;
        private float _aboveRest;
        private bool _captured;

        public string ValueText => _value.text;
        public bool Critical => _critical == true;
        public bool ShieldVisible => _shieldRow.activeSelf;

        private void OnEnable()
        {
            var health = _run.PlayerHealth.Health;
            health.Changed += OnChanged;
            _fraction = _trail = health.Fraction;
            _shown = -1;
            _critical = null;
        }

        private void OnDisable()
        {
            _run.PlayerHealth.Health.Changed -= OnChanged;
            _flashStrength = 0f;
            _flash.alpha = 0f;
        }

        /// <summary>Shows the shield row; a maximum of zero hides it again.</summary>
        public void SetShield(float current, float max)
        {
            if (!_captured)
            {
                _captured = true;
                _aboveRest = _above.anchoredPosition.y;
            }

            var visible = max > 0f;
            _shieldRow.SetActive(visible);
            var lift = visible ? ((RectTransform)_shieldRow.transform).rect.height : 0f;
            _above.anchoredPosition = new Vector2(_above.anchoredPosition.x, _aboveRest + lift);
            if (!visible)
                return;

            _shieldBar.Set(current / max);
            _shieldValue.text = Mathf.CeilToInt(current).ToString();
        }

        private void LateUpdate()
        {
            var health = _run.PlayerHealth.Health;
            var delta = Time.deltaTime;
            if (_hold > 0f)
                _hold -= delta;
            else
                _trail = Mathf.MoveTowards(_trail, health.Fraction, TrailSpeed * delta);
            _trail = Mathf.Max(_trail, health.Fraction);
            _bar.Set(health.Fraction, _trail);

            _flashStrength = Mathf.MoveTowards(_flashStrength, 0f, delta * 2.5f);
            _flash.alpha = _flashStrength;

            var shown = Mathf.CeilToInt(health.Current);
            if (shown != _shown)
            {
                _shown = shown;
                _value.text = shown.ToString();
            }

            var critical = health.Fraction <= _theme.criticalHealth;
            if (critical == _critical)
                return;

            _critical = critical;
            var color = critical ? _theme.colors.danger : _theme.colors.magenta;
            _bar.color = color;
            _icon.color = color;
            _value.color = critical ? _theme.colors.danger : _theme.colors.text;
            _label.text = critical ? "HEALTH // CRITICAL" : "HEALTH";
            _label.color = critical ? _theme.colors.danger : _theme.colors.text;
            _warning.SetActive(critical);
        }

        private void OnChanged()
        {
            var now = _run.PlayerHealth.Health.Fraction;
            if (now < _fraction - 0.0001f)
            {
                _flashStrength = 1f;
                _hold = TrailDelay;
                _trail = Mathf.Max(_trail, _fraction);
            }

            _fraction = now;
        }
    }
}
