using ProjectNexus.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace ProjectNexus.UI
{
    /// <summary>
    /// Visual states of every interactive widget: normal, hover, keyboard focus, pressed and disabled.
    /// Focus adds a bright frame, a glow and a marker, so it never depends on colour alone.
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class UiSelectableFx : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler,
        IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, ISubmitHandler
    {
        public enum State
        {
            Normal, Hover, Focus, Pressed, Disabled,
        }

        [SerializeField] private UiTheme _theme;
        [SerializeField] private Graphic _fill;
        [SerializeField] private Graphic _line;
        [SerializeField] private Graphic _glow;
        [SerializeField] private Graphic _marker;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private AudioService _audio;
        [SerializeField] private bool _clickSound = true;

        private Selectable _selectable;
        private bool _selected;
        private bool _hovered;
        private bool _pressed;

        public State Current { get; private set; }

        public void SetAudio(AudioService audio) => _audio = audio;

        private void Awake() => _selectable = GetComponent<Selectable>();

        private void OnEnable()
        {
            _selected = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            Apply(Evaluate(), true);
        }

        private void OnDisable()
        {
            _selected = _hovered = _pressed = false;
        }

        private void Update()
        {
            var next = Evaluate();
            if (next != Current)
                Apply(next, false);
        }

        private State Evaluate()
        {
            if (_selectable != null && !_selectable.IsInteractable())
                return State.Disabled;
            if (_pressed)
                return State.Pressed;
            if (_selected)
                return State.Focus;
            return _hovered ? State.Hover : State.Normal;
        }

        private void Apply(State state, bool instant)
        {
            Current = state;
            if (_theme == null)
                return;

            var c = _theme.colors;
            Color fill, line, label;
            var glow = 0f;
            switch (state)
            {
                case State.Hover:
                    fill = Color.Lerp(c.background, c.electric, 0.28f);
                    line = c.cyan;
                    label = c.text;
                    glow = 0.35f;
                    break;
                case State.Focus:
                    fill = Color.Lerp(c.background, c.electric, 0.45f);
                    line = c.cyan;
                    label = Color.white;
                    glow = 0.8f;
                    break;
                case State.Pressed:
                    fill = c.cyan;
                    line = Color.white;
                    label = c.background;
                    glow = 1f;
                    break;
                case State.Disabled:
                    fill = UiTheme.WithAlpha(c.background, 0.5f);
                    line = UiTheme.WithAlpha(c.textDim, 0.25f);
                    label = UiTheme.WithAlpha(c.textDim, 0.45f);
                    break;
                default:
                    fill = _theme.PanelFill;
                    line = _theme.Line;
                    label = c.text;
                    break;
            }

            var duration = instant ? 0f : _theme.motion.fast;
            Tint(_fill, fill, duration);
            Tint(_line, line, duration);
            Tint(_glow, UiTheme.WithAlpha(c.cyan, glow * 0.6f), duration);
            if (_label != null)
                _label.color = label;
            if (_marker != null)
                _marker.enabled = state == State.Focus || state == State.Pressed;
        }

        private static void Tint(Graphic graphic, Color color, float duration)
        {
            if (graphic == null)
                return;

            // CrossFadeColor multiplies the vertex colour, so the graphic itself stays white.
            graphic.color = Color.white;
            graphic.CrossFadeColor(color, duration, true, true);
        }

        public void OnSelect(BaseEventData eventData) => _selected = true;

        public void OnDeselect(BaseEventData eventData) => _selected = false;

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            // The pointer and the keyboard share one focus, so only one item ever looks chosen.
            if (_selectable != null && _selectable.IsInteractable() && _selectable.navigation.mode != Navigation.Mode.None &&
                EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerExit(PointerEventData eventData) => _hovered = _pressed = false;

        public void OnPointerDown(PointerEventData eventData) => _pressed = true;

        public void OnPointerUp(PointerEventData eventData) => _pressed = false;

        public void OnPointerClick(PointerEventData eventData) => Click();

        public void OnSubmit(BaseEventData eventData) => Click();

        private void Click()
        {
            if (_clickSound && _audio != null && (_selectable == null || _selectable.IsInteractable()))
                _audio.Play(SoundId.UiClick);
        }
    }
}
