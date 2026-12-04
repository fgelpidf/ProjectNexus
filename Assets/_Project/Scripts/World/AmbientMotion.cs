using UnityEngine;

namespace ProjectNexus.World
{
    /// <summary>Slow rotation and light breathing for set dressing such as the reactor.</summary>
    public sealed class AmbientMotion : MonoBehaviour
    {
        [SerializeField] private Vector3 _degreesPerSecond;
        [SerializeField] private Light _light;
        [SerializeField, Range(0f, 1f)] private float _pulse;
        [SerializeField, Min(0f)] private float _pulseSpeed = 1.5f;

        private float _intensity;

        private void Awake()
        {
            if (_light != null)
                _intensity = _light.intensity;
        }

        private void Update()
        {
            if (_degreesPerSecond != Vector3.zero)
                transform.Rotate(_degreesPerSecond * Time.deltaTime, Space.Self);
            if (_light != null)
                _light.intensity = _intensity * (1f + _pulse * Mathf.Sin(Time.time * _pulseSpeed));
        }
    }
}
