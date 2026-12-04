using UnityEngine;

namespace ProjectNexus.Waves
{
    /// <summary>A spawn pocket with a warning light.</summary>
    public sealed class SpawnGate : MonoBehaviour
    {
        [SerializeField] private Light _warning;
        [SerializeField, Min(0f)] private float _intensity = 25f;

        private float _remaining;

        public void Warn(float seconds) => _remaining = Mathf.Max(_remaining, seconds);

        private void Update()
        {
            if (_warning == null)
                return;

            _remaining = Mathf.Max(0f, _remaining - Time.deltaTime);
            _warning.enabled = _remaining > 0f;
            if (_warning.enabled)
                _warning.intensity = _intensity * (0.55f + 0.45f * Mathf.Sin(_remaining * 22f));
        }
    }
}
