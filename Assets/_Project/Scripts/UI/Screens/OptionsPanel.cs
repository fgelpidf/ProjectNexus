using System;
using System.Collections.Generic;
using ProjectNexus.Core;
using ProjectNexus.Save;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>Settings screen shared by the main menu and the pause menu. Changes apply live and save on close.</summary>
    public sealed class OptionsPanel : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private Slider _sensitivity;
        [SerializeField] private Slider _fieldOfView;
        [SerializeField] private Slider _master;
        [SerializeField] private Slider _music;
        [SerializeField] private Slider _sfx;
        [SerializeField] private Slider _uiScale;
        [SerializeField] private Toggle _invertY;
        [SerializeField] private Toggle _fullscreen;
        [SerializeField] private UiSelector _quality;
        [SerializeField] private UiSelector _resolution;
        [SerializeField] private Button _back;
        [SerializeField] private TMP_Text _sensitivityValue;
        [SerializeField] private TMP_Text _fieldOfViewValue;
        [SerializeField] private TMP_Text _masterValue;
        [SerializeField] private TMP_Text _musicValue;
        [SerializeField] private TMP_Text _sfxValue;
        [SerializeField] private TMP_Text _uiScaleValue;

        [Header("Sections: controls, video, audio, interface")]
        [SerializeField] private Button[] _tabs;
        [Tooltip("Hidden sections stay active but cannot be seen, clicked or focused.")]
        [SerializeField] private CanvasGroup[] _pages;
        [SerializeField] private Graphic[] _tabMarks;
        [SerializeField] private Selectable[] _pageEntries;

        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
        private GameSettings _settings;
        private bool _wired;
        private bool _loading;

        public bool IsOpen => gameObject.activeSelf;
        public int Tab { get; private set; }
        public int TabCount => _tabs.Length;

        public event Action<GameSettings> Changed;
        public event Action Closed;

        public void Open()
        {
            gameObject.SetActive(true);
            Wire();
            _settings = ProfileStore.Load().settings;
            CollectResolutions();
            _loading = true;
            _sensitivity.value = _settings.mouseSensitivity;
            _fieldOfView.value = _settings.fieldOfView;
            _master.value = _settings.masterVolume;
            _music.value = _settings.musicVolume;
            _sfx.value = _settings.sfxVolume;
            _uiScale.value = _settings.uiScale;
            _invertY.isOn = _settings.invertY;
            _fullscreen.isOn = _settings.fullscreen;
            _loading = false;
            RefreshLabels();
            ShowTab(0);
            Select(_pageEntries[0]);
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            ProfileStore.SaveSettings(_settings);
            SettingsApplier.ApplyDisplay(_settings);
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        public void ShowTab(int index)
        {
            Tab = Mathf.Clamp(index, 0, _pages.Length - 1);
            for (var i = 0; i < _pages.Length; i++)
            {
                var current = i == Tab;
                _pages[i].alpha = current ? 1f : 0f;
                _pages[i].interactable = current;
                _pages[i].blocksRaycasts = current;
                _tabMarks[i].enabled = current;
            }
        }

        private void Wire()
        {
            if (_wired)
                return;

            _wired = true;
            Bind(_sensitivity, GameSettings.MinSensitivity, GameSettings.MaxSensitivity, v => _settings.mouseSensitivity = v);
            Bind(_fieldOfView, GameSettings.MinFov, GameSettings.MaxFov, v => _settings.fieldOfView = Mathf.Round(v));
            Bind(_master, 0f, 1f, v => _settings.masterVolume = v);
            Bind(_music, 0f, 1f, v => _settings.musicVolume = v);
            Bind(_sfx, 0f, 1f, v => _settings.sfxVolume = v);
            Bind(_uiScale, GameSettings.MinUiScale, GameSettings.MaxUiScale, v => _settings.uiScale = v);
            _invertY.onValueChanged.AddListener(v => Apply(() => _settings.invertY = v));
            _fullscreen.onValueChanged.AddListener(v => Apply(() => _settings.fullscreen = v));
            _quality.Stepped += direction => Apply(() => _settings.qualityLevel =
                Wrap(_settings.qualityLevel + direction, QualitySettings.names.Length));
            _resolution.Stepped += direction => Apply(() => StepResolution(direction));
            _back.onClick.AddListener(Close);
            for (var i = 0; i < _tabs.Length; i++)
            {
                var index = i;
                _tabs[i].onClick.AddListener(() => ShowTab(index));
            }
        }

        private void Bind(Slider slider, float min, float max, Action<float> assign)
        {
            slider.minValue = min;
            slider.maxValue = max;
            slider.onValueChanged.AddListener(v => Apply(() => assign(v)));
        }

        private void Apply(Action change)
        {
            if (_loading || _settings == null)
                return;

            change();
            _settings.Sanitize();
            RefreshLabels();
            Changed?.Invoke(_settings);
        }

        private void CollectResolutions()
        {
            _resolutions.Clear();
            _resolutions.Add(Vector2Int.zero);
            foreach (var resolution in Screen.resolutions)
            {
                var size = new Vector2Int(resolution.width, resolution.height);
                if (size.x >= 1280 && !_resolutions.Contains(size))
                    _resolutions.Add(size);
            }
        }

        private void StepResolution(int direction)
        {
            var index = _resolutions.IndexOf(new Vector2Int(_settings.resolutionWidth, _settings.resolutionHeight));
            var next = _resolutions[Wrap(index + direction, _resolutions.Count)];
            _settings.resolutionWidth = next.x;
            _settings.resolutionHeight = next.y;
        }

        private static int Wrap(int value, int count) => (value % count + count) % count;

        private void RefreshLabels()
        {
            _sensitivityValue.text = _settings.mouseSensitivity.ToString("0.00");
            _fieldOfViewValue.text = _settings.fieldOfView.ToString("0");
            _masterValue.text = $"{_settings.masterVolume * 100f:0}%";
            _musicValue.text = $"{_settings.musicVolume * 100f:0}%";
            _sfxValue.text = $"{_settings.sfxVolume * 100f:0}%";
            _uiScaleValue.text = $"{_settings.uiScale * 100f:0}%";
            var names = QualitySettings.names;
            _quality.Show(names[Mathf.Clamp(_settings.qualityLevel, 0, names.Length - 1)].ToUpperInvariant());
            _resolution.Show(_settings.resolutionWidth > 0
                ? $"{_settings.resolutionWidth} x {_settings.resolutionHeight}"
                : "NATIVE");
        }

        private static void Select(Selectable selectable)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }
    }
}
