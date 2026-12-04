using UnityEngine;

namespace ProjectNexus.Weapons
{
    /// <summary>First-person view model: recoil kick, reload dip, switch raise, walk bob and muzzle flash.</summary>
    public sealed class WeaponView : MonoBehaviour
    {
        [SerializeField] private Transform _muzzle;
        [SerializeField] private GameObject _flash;
        [SerializeField] private float _kickDistance = 0.07f;
        [SerializeField] private float _kickPitch = 4f;

        private const float FlashSeconds = 0.045f;

        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private bool _cached;
        private float _kick;
        private float _flashRemaining;
        private float _reload;
        private float _switch;
        private float _speed;
        private float _bobPhase;

        public Transform Muzzle => _muzzle != null ? _muzzle : transform;

        private void Awake() => Cache();

        private void Cache()
        {
            if (_cached)
                return;

            _restPosition = transform.localPosition;
            _restRotation = transform.localRotation;
            _cached = true;
        }

        private void OnEnable()
        {
            Cache();
            _kick = _flashRemaining = 0f;
            if (_flash != null)
                _flash.SetActive(false);
        }

        public void SetState(float reloadProgress, float switchFraction, float planarSpeed)
        {
            _reload = reloadProgress;
            _switch = switchFraction;
            _speed = planarSpeed;
        }

        public void Kick()
        {
            _kick = 1f;
            _flashRemaining = FlashSeconds;
            if (_flash != null)
            {
                _flash.SetActive(true);
                _flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 90f));
            }
        }

        private void LateUpdate()
        {
            var deltaTime = Time.deltaTime;
            _kick = Mathf.MoveTowards(_kick, 0f, deltaTime * 9f);
            if (_flashRemaining > 0f)
            {
                _flashRemaining -= deltaTime;
                if (_flashRemaining <= 0f && _flash != null)
                    _flash.SetActive(false);
            }

            _bobPhase += deltaTime * _speed * 1.6f;
            var bob = new Vector3(Mathf.Cos(_bobPhase), Mathf.Abs(Mathf.Sin(_bobPhase)), 0f) * (0.006f * Mathf.Min(1f, _speed / 6f));
            var dip = Mathf.Sin(Mathf.Clamp01(_reload) * Mathf.PI);
            var lowered = Mathf.Max(dip, _switch);

            transform.localPosition = _restPosition + bob + new Vector3(0f, -0.22f * lowered, -_kickDistance * _kick);
            transform.localRotation = _restRotation * Quaternion.Euler(-_kickPitch * _kick + 35f * lowered, 0f, 25f * dip);
        }
    }
}
