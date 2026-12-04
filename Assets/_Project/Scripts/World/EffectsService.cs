using System.Collections.Generic;
using UnityEngine;

namespace ProjectNexus.World
{
    /// <summary>Pooled tracers, impact bursts, explosions and ground telegraphs.</summary>
    public sealed class EffectsService : MonoBehaviour
    {
        [SerializeField] private Material _tracerMaterial;
        [SerializeField] private Material _particleMaterial;
        [SerializeField] private Material _ringMaterial;

        private const float TracerSeconds = 0.06f;
        private const int RingSegments = 48;

        private sealed class Line
        {
            public LineRenderer Renderer;
            public float Remaining;
            public float Duration;
            public Color Color;
        }

        private readonly List<Line> _tracers = new List<Line>();
        private readonly List<Line> _rings = new List<Line>();
        private ParticleSystem _sparks;

        private void Awake()
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(transform, false);
            _sparks = go.AddComponent<ParticleSystem>();
            _sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _sparks.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1500;
            main.gravityModifier = 1f;
            var emission = _sparks.emission;
            emission.enabled = false;
            var shape = _sparks.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = _particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.03f;
            renderer.lengthScale = 1f;
            _sparks.Play();
        }

        public void Tracer(Vector3 from, Vector3 to, Color color, float width)
        {
            var line = Acquire(_tracers, _tracerMaterial, 2);
            line.Renderer.SetPosition(0, from);
            line.Renderer.SetPosition(1, to);
            line.Renderer.startWidth = width * 0.4f;
            line.Renderer.endWidth = width;
            Show(line, color, TracerSeconds);
        }

        /// <summary>A flat circle that warns of an area attack for <paramref name="seconds"/>.</summary>
        public void Ring(Vector3 center, float radius, Color color, float seconds)
        {
            var line = Acquire(_rings, _ringMaterial, RingSegments);
            line.Renderer.loop = true;
            line.Renderer.widthMultiplier = 0.18f;
            for (var i = 0; i < RingSegments; i++)
            {
                var angle = i * Mathf.PI * 2f / RingSegments;
                line.Renderer.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, 0.08f, Mathf.Sin(angle) * radius));
            }

            Show(line, color, seconds);
        }

        public void Impact(Vector3 point, Vector3 normal, Color color) => Burst(point, normal, color, 7, 5f, 0.05f, 0.25f);

        public void Explosion(Vector3 point, Color color, float scale) =>
            Burst(point, Vector3.up, color, Mathf.RoundToInt(35 * scale), 8f * scale, 0.14f * scale, 0.6f);

        private void Burst(Vector3 point, Vector3 normal, Color color, int count, float speed, float size, float lifetime)
        {
            if (_sparks == null)
                return;

            var parameters = new ParticleSystem.EmitParams { position = point, startColor = color };
            for (var i = 0; i < count; i++)
            {
                var direction = (normal + Random.insideUnitSphere * 0.9f).normalized;
                parameters.velocity = direction * Random.Range(speed * 0.35f, speed);
                parameters.startSize = Random.Range(size * 0.5f, size);
                parameters.startLifetime = Random.Range(lifetime * 0.5f, lifetime);
                _sparks.Emit(parameters, 1);
            }
        }

        private void Update()
        {
            Fade(_tracers);
            Fade(_rings);
        }

        private static void Fade(List<Line> lines)
        {
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (line.Remaining <= 0f)
                    continue;

                line.Remaining -= Time.deltaTime;
                if (line.Remaining <= 0f)
                {
                    line.Renderer.enabled = false;
                    continue;
                }

                var color = line.Color;
                color.a *= Mathf.Clamp01(line.Remaining / line.Duration + 0.25f);
                line.Renderer.startColor = line.Renderer.endColor = color;
            }
        }

        private static void Show(Line line, Color color, float seconds)
        {
            line.Color = color;
            line.Duration = line.Remaining = seconds;
            line.Renderer.startColor = line.Renderer.endColor = color;
            line.Renderer.enabled = true;
        }

        private Line Acquire(List<Line> pool, Material material, int positions)
        {
            foreach (var existing in pool)
            {
                if (existing.Remaining <= 0f)
                    return existing;
            }

            var go = new GameObject("Line");
            go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<LineRenderer>();
            renderer.sharedMaterial = material;
            renderer.positionCount = positions;
            renderer.useWorldSpace = true;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var line = new Line { Renderer = renderer };
            pool.Add(line);
            return line;
        }
    }
}
