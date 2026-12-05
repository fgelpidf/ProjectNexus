using ProjectNexus.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Everything around the aim point: spread crosshair, hit marker, damage feedback, reload and prompts.</summary>
    public sealed class CrosshairController : HudModule
    {
        [Header("Crosshair")]
        [SerializeField] private RectTransform[] _crosshair;
        [SerializeField] private CanvasGroup _hitMarker;
        [SerializeField] private Graphic[] _hitMarkerBars;

        [Header("Reload and warnings")]
        [SerializeField] private GameObject _reloadBar;
        [SerializeField] private Image _reloadFill;
        [SerializeField] private TMP_Text _prompt;
        [SerializeField] private GameObject _promptIcon;
        [Tooltip("Dark backing that keeps the prompt readable over bright scenery.")]
        [SerializeField] private GameObject _promptPlate;

        [Header("Damage")]
        [SerializeField] private CanvasGroup _damageFlash;
        [SerializeField] private RectTransform _damageDirection;
        [SerializeField] private CanvasGroup _damageDirectionGroup;

        private float _hit;
        private float _damage;
        private Vector3 _attacker;
        private int _shownCountdown = -1;
        private string _shownPrompt;

        public string PromptText => _prompt.text;

        private void OnEnable()
        {
            _run.Weapons.HitConfirmed += OnHit;
            _run.PlayerHealth.Damaged += OnDamaged;
            _hit = _damage = 0f;
            _shownPrompt = null;
            _shownCountdown = -1;
            _hitMarker.alpha = _damageFlash.alpha = _damageDirectionGroup.alpha = 0f;
        }

        private void OnDisable()
        {
            _run.Weapons.HitConfirmed -= OnHit;
            _run.PlayerHealth.Damaged -= OnDamaged;
        }

        private void LateUpdate()
        {
            var current = _run.Weapons.Current;
            // Four bars drift apart with the current spread.
            var gap = 7f + current.Spread * _run.Modifiers.Handling * 7f;
            _crosshair[0].anchoredPosition = new Vector2(0f, gap);
            _crosshair[1].anchoredPosition = new Vector2(0f, -gap);
            _crosshair[2].anchoredPosition = new Vector2(-gap, 0f);
            _crosshair[3].anchoredPosition = new Vector2(gap, 0f);

            if (_reloadBar.activeSelf != current.IsReloading)
                _reloadBar.SetActive(current.IsReloading);
            if (current.IsReloading)
                _reloadFill.fillAmount = current.ReloadProgress;

            UpdatePrompt();
            UpdateFeedback(Time.deltaTime);
        }

        private void UpdatePrompt()
        {
            var current = _run.Weapons.Current;
            if (_run.State == GameState.Ready || (_run.State == GameState.Intermission && !_run.AwaitingUpgrade))
            {
                var countdown = Mathf.CeilToInt(_run.Countdown);
                if (countdown == _shownCountdown)
                    return;

                _shownCountdown = countdown;
                _shownPrompt = null;
                Write($"NEXT WAVE IN {countdown}  //  ENTER TO START NOW", _theme.colors.cyan, false);
                return;
            }

            string prompt;
            var color = _theme.colors.warning;
            if (current.IsReloading)
                prompt = "RELOADING";
            else if (current.Ammo.Magazine == 0 && current.Ammo.Reserve == 0)
            {
                prompt = "NO AMMO  //  SWITCH WEAPON OR FIND A CACHE";
                color = _theme.colors.danger;
            }
            else if (current.Ammo.Magazine <= current.Ammo.MagazineSize / 4)
                prompt = "LOW AMMO  //  R TO RELOAD";
            else
                prompt = "";

            if (_shownCountdown < 0 && ReferenceEquals(prompt, _shownPrompt))
                return;

            _shownCountdown = -1;
            _shownPrompt = prompt;
            Write(prompt, color, prompt.Length > 0 && !current.IsReloading);
        }

        private void Write(string text, Color color, bool warning)
        {
            _prompt.text = text;
            _prompt.color = color;
            _promptPlate.SetActive(text.Length > 0);
            _promptIcon.SetActive(warning);
        }

        private void UpdateFeedback(float deltaTime)
        {
            _hit = Mathf.MoveTowards(_hit, 0f, deltaTime * 5f);
            _hitMarker.alpha = _hit;
            _damage = Mathf.MoveTowards(_damage, 0f, deltaTime * 1.4f);
            _damageFlash.alpha = Mathf.Max(_damage, _run.PlayerHealth.Health.Fraction < 0.3f ? 0.12f : 0f);
            _damageDirectionGroup.alpha = Mathf.Clamp01(_damage * 2f);
            if (_damage <= 0f)
                return;

            var local = _run.Player.transform.InverseTransformPoint(_attacker);
            _damageDirection.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg);
        }

        private void OnHit(bool weak, bool killed)
        {
            _hit = 1f;
            var color = killed ? _theme.colors.danger : weak ? _theme.colors.warning : _theme.colors.text;
            foreach (var bar in _hitMarkerBars)
                bar.color = color;
            _hitMarker.transform.localScale = Vector3.one * (killed ? 1.6f : weak ? 1.3f : 1f);
        }

        private void OnDamaged(Vector3 attacker, float amount)
        {
            _attacker = attacker;
            _damage = Mathf.Clamp01(_damage + 0.3f + amount / 60f);
        }
    }
}
