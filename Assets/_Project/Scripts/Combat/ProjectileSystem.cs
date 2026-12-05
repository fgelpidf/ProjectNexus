using System.Collections.Generic;
using ProjectNexus.Core;
using ProjectNexus.World;
using UnityEngine;

namespace ProjectNexus.Combat
{
    /// <summary>Pooled, dodgeable enemy projectiles moved by swept sphere casts so they never tunnel.</summary>
    public sealed class ProjectileSystem : MonoBehaviour
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField] private EffectsService _effects;
        [SerializeField, Min(0.01f)] private float _radius = 0.18f;
        [SerializeField, Min(0.5f)] private float _lifetime = 6f;

        private sealed class Shot
        {
            public Transform Transform;
            public Vector3 Velocity;
            public float Damage;
            public float Remaining;
            public GameObject Source;
            public Color Color;
        }

        private readonly List<Shot> _active = new List<Shot>();
        private readonly Stack<Shot> _free = new Stack<Shot>();

        public int ActiveCount => _active.Count;

        public void Fire(Vector3 origin, Vector3 direction, float speed, float damage, GameObject source, Color color)
        {
            var shot = _free.Count > 0 ? _free.Pop() : new Shot { Transform = Instantiate(_prefab, transform).transform };
            shot.Velocity = direction.normalized * speed;
            shot.Damage = damage;
            shot.Remaining = _lifetime;
            shot.Source = source;
            shot.Color = color;
            shot.Transform.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            shot.Transform.gameObject.SetActive(true);
            _active.Add(shot);
        }

        public void Clear()
        {
            for (var i = _active.Count - 1; i >= 0; i--)
                Release(i);
        }

        private void Update()
        {
            var deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            // A hit can end the run, and ending the run clears the list while it is being walked.
            for (var i = _active.Count - 1; i >= 0; i = Mathf.Min(i, _active.Count) - 1)
            {
                var shot = _active[i];
                shot.Remaining -= deltaTime;
                var position = shot.Transform.position;
                var step = shot.Velocity * deltaTime;

                if (Physics.SphereCast(position, _radius, step.normalized, out var hit, step.magnitude,
                        GameLayers.EnemyShotMask, QueryTriggerInteraction.Ignore))
                {
                    if (_effects != null)
                        _effects.Impact(hit.point, hit.normal, shot.Color);
                    var damage = new DamageInfo(shot.Damage, shot.Source, DamageType.Energy, hit.point);
                    Release(i);
                    if (Hitbox.TryResolve(hit.collider, out var target, out _))
                        target.ApplyDamage(damage);
                    continue;
                }

                shot.Transform.position = position + step;
                if (shot.Remaining <= 0f)
                    Release(i);
            }
        }

        private void Release(int index)
        {
            var shot = _active[index];
            shot.Transform.gameObject.SetActive(false);
            _active.RemoveAt(index);
            _free.Push(shot);
        }
    }
}
