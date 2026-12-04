using System;
using System.Collections.Generic;
using ProjectNexus.Audio;
using ProjectNexus.Combat;
using ProjectNexus.Enemies;
using ProjectNexus.Player;
using ProjectNexus.Save;
using ProjectNexus.Waves;
using ProjectNexus.Weapons;
using ProjectNexus.World;
using UnityEngine;

namespace ProjectNexus.Core
{
    public readonly struct RunSummary
    {
        public RunSummary(bool victory, int wave, ScoreTracker score, bool newRecord, int bestScore)
        {
            Victory = victory;
            Wave = wave;
            Score = score.Score;
            Kills = score.Kills;
            Seconds = score.ElapsedSeconds;
            Accuracy = score.Accuracy;
            NewRecord = newRecord;
            BestScore = bestScore;
        }

        public bool Victory { get; }
        public int Wave { get; }
        public int Score { get; }
        public int Kills { get; }
        public float Seconds { get; }
        public float Accuracy { get; }
        public bool NewRecord { get; }
        public int BestScore { get; }
    }

    /// <summary>
    /// Thin coordinator of one run: owns the state machine and connects the player, waves, score and upgrades.
    /// All run state lives in this scene, so reloading it is a complete reset.
    /// </summary>
    public sealed class RunController : MonoBehaviour
    {
        [Header("Player")]
        [SerializeField] private PlayerController _player;
        [SerializeField] private PlayerHealth _playerHealth;
        [SerializeField] private WeaponController _weapons;
        [SerializeField] private Transform _playerAim;

        [Header("World")]
        [SerializeField] private WaveDirector _waves;
        [SerializeField] private EnemyFactory _factory;
        [SerializeField] private ProjectileSystem _projectiles;
        [SerializeField] private EffectsService _effects;
        [SerializeField] private AudioService _audio;
        [SerializeField] private Pickup[] _pickups;
        [SerializeField] private Transform[] _shieldNodeAnchors;
        [SerializeField] private UpgradeDefinition[] _upgrades;

        private const int UpgradeChoices = 3;
        private const float WeakPointDropChance = 0.1f;

        private readonly System.Random _random = new System.Random();
        private RunStateMachine _state;
        private RunModifiers _modifiers;
        private UpgradeState _upgradeState;
        private List<UpgradeDefinition> _offer = new List<UpgradeDefinition>();
        private float _countdown;

        public GameState State => _state?.Current ?? GameState.LoadingArena;
        public GameState UnderlyingState => _state?.Underlying ?? GameState.LoadingArena;
        public ScoreTracker Score { get; } = new ScoreTracker();
        public GameSettings Settings { get; private set; }
        public PlayerController Player => _player;
        public PlayerHealth PlayerHealth => _playerHealth;
        public WeaponController Weapons => _weapons;
        public WaveDirector Waves => _waves;
        public EnemyFactory Factory => _factory;
        public IReadOnlyList<Pickup> Pickups => _pickups;
        public IReadOnlyList<UpgradeDefinition> Offer => _offer;
        public UpgradeState Upgrades => _upgradeState;
        public RunModifiers Modifiers => _modifiers;

        /// <summary>True while the intermission waits for an upgrade choice.</summary>
        public bool AwaitingUpgrade => UnderlyingState == GameState.Intermission && _offer.Count > 0;

        /// <summary>Seconds left before the next wave, while counting down.</summary>
        public float Countdown => _countdown;

        /// <summary>Lets an open sub-menu consume the back key before it toggles pause.</summary>
        public Func<bool> BackHandler { get; set; }

        public RunSummary? Summary { get; private set; }

        public event Action<GameState> StateChanged;
        public event Action IntermissionChanged;
        public event Action<RunSummary> RunEnded;
        public event Action<string> Announcement;

        private void Awake()
        {
            if (_player == null || _playerHealth == null || _weapons == null || _waves == null || _factory == null)
            {
                Debug.LogError("RunController: scene references are missing. Regenerate the arena.", this);
                enabled = false;
                return;
            }

            Time.timeScale = 1f;
            AudioListener.pause = false;
            _state = new RunStateMachine();
            _modifiers = new RunModifiers();
            _upgradeState = new UpgradeState(_modifiers, _playerHealth.Health);
            _weapons.Modifiers = _modifiers;
            foreach (var pickup in _pickups)
                pickup.Modifiers = _modifiers;

            _factory.Context = new EnemyContext
            {
                Target = _player.transform,
                TargetAim = _playerAim,
                TargetHealth = _playerHealth,
                Projectiles = _projectiles,
                Effects = _effects,
                Audio = _audio,
                ShieldNodeAnchors = _shieldNodeAnchors,
            };
            _waves.Configure(_player.transform, _player.Camera.transform);
        }

        private void OnEnable()
        {
            if (_state == null)
                return;

            _state.Changed += OnStateChanged;
            _waves.WaveStarted += OnWaveStarted;
            _waves.WaveCleared += OnWaveCleared;
            _factory.Killed += OnEnemyKilled;
            _weapons.ShotResolved += Score.RegisterShot;
            _weapons.Unlocked += OnWeaponUnlocked;
            _playerHealth.Health.Died += OnPlayerDied;
        }

        private void OnDisable()
        {
            if (_state == null)
                return;

            _state.Changed -= OnStateChanged;
            _waves.WaveStarted -= OnWaveStarted;
            _waves.WaveCleared -= OnWaveCleared;
            _factory.Killed -= OnEnemyKilled;
            _weapons.ShotResolved -= Score.RegisterShot;
            _weapons.Unlocked -= OnWeaponUnlocked;
            _playerHealth.Health.Died -= OnPlayerDied;
        }

        private void Start()
        {
            ApplySettings(ProfileStore.Load().settings);
            _countdown = _waves.Waves.readySeconds;
            _state.TryTransition(GameState.Ready);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private void Update()
        {
            if (_player.Input.PausePressed && (BackHandler == null || !BackHandler()))
                TogglePause();

            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            switch (State)
            {
                case GameState.Ready:
                    _countdown -= deltaTime;
                    if (_countdown <= 0f)
                        StartNextWave();
                    break;
                case GameState.WaveActive:
                    Score.Tick(deltaTime);
                    break;
                case GameState.Intermission:
                    if (AwaitingUpgrade)
                        break;
                    _countdown -= deltaTime;
                    if (_countdown <= 0f)
                        StartNextWave();
                    break;
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !Application.isEditor && !Application.isBatchMode && !Application.runInBackground &&
                _state != null && !_state.IsPaused)
                TogglePause();
        }

        public void ApplySettings(GameSettings settings)
        {
            Settings = settings.Sanitize();
            _player.ApplySettings(Settings);
            if (_audio != null)
                _audio.ApplyVolumes(Settings);
        }

        public void TogglePause()
        {
            if (_state != null && !_state.IsOver)
                _state.TogglePause();
        }

        public bool ChooseUpgrade(int index)
        {
            if (State != GameState.Intermission || index < 0 || index >= _offer.Count || !_upgradeState.Take(_offer[index]))
                return false;

            _offer.Clear();
            _countdown = _waves.Waves.intermissionSeconds;
            Play(SoundId.Upgrade);
            RefreshControls();
            IntermissionChanged?.Invoke();
            return true;
        }

        public void SkipCountdown()
        {
            if ((State == GameState.Intermission && !AwaitingUpgrade) || State == GameState.Ready)
                _countdown = 0f;
        }

        public void Restart() => SceneFlow.LoadArena();

        public void ReturnToMenu() => SceneFlow.LoadMainMenu();

        private void StartNextWave()
        {
            _countdown = 0f;
            if (_state.TryTransition(GameState.WaveActive))
                _waves.StartWave(_waves.WaveNumber + 1);
        }

        private void OnWaveStarted(int number)
        {
            _weapons.UnlockForWave(number);
            Play(SoundId.WaveStart);
            Announcement?.Invoke(number == _waves.WaveCount ? "FINAL WAVE" : $"WAVE {number}");
        }

        private void OnWeaponUnlocked(WeaponDefinition weapon) =>
            Announcement?.Invoke($"{weapon.displayName.ToUpperInvariant()} UNLOCKED");

        private void OnWaveCleared(int number, float seconds)
        {
            var wave = _waves.Waves.waves[number - 1];
            Score.RegisterWaveClear(wave.clearBonus, seconds, wave.parSeconds);
            _projectiles.Clear();

            if (number >= _waves.WaveCount)
            {
                EndRun(true);
                return;
            }

            _offer = _upgradeState.Offer(_upgrades, UpgradeChoices, _random);
            _countdown = _waves.Waves.intermissionSeconds;
            foreach (var pickup in _pickups)
                pickup.Restore();
            Play(SoundId.WaveClear);
            if (_state.TryTransition(GameState.Intermission))
            {
                Announcement?.Invoke("WAVE CLEARED");
                IntermissionChanged?.Invoke();
            }
        }

        private void OnEnemyKilled(EnemyBrain enemy, DamageInfo damage)
        {
            if (_state.IsOver)
                return;

            Score.RegisterKill(enemy.Definition.score, damage.WeakPoint);
            // A precise kill sometimes returns a little ammunition, rewarding aim over spraying.
            if (damage.WeakPoint && _random.NextDouble() < WeakPointDropChance)
                _weapons.RefillReserves(0.05f);
        }

        private void OnPlayerDied() => EndRun(false);

        private void EndRun(bool victory)
        {
            if (_state.IsOver)
                return;

            if (_state.IsPaused)
                _state.TogglePause();
            if (!_state.TryTransition(victory ? GameState.Victory : GameState.GameOver))
                return;

            _offer.Clear();
            if (!victory)
                _waves.Abort();
            _projectiles.Clear();
            var wave = _waves.WaveNumber;
            var record = ProfileStore.SubmitRun(Score.Score, wave, victory);
            Summary = new RunSummary(victory, wave, Score, record, ProfileStore.Load().bestScore);
            Play(victory ? SoundId.Victory : SoundId.GameOver);
            RunEnded?.Invoke(Summary.Value);
        }

        private void OnStateChanged(GameState previous, GameState next)
        {
            var paused = next == GameState.Paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            RefreshControls();
            StateChanged?.Invoke(next);
        }

        private void RefreshControls()
        {
            var playing = State == GameState.Ready || State == GameState.WaveActive ||
                          (State == GameState.Intermission && !AwaitingUpgrade);
            _player.ControlsEnabled = playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
        }

        private void Play(SoundId sound)
        {
            if (_audio != null)
                _audio.Play(sound);
        }
    }
}
