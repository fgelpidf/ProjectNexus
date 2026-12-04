using System;
using ProjectNexus.Audio;
using ProjectNexus.Combat;
using ProjectNexus.Core;
using UnityEngine;
using UnityEngine.AI;

namespace ProjectNexus.Enemies
{
    /// <summary>Explicit enemy state machine: spawn, chase, telegraph, strike, recover, reposition, death.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(EnemyHealth))]
    public sealed class EnemyBrain : MonoBehaviour
    {
        [SerializeField] private EnemyVisuals _visuals;
        [SerializeField] private Transform _eye;
        [SerializeField] private Transform _muzzle;
        [SerializeField] private Collider[] _colliders;

        private const float RepathSeconds = 0.2f;
        private const float DeathSeconds = 0.7f;
        private const float RepositionSeconds = 1.4f;

        private NavMeshAgent _agent;
        private EnemyHealth _health;
        private EnemyContext _context;
        private float _stateTime;
        private float _repath;
        private float _cooldown;
        private float _damageScale = 1f;
        private int _shotsLeft;
        private float _nextShot;
        private Vector3 _slamCenter;
        private bool _lineOfSight;
        private float _sightTimer;

        public EnemyDefinition Definition { get; private set; }
        public EnemyState State { get; private set; } = EnemyState.Inactive;
        public EnemyHealth Health => _health != null ? _health : _health = GetComponent<EnemyHealth>();
        public EnemyVisuals Visuals => _visuals;
        public EnemyContext Context => _context;
        public Transform Muzzle => _muzzle;
        public float DamageScale => _damageScale;

        /// <summary>Raised once, the moment the enemy dies.</summary>
        public event Action<EnemyBrain, DamageInfo> Killed;

        /// <summary>Raised when the death presentation ended and the object can return to its pool.</summary>
        public event Action<EnemyBrain> ReadyForRelease;

        /// <summary>Raised every time damage is about to be dealt, after the telegraph.</summary>
        public event Action<EnemyBrain> Struck;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _health = GetComponent<EnemyHealth>();
            _health.Damaged += OnDamaged;
            _health.Died += OnDied;
        }

        private void OnDestroy()
        {
            if (_health == null)
                return;

            _health.Damaged -= OnDamaged;
            _health.Died -= OnDied;
        }

        /// <summary>Puts a new or pooled enemy into play at a NavMesh position.</summary>
        public void Spawn(EnemyDefinition definition, EnemyContext context, Vector3 position, Quaternion rotation,
            float healthScale = 1f, float damageScale = 1f)
        {
            Definition = definition;
            _context = context;
            _damageScale = damageScale;
            _cooldown = 0.5f;
            _shotsLeft = 0;
            _sightTimer = 0f;

            gameObject.SetActive(true);
            _agent.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _agent.enabled = true;
            _agent.Warp(position);
            _agent.speed = definition.moveSpeed;
            _agent.acceleration = definition.acceleration;
            _agent.angularSpeed = definition.turnSpeed;

            _health.ResetHealth(definition.maxHealth * healthScale);
            SetColliders(true);
            if (_visuals != null)
                _visuals.ResetVisuals(definition.coreColor);
            Enter(EnemyState.Spawning);
        }

        /// <summary>Silently takes the enemy out of play (run end, restart, tests).</summary>
        public void Despawn()
        {
            State = EnemyState.Inactive;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f || State == EnemyState.Inactive || _context == null)
                return;

            _stateTime += deltaTime;
            _cooldown -= deltaTime;

            switch (State)
            {
                case EnemyState.Spawning: UpdateSpawning(); break;
                case EnemyState.Chase: UpdateChase(deltaTime); break;
                case EnemyState.Windup: UpdateWindup(deltaTime); break;
                case EnemyState.Attack: UpdateBurst(deltaTime); break;
                case EnemyState.Recover: UpdateRecover(); break;
                case EnemyState.Reposition: UpdateReposition(deltaTime); break;
                case EnemyState.Dead: UpdateDeath(); break;
            }

            if (_visuals != null)
                _visuals.SetSpeed(_agent.enabled ? _agent.velocity.magnitude : 0f);
        }

        private void UpdateSpawning()
        {
            var progress = Definition.spawnSeconds > 0f ? _stateTime / Definition.spawnSeconds : 1f;
            if (_visuals != null)
                _visuals.SetPresence(progress);
            if (progress < 1f)
                return;

            Sound(SoundId.EnemyAlert);
            Enter(EnemyState.Chase);
        }

        private void UpdateChase(float deltaTime)
        {
            if (_context.TargetHealth == null || !_context.TargetHealth.IsAlive)
            {
                Stop();
                return;
            }

            _sightTimer -= deltaTime;
            if (_sightTimer <= 0f)
            {
                _sightTimer = 0.15f;
                _lineOfSight = HasLineOfSight();
            }

            var distance = DistanceToTarget();
            var intent = EnemyDecision.Decide(distance, _lineOfSight, _cooldown <= 0f, Definition.attackRange,
                Definition.preferredMinRange, Definition.preferredMaxRange);

            switch (intent)
            {
                case EnemyIntent.StartAttack:
                    BeginWindup();
                    return;
                case EnemyIntent.Approach:
                    MoveTo(_context.Target.position, deltaTime);
                    break;
                case EnemyIntent.Retreat:
                    var away = transform.position - _context.Target.position;
                    away.y = 0f;
                    MoveTo(transform.position + away.normalized * 6f, deltaTime);
                    break;
                default:
                    Stop();
                    break;
            }

            if (intent == EnemyIntent.Hold || distance < Definition.attackRange * 1.2f)
                FaceTarget(deltaTime);
        }

        private void BeginWindup()
        {
            Stop();
            Enter(EnemyState.Windup);
            Sound(SoundId.EnemyTelegraph);
            if (Definition.attack != AttackKind.GroundSlam)
                return;

            _slamCenter = transform.position;
            if (_context.Effects != null)
                _context.Effects.Ring(_slamCenter, Definition.slamRadius, Definition.coreColor, Definition.windupSeconds);
        }

        private void UpdateWindup(float deltaTime)
        {
            // A slam is committed to its marked area; other attacks keep tracking during the telegraph.
            if (Definition.attack != AttackKind.GroundSlam)
                FaceTarget(deltaTime);

            var progress = _stateTime / Definition.windupSeconds;
            if (_visuals != null)
                _visuals.SetTelegraph(progress);
            if (progress < 1f)
                return;

            if (_visuals != null)
                _visuals.SetTelegraph(0f);

            switch (Definition.attack)
            {
                case AttackKind.Melee:
                    StrikeMelee();
                    EnterRecover();
                    break;
                case AttackKind.GroundSlam:
                    StrikeSlam();
                    EnterRecover();
                    break;
                default:
                    _shotsLeft = Definition.burstCount;
                    _nextShot = 0f;
                    Enter(EnemyState.Attack);
                    break;
            }
        }

        private void StrikeMelee()
        {
            Struck?.Invoke(this);
            Sound(SoundId.EnemyMelee);
            var offset = _context.Target.position - transform.position;
            offset.y = 0f;
            // Stepping back or breaking sight during the telegraph dodges the hit.
            if (DistanceToTarget() > Definition.attackRange * 1.25f || Vector3.Angle(transform.forward, offset) > 75f || !HasLineOfSight())
                return;

            Damage(Definition.attackDamage, DamageType.Melee);
        }

        private void StrikeSlam()
        {
            Struck?.Invoke(this);
            Sound(SoundId.HeavySlam);
            if (_context.Effects != null)
                _context.Effects.Explosion(_slamCenter + Vector3.up * 0.3f, Definition.coreColor, 1.2f);

            var offset = _context.Target.position - _slamCenter;
            // Jumping over the shockwave avoids it.
            if (new Vector2(offset.x, offset.z).magnitude <= Definition.slamRadius && offset.y < 0.8f)
                Damage(Definition.attackDamage, DamageType.Explosive);
        }

        private void UpdateBurst(float deltaTime)
        {
            FaceTarget(deltaTime);
            _nextShot -= deltaTime;
            if (_nextShot > 0f)
                return;

            FireProjectile();
            _shotsLeft--;
            _nextShot = Definition.burstInterval;
            if (_shotsLeft <= 0)
                EnterRecover();
        }

        private void FireProjectile()
        {
            if (_context.Projectiles == null)
                return;

            Struck?.Invoke(this);
            var origin = _muzzle != null ? _muzzle.position : EyePosition;
            var aim = _context.TargetAim != null ? _context.TargetAim.position : _context.Target.position + Vector3.up;
            var direction = BallisticsMath.Spread(aim - origin, Definition.spreadDegrees, UnityEngine.Random.insideUnitCircle);
            _context.Projectiles.Fire(origin, direction, Definition.projectileSpeed,
                Definition.attackDamage * _damageScale, gameObject, Definition.coreColor);
            Sound(SoundId.EnemyShot);
        }

        private void Damage(float amount, DamageType type)
        {
            _context.TargetHealth.ApplyDamage(new DamageInfo(amount * _damageScale, gameObject, type, _context.Target.position));
        }

        private void EnterRecover()
        {
            Enter(EnemyState.Recover);
            _health.DamageMultiplier = Definition.recoveryVulnerability;
            if (_visuals != null && Definition.recoveryVulnerability > 1f)
                _visuals.SetVulnerable(true);
        }

        private void UpdateRecover()
        {
            if (_stateTime < Definition.recoverySeconds)
                return;

            _health.DamageMultiplier = 1f;
            if (_visuals != null)
                _visuals.SetVulnerable(false);
            _cooldown = Definition.cooldownSeconds;
            if (Definition.attack == AttackKind.ProjectileBurst && Definition.role == EnemyRole.Gunner)
                BeginReposition();
            else
                Enter(EnemyState.Chase);
        }

        private void BeginReposition()
        {
            Enter(EnemyState.Reposition);
            var toTarget = _context.Target.position - transform.position;
            var side = Vector3.Cross(Vector3.up, toTarget).normalized * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            if (_agent.isOnNavMesh && NavMesh.SamplePosition(transform.position + side * 5f, out var hit, 3f, NavMesh.AllAreas))
            {
                _agent.isStopped = false;
                _agent.SetDestination(hit.position);
            }
        }

        private void UpdateReposition(float deltaTime)
        {
            FaceTarget(deltaTime);
            if (_stateTime >= RepositionSeconds)
                Enter(EnemyState.Chase);
        }

        private void UpdateDeath()
        {
            if (_visuals != null)
                _visuals.SetPresence(1f - _stateTime / DeathSeconds);
            if (_stateTime < DeathSeconds)
                return;

            Despawn();
            ReadyForRelease?.Invoke(this);
        }

        private void OnDamaged(DamageInfo damage, float applied)
        {
            if (_visuals != null)
                _visuals.Flash();
            Sound(SoundId.EnemyHit);
        }

        private void OnDied(EnemyHealth health, DamageInfo damage)
        {
            Stop();
            _agent.enabled = false;
            SetColliders(false);
            Enter(EnemyState.Dead);
            if (_visuals != null)
            {
                _visuals.SetTelegraph(0f);
                _visuals.SetShield(false);
            }

            if (_context?.Effects != null)
                _context.Effects.Explosion(EyePosition, Definition.coreColor, Definition.role == EnemyRole.Warden ? 2.5f : 1f);
            Sound(SoundId.EnemyDeath);
            Killed?.Invoke(this, damage);
        }

        private void Enter(EnemyState state)
        {
            State = state;
            _stateTime = 0f;
            _repath = 0f;
        }

        private Vector3 EyePosition => _eye != null ? _eye.position : transform.position + Vector3.up;

        private float DistanceToTarget()
        {
            var offset = _context.Target.position - transform.position;
            return offset.magnitude;
        }

        public bool HasLineOfSight()
        {
            var aim = _context.TargetAim != null ? _context.TargetAim.position : _context.Target.position + Vector3.up;
            return !Physics.Linecast(EyePosition, aim, GameLayers.EnvironmentMask, QueryTriggerInteraction.Ignore);
        }

        private void MoveTo(Vector3 destination, float deltaTime)
        {
            if (!_agent.enabled || !_agent.isOnNavMesh)
                return;

            _repath -= deltaTime;
            if (_repath > 0f)
                return;

            _repath = RepathSeconds;
            _agent.isStopped = false;
            if (NavMesh.SamplePosition(destination, out var hit, 4f, NavMesh.AllAreas))
                _agent.SetDestination(hit.position);
        }

        private void Stop()
        {
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
            }

            _repath = 0f;
        }

        private void FaceTarget(float deltaTime)
        {
            var direction = _context.Target.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f)
                return;

            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                Definition.turnSpeed * deltaTime);
        }

        private void SetColliders(bool enabledState)
        {
            if (_colliders == null)
                return;

            foreach (var item in _colliders)
                item.enabled = enabledState;
        }

        private void Sound(SoundId id)
        {
            if (_context?.Audio != null)
                _context.Audio.PlayAt(id, transform.position);
        }
    }
}
