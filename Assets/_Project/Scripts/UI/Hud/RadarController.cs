using System.Collections.Generic;
using ProjectNexus.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.UI
{
    /// <summary>
    /// Heading-up radar. Contacts differ in shape as well as colour: hostiles are dots, the Warden a hexagon,
    /// shield nodes hollow diamonds, health caches crosses and ammunition squares.
    /// </summary>
    public sealed class RadarController : HudModule
    {
        [SerializeField] private RectTransform _contacts;
        [SerializeField] private Image _contactTemplate;
        [SerializeField] private RectTransform _sweep;
        [SerializeField] private RectTransform _north;
        [SerializeField] private TMP_Text _distance;
        [SerializeField, Min(5f)] private float _range = 30f;
        [SerializeField, Min(10f)] private float _sweepDegreesPerSecond = 110f;

        private readonly List<Image> _pool = new List<Image>();
        private Vector3 _origin;
        private float _yaw;
        private float _radius;
        private int _used;
        private int _shownDistance = -2;

        /// <summary>Contacts drawn on the last frame.</summary>
        public int ContactCount => _used;

        private void LateUpdate()
        {
            var eye = _run.Player.Camera.transform;
            _origin = eye.position;
            _yaw = eye.eulerAngles.y;
            _radius = _contacts.rect.width * 0.5f;
            _used = 0;

            _sweep.localRotation = Quaternion.Euler(0f, 0f, -Time.time * _sweepDegreesPerSecond % 360f);
            var radians = -_yaw * Mathf.Deg2Rad;
            _north.anchoredPosition = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians)) * (_radius - 4f);

            var s = _theme.sprites;
            var c = _theme.colors;
            var pickups = _run.Pickups;
            for (var i = 0; i < pickups.Count; i++)
            {
                var pickup = pickups[i];
                if (!pickup.IsAvailable)
                    continue;

                var health = pickup.Definition.kind == PickupKind.Health;
                Show(pickup.transform.position, health ? s.cross : s.square, health ? c.success : c.warning, health ? 13f : 10f);
            }

            var warden = _run.Waves.Warden;
            var active = _run.Factory.Active;
            for (var i = 0; i < active.Count; i++)
            {
                var enemy = active[i];
                if (warden != null && enemy.gameObject == warden.gameObject)
                    Show(enemy.transform.position, s.hexagon, c.magenta, 22f);
                else
                    Show(enemy.transform.position, s.dot, c.danger, 12f);
            }

            if (warden != null)
            {
                var nodes = warden.Nodes;
                for (var i = 0; i < nodes.Count; i++)
                {
                    if (nodes[i].IsAlive)
                        Show(nodes[i].transform.position, s.diamondLine, c.cyan, 18f);
                }
            }

            for (var i = _used; i < _pool.Count; i++)
                _pool[i].enabled = false;

            var distance = -1;
            if (HudTargets.Find(_run, _origin, out var target) != ObjectiveTarget.None)
            {
                var flat = target - _origin;
                flat.y = 0f;
                distance = Mathf.RoundToInt(flat.magnitude);
            }

            if (distance == _shownDistance)
                return;

            _shownDistance = distance;
            _distance.text = distance >= 0 ? $"{distance} m" : "NO CONTACT";
        }

        private void Show(Vector3 position, Sprite sprite, Color color, float size)
        {
            if (_used == _pool.Count)
                _pool.Add(Instantiate(_contactTemplate, _contacts));

            var contact = _pool[_used++];
            if (!contact.gameObject.activeSelf)
                contact.gameObject.SetActive(true);
            var point = RadarMath.Project(position - _origin, _yaw, _range, _radius - 8f, out var far);
            contact.enabled = true;
            contact.sprite = sprite;
            contact.color = far ? UiTheme.WithAlpha(color, 0.6f) : color;
            var rect = contact.rectTransform;
            rect.anchoredPosition = point;
            rect.sizeDelta = Vector2.one * (far ? size * 0.75f : size);
        }
    }
}
