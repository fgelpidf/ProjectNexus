using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ProjectNexus.Core;
using ProjectNexus.Enemies;
using ProjectNexus.Player;
using ProjectNexus.Save;
using ProjectNexus.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectNexus.Tests.PlayMode
{
    public sealed class ScriptedInput : IPlayerInput
    {
        private int _jumpFrame = -1, _fireFrame = -1, _reloadFrame = -1, _pauseFrame = -1, _slotFrame = -1, _slot;

        public Vector2 Move { get; set; }
        public Vector2 Look { get; set; }
        public bool SprintHeld { get; set; }
        public bool FireHeld { get; set; }
        public bool JumpPressed => Time.frameCount == _jumpFrame;
        public bool FirePressed => Time.frameCount == _fireFrame;
        public bool ReloadPressed => Time.frameCount == _reloadFrame;
        public bool PausePressed => Time.frameCount == _pauseFrame;
        public int WeaponSlotPressed => Time.frameCount == _slotFrame ? _slot : -1;
        public int WeaponCycle => 0;

        // Presses are scheduled for the next frame, which the components have not processed yet.
        public void PressJump() => _jumpFrame = Time.frameCount + 1;
        public void PressReload() => _reloadFrame = Time.frameCount + 1;
        public void PressPause() => _pauseFrame = Time.frameCount + 1;
        public void PressFire() => _fireFrame = Time.frameCount + 1;

        public void PressSlot(int slot)
        {
            _slot = slot;
            _slotFrame = Time.frameCount + 1;
        }
    }

    public abstract class ArenaTestBase
    {
        protected const float Step = 0.02f;

        protected RunController Run;
        protected PlayerController Player;
        protected ScriptedInput Input;
        private string _profile;

        [UnitySetUp]
        public IEnumerator LoadArena()
        {
            _profile = Path.Combine(Application.temporaryCachePath, "nexus-playmode-profile.json");
            if (File.Exists(_profile))
                File.Delete(_profile);
            ProfileStore.OverridePath(_profile);
            // Fixed simulated frames: deterministic and as fast as the machine allows.
            Time.captureDeltaTime = Step;
            yield return Load();
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            ProfileStore.OverridePath(null);
            if (File.Exists(_profile))
                File.Delete(_profile);
            yield return null;
        }

        protected IEnumerator Load()
        {
            SceneManager.LoadScene(SceneNames.Arena);
            yield return null;
            yield return null;
            Bind();
        }

        protected void Bind()
        {
            Run = UnityEngine.Object.FindAnyObjectByType<RunController>();
            Assert.IsNotNull(Run);
            Player = Run.Player;
            Input = new ScriptedInput();
            Player.Input = Input;
        }

        protected static T Find<T>() where T : UnityEngine.Object =>
            UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        protected RunScreens Screens => Find<RunScreens>();

        /// <summary>Stops the wave flow so a test can stage its own situation.</summary>
        protected void IsolateFromWaves() => Run.enabled = false;

        protected EnemyDefinition Enemy(EnemyRole role) =>
            Run.Waves.Waves.waves.SelectMany(w => w.groups).Select(g => g.enemy).First(e => e.role == role);

        protected static IEnumerator Seconds(float seconds)
        {
            for (var t = 0f; t < seconds; t += Step)
                yield return null;
        }

        protected static IEnumerator Until(Func<bool> condition, float timeout, string what)
        {
            for (var t = 0f; t < timeout; t += Step)
            {
                if (condition())
                    yield break;
                yield return null;
            }

            Assert.Fail($"Timed out after {timeout}s: {what}");
        }

        protected void AimAt(Vector3 point)
        {
            var direction = point - Player.Camera.transform.position;
            var yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            var pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            Player.SetLook(yaw, pitch);
        }
    }
}
