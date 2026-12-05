using ProjectNexus.Core;
using UnityEngine;

namespace ProjectNexus.UI
{
    /// <summary>
    /// The face of the HUD: shows it while the run is on and exposes what tests and automated runs read. Each module
    /// reads gameplay and listens to its events on its own; gameplay never knows the interface.
    /// </summary>
    public sealed class HudPresenter : MonoBehaviour
    {
        [SerializeField] private RunController _run;
        [SerializeField] private GameObject _root;
        [Tooltip("Fades the HUD back while a window is in front of it.")]
        [SerializeField] private CanvasGroup _dim;
        [SerializeField, Range(0f, 1f)] private float _behindWindowAlpha = 0.25f;
        [SerializeField] private MissionPanelController _mission;
        [SerializeField] private HealthShieldController _health;
        [SerializeField] private WeaponHudController _weapon;
        [SerializeField] private BossHudController _boss;
        [SerializeField] private CombatNotificationController _notifications;

        public string WaveText => _mission.WaveText;
        public string HealthText => _health.ValueText;
        public string AmmoText => _weapon.AmmoText;
        public bool BossVisible => _boss.IsVisible;
        public MissionPanelController Mission => _mission;
        public HealthShieldController Health => _health;
        public WeaponHudController Weapon => _weapon;
        public BossHudController Boss => _boss;
        public CombatNotificationController Notifications => _notifications;

        private void Awake()
        {
            if (_run != null && _root != null && _dim != null && _mission != null && _health != null && _weapon != null && _boss != null)
                return;

            Debug.LogError("HudPresenter: references are missing. Regenerate the arena.", this);
            enabled = false;
        }

        private void LateUpdate()
        {
            var playing = _run.State != GameState.Victory && _run.State != GameState.GameOver;
            if (_root.activeSelf != playing)
                _root.SetActive(playing);
            var covered = _run.State == GameState.Paused || (_run.State == GameState.Intermission && _run.AwaitingUpgrade);
            _dim.alpha = covered ? _behindWindowAlpha : 1f;
        }
    }
}
