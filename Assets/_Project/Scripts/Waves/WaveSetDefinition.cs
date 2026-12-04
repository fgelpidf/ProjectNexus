using System;
using UnityEngine;

namespace ProjectNexus.Waves
{
    /// <summary>The whole run: wave order and pacing between waves.</summary>
    [CreateAssetMenu(menuName = "Project Nexus/Wave Set", fileName = "WaveSet")]
    public sealed class WaveSetDefinition : ScriptableObject
    {
        public WaveDefinition[] waves = Array.Empty<WaveDefinition>();
        [Min(0f)] public float readySeconds = 3f;
        [Min(0f)] public float intermissionSeconds = 12f;
        [Min(0f)] public float spawnWarningSeconds = 1f;
        [Min(0f)] public float minSpawnDistance = 14f;
    }
}
