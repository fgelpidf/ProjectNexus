using ProjectNexus.Core;
using ProjectNexus.Enemies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Reflects run state on the HUD. Reads gameplay and listens to its events; gameplay never knows it.</summary>
    public sealed class HudPresenter : MonoBehaviour
    {
        [SerializeField] private RunController _run;
        [SerializeField] private GameObject _root;

        [Header("Crosshair")]
        [SerializeField] private RectTransform[] _crosshair;
        [SerializeField] private CanvasGroup _hitMarker;
        [SerializeField] private Graphic[] _hitMarkerBars;

        [Header("Status")]
        [SerializeField] private TMP_Text _wave;
        [SerializeField] private TMP_Text _remaining;
        [SerializeField] private TMP_Text _score;
        [SerializeField] private TMP_Text _combo;
        [SerializeField] private Image _healthFill;
        [SerializeField] private TMP_Text _health;
        [SerializeField] private TMP_Text _upgrades;
        [SerializeField] private TMP_Text _weapon;
        [SerializeField] private TMP_Text _ammo;
        [SerializeField] private TMP_Text _slots;
        [SerializeField] private Image _reloadFill;
        [SerializeField] private GameObject _reloadBar;
        [SerializeField] private TMP_Text _prompt;
        [SerializeField] private TMP_Text _banner;

        [Header("Damage")]
        [SerializeField] private CanvasGroup _damageFlash;
        [SerializeField] private RectTransform _damageDirection;
        [SerializeField] private CanvasGroup _damageDirectionGroup;

        [Header("Boss")]
        [SerializeField] private GameObject _boss;
        [SerializeField] private Image _bossFill;
        [SerializeField] private TMP_Text _bossLabel;

        private const float BannerSeconds = 2.2f;

        private WardenController _warden;
        private float _hit;
        private float _damage;
        private float _bannerRemaining;
        private Vector3 _attacker;
        private int _shownRemaining = -1;
        private int _shownScore = -1;
        private int _shownHealth = -1;
        private int _shownMagazine = -1;
        private int _shownReserve = -1;
        private int _shownWeapon = -1;
        private int _shownCountdown = -1;
        private int _shownCombo = -1;
        private string _shownPrompt;

        public string WaveText => _wave.text;
        public string HealthText => _health.text;
        public string AmmoText => _ammo.text;
        public bool BossVisible => _boss.activeSelf;

        private void OnEnable()
        {
            _run.Weapons.HitConfirmed += OnHit;
            _run.Weapons.StateChanged += InvalidateWeapon;
            _run.PlayerHealth.Damaged += OnDamaged;
            _run.Waves.BossAppeared += OnBoss;
            _run.Waves.BossGone += OnBossGone;
            _run.Announcement += Announce;
            _run.IntermissionChanged += RefreshUpgrades;
        }

        private void OnDisable()
        {
            _run.Weapons.HitConfirmed -= OnHit;
            _run.Weapons.StateChanged -= InvalidateWeapon;
            _run.PlayerHealth.Damaged -= OnDamaged;
            _run.Waves.BossAppeared -= OnBoss;
            _run.Waves.BossGone -= OnBossGone;
            _run.Announcement -= Announce;
            _run.IntermissionChanged -= RefreshUpgrades;
        }

        private void Start()
        {
            _boss.SetActive(false);
            _banner.text = "";
            _hitMarker.alpha = 0f;
            _damageFlash.alpha = 0f;
            _damageDirectionGroup.alpha = 0f;
            RefreshUpgrades();
        }

        private void LateUpdate()
        {
            var playing = _run.State != GameState.Victory && _run.State != GameState.GameOver;
            if (_root.activeSelf != playing)
                _root.SetActive(playing);
            if (!playing)
                return;

            UpdateStatus();
            UpdateWeapon();
            UpdateFeedback(Time.deltaTime);
            UpdateBoss();
        }

        private void UpdateStatus()
        {
            var waves = _run.Waves;
            var remaining = waves.Remaining;
            if (remaining != _shownRemaining)
            {
                _shownRemaining = remaining;
                _wave.text = waves.WaveNumber > 0 ? $"WAVE {waves.WaveNumber} / {waves.WaveCount}" : "STAND BY";
                _remaining.text = waves.IsRunning ? $"HOSTILES {remaining}" : "";
            }

            if (_run.Score.Score != _shownScore)
            {
                _shownScore = _run.Score.Score;
                _score.text = $"SCORE {_shownScore:N0}";
            }

            var combo = _run.Score.Multiplier > 1f ? Mathf.RoundToInt(_run.Score.Multiplier * 10f) : 0;
            if (combo != _shownCombo)
            {
                _shownCombo = combo;
                _combo.text = combo > 0 ? $"COMBO x{combo / 10f:0.0}" : "";
            }

            _combo.alpha = 0.35f + 0.65f * _run.Score.ComboFraction;

            var health = _run.PlayerHealth.Health;
            _healthFill.fillAmount = health.Fraction;
            _healthFill.color = health.Fraction > 0.35f ? new Color(0f, 0.78f, 1f) : new Color(1f, 0.24f, 0.3f);
            var shown = Mathf.CeilToInt(health.Current);
            if (shown != _shownHealth)
            {
                _shownHealth = shown;
                _health.text = health.Fraction > 0.35f ? $"HEALTH {shown}" : $"! HEALTH {shown}";
            }
        }

        private void UpdateWeapon()
        {
            var weapons = _run.Weapons;
            var current = weapons.Current;
            if (weapons.CurrentIndex != _shownWeapon)
            {
                _shownWeapon = weapons.CurrentIndex;
                _weapon.text = current.Definition.displayName.ToUpperInvariant();
                _weapon.color = current.Definition.energyColor;
                var text = "";
                for (var i = 0; i < weapons.Weapons.Count; i++)
                {
                    var name = weapons.IsUnlocked(i) ? weapons.Weapons[i].Definition.displayName : "LOCKED";
                    text += i == weapons.CurrentIndex ? $"[{i + 1} {name}]  " : $"{i + 1} {name}  ";
                }

                _slots.text = text.ToUpperInvariant();
            }

            if (current.Ammo.Magazine != _shownMagazine || current.Ammo.Reserve != _shownReserve)
            {
                _shownMagazine = current.Ammo.Magazine;
                _shownReserve = current.Ammo.Reserve;
                _ammo.text = $"{_shownMagazine} <size=60%>/ {_shownReserve}</size>";
            }

            _reloadBar.SetActive(current.IsReloading);
            _reloadFill.fillAmount = current.ReloadProgress;
            UpdatePrompt();

            // Four bars drift apart with the current spread.
            var gap = 7f + current.Spread * _run.Modifiers.Handling * 7f;
            _crosshair[0].anchoredPosition = new Vector2(0f, gap);
            _crosshair[1].anchoredPosition = new Vector2(0f, -gap);
            _crosshair[2].anchoredPosition = new Vector2(-gap, 0f);
            _crosshair[3].anchoredPosition = new Vector2(gap, 0f);
        }

        private void UpdatePrompt()
        {
            var current = _run.Weapons.Current;
            string prompt;
            var countdown = -1;
            if (_run.State == GameState.Ready || (_run.State == GameState.Intermission && !_run.AwaitingUpgrade))
            {
                countdown = Mathf.CeilToInt(_run.Countdown);
                if (countdown != _shownCountdown)
                {
                    _shownCountdown = countdown;
                    _shownPrompt = null;
                    _prompt.text = $"NEXT WAVE IN {countdown}  //  ENTER TO START NOW";
                }

                return;
            }

            _shownCountdown = countdown;
            if (current.IsReloading)
                prompt = "RELOADING";
            else if (current.Ammo.Magazine == 0 && current.Ammo.Reserve == 0)
                prompt = "NO AMMO  //  SWITCH WEAPON OR FIND A CACHE";
            else if (current.Ammo.Magazine <= current.Ammo.MagazineSize / 4)
                prompt = "LOW AMMO  //  R TO RELOAD";
            else
                prompt = "";

            if (!ReferenceEquals(prompt, _shownPrompt))
            {
                _shownPrompt = prompt;
                _prompt.text = prompt;
            }
        }

        private void UpdateFeedback(float deltaTime)
        {
            _hit = Mathf.MoveTowards(_hit, 0f, deltaTime * 5f);
            _hitMarker.alpha = _hit;
            _damage = Mathf.MoveTowards(_damage, 0f, deltaTime * 1.4f);
            var health = _run.PlayerHealth.Health.Fraction;
            _damageFlash.alpha = Mathf.Max(_damage, health < 0.3f ? 0.25f : 0f);
            _damageDirectionGroup.alpha = Mathf.Clamp01(_damage * 2f);
            if (_damage > 0f)
            {
                var local = _run.Player.transform.InverseTransformPoint(_attacker);
                _damageDirection.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg);
            }

            if (_bannerRemaining > 0f)
            {
                _bannerRemaining -= deltaTime;
                _banner.alpha = Mathf.Clamp01(_bannerRemaining * 2f);
                if (_bannerRemaining <= 0f)
                    _banner.text = "";
            }
        }

        private void UpdateBoss()
        {
            if (_warden == null)
                return;

            var brain = _warden.GetComponent<EnemyBrain>();
            _bossFill.fillAmount = brain.Health.Health.Fraction;
            _bossFill.color = _warden.Shielded ? new Color(0f, 0.78f, 1f) : new Color(1f, 0.24f, 0.3f);
            _bossLabel.text = _warden.Shielded
                ? $"WARDEN  //  PHASE {_warden.Phase}  //  SHIELDED - DESTROY THE CYAN NODES"
                : $"WARDEN  //  PHASE {_warden.Phase}";
        }

        private void OnHit(bool weak, bool killed)
        {
            _hit = 1f;
            var color = killed ? new Color(1f, 0.24f, 0.3f) : weak ? new Color(1f, 0.65f, 0.14f) : Color.white;
            foreach (var bar in _hitMarkerBars)
                bar.color = color;
            _hitMarker.transform.localScale = Vector3.one * (killed ? 1.6f : weak ? 1.3f : 1f);
        }

        private void OnDamaged(Vector3 attacker, float amount)
        {
            _attacker = attacker;
            _damage = Mathf.Clamp01(_damage + 0.3f + amount / 60f);
        }

        private void OnBoss(WardenController warden)
        {
            _warden = warden;
            _boss.SetActive(true);
            Announce("THE WARDEN HAS ARRIVED");
        }

        private void OnBossGone()
        {
            _warden = null;
            _boss.SetActive(false);
        }

        private void Announce(string message)
        {
            _banner.text = message;
            _banner.alpha = 1f;
            _bannerRemaining = BannerSeconds;
        }

        private void InvalidateWeapon() => _shownWeapon = -1;

        private void RefreshUpgrades()
        {
            // The upgrade screen has its own title: a banner behind it would only overlap.
            if (_run.AwaitingUpgrade)
                _bannerRemaining = 0.001f;

            if (_run.Upgrades == null)
                return;

            var m = _run.Modifiers;
            var text = "";
            if (m.Damage > 1f) text += $"DMG +{(m.Damage - 1f) * 100f:0}%  ";
            if (m.ReloadSpeed > 1f) text += $"RELOAD +{(m.ReloadSpeed - 1f) * 100f:0}%  ";
            if (m.Handling < 1f) text += $"HANDLING +{(1f - m.Handling) * 100f:0}%  ";
            if (m.PickupEfficiency > 1f) text += $"PICKUPS +{(m.PickupEfficiency - 1f) * 100f:0}%  ";
            _upgrades.text = text;
        }
    }
}
