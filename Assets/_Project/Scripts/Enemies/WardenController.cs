using System;
using System.Collections.Generic;
using ProjectNexus.Audio;
using ProjectNexus.Combat;
using UnityEngine;

namespace ProjectNexus.Enemies
{
    /// <summary>
    /// The Warden's dedicated mechanics: at each health threshold it raises a shield powered by nodes the player
    /// must destroy and calls supports; from phase two it releases radial overcharge novas; it slams when crowded.
    /// Base movement and ranged volleys come from <see cref="EnemyBrain"/>.
    /// </summary>
    [RequireComponent(typeof(EnemyBrain))]
    public sealed class WardenController : MonoBehaviour
    {
        [SerializeField] private WardenDefinition _definition;
        [SerializeField] private ShieldNode _nodePrefab;

        private readonly List<ShieldNode> _nodes = new List<ShieldNode>();
        private EnemyBrain _brain;
        private BossPhases _phases;
        private float _novaTimer;
        private float _novaWindup = -1f;
        private float _slamTimer;
        private float _slamWindup = -1f;
        private Vector3 _slamCenter;
        private int _liveNodes;
        private bool _alive;

        public int Phase => _phases?.Phase ?? 1;
        public bool Shielded => _liveNodes > 0;
        public IReadOnlyList<ShieldNode> Nodes => _nodes;
        public WardenDefinition Definition => _definition;

        public event Action<int> ReinforcementsRequested;
        public event Action Changed;

        private void Awake() => _brain = GetComponent<EnemyBrain>();

        private void OnEnable()
        {
            _brain = GetComponent<EnemyBrain>();
            _alive = false;
        }

        private void OnDisable() => ClearNodes();

        /// <summary>Called by the encounter once the enemy has been spawned.</summary>
        public void BeginEncounter()
        {
            ClearNodes();
            _phases = new BossPhases(_definition.shieldThresholds);
            _brain.Health.FloorFraction = _phases.NextFloor;
            _novaTimer = _definition.novaInterval;
            _slamTimer = 2f;
            _novaWindup = _slamWindup = -1f;
            _alive = true;
            if (_brain.Context?.Audio != null)
                _brain.Context.Audio.Play(SoundId.BossReveal);
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            if (!_alive || deltaTime <= 0f || _brain.Context == null)
                return;

            if (_brain.State == EnemyState.Dead)
            {
                _alive = false;
                ClearNodes();
                return;
            }

            if (_brain.State == EnemyState.Spawning)
                return;

            if (!Shielded && _phases.TryAdvance(_brain.Health.Health.Fraction))
                RaiseShield();

            UpdateSlam(deltaTime);
            if (Phase >= 2)
                UpdateNova(deltaTime);
        }

        private void RaiseShield()
        {
            var anchors = _brain.Context.ShieldNodeAnchors;
            if (anchors == null || anchors.Length == 0)
                return;

            var count = Mathf.Min(_definition.shieldNodes, anchors.Length);
            var offset = Phase - 2;
            for (var i = 0; i < count; i++)
            {
                if (i >= _nodes.Count)
                {
                    var node = Instantiate(_nodePrefab, _brain.transform.parent);
                    node.Destroyed += OnNodeDestroyed;
                    _nodes.Add(node);
                }

                _nodes[i].Activate(anchors[(i + offset) % anchors.Length].position, _definition.nodeHealth);
            }

            _liveNodes = count;
            _brain.Health.Shielded = true;
            if (_brain.Visuals != null)
                _brain.Visuals.SetShield(true);
            Sound(SoundId.ShieldUp);
            ReinforcementsRequested?.Invoke(_definition.reinforcementsPerPhase);
            Changed?.Invoke();
        }

        private void OnNodeDestroyed(ShieldNode node)
        {
            if (_brain.Context?.Effects != null)
                _brain.Context.Effects.Explosion(node.transform.position, Color.cyan, 1f);
            _liveNodes = Mathf.Max(0, _liveNodes - 1);
            if (_liveNodes == 0)
            {
                _brain.Health.Shielded = false;
                _brain.Health.FloorFraction = _phases.NextFloor;
                if (_brain.Visuals != null)
                    _brain.Visuals.SetShield(false);
                Sound(SoundId.ShieldDown);
            }

            Changed?.Invoke();
        }

        private void UpdateSlam(float deltaTime)
        {
            var context = _brain.Context;
            if (_slamWindup >= 0f)
            {
                _slamWindup -= deltaTime;
                if (_slamWindup >= 0f)
                    return;

                if (context.Effects != null)
                    context.Effects.Explosion(_slamCenter + Vector3.up * 0.3f, _brain.Definition.coreColor, 1.8f);
                Sound(SoundId.HeavySlam);
                var offset = context.Target.position - _slamCenter;
                if (new Vector2(offset.x, offset.z).magnitude <= _definition.slamRadius && offset.y < 0.8f)
                    context.TargetHealth.ApplyDamage(new DamageInfo(_definition.slamDamage * _brain.DamageScale,
                        gameObject, DamageType.Explosive, context.Target.position));
                _slamTimer = _definition.slamCooldown;
                return;
            }

            _slamTimer -= deltaTime;
            if (_slamTimer > 0f || Vector3.Distance(context.Target.position, transform.position) > _definition.slamTriggerRange)
                return;

            _slamWindup = _definition.slamWindup;
            _slamCenter = transform.position;
            if (context.Effects != null)
                context.Effects.Ring(_slamCenter, _definition.slamRadius, _brain.Definition.coreColor, _definition.slamWindup);
            Sound(SoundId.EnemyTelegraph);
        }

        private void UpdateNova(float deltaTime)
        {
            var context = _brain.Context;
            if (_novaWindup >= 0f)
            {
                _novaWindup -= deltaTime;
                if (_novaWindup >= 0f)
                    return;

                var origin = new Vector3(transform.position.x, context.Target.position.y + 0.9f, transform.position.z);
                var phaseOffset = UnityEngine.Random.Range(0f, 360f);
                for (var i = 0; i < _definition.novaProjectiles; i++)
                {
                    var direction = Quaternion.Euler(0f, phaseOffset + i * 360f / _definition.novaProjectiles, 0f) * Vector3.forward;
                    context.Projectiles.Fire(origin + direction * 1.8f, direction, _definition.novaSpeed,
                        _definition.novaDamage * _brain.DamageScale, gameObject, new Color(0.7f, 0.35f, 1f));
                }

                Sound(SoundId.EnemyShot);
                _novaTimer = _definition.novaInterval;
                return;
            }

            _novaTimer -= deltaTime;
            if (_novaTimer > 0f)
                return;

            _novaWindup = _definition.novaWindup;
            if (context.Effects != null)
                context.Effects.Ring(transform.position, 3.5f, new Color(0.7f, 0.35f, 1f), _definition.novaWindup);
            Sound(SoundId.ShieldUp);
        }

        private void ClearNodes()
        {
            foreach (var node in _nodes)
            {
                if (node != null)
                    node.gameObject.SetActive(false);
            }

            _liveNodes = 0;
        }

        private void Sound(SoundId id)
        {
            if (_brain.Context?.Audio != null)
                _brain.Context.Audio.PlayAt(id, transform.position);
        }
    }
}
