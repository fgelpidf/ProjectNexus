using UnityEngine;

namespace ProjectNexus.UI
{
    /// <summary>Fades and slides a panel in whenever it appears. It never blocks input or delays an action.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class UiPanelIntro : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private Vector2 _direction = new Vector2(0f, -1f);

        private CanvasGroup _group;
        private RectTransform _rect;
        private Vector2 _rest;
        private bool _captured;

        private void OnEnable()
        {
            _group = GetComponent<CanvasGroup>();
            _rect = (RectTransform)transform;
            if (!_captured)
            {
                _captured = true;
                _rest = _rect.anchoredPosition;
            }

            if (_theme != null)
                StartCoroutine(UiTween.SlideIn(_theme, _group, _rect, _rest, _direction * _theme.motion.slideDistance, _theme.motion.normal));
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (!_captured)
                return;

            _group.alpha = 1f;
            _rect.anchoredPosition = _rest;
        }
    }
}
