using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Wave number, completed waves, animated score and the decaying combo multiplier.</summary>
    public sealed class RankPanelController : HudModule
    {
        [SerializeField] private TMP_Text _wave;
        [SerializeField] private UiSegmentedBar _progress;
        [SerializeField] private TMP_Text _score;
        [SerializeField] private GameObject _comboRoot;
        [SerializeField] private TMP_Text _combo;
        [SerializeField] private Image _comboDecay;

        private float _shownScore;
        private int _writtenScore = -1;
        private float _scoreRate;
        private int _target = -1;
        private int _shownWave = -1;
        private float _completed;
        private int _shownCombo = -1;

        public string ScoreText => _score.text;

        private void OnEnable()
        {
            _shownScore = _run.Score.Score;
            _target = -1;
            _writtenScore = -1;
        }

        private void LateUpdate()
        {
            var waves = _run.Waves;
            if (waves.WaveNumber != _shownWave)
            {
                _shownWave = waves.WaveNumber;
                _wave.text = _shownWave.ToString("00");
                _progress.Segments = Mathf.Max(1, waves.WaveCount);
            }

            var done = (float)(waves.WaveNumber - (waves.IsRunning ? 1 : 0)) / Mathf.Max(1, waves.WaveCount);
            _completed = Mathf.MoveTowards(_completed, done, Time.deltaTime / Mathf.Max(0.1f, _theme.motion.slow) * 0.2f);
            _progress.Set(_completed, (float)waves.WaveNumber / Mathf.Max(1, waves.WaveCount));

            UpdateScore();
            UpdateCombo();
        }

        private void UpdateScore()
        {
            var score = _run.Score.Score;
            if (score != _target)
            {
                _target = score;
                _scoreRate = Mathf.Max(1f, Mathf.Abs(score - _shownScore) / _theme.motion.counterSeconds);
            }

            // A frozen game shows the final figure, matching the pause summary.
            _shownScore = Time.timeScale > 0f ? Mathf.MoveTowards(_shownScore, score, _scoreRate * Time.deltaTime) : score;
            var whole = Mathf.RoundToInt(_shownScore);
            if (whole == _writtenScore)
                return;

            _writtenScore = whole;
            _score.text = whole.ToString("N0");
        }

        private void UpdateCombo()
        {
            var combo = _run.Score.Multiplier > 1f ? Mathf.RoundToInt(_run.Score.Multiplier * 10f) : 0;
            if (combo != _shownCombo)
            {
                _shownCombo = combo;
                _comboRoot.SetActive(combo > 0);
                if (combo > 0)
                    _combo.text = $"x{combo / 10f:0.0}";
            }

            if (combo > 0)
                _comboDecay.fillAmount = _run.Score.ComboFraction;
        }
    }
}
