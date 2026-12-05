using ProjectNexus.Audio;
using ProjectNexus.Core;
using ProjectNexus.Save;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Main menu: new run, options, credits, quit and the local combat record.</summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject _home;
        [SerializeField] private Button _newRunButton;
        [SerializeField] private Button _optionsButton;
        [SerializeField] private Button _creditsButton;
        [SerializeField] private Button _quitButton;
        [SerializeField] private OptionsPanel _options;
        [SerializeField] private GameObject _credits;
        [SerializeField] private Button _creditsBack;
        [SerializeField] private TMP_Text _bestScore;
        [SerializeField] private TMP_Text _bestWave;
        [SerializeField] private TMP_Text _bestOutcome;
        [SerializeField] private AudioService _audio;
        [SerializeField] private UiScale _uiScale;

        public OptionsPanel Options => _options;
        public Button NewRunButton => _newRunButton;
        public Button OptionsButton => _optionsButton;
        public Button CreditsButton => _creditsButton;
        public Button CreditsBackButton => _creditsBack;
        public bool CreditsVisible => _credits.activeSelf;

        private void Awake()
        {
            if (_newRunButton == null || _quitButton == null || _options == null || _credits == null || _bestScore == null)
            {
                Debug.LogError("MainMenuController: references are missing. Regenerate the menu scene.", this);
                enabled = false;
                return;
            }

            _newRunButton.onClick.AddListener(SceneFlow.LoadArena);
            _optionsButton.onClick.AddListener(OpenOptions);
            _creditsButton.onClick.AddListener(() => ShowCredits(true));
            _creditsBack.onClick.AddListener(() => ShowCredits(false));
            _quitButton.onClick.AddListener(SceneFlow.Quit);
        }

        private void OnEnable()
        {
            _options.Changed += OnSettingsChanged;
            _options.Closed += OnOptionsClosed;
        }

        private void OnDisable()
        {
            _options.Changed -= OnSettingsChanged;
            _options.Closed -= OnOptionsClosed;
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var profile = ProfileStore.Load();
            if (_uiScale != null)
                _uiScale.Apply(profile.settings.uiScale);
            ShowRecord(profile);
            _credits.SetActive(false);
            _options.gameObject.SetActive(false);
            _home.SetActive(true);
            Select(_newRunButton);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
                return;

            if (_options.IsOpen)
                _options.Close();
            else if (_credits.activeSelf)
                ShowCredits(false);
        }

        private void ShowRecord(ProfileData profile)
        {
            var any = profile.bestScore > 0 || profile.bestWave > 0;
            _bestScore.text = any ? profile.bestScore.ToString("N0") : "-";
            _bestWave.text = any ? profile.bestWave.ToString("00") : "-";
            _bestOutcome.text = !any ? "NO RUN RECORDED YET" : profile.bestRunWasVictory ? "VICTORY" : "SECTOR NOT SECURED";
        }

        private void OpenOptions()
        {
            _home.SetActive(false);
            _options.Open();
        }

        private void ShowCredits(bool show)
        {
            _credits.SetActive(show);
            _home.SetActive(!show);
            Select(show ? _creditsBack : _creditsButton);
        }

        private void OnOptionsClosed()
        {
            _home.SetActive(true);
            Select(_optionsButton);
        }

        private void OnSettingsChanged(GameSettings settings)
        {
            if (_audio != null)
                _audio.ApplyVolumes(settings);
            if (_uiScale != null)
                _uiScale.Apply(settings.uiScale);
        }

        private static void Select(Button button)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
        }
    }
}
