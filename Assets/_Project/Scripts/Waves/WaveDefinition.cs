using System;
using ProjectNexus.Enemies;
using UnityEngine;

namespace ProjectNexus.Waves
{
    [CreateAssetMenu(menuName = "Project Nexus/Wave", fileName = "WV_New")]
    public sealed class WaveDefinition : ScriptableObject
    {
        [Serializable]
        public struct Group
        {
            public EnemyDefinition enemy;
            [Min(0)] public int count;
        }

        public Group[] groups = Array.Empty<Group>();
        [Min(1)] public int maxAlive = 8;
        [Min(0f)] public float spawnInterval = 1.2f;
        [Min(0.1f)] public float healthScale = 1f;
        [Min(0.1f)] public float damageScale = 1f;
        [Min(0)] public int clearBonus = 500;
        [Tooltip("Seconds under which the speed bonus applies.")]
        [Min(0f)] public float parSeconds = 90f;

        [Tooltip("Archetype called in as support during a boss encounter.")]
        public EnemyDefinition reinforcement;

        public int TotalEnemies
        {
            get
            {
                var total = 0;
                foreach (var group in groups)
                    total += group.count;
                return total;
            }
        }
    }
}
