using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>A short digital disturbance reserved for special events: the Warden, the final wave, defeat.</summary>
    public sealed class UiGlitch : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private Graphic _target;

        private Vector2 _rest;
        private Color _color;
        private Coroutine _running;

        public bool IsPlaying => _running != null;

        public void Play()
        {
            if (!isActiveAndEnabled || _target == null || _theme == null)
                return;

            Stop();
            _rest = _target.rectTransform.anchoredPosition;
            _color = _target.color;
            _running = StartCoroutine(Run());
        }

        private void OnDisable() => Stop();

        private void Stop()
        {
            if (_running == null)
                return;

            StopCoroutine(_running);
            Restore();
        }

        private void Restore()
        {
            _running = null;
            _target.rectTransform.anchoredPosition = _rest;
            _target.color = _color;
        }

        private IEnumerator Run()
        {
            var duration = _theme.motion.glitchSeconds;
            for (var t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                var strength = 1f - t / duration;
                _target.rectTransform.anchoredPosition = _rest + new Vector2(Random.Range(-14f, 14f), Random.Range(-3f, 3f)) * strength;
                var tint = Random.value < 0.5f ? _theme.colors.magenta : _theme.colors.cyan;
                _target.color = Random.value < 0.35f * strength ? UiTheme.WithAlpha(tint, _color.a) : _color;
                yield return new WaitForSecondsRealtime(0.04f);
                t += 0.04f;
            }

            Restore();
        }
    }
}
