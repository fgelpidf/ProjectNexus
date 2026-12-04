using System;
using System.Collections.Generic;
using ProjectNexus.Audio;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using ProjectNexus.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNexus.Waves
{
    /// <summary>Runs one wave at a time: pacing, gate warnings, spawning, supports and the clear condition.</summary>
    public sealed class WaveDirector : MonoBehaviour
    {
        [SerializeField] private WaveSetDefinition _waves;
        [SerializeField] private EnemyFactory _factory;
        [SerializeField] private SpawnGate[] _gates;
        [SerializeField] private AudioService _audio;

        private struct Warning
        {
            public EnemyDefinition Enemy;
            public int Gate;
            public float Remaining;
        }

        private readonly List<Warning> _warnings = new List<Warning>();
        private readonly List<SpawnCandidate> _candidates = new List<SpawnCandidate>();
        private WaveProgress<EnemyDefinition> _progress;
        private WaveDefinition _wave;
        private WardenController _warden;
        private Transform _player;
        private Transform _playerEye;
        private int _lastGate = -1;
        private float _elapsed;

        public WaveSetDefinition Waves => _waves;
        public int WaveCount => _waves != null ? _waves.waves.Length : 0;

        /// <summary>One-based number of the current or last started wave.</summary>
        public int WaveNumber { get; private set; }

        public bool IsRunning => _progress != null;
        public int Remaining => _progress?.Remaining ?? 0;
        public int Alive => _progress?.Alive ?? 0;
        public WardenController Warden => _warden;
        public IReadOnlyList<SpawnGate> Gates => _gates;

        public event Action<int> WaveStarted;
        public event Action<int, float> WaveCleared;
        public event Action RemainingChanged;
        public event Action<WardenController> BossAppeared;
        public event Action BossGone;

        public void Configure(Transform player, Transform playerEye)
        {
            _player = player;
            _playerEye = playerEye;
        }

        private void OnEnable()
        {
            if (_factory != null)
                _factory.Killed += OnKilled;
        }

        private void OnDisable()
        {
            if (_factory != null)
                _factory.Killed -= OnKilled;
        }

        /// <summary>Starts a wave. Returns false if one is already running or the number is out of range.</summary>
        public bool StartWave(int number)
        {
            if (IsRunning || number < 1 || number > WaveCount)
                return false;

            _wave = _waves.waves[number - 1];
            var groups = new List<(EnemyDefinition, int)>();
            var bosses = new List<EnemyDefinition>();
            foreach (var group in _wave.groups)
            {
                if (group.enemy.role == EnemyRole.Warden)
                {
                    for (var i = 0; i < group.count; i++)
                        bosses.Add(group.enemy);
                }
                else
                {
                    groups.Add((group.enemy, group.count));
                }
            }

            var order = WaveComposer.Interleave(groups);
            order.InsertRange(0, bosses);
            _progress = new WaveProgress<EnemyDefinition>(order, _wave.maxAlive, _wave.spawnInterval);
            _warnings.Clear();
            _elapsed = 0f;
            WaveNumber = number;
            WaveStarted?.Invoke(number);
            RemainingChanged?.Invoke();
            return true;
        }

        /// <summary>Drops the running wave without clearing it (run over).</summary>
        public void Abort()
        {
            _progress = null;
            _warnings.Clear();
            ReleaseBoss();
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            if (_progress == null || deltaTime <= 0f)
                return;

            _elapsed += deltaTime;
            if (_progress.TryTakeSpawn(deltaTime, out var next))
                Announce(next);

            for (var i = _warnings.Count - 1; i >= 0; i--)
            {
                var warning = _warnings[i];
                warning.Remaining -= deltaTime;
                _warnings[i] = warning;
                if (warning.Remaining > 0f)
                    continue;

                _warnings.RemoveAt(i);
                Place(warning.Enemy, warning.Gate);
            }

            if (_progress.IsCleared)
            {
                var number = WaveNumber;
                var seconds = _elapsed;
                _progress = null;
                ReleaseBoss();
                WaveCleared?.Invoke(number, seconds);
            }
        }

        private void Announce(EnemyDefinition enemy)
        {
            var gate = ChooseGate();
            if (gate < 0)
            {
                _progress.ReturnSpawn(enemy);
                return;
            }

            _lastGate = gate;
            var delay = _waves.spawnWarningSeconds;
            _gates[gate].Warn(delay);
            if (_audio != null)
                _audio.PlayAt(SoundId.SpawnWarning, _gates[gate].transform.position);
            _warnings.Add(new Warning { Enemy = enemy, Gate = gate, Remaining = delay });
        }

        private int ChooseGate()
        {
            _candidates.Clear();
            var eye = _playerEye.position;
            foreach (var gate in _gates)
            {
                var point = gate.transform.position;
                var visible = !Physics.Linecast(eye, point + Vector3.up, GameLayers.EnvironmentMask, QueryTriggerInteraction.Ignore);
                _candidates.Add(new SpawnCandidate(point, visible));
            }

            return SpawnSelector.Choose(_candidates, _player.position, _playerEye.forward, _waves.minSpawnDistance,
                _lastGate, UnityEngine.Random.value);
        }

        private void Place(EnemyDefinition definition, int gateIndex)
        {
            // The player may have walked into the pocket during the warning.
            var offset = _gates[gateIndex].transform.position - _player.position;
            offset.y = 0f;
            if (offset.magnitude < _waves.minSpawnDistance * 0.5f)
            {
                _progress.ReturnSpawn(definition);
                return;
            }

            var gate = _gates[gateIndex].transform;
            var jitter = UnityEngine.Random.insideUnitCircle * 2f;
            var wanted = gate.position + new Vector3(jitter.x, 0f, jitter.y);
            if (!NavMesh.SamplePosition(wanted, out var hit, 3f, NavMesh.AllAreas))
            {
                _progress.ReturnSpawn(definition);
                return;
            }

            var enemy = _factory.Spawn(definition, hit.position, gate.rotation, _wave.healthScale, _wave.damageScale);
            if (definition.role == EnemyRole.Warden && enemy.TryGetComponent(out WardenController warden))
            {
                _warden = warden;
                warden.ReinforcementsRequested += OnReinforcements;
                warden.BeginEncounter();
                BossAppeared?.Invoke(warden);
            }
        }

        private void OnReinforcements(int count)
        {
            if (_progress == null || _wave.reinforcement == null)
                return;

            _progress.AddReinforcements(_wave.reinforcement, count);
            RemainingChanged?.Invoke();
        }

        private void OnKilled(EnemyBrain enemy, DamageInfo damage)
        {
            if (_warden != null && enemy.gameObject == _warden.gameObject)
                ReleaseBoss();
            if (_progress == null)
                return;

            _progress.NotifyDeath();
            RemainingChanged?.Invoke();
        }

        private void ReleaseBoss()
        {
            if (_warden == null)
                return;

            _warden.ReinforcementsRequested -= OnReinforcements;
            _warden = null;
            BossGone?.Invoke();
        }
    }
}
