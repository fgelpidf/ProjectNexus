using System.Collections;
using UnityEngine;

namespace ProjectNexus.UI
{
    /// <summary>The shared tween helper. It runs on unscaled time, so menus keep moving while the game is paused.</summary>
    public static class UiTween
    {
        /// <summary>Progress from 0 to 1 over <paramref name="duration"/>, shaped by the theme curve.</summary>
        public static float Ease(UiTheme theme, float elapsed, float duration)
        {
            var t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
            return theme != null && theme.motion.ease != null && theme.motion.ease.length > 1 ? theme.motion.ease.Evaluate(t) : t;
        }

        /// <summary>Fades a group and slides it from <paramref name="offset"/> to its resting position.</summary>
        public static IEnumerator SlideIn(UiTheme theme, CanvasGroup group, RectTransform rect, Vector2 rest, Vector2 offset, float duration)
        {
            for (var t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                var k = Ease(theme, t, duration);
                group.alpha = k;
                rect.anchoredPosition = rest + offset * (1f - k);
                yield return null;
            }

            group.alpha = 1f;
            rect.anchoredPosition = rest;
        }

        public static IEnumerator Fade(UiTheme theme, CanvasGroup group, float to, float duration)
        {
            var from = group.alpha;
            for (var t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, Ease(theme, t, duration));
                yield return null;
            }

            group.alpha = to;
        }
    }
}
