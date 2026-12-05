using System;
using ProjectNexus.Combat;
using ProjectNexus.Enemies;
using ProjectNexus.Weapons;
using ProjectNexus.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>
    /// Two prioritised queues: one central banner for events that change the fight and a side feed for kills,
    /// combos, reloads and pickups. Both wait while the upgrade screen is up.
    /// </summary>
    public sealed class CombatNotificationController : HudModule
    {
        [SerializeField] private GameObject _body;

        [Header("Banner")]
        [SerializeField] private CanvasGroup _banner;
        [SerializeField] private TMP_Text _bannerTitle;
        [SerializeField] private TMP_Text _bannerDetail;
        [SerializeField] private Image _bannerLine;
        [SerializeField] private UiGlitch _glitch;

        [Header("Feed")]
        [SerializeField] private CanvasGroup[] _rows;
        [SerializeField] private TMP_Text[] _rowLabels;
        [SerializeField] private Image[] _rowIcons;

        private const float FadeSeconds = 0.25f;

        private NotificationQueue _major;
        private NotificationQueue _minor;
        private Vector2 _bannerRest;
        private Vector2[] _rowRest;
        private WardenController _warden;
        private bool _shielded;
        private int _majorVersion = -1;
        private int _minorVersion = -1;
        private float _multiplier = 1f;
        private WeaponRuntime _reloading;

        public string BannerText => _major != null && _major.Visible.Count > 0 ? _major.Visible[0].Title : "";
        public int FeedCount => _minor?.Visible.Count ?? 0;

        protected override void Awake()
        {
            base.Awake();
            _major = new NotificationQueue(1);
            _minor = new NotificationQueue(_rows.Length);
            _bannerRest = ((RectTransform)_banner.transform).anchoredPosition;
            _rowRest = new Vector2[_rows.Length];
            for (var i = 0; i < _rows.Length; i++)
                _rowRest[i] = ((RectTransform)_rows[i].transform).anchoredPosition;
        }

        private void OnEnable()
        {
            _run.Waves.WaveStarted += OnWaveStarted;
            _run.Waves.WaveCleared += OnWaveCleared;
            _run.Waves.BossAppeared += OnBoss;
            _run.Waves.BossGone += OnBossGone;
            _run.Weapons.Unlocked += OnUnlocked;
            _run.Factory.Killed += OnKilled;
            _run.Score.Changed += OnScore;
            _run.IntermissionChanged += OnIntermission;
            foreach (var pickup in _run.Pickups)
                pickup.Collected += OnPickup;
            Redraw();
        }

        private void OnDisable()
        {
            _run.Waves.WaveStarted -= OnWaveStarted;
            _run.Waves.WaveCleared -= OnWaveCleared;
            _run.Waves.BossAppeared -= OnBoss;
            _run.Waves.BossGone -= OnBossGone;
            _run.Weapons.Unlocked -= OnUnlocked;
            _run.Factory.Killed -= OnKilled;
            _run.Score.Changed -= OnScore;
            _run.IntermissionChanged -= OnIntermission;
            foreach (var pickup in _run.Pickups)
                pickup.Collected -= OnPickup;
            OnBossGone();
            _major.Clear();
            _minor.Clear();
        }

        private void LateUpdate()
        {
            var hidden = _run.AwaitingUpgrade;
            if (_body.activeSelf == hidden)
            {
                _body.SetActive(!hidden);
                Redraw();
            }

            if (hidden)
                return;

            WatchReload();
            // Game time: messages do not expire behind the pause screen.
            _major.Tick(Time.deltaTime);
            _minor.Tick(Time.deltaTime);
            if (_major.Version != _majorVersion)
                DrawBanner();
            if (_minor.Version != _minorVersion)
                DrawFeed();
            Animate();
        }

        private void Major(string title, string detail, NotificationKind kind, int priority, string key = null) =>
            _major.Push(title, kind, priority, _theme.motion.bannerSeconds, key, detail);

        private void Minor(string title, NotificationKind kind, int priority, string key = null) =>
            _minor.Push(title, kind, priority, _theme.motion.feedSeconds, key);

        private void OnWaveStarted(int number)
        {
            var final = number == _run.Waves.WaveCount;
            Major(final ? "FINAL WAVE" : $"WAVE {number}", final ? "The last line of defence" : "Hostiles inbound",
                final ? NotificationKind.Alert : NotificationKind.Wave, final ? 90 : 50);
        }

        private void OnWaveCleared(int number, float seconds)
        {
            if (number < _run.Waves.WaveCount)
                Major("OBJECTIVE COMPLETE", $"Wave {number} cleared in {seconds:0} s", NotificationKind.Objective, 70);
        }

        private void OnBoss(WardenController warden)
        {
            OnBossGone();
            _warden = warden;
            _shielded = warden.Shielded;
            warden.Changed += OnWardenChanged;
            Major("THE WARDEN HAS ARRIVED", "Elite security unit", NotificationKind.Alert, 100);
        }

        private void OnBossGone()
        {
            if (_warden != null)
                _warden.Changed -= OnWardenChanged;
            _warden = null;
        }

        private void OnWardenChanged()
        {
            if (_warden.Shielded == _shielded)
                return;

            _shielded = _warden.Shielded;
            if (_shielded)
                Major("WARDEN SHIELDED", "Destroy the cyan nodes", NotificationKind.Alert, 80, "shield");
            else
                Major("SHIELD DOWN", "The Warden is vulnerable", NotificationKind.Objective, 80, "shield");
        }

        private void OnUnlocked(WeaponDefinition weapon) =>
            Major($"{weapon.displayName.ToUpperInvariant()} UNLOCKED", "New weapon available", NotificationKind.Unlock, 60);

        private void OnKilled(EnemyBrain enemy, DamageInfo damage) =>
            Minor($"{enemy.Definition.displayName.ToUpperInvariant()} ELIMINATED{(damage.WeakPoint ? "  //  WEAK POINT" : "")}",
                NotificationKind.Kill, 20);

        private void OnScore()
        {
            var multiplier = _run.Score.Multiplier;
            if (multiplier > _multiplier + 0.001f && multiplier >= 1.3f)
                Minor($"COMBO x{multiplier:0.0}", NotificationKind.Combo, 30, "combo");
            _multiplier = multiplier;
        }

        private void OnPickup(PickupKind kind) =>
            Minor(kind == PickupKind.Health ? "HEALTH CACHE COLLECTED" : "AMMO CACHE COLLECTED", NotificationKind.Pickup, 25);

        private void OnIntermission()
        {
            // The upgrade screen has its own title; stale combat lines would only clutter the next countdown.
            if (_run.AwaitingUpgrade)
                _minor.Clear();
        }

        private void WatchReload()
        {
            var current = _run.Weapons.Current;
            if (current.IsReloading)
            {
                _reloading = current;
                return;
            }

            // A reload cancelled by switching weapons leaves another weapon in hand.
            if (ReferenceEquals(_reloading, current))
                Minor("WEAPON RELOADED", NotificationKind.Info, 10, "reload");
            _reloading = null;
        }

        private void Redraw()
        {
            DrawBanner();
            DrawFeed();
            Animate();
        }

        private void DrawBanner()
        {
            _majorVersion = _major.Version;
            var any = _major.Visible.Count > 0;
            _banner.gameObject.SetActive(any);
            if (!any)
                return;

            var item = _major.Visible[0];
            var color = Tone(item.Kind);
            var changed = _bannerTitle.text != item.Title;
            _bannerTitle.text = item.Title;
            _bannerTitle.color = color;
            _bannerDetail.text = item.Detail;
            _bannerLine.color = color;
            if (changed && item.Kind == NotificationKind.Alert)
                _glitch.Play();
        }

        private void DrawFeed()
        {
            _minorVersion = _minor.Version;
            for (var i = 0; i < _rows.Length; i++)
            {
                var used = i < _minor.Visible.Count;
                _rows[i].gameObject.SetActive(used);
                if (!used)
                    continue;

                var item = _minor.Visible[i];
                _rowLabels[i].text = item.Title;
                _rowIcons[i].sprite = Symbol(item.Kind);
                _rowIcons[i].color = Tone(item.Kind);
            }
        }

        private void Animate()
        {
            if (_major.Visible.Count > 0)
                Fade(_banner, _bannerRest, _major.Visible[0], new Vector2(0f, _theme.motion.slideDistance));
            for (var i = 0; i < _rows.Length && i < _minor.Visible.Count; i++)
                Fade(_rows[i], _rowRest[i], _minor.Visible[i], new Vector2(_theme.motion.slideDistance, 0f));
        }

        private void Fade(CanvasGroup group, Vector2 rest, Notification item, Vector2 offset)
        {
            var entering = UiTween.Ease(_theme, item.Age, FadeSeconds);
            group.alpha = Mathf.Min(entering, Mathf.Clamp01(item.Remaining / FadeSeconds));
            ((RectTransform)group.transform).anchoredPosition = rest + offset * (1f - entering);
        }

        private Color Tone(NotificationKind kind)
        {
            var c = _theme.colors;
            switch (kind)
            {
                case NotificationKind.Kill: return c.danger;
                case NotificationKind.Combo: return c.warning;
                case NotificationKind.Pickup:
                case NotificationKind.Objective: return c.success;
                case NotificationKind.Unlock: return c.magenta;
                case NotificationKind.Alert: return c.danger;
                case NotificationKind.Info: return c.textDim;
                default: return c.cyan;
            }
        }

        private Sprite Symbol(NotificationKind kind)
        {
            var s = _theme.sprites;
            switch (kind)
            {
                case NotificationKind.Kill: return s.cross;
                case NotificationKind.Combo: return s.chevron;
                case NotificationKind.Pickup: return s.square;
                default: return s.diamond;
            }
        }
    }
}
