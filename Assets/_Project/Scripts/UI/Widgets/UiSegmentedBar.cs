using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>A bar of slanted segments with an optional trail that shows the value just lost.</summary>
    public sealed class UiSegmentedBar : MaskableGraphic
    {
        [SerializeField, Min(1)] private int _segments = 20;
        [SerializeField, Min(0f)] private float _gap = 3f;
        [SerializeField] private float _slant = 6f;
        [SerializeField] private Color _empty = new Color(0.1f, 0.15f, 0.2f, 0.75f);
        [SerializeField] private Color _trail = new Color(1f, 1f, 1f, 0.7f);
        [SerializeField, Range(0f, 1f)] private float _value = 1f;

        private float _trailValue;

        public float Value => _value;
        public float TrailValue => _trailValue;

        public int Segments
        {
            get => _segments;
            set
            {
                value = Mathf.Max(1, value);
                if (value == _segments)
                    return;
                _segments = value;
                SetVerticesDirty();
            }
        }

        /// <summary>Sets the lit and trailing fractions; the mesh is rebuilt only when something visibly changed.</summary>
        public void Set(float value, float trail = 0f)
        {
            value = Mathf.Clamp01(value);
            trail = Mathf.Clamp01(trail);
            if (Mathf.Abs(value - _value) < 0.001f && Mathf.Abs(trail - _trailValue) < 0.001f)
                return;

            _value = value;
            _trailValue = trail;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = rectTransform.rect;
            var width = (rect.width - Mathf.Abs(_slant) - _gap * (_segments - 1)) / _segments;
            if (width <= 0f || rect.height <= 0f)
                return;

            for (var i = 0; i < _segments; i++)
            {
                var x = rect.xMin + i * (width + _gap);
                var start = (float)i / _segments;
                Quad(vh, x, width, rect, _empty);
                var lit = Mathf.Clamp01((_value - start) * _segments);
                var trailing = Mathf.Clamp01((_trailValue - start) * _segments);
                if (trailing > lit)
                    Quad(vh, x + width * lit, width * (trailing - lit), rect, _trail);
                if (lit > 0f)
                    Quad(vh, x, width * lit, rect, color);
            }
        }

        private void Quad(VertexHelper vh, float x, float width, Rect rect, Color tint)
        {
            var index = vh.currentVertCount;
            var vertex = UIVertex.simpleVert;
            vertex.color = tint;
            vertex.position = new Vector3(x, rect.yMin);
            vh.AddVert(vertex);
            vertex.position = new Vector3(x + _slant, rect.yMax);
            vh.AddVert(vertex);
            vertex.position = new Vector3(x + _slant + width, rect.yMax);
            vh.AddVert(vertex);
            vertex.position = new Vector3(x + width, rect.yMin);
            vh.AddVert(vertex);
            vh.AddTriangle(index, index + 1, index + 2);
            vh.AddTriangle(index + 2, index + 3, index);
        }
    }
}
