using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>The mission update panel: objective derived from the run, wave, hostiles left and status.</summary>
    public sealed class MissionPanelController : HudModule
    {
        [SerializeField] private CanvasGroup _objective;
        [SerializeField] private TMP_Text _headline;
        [SerializeField] private TMP_Text _detail;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _wave;
        [SerializeField] private TMP_Text _hostiles;

        private Vector2 _rest;
        private ObjectiveKind? _shown;
        private int _shownWave = -1;
        private int _shownRemaining = -1;
        private int _shownNumber = -1;

        public string WaveText => _wave.text;
        public string Headline => _headline.text;

        protected override void Awake()
        {
            base.Awake();
            _rest = ((RectTransform)_objective.transform).anchoredPosition;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _objective.alpha = 1f;
            ((RectTransform)_objective.transform).anchoredPosition = _rest;
            _shown = null;
        }

        private void LateUpdate()
        {
            var waves = _run.Waves;
            if (waves.WaveNumber != _shownWave || waves.Remaining != _shownRemaining)
            {
                _shownWave = waves.WaveNumber;
                _shownRemaining = waves.Remaining;
                _wave.text = waves.WaveNumber > 0 ? $"WAVE {waves.WaveNumber} / {waves.WaveCount}" : "STAND BY";
                _hostiles.text = waves.IsRunning ? $"HOSTILES {waves.Remaining}" : "AREA CLEAR";
            }

            var warden = waves.Warden;
            var state = _run.State == Core.GameState.Paused ? _run.UnderlyingState : _run.State;
            var kind = ObjectiveRules.Evaluate(state, _run.AwaitingUpgrade, waves.WaveNumber, warden != null,
                warden != null && warden.Shielded);
            var number = Number(kind);
            if (kind != _shown)
            {
                var first = _shown == null;
                _shown = kind;
                _shownNumber = number;
                StopAllCoroutines();
                StartCoroutine(Swap(kind, number, first));
            }
            else if (number != _shownNumber)
            {
                _shownNumber = number;
                _detail.text = Detail(kind, number);
            }
        }

        private int Number(ObjectiveKind kind)
        {
            switch (kind)
            {
                case ObjectiveKind.Standby:
                case ObjectiveKind.Prepare: return Mathf.CeilToInt(_run.Countdown);
                case ObjectiveKind.DestroyNodes: return HudTargets.LiveNodes(_run.Waves.Warden);
                default: return 0;
            }
        }

        // The old objective leaves, the new one arrives.
        private IEnumerator Swap(ObjectiveKind kind, int number, bool immediate)
        {
            var rect = (RectTransform)_objective.transform;
            if (!immediate)
                yield return UiTween.Fade(_theme, _objective, 0f, _theme.motion.fast);

            Show(kind, _shownNumber);
            yield return UiTween.SlideIn(_theme, _objective, rect, _rest, new Vector2(-_theme.motion.slideDistance, 0f),
                _theme.motion.normal);
        }

        private void Show(ObjectiveKind kind, int number)
        {
            var c = _theme.colors;
            var accent = c.cyan;
            var status = "ACTIVE";
            switch (kind)
            {
                case ObjectiveKind.Standby:
                    _headline.text = "PREPARE FOR COMBAT";
                    status = "STANDBY";
                    break;
                case ObjectiveKind.Prepare:
                    _headline.text = $"PREPARE FOR WAVE {_run.Waves.WaveNumber + 1}";
                    status = "STANDBY";
                    break;
                case ObjectiveKind.ChooseUpgrade:
                    _headline.text = "CHOOSE AN UPGRADE";
                    status = "COMPLETE";
                    accent = c.success;
                    break;
                case ObjectiveKind.Survive:
                    _headline.text = $"SURVIVE WAVE {_run.Waves.WaveNumber}";
                    break;
                case ObjectiveKind.DestroyNodes:
                    _headline.text = "DESTROY THE SHIELD NODES";
                    status = "PRIORITY";
                    accent = c.warning;
                    break;
                case ObjectiveKind.KillWarden:
                    _headline.text = "ELIMINATE THE WARDEN";
                    status = "PRIORITY";
                    accent = c.danger;
                    break;
            }

            _detail.text = Detail(kind, number);
            _status.text = status;
            _status.color = accent;
            _icon.color = accent;
        }

        private static string Detail(ObjectiveKind kind, int number)
        {
            switch (kind)
            {
                case ObjectiveKind.Standby: return $"First wave in {number} s";
                case ObjectiveKind.Prepare: return $"Next wave in {number} s";
                case ObjectiveKind.ChooseUpgrade: return "Sector secured";
                case ObjectiveKind.Survive: return "Eliminate all hostile units";
                case ObjectiveKind.DestroyNodes: return $"Shield nodes remaining: {number}";
                default: return "Shield down: concentrate fire";
            }
        }
    }
}
