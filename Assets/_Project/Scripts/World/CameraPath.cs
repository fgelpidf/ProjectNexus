using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectNexus.World
{
    /// <summary>
    /// Camera of the demo scene: glides through authored viewpoints, and switches to free first-person
    /// movement (WASD, mouse while the right button is held) as soon as the player moves. Tab resumes the tour.
    /// </summary>
    public sealed class CameraPath : MonoBehaviour
    {
        [SerializeField] private Vector3[] _positions;
        [SerializeField] private Vector3[] _targets;
        [SerializeField, Min(0.5f)] private float _secondsPerSegment = 6f;
        [SerializeField, Min(0.1f)] private float _walkSpeed = 2.4f;
        [SerializeField, Min(0.01f)] private float _lookSpeed = 0.12f;

        private float _time;
        private bool _free;

        public int ViewpointCount => _positions == null ? 0 : _positions.Length;

        /// <summary>Catmull-Rom through the points; <paramref name="t"/> is measured in segments and clamped.</summary>
        public static Vector3 Evaluate(IReadOnlyList<Vector3> points, float t)
        {
            var last = points.Count - 1;
            t = Mathf.Clamp(t, 0f, last);
            var i = Mathf.Min((int)t, Mathf.Max(0, last - 1));
            var u = t - i;
            if (u <= 0f)
                return points[i];
            if (u >= 1f)
                return points[Mathf.Min(i + 1, last)];

            var p0 = points[Mathf.Max(i - 1, 0)];
            var p1 = points[i];
            var p2 = points[Mathf.Min(i + 1, last)];
            var p3 = points[Mathf.Min(i + 2, last)];
            return 0.5f * (2f * p1 + (p2 - p0) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (u * u)
                + (3f * p1 - p0 - 3f * p2 + p3) * (u * u * u));
        }

        /// <summary>Holds the camera on one authored viewpoint and stops the tour.</summary>
        public void Hold(int index)
        {
            _free = true;
            Place(index);
        }

        private void Start()
        {
            if (ViewpointCount > 0 && !_free)
                Place(0);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                _free = false;
                _time = 0f;
            }

            var move = keyboard == null ? Vector2.zero : new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            var mouse = Mouse.current;
            var looking = mouse != null && mouse.rightButton.isPressed;
            _free |= move != Vector2.zero || looking;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Application.Quit();

            if (_free)
            {
                if (looking)
                {
                    var delta = mouse.delta.ReadValue() * _lookSpeed;
                    var euler = transform.eulerAngles;
                    var pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x) - delta.y, -80f, 80f);
                    transform.rotation = Quaternion.Euler(pitch, euler.y + delta.x, 0f);
                }

                // Walking stays at eye height: this is a first-person tour, not a fly camera.
                var forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                var right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
                transform.position += (forward * move.y + right * move.x) * (_walkSpeed * Time.deltaTime);
                return;
            }

            if (ViewpointCount < 2)
                return;

            _time = (_time + Time.deltaTime / _secondsPerSegment) % (ViewpointCount - 1);
            Apply(_time);
        }

        private void Place(int index) => Apply(Mathf.Clamp(index, 0, ViewpointCount - 1));

        private void Apply(float t)
        {
            var position = Evaluate(_positions, t);
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(Evaluate(_targets, t) - position));
        }
    }
}
