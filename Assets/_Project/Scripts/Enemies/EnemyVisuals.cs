using UnityEngine;

namespace ProjectNexus.Enemies
{
    /// <summary>Procedural presentation: walk bob, telegraph glow and crouch, hit flash, spawn and death scaling.</summary>
    public sealed class EnemyVisuals : MonoBehaviour
    {
        [SerializeField] private Transform _model;
        [SerializeField] private Renderer[] _cores;
        [SerializeField] private Renderer[] _plates;
        [SerializeField] private GameObject _shield;
        [SerializeField] private Animator _animator;

        private static readonly int Emission = Shader.PropertyToID("_EmissiveColor");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Pace = Animator.StringToHash("Pace");

        // Planar speed at which the walk clips play at their authored rate.
        private const float StrideSpeed = 3f;

        private MaterialPropertyBlock _block;
        private Color[] _plateColors;
        private Vector3 _modelScale = Vector3.one;
        private Vector3 _modelPosition;
        private Color _core = Color.red;
        private float _flash;
        private float _telegraph;
        private float _presence = 1f;
        private float _phase;
        private float _speed;
        private bool _vulnerable;
        private bool _cached;

        private void Cache()
        {
            if (_cached)
                return;

            _block = new MaterialPropertyBlock();
            if (_model != null)
            {
                _modelScale = _model.localScale;
                _modelPosition = _model.localPosition;
            }

            _plateColors = new Color[_plates?.Length ?? 0];
            for (var i = 0; i < _plateColors.Length; i++)
                _plateColors[i] = _plates[i].sharedMaterial.GetColor(BaseColor);
            _cached = true;
        }

        public void ResetVisuals(Color core)
        {
            Cache();
            _core = core;
            _flash = _telegraph = _speed = 0f;
            _vulnerable = false;
            _presence = 0f;
            SetShield(false);
            Apply();
        }

        public void SetPresence(float amount) => _presence = Mathf.Clamp01(amount);
        public void SetTelegraph(float amount) => _telegraph = Mathf.Clamp01(amount);

        public void SetSpeed(float speed)
        {
            _speed = speed;
            if (_animator == null || !_animator.isActiveAndEnabled)
                return;

            _animator.SetFloat(Speed, speed);
            _animator.SetFloat(Pace, Mathf.Clamp(speed / StrideSpeed, 0f, 2f));
        }

        public void SetVulnerable(bool vulnerable) => _vulnerable = vulnerable;
        public void Flash() => _flash = 1f;

        public void SetShield(bool active)
        {
            if (_shield != null)
                _shield.SetActive(active);
        }

        private void LateUpdate()
        {
            if (!_cached)
                return;

            _flash = Mathf.MoveTowards(_flash, 0f, Time.deltaTime * 8f);
            _phase += Time.deltaTime * (2f + _speed * 2f);
            Apply();
        }

        private void Apply()
        {
            if (_model != null)
            {
                var crouch = 1f - 0.18f * _telegraph;
                var scale = Vector3.Scale(_modelScale, new Vector3(1f + 0.1f * _telegraph, crouch, 1f + 0.1f * _telegraph));
                _model.localScale = scale * Mathf.Max(0.01f, _presence);
                var bob = Mathf.Abs(Mathf.Sin(_phase)) * Mathf.Min(1f, _speed / 3f) * 0.08f;
                _model.localPosition = _modelPosition + Vector3.up * bob;
            }

            // Telegraph blinks faster as the strike gets closer, so it reads without colour alone.
            var blink = _telegraph > 0f ? 1f + 4f * _telegraph * (0.6f + 0.4f * Mathf.Sin(_telegraph * _telegraph * 60f)) : 1f;
            var color = _vulnerable ? new Color(1f, 0.75f, 0.2f) : _core;
            var emission = Color.Lerp(color * (1.25f * blink), Color.white * 2.5f, _flash);
            if (_cores != null)
            {
                foreach (var core in _cores)
                {
                    core.GetPropertyBlock(_block);
                    _block.SetColor(Emission, emission);
                    core.SetPropertyBlock(_block);
                }
            }

            for (var i = 0; i < _plateColors.Length; i++)
            {
                _plates[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColor, Color.Lerp(_plateColors[i], Color.white, _flash * 0.7f));
                _plates[i].SetPropertyBlock(_block);
            }
        }
    }
}
