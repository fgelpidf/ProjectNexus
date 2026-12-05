using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>A gentle glow: the alpha of one graphic breathes on unscaled time.</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class UiPulse : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _minimum = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _maximum = 1f;
        [SerializeField, Min(0f)] private float _speed = 2f;

        private CanvasRenderer _renderer;

        private void OnEnable() => _renderer = GetComponent<CanvasRenderer>();

        private void OnDisable() => _renderer.SetAlpha(1f);

        // The renderer alpha avoids rebuilding the canvas mesh every frame.
        private void Update() =>
            _renderer.SetAlpha(Mathf.Lerp(_minimum, _maximum, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _speed)));
    }
}
