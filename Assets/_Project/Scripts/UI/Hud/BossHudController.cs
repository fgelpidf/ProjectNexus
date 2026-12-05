using ProjectNexus.Enemies;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>The Warden bar: health, phase, shield state and what to do about it.</summary>
    public sealed class BossHudController : HudModule
    {
        [SerializeField] private GameObject _body;
        [SerializeField] private UiSegmentedBar _bar;
        [SerializeField] private TMP_Text _phase;
        [SerializeField] private TMP_Text _state;
        [SerializeField] private TMP_Text _instruction;
        [SerializeField] private Image _line;
        [SerializeField] private Image _stateIcon;
        [SerializeField] private UiGlitch _glitch;
        [Tooltip("Width kept free on each side for the modules in the top corners.")]
        [SerializeField, Min(0f)] private float _sideReserve = 456f;

        private WardenController _warden;
        private EnemyBrain _brain;
        private int _shownPhase = -1;
        private int _shownNodes = -1;
        private bool? _shownShield;

        public bool IsVisible => _body.activeSelf;
        public string StateText => _state.text;
        public string InstructionText => _instruction.text;

        private void OnEnable()
        {
            _run.Waves.BossAppeared += Show;
            _run.Waves.BossGone += Hide;
            if (_run.Waves.Warden != null)
                Show(_run.Waves.Warden);
            else
                Hide();
        }

        private void OnDisable()
        {
            _run.Waves.BossAppeared -= Show;
            _run.Waves.BossGone -= Hide;
        }

        private void Show(WardenController warden)
        {
            _warden = warden;
            _brain = warden.GetComponent<EnemyBrain>();
            _shownPhase = _shownNodes = -1;
            _shownShield = null;
            _body.SetActive(true);
            _glitch.Play();
            LateUpdate();
        }

        private void Hide()
        {
            _warden = null;
            _brain = null;
            _body.SetActive(false);
        }

        /// <summary>Scale that keeps a centred bar clear of the corner modules; never larger than its design size.</summary>
        public static float FitScale(float screenWidth, float barWidth, float sideReserve) =>
            Mathf.Clamp((screenWidth - sideReserve * 2f) / barWidth, 0.6f, 1f);

        private void LateUpdate()
        {
            if (_warden == null)
                return;

            var body = (RectTransform)_body.transform;
            var scale = FitScale(((RectTransform)body.parent).rect.width, body.rect.width, _sideReserve);
            body.localScale = new Vector3(scale, scale, 1f);

            _bar.Set(_brain.Health.Health.Fraction);
            var shielded = _warden.Shielded;
            var nodes = HudTargets.LiveNodes(_warden);
            if (_warden.Phase == _shownPhase && nodes == _shownNodes && shielded == _shownShield)
                return;

            _shownPhase = _warden.Phase;
            _shownNodes = nodes;
            _shownShield = shielded;
            var c = _theme.colors;
            var color = shielded ? c.cyan : c.danger;
            _bar.color = color;
            _line.color = color;
            _stateIcon.color = color;
            _stateIcon.sprite = shielded ? _theme.sprites.shield : _theme.sprites.warning;
            _phase.text = $"PHASE {_shownPhase}";
            _state.text = shielded ? "SHIELDED" : "VULNERABLE";
            _state.color = color;
            _instruction.text = shielded ? $"DESTROY THE CYAN NODES  //  {nodes} LEFT" : "CONCENTRATE FIRE ON THE WARDEN";
        }
    }
}
