using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Heading strip with the cardinals and a marker with distance toward the current objective.</summary>
    public sealed class CompassController : HudModule
    {
        [SerializeField] private RectTransform _strip;
        [Tooltip("N, NE, E, SE, S, SW, W, NW.")]
        [SerializeField] private TMP_Text[] _cardinals;
        [Tooltip("Minor marks, evenly spread over the full circle.")]
        [SerializeField] private Graphic[] _ticks;
        [SerializeField] private RectTransform _marker;
        [SerializeField] private Image _markerIcon;
        [SerializeField] private TMP_Text _markerName;
        [SerializeField] private TMP_Text _markerDistance;
        [SerializeField, Range(30f, 180f)] private float _halfArc = 75f;

        private const float MarkerInset = 60f;

        private ObjectiveTarget _shownTarget = (ObjectiveTarget)(-1);
        private int _shownDistance = -1;

        private void LateUpdate()
        {
            var eye = _run.Player.Camera.transform;
            var heading = eye.eulerAngles.y;
            var width = _strip.rect.width;
            for (var i = 0; i < _cardinals.Length; i++)
                Place(_cardinals[i], CompassMath.Offset(heading, i * 360f / _cardinals.Length), width);
            for (var i = 0; i < _ticks.Length; i++)
                Place(_ticks[i], CompassMath.Offset(heading, i * 360f / _ticks.Length), width);

            var target = HudTargets.Find(_run, eye.position, out var position);
            if (target != _shownTarget)
            {
                _shownTarget = target;
                _shownDistance = -1;
                _marker.gameObject.SetActive(target != ObjectiveTarget.None);
                Describe(target);
            }

            if (target == ObjectiveTarget.None)
                return;

            var offset = CompassMath.Offset(heading, CompassMath.Bearing(eye.position, position));
            var x = CompassMath.StripPosition(offset, _halfArc, width, out var outside);
            // The marker carries text, so it stops short of the ends to stay clear of the corner panels.
            var limit = width * 0.5f - MarkerInset;
            x = Mathf.Clamp(x, -limit, limit);
            _marker.anchoredPosition = new Vector2(x, _marker.anchoredPosition.y);
            _markerIcon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, outside ? (x < 0f ? -90f : 90f) : 0f);
            _markerIcon.sprite = outside ? _theme.sprites.chevron : _theme.sprites.diamond;

            var flat = position - eye.position;
            flat.y = 0f;
            var distance = Mathf.RoundToInt(flat.magnitude);
            if (distance == _shownDistance)
                return;

            _shownDistance = distance;
            _markerDistance.text = $"{distance} m";
        }

        private void Place(Graphic graphic, float offset, float width)
        {
            var x = CompassMath.StripPosition(offset, _halfArc, width, out var outside);
            // Marks fade toward the ends of the strip instead of popping.
            graphic.canvasRenderer.SetAlpha(outside ? 0f : Mathf.Clamp01((_halfArc - Mathf.Abs(offset)) / (_halfArc * 0.25f)));
            var rect = graphic.rectTransform;
            rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        }

        private void Describe(ObjectiveTarget target)
        {
            var c = _theme.colors;
            var color = c.cyan;
            switch (target)
            {
                case ObjectiveTarget.ShieldNode:
                    _markerName.text = "SHIELD NODE";
                    break;
                case ObjectiveTarget.Warden:
                    _markerName.text = "WARDEN";
                    color = c.magenta;
                    break;
                case ObjectiveTarget.Hostile:
                    _markerName.text = "HOSTILE";
                    color = c.danger;
                    break;
            }

            _markerIcon.color = color;
            _markerName.color = color;
        }
    }
}
