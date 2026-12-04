using ProjectNexus.Audio;
using ProjectNexus.Core;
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
        [SerializeField] private AudioService _audio;
        [SerializeField] private UiScale[] _uiScales;

        [Header("Pause")]
        [SerializeField] private GameObject _pause;
        [SerializeField] private Button _resume;
        [SerializeField] private Button _optionsButton;
        [SerializeField] private Button _restart;
        [SerializeField] private Button _menu;
        [SerializeField] private OptionsPanel _options;

        [Header("Intermission")]
        [SerializeField] private GameObject _intermission;
        [SerializeField] private TMP_Text _intermissionTitle;
        [SerializeField] private Button[] _choices;
        [SerializeField] private TMP_Text[] _choiceLabels;

        [Header("Results")]
        [SerializeField] private GameObject _results;
        [SerializeField] private TMP_Text _resultsTitle;
        [SerializeField] private TMP_Text _resultsBody;
        [SerializeField] private Button _resultsRestart;
        [SerializeField] private Button _resultsMenu;
        [SerializeField, Min(0f)] private float _resultsDelay = 0.8f;

        private float _resultsTimer = -1f;

        public bool PauseVisible => _pause.activeSelf;
        public bool IntermissionVisible => _intermission.activeSelf;
        public bool ResultsVisible => _results.activeSelf;
        public string ResultsTitle => _resultsTitle.text;
        public OptionsPanel Options => _options;
        public Button ResumeButton => _resume;
        public Button RestartButton => _resultsRestart;
        public Button[] Choices => _choices;

        private void Awake()
        {
            _resume.onClick.AddListener(() => { Click(); _run.TogglePause(); });
            _optionsButton.onClick.AddListener(OpenOptions);
            _restart.onClick.AddListener(_run.Restart);
            _menu.onClick.AddListener(_run.ReturnToMenu);
            _resultsRestart.onClick.AddListener(_run.Restart);
            _resultsMenu.onClick.AddListener(_run.ReturnToMenu);
            for (var i = 0; i < _choices.Length; i++)
            {
                var index = i;
                _choices[i].onClick.AddListener(() => _run.ChooseUpgrade(index));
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

        private void Start() => ApplyScale(Save.ProfileStore.Load().settings.uiScale);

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
                if (keyboard.digit1Key.wasPressedThisFrame) _run.ChooseUpgrade(0);
                else if (keyboard.digit2Key.wasPressedThisFrame) _run.ChooseUpgrade(1);
                else if (keyboard.digit3Key.wasPressedThisFrame) _run.ChooseUpgrade(2);
            }
            else if (!_pause.activeSelf && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                _run.SkipCountdown();
            }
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
            _pause.SetActive(paused);
            if (!paused)
                _options.gameObject.SetActive(false);
            RefreshIntermission();
            if (paused)
                Select(_resume);
        }

        private void RefreshIntermission()
        {
            var visible = _run.State == GameState.Intermission && _run.AwaitingUpgrade;
            var wasVisible = _intermission.activeSelf;
            _intermission.SetActive(visible);
            if (!visible)
                return;

            _intermissionTitle.text = $"WAVE {_run.Waves.WaveNumber} CLEARED  //  CHOOSE AN UPGRADE";
            for (var i = 0; i < _choices.Length; i++)
            {
                var available = i < _run.Offer.Count;
                _choices[i].gameObject.SetActive(available);
                if (!available)
                    continue;

                var upgrade = _run.Offer[i];
                _choiceLabels[i].text =
                    $"<b>{i + 1}  {upgrade.title.ToUpperInvariant()}</b>\n\n<size=75%>{upgrade.description}\n\n" +
                    $"{_run.Upgrades.Stacks(upgrade)} / {upgrade.maxStacks}</size>";
            }

            if (!wasVisible)
                Select(_choices[0]);
        }

        private void OnRunEnded(RunSummary summary)
        {
            _pause.SetActive(false);
            _intermission.SetActive(false);
            _resultsTitle.text = summary.Victory ? "VICTORY" : "GAME OVER";
            _resultsTitle.color = summary.Victory ? new Color(0f, 0.78f, 1f) : new Color(1f, 0.24f, 0.3f);
            var time = System.TimeSpan.FromSeconds(summary.Seconds);
            _resultsBody.text =
                $"WAVE REACHED   {summary.Wave}\nSCORE   {summary.Score:N0}\nELIMINATIONS   {summary.Kills}\n" +
                $"ACCURACY   {summary.Accuracy * 100f:0}%\nCOMBAT TIME   {(int)time.TotalMinutes:00}:{time.Seconds:00}\n\n" +
                (summary.NewRecord ? "<color=#F5A623>NEW BEST SCORE</color>" : $"BEST SCORE   {summary.BestScore:N0}");
            _resultsTimer = _resultsDelay;
        }

        private void OpenOptions()
        {
            Click();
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

        private void Click()
        {
            if (_audio != null)
                _audio.Play(SoundId.UiClick);
        }
    }
}
