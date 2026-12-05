using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>A "&lt; value &gt;" picker: arrows for the pointer, left, right and submit for the keyboard.</summary>
    public sealed class UiSelector : Selectable, ISubmitHandler
    {
        [SerializeField] private Button _previous;
        [SerializeField] private Button _next;
        [SerializeField] private TMP_Text _value;

        public string Value => _value.text;

        /// <summary>Raised with -1 or +1.</summary>
        public event Action<int> Stepped;

        protected override void Awake()
        {
            base.Awake();
            if (!Application.isPlaying || _previous == null || _next == null)
                return;

            _previous.onClick.AddListener(() => StepFromArrow(-1));
            _next.onClick.AddListener(() => StepFromArrow(1));
        }

        public void Show(string value) => _value.text = value;

        public void Step(int direction)
        {
            if (IsInteractable())
                Stepped?.Invoke(direction);
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left)
                Step(-1);
            else if (eventData.moveDir == MoveDirection.Right)
                Step(1);
            else
                base.OnMove(eventData);
        }

        public void OnSubmit(BaseEventData eventData) => Step(1);

        private void StepFromArrow(int direction)
        {
            // The arrows are pointer targets only: focus stays on the selector itself.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
            Step(direction);
        }
    }
}
