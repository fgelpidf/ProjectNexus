using ProjectNexus.Audio;
using ProjectNexus.Core;
using UnityEngine;

namespace ProjectNexus.Player
{
    /// <summary>First-person movement and look on top of a CharacterController.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerDefinition _definition;
        [SerializeField] private Camera _camera;
        [SerializeField] private PlayerInputReader _inputReader;
        [SerializeField] private AudioService _audio;

        private const float KillPlaneY = -8f;

        private CharacterController _body;
        private IPlayerInput _input;
        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private float _yaw;
        private float _pitch;
        private float _recoil;
        private float _coyote;
        private float _stepDistance;
        private bool _wasGrounded = true;
        private Vector3 _spawnPosition;
        private float _sensitivity = 0.1f;
        private bool _invertY;

        public IPlayerInput Input
        {
            get => _input ?? _inputReader;
            set => _input = value;
        }

        /// <summary>False while a menu owns the input or the player is dead.</summary>
        public bool ControlsEnabled { get; set; } = true;

        public PlayerDefinition Definition => _definition;
        public Camera Camera => _camera;
        public bool IsGrounded => _body != null && _body.isGrounded;
        public bool IsSprinting { get; private set; }
        public float PlanarSpeed => _planarVelocity.magnitude;
        public float Pitch => _pitch;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            if (_definition == null || _camera == null || _inputReader == null)
            {
                Debug.LogError("PlayerController: definition, camera and input reader are required.", this);
                enabled = false;
                return;
            }

            _yaw = transform.eulerAngles.y;
            _spawnPosition = transform.position;
        }

        public void ApplySettings(GameSettings settings)
        {
            _sensitivity = settings.mouseSensitivity;
            _invertY = settings.invertY;
            _camera.fieldOfView = Camera.HorizontalToVerticalFieldOfView(settings.fieldOfView, 16f / 9f);
        }

        /// <summary>Kicks the aim; the pitch part settles back on its own.</summary>
        public void AddRecoil(float pitchDegrees, float yawDegrees)
        {
            _recoil = Mathf.Min(_recoil + pitchDegrees, 12f);
            _yaw += yawDegrees;
        }

        /// <summary>Places the view: used at spawn, by tests and by the autopilot.</summary>
        public void SetLook(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = Mathf.Clamp(pitch, -_definition.maxPitch, _definition.maxPitch);
            _recoil = 0f;
            ApplyRotation();
        }

        public void Teleport(Vector3 position)
        {
            _body.enabled = false;
            transform.position = position;
            _body.enabled = true;
            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            Physics.SyncTransforms();
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            var input = Input;
            Look(input, deltaTime);
            Move(input, deltaTime);

            // Safety net: nothing in the arena should let the player out, but never leave them falling forever.
            if (transform.position.y < KillPlaneY)
                Teleport(_spawnPosition);
        }

        private void Look(IPlayerInput input, float deltaTime)
        {
            if (ControlsEnabled)
            {
                var look = input.Look * _sensitivity;
                _yaw = Mathf.Repeat(_yaw + look.x, 360f);
                _pitch += _invertY ? look.y : -look.y;
                _pitch = Mathf.Clamp(_pitch, -_definition.maxPitch, _definition.maxPitch);
            }

            _recoil = Mathf.MoveTowards(_recoil, 0f, _definition.recoilRecovery * deltaTime);
            ApplyRotation();
        }

        private void ApplyRotation()
        {
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            var pitch = Mathf.Clamp(_pitch - _recoil, -89f, 89f);
            _camera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Move(IPlayerInput input, float deltaTime)
        {
            var grounded = _body.isGrounded;
            _coyote = grounded ? _definition.coyoteSeconds : _coyote - deltaTime;

            var move = ControlsEnabled ? input.Move : Vector2.zero;
            IsSprinting = ControlsEnabled && MovementMath.CanSprint(move, input.SprintHeld, input.FireHeld);
            var speed = IsSprinting ? _definition.sprintSpeed : _definition.walkSpeed;
            var wish = MovementMath.WishVelocity(move, transform.rotation, speed);
            var acceleration = grounded ? _definition.groundAcceleration : _definition.airAcceleration;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, wish, acceleration * deltaTime);

            if (grounded && _verticalVelocity < 0f)
                _verticalVelocity = -2f;

            if (ControlsEnabled && input.JumpPressed && _coyote > 0f && _verticalVelocity <= 0f)
            {
                _verticalVelocity = MovementMath.JumpVelocity(_definition.jumpHeight, _definition.gravity);
                _coyote = 0f;
                Play(SoundId.Jump);
            }

            _verticalVelocity -= _definition.gravity * deltaTime;
            var before = transform.position;
            var flags = _body.Move((_planarVelocity + Vector3.up * _verticalVelocity) * deltaTime);
            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
                _verticalVelocity = 0f;

            if (_body.isGrounded)
            {
                if (!_wasGrounded && _verticalVelocity < -5f)
                    Play(SoundId.Land);
                var travelled = transform.position - before;
                travelled.y = 0f;
                _stepDistance += travelled.magnitude;
                if (_stepDistance > (IsSprinting ? 2.6f : 2.1f))
                {
                    _stepDistance = 0f;
                    Play(SoundId.Footstep);
                }
            }

            _wasGrounded = _body.isGrounded;
        }

        private void Play(SoundId sound)
        {
            if (_audio != null)
                _audio.Play(sound);
        }
    }
}
