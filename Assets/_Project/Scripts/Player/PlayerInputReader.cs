using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectNexus.Player
{
    /// <summary>Keyboard and mouse bindings built on the Input System.</summary>
    public sealed class PlayerInputReader : MonoBehaviour, IPlayerInput
    {
        private InputActionMap _map;
        private InputAction _move, _look, _sprint, _jump, _fire, _reload, _pause, _scroll;
        private InputAction[] _slots;

        public Vector2 Move => _move.ReadValue<Vector2>();
        public Vector2 Look => _look.ReadValue<Vector2>();
        public bool SprintHeld => _sprint.IsPressed();
        public bool JumpPressed => _jump.WasPressedThisFrame();
        public bool FireHeld => _fire.IsPressed();
        public bool FirePressed => _fire.WasPressedThisFrame();
        public bool ReloadPressed => _reload.WasPressedThisFrame();
        public bool PausePressed => _pause.WasPressedThisFrame();

        public int WeaponSlotPressed
        {
            get
            {
                for (var i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i].WasPressedThisFrame())
                        return i;
                }

                return -1;
            }
        }

        public int WeaponCycle
        {
            get
            {
                var value = _scroll.ReadValue<float>();
                return value > 0.01f ? -1 : value < -0.01f ? 1 : 0;
            }
        }

        private void Awake()
        {
            _map = new InputActionMap("Gameplay");
            _move = _map.AddAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _look = _map.AddAction("Look", InputActionType.Value, "<Mouse>/delta");
            _sprint = _map.AddAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _jump = _map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _fire = _map.AddAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            _reload = _map.AddAction("Reload", InputActionType.Button, "<Keyboard>/r");
            _pause = _map.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            _pause.AddBinding("<Keyboard>/p");
            _scroll = _map.AddAction("Cycle", InputActionType.Value, "<Mouse>/scroll/y");
            _slots = new[]
            {
                _map.AddAction("Slot1", InputActionType.Button, "<Keyboard>/1"),
                _map.AddAction("Slot2", InputActionType.Button, "<Keyboard>/2"),
                _map.AddAction("Slot3", InputActionType.Button, "<Keyboard>/3"),
            };
        }

        private void OnEnable() => _map.Enable();

        private void OnDisable() => _map.Disable();

        private void OnDestroy() => _map.Dispose();
    }
}
