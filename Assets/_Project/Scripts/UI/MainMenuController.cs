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
    /// <summary>Main menu: new run, options, credits, quit and the local best score.</summary>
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
        [SerializeField] private TMP_Text _best;
        [SerializeField] private AudioService _audio;
        [SerializeField] private UiScale _uiScale;

        public OptionsPanel Options => _options;
        public Button NewRunButton => _newRunButton;

        private void Awake()
        {
            if (_newRunButton == null || _quitButton == null || _options == null)
            {
                Debug.LogError("MainMenuController: references are missing. Regenerate the menu scene.", this);
                enabled = false;
                return;
            }

            _newRunButton.onClick.AddListener(() => { Click(); SceneFlow.LoadArena(); });
            _optionsButton.onClick.AddListener(OpenOptions);
            _creditsButton.onClick.AddListener(() => ShowCredits(true));
            _creditsBack.onClick.AddListener(() => ShowCredits(false));
            _quitButton.onClick.AddListener(SceneFlow.Quit);
            _options.Changed += OnSettingsChanged;
            _options.Closed += ShowHome;
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var profile = ProfileStore.Load();
            if (_uiScale != null)
                _uiScale.Apply(profile.settings.uiScale);
            if (_best != null)
                _best.text = profile.bestScore > 0
                    ? $"BEST SCORE {profile.bestScore:N0}  //  WAVE {profile.bestWave}{(profile.bestRunWasVictory ? "  //  VICTORY" : "")}"
                    : "NO RUN RECORDED YET";
            ShowHome();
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

        private void OpenOptions()
        {
            Click();
            _home.SetActive(false);
            _options.Open();
        }

        private void ShowCredits(bool show)
        {
            Click();
            _credits.SetActive(show);
            _home.SetActive(!show);
            Select(show ? _creditsBack : _creditsButton);
        }

        private void ShowHome()
        {
            _home.SetActive(true);
            _credits.SetActive(false);
            _options.gameObject.SetActive(false);
            Select(_newRunButton);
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

        private void Click()
        {
            if (_audio != null)
                _audio.Play(SoundId.UiClick);
        }
    }
}
