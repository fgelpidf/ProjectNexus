using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Slow life of a backdrop: a drifting grid and a scan line. Unscaled time, no 3D assets.</summary>
    public sealed class UiAmbient : MonoBehaviour
    {
        [SerializeField] private RawImage _grid;
        [SerializeField] private RectTransform _scan;
        [SerializeField] private Vector2 _drift = new Vector2(0.01f, 0.02f);
        [SerializeField, Min(0.5f)] private float _scanSeconds = 7f;

        private void Update()
        {
            var time = Time.unscaledTime;
            if (_grid != null)
            {
                var uv = _grid.uvRect;
                // Tiles stay square whatever the screen shape is.
                var size = _grid.rectTransform.rect.size / _grid.texture.width;
                uv.size = size;
                uv.position = new Vector2(Mathf.Repeat(time * _drift.x, 1f), Mathf.Repeat(time * _drift.y, 1f));
                _grid.uvRect = uv;
            }

            if (_scan == null)
                return;

            var height = ((RectTransform)transform).rect.height;
            _scan.anchoredPosition = new Vector2(0f, Mathf.Lerp(height * 0.5f, -height * 0.5f, Mathf.Repeat(time / _scanSeconds, 1f)));
        }
    }
}
