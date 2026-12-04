using System;
using System.Collections.Generic;
using ProjectNexus.Combat;
using UnityEngine;

namespace ProjectNexus.Enemies
{
    /// <summary>Spawns enemies from per-archetype pools and keeps the list of those in play.</summary>
    public sealed class EnemyFactory : MonoBehaviour
    {
        private readonly Dictionary<EnemyDefinition, Stack<EnemyBrain>> _pools = new Dictionary<EnemyDefinition, Stack<EnemyBrain>>();
        private readonly List<EnemyBrain> _active = new List<EnemyBrain>();

        public EnemyContext Context { get; set; }

        /// <summary>Living enemies (dying ones are already removed).</summary>
        public IReadOnlyList<EnemyBrain> Active => _active;

        public int PooledCount
        {
            get
            {
                var count = 0;
                foreach (var pool in _pools.Values)
                    count += pool.Count;
                return count;
            }
        }

        public event Action<EnemyBrain> Spawned;
        public event Action<EnemyBrain, DamageInfo> Killed;

        public EnemyBrain Spawn(EnemyDefinition definition, Vector3 position, Quaternion rotation,
            float healthScale = 1f, float damageScale = 1f)
        {
            if (definition == null || definition.prefab == null)
                throw new ArgumentException("Enemy definition without a prefab.", nameof(definition));

            if (!_pools.TryGetValue(definition, out var pool))
                _pools[definition] = pool = new Stack<EnemyBrain>();

            EnemyBrain enemy;
            if (pool.Count > 0)
            {
                enemy = pool.Pop();
            }
            else
            {
                enemy = Instantiate(definition.prefab, position, rotation, transform);
                enemy.Killed += OnKilled;
                enemy.ReadyForRelease += OnReadyForRelease;
            }

            _active.Add(enemy);
            enemy.Spawn(definition, Context, position, rotation, healthScale, damageScale);
            Spawned?.Invoke(enemy);
            return enemy;
        }

        public void DespawnAll()
        {
            for (var i = _active.Count - 1; i >= 0; i--)
            {
                var enemy = _active[i];
                _active.RemoveAt(i);
                enemy.Despawn();
                _pools[enemy.Definition].Push(enemy);
            }
        }

        private void OnKilled(EnemyBrain enemy, DamageInfo damage)
        {
            _active.Remove(enemy);
            Killed?.Invoke(enemy, damage);
        }

        private void OnReadyForRelease(EnemyBrain enemy) => _pools[enemy.Definition].Push(enemy);
    }
}
