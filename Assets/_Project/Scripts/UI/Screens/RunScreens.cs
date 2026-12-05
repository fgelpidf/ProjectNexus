using ProjectNexus.Core;
using ProjectNexus.Save;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>The modal screens of a run: pause, options, upgrade choice and results.</summary>
    public sealed class RunScreens : MonoBehaviour
    {
        [SerializeField] private RunController _run;
        [SerializeField] private UiScale[] _uiScales;

        [Header("Pause")]
        [SerializeField] private GameObject _pause;
        [SerializeField] private PauseSummary _pauseSummary;
        [SerializeField] private Button _resume;
        [SerializeField] private Button _optionsButton;
        [SerializeField] private Button _restart;
        [SerializeField] private Button _menu;
        [SerializeField] private OptionsPanel _options;

        [Header("Intermission")]
        [SerializeField] private GameObject _intermission;
        [SerializeField] private TMP_Text _intermissionTitle;
        [SerializeField] private Button[] _choices;
        [SerializeField] private UpgradeCard[] _cards;

        [Header("Results")]
        [SerializeField] private GameObject _results;
        [SerializeField] private ResultsView _resultsView;
        [SerializeField] private Button _resultsRestart;
        [SerializeField] private Button _resultsMenu;
        [SerializeField, Min(0f)] private float _resultsDelay = 0.8f;

        private float _resultsTimer = -1f;
        private int _focusedChoice;

        public bool PauseVisible => _pause.activeSelf;
        public bool IntermissionVisible => _intermission.activeSelf;
        public bool ResultsVisible => _results.activeSelf;
        public string ResultsTitle => _resultsView.Title;
        public OptionsPanel Options => _options;
        public Button ResumeButton => _resume;
        public Button OptionsButton => _optionsButton;
        public Button RestartButton => _resultsRestart;
        public Button[] Choices => _choices;

        private void Awake()
        {
            if (_run == null || _pause == null || _intermission == null || _results == null || _options == null ||
                _resultsView == null || _pauseSummary == null || _cards == null || _cards.Length != _choices.Length)
            {
                Debug.LogError("RunScreens: references are missing. Regenerate the arena.", this);
                enabled = false;
                return;
            }

            _resume.onClick.AddListener(_run.TogglePause);
            _optionsButton.onClick.AddListener(OpenOptions);
            _restart.onClick.AddListener(_run.Restart);
            _menu.onClick.AddListener(_run.ReturnToMenu);
            _resultsRestart.onClick.AddListener(_run.Restart);
            _resultsMenu.onClick.AddListener(_run.ReturnToMenu);
            for (var i = 0; i < _choices.Length; i++)
            {
                var index = i;
                _choices[i].onClick.AddListener(() => Choose(index));
            }

            _pause.SetActive(false);
            _intermission.SetActive(false);
            _results.SetActive(false);
            _options.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            _run.StateChanged += OnStateChanged;
            _run.IntermissionChanged += RefreshIntermission;
            _run.RunEnded += OnRunEnded;
            _options.Changed += OnSettingsChanged;
            _options.Closed += OnOptionsClosed;
            _run.BackHandler = HandleBack;
        }

        private void OnDisable()
        {
            _run.StateChanged -= OnStateChanged;
            _run.IntermissionChanged -= RefreshIntermission;
            _run.RunEnded -= OnRunEnded;
            _options.Changed -= OnSettingsChanged;
            _options.Closed -= OnOptionsClosed;
            _run.BackHandler = null;
        }

        private void Start() => ApplyScale(ProfileStore.Load().settings.uiScale);

        private void Update()
        {
            if (_resultsTimer >= 0f)
            {
                // The run ends with time flowing normally, so game time keeps this in step with the simulation.
                _resultsTimer -= Time.deltaTime;
                if (_resultsTimer < 0f)
                {
                    _results.SetActive(true);
                    Select(_resultsRestart);
                }
            }

            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (_intermission.activeSelf)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) Choose(0);
                else if (keyboard.digit2Key.wasPressedThisFrame) Choose(1);
                else if (keyboard.digit3Key.wasPressedThisFrame) Choose(2);
            }
            else if (!_pause.activeSelf && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                _run.SkipCountdown();
            }
        }

        private void Choose(int index)
        {
            if (_run.ChooseUpgrade(index))
                _focusedChoice = 0;
        }

        private bool HandleBack()
        {
            if (!_options.IsOpen)
                return false;

            _options.Close();
            return true;
        }

        private void OnStateChanged(GameState state)
        {
            var paused = state == GameState.Paused;
            if (paused)
                _pauseSummary.Show(_run);
            RefreshIntermission();
            _pause.SetActive(paused);
            if (!paused)
                _options.gameObject.SetActive(false);
            else
                Select(_resume);
        }

        private void RefreshIntermission()
        {
            var visible = _run.State == GameState.Intermission && _run.AwaitingUpgrade;
            var wasVisible = _intermission.activeSelf;
            if (wasVisible && !visible)
                RememberChoice();
            _intermission.SetActive(visible);
            if (!visible)
                return;

            _intermissionTitle.text = $"WAVE {_run.Waves.WaveNumber} CLEARED";
            for (var i = 0; i < _choices.Length; i++)
            {
                var available = i < _run.Offer.Count;
                _choices[i].gameObject.SetActive(available);
                if (available)
                    _cards[i].Show(_run.Offer[i], _run.Upgrades.Stacks(_run.Offer[i]));
            }

            if (!wasVisible)
                Select(_choices[_focusedChoice < _run.Offer.Count ? _focusedChoice : 0]);
        }

        private void RememberChoice()
        {
            if (EventSystem.current == null)
                return;

            for (var i = 0; i < _choices.Length; i++)
            {
                if (EventSystem.current.currentSelectedGameObject == _choices[i].gameObject)
                    _focusedChoice = i;
            }
        }

        private void OnRunEnded(RunSummary summary)
        {
            _pause.SetActive(false);
            _intermission.SetActive(false);
            _resultsView.Prepare(summary);
            _resultsTimer = _resultsDelay;
        }

        private void OpenOptions()
        {
            _pause.SetActive(false);
            _options.Open();
        }

        private void OnOptionsClosed()
        {
            if (_run.State != GameState.Paused)
                return;

            _pause.SetActive(true);
            Select(_optionsButton);
        }

        private void OnSettingsChanged(GameSettings settings)
        {
            _run.ApplySettings(settings);
            ApplyScale(settings.uiScale);
        }

        private void ApplyScale(float scale)
        {
            foreach (var item in _uiScales)
                item.Apply(scale);
        }

        private static void Select(Button button)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
