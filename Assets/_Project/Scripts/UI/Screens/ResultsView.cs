using System;
using System.Collections;
using ProjectNexus.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Victory and defeat, told apart by colour, words and motion, with a counting score.</summary>
    public sealed class ResultsView : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _subtitle;
        [SerializeField] private TMP_Text _wave;
        [SerializeField] private TMP_Text _score;
        [SerializeField] private TMP_Text _kills;
        [SerializeField] private TMP_Text _accuracy;
        [SerializeField] private TMP_Text _time;
        [SerializeField] private TMP_Text _best;
        [SerializeField] private GameObject _record;
        [SerializeField] private Graphic[] _accents;
        [SerializeField] private UiGlitch _glitch;

        private int _finalScore;
        private bool _victory;

        public string Title => _title.text;
        public string ScoreText => _score.text;

        /// <summary>Fills the screen; the entrance plays when it becomes visible.</summary>
        public void Prepare(RunSummary summary)
        {
            _victory = summary.Victory;
            _finalScore = summary.Score;
            var accent = _victory ? _theme.colors.cyan : _theme.colors.danger;
            var second = _victory ? _theme.colors.success : _theme.colors.magenta;
            _title.text = _victory ? "VICTORY" : "GAME OVER";
            _title.color = accent;
            _subtitle.text = _victory ? "SECTOR A SECURED" : "OPERATOR DOWN";
            _subtitle.color = second;
            foreach (var graphic in _accents)
                graphic.color = UiTheme.WithAlpha(accent, graphic.color.a);

            var time = TimeSpan.FromSeconds(summary.Seconds);
            _wave.text = summary.Wave.ToString("00");
            _score.text = summary.Score.ToString("N0");
            _kills.text = summary.Kills.ToString();
            _accuracy.text = $"{summary.Accuracy * 100f:0}%";
            _time.text = $"{(int)time.TotalMinutes:00}:{time.Seconds:00}";
            _best.text = summary.BestScore.ToString("N0");
            _record.SetActive(summary.NewRecord);
        }

        private void OnEnable()
        {
            if (_finalScore > 0)
                StartCoroutine(CountScore());
            if (!_victory && _glitch != null)
                _glitch.Play();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            _score.text = _finalScore.ToString("N0");
        }

        private IEnumerator CountScore()
        {
            var duration = _theme.motion.counterSeconds;
            for (var t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                _score.text = Mathf.RoundToInt(_finalScore * UiTween.Ease(_theme, t, duration)).ToString("N0");
                yield return null;
            }

            _score.text = _finalScore.ToString("N0");
        }
    }
}
