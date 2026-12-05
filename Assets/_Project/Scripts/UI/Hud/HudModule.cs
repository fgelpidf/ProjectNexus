using ProjectNexus.Core;
using ProjectNexus.Enemies;
using UnityEngine;

namespace ProjectNexus.UI
{
    /// <summary>Common ground of the HUD components: the run they read and the theme they draw with.</summary>
    public abstract class HudModule : MonoBehaviour
    {
        [SerializeField] protected RunController _run;
        [SerializeField] protected UiTheme _theme;

        protected virtual void Awake()
        {
            if (_run != null && _theme != null)
                return;

            Debug.LogError($"{GetType().Name}: run and theme are required. Regenerate the arena.", this);
            enabled = false;
        }
    }

    public enum ObjectiveTarget
    {
        None, ShieldNode, Warden, Hostile,
    }

    /// <summary>What the compass and the radar point at: a shield node, else the Warden, else the nearest hostile.</summary>
    public static class HudTargets
    {
        public static ObjectiveTarget Find(RunController run, Vector3 from, out Vector3 position)
        {
            position = default;
            var warden = run.Waves.Warden;
            if (warden != null)
            {
                var nodes = warden.Nodes;
                var best = float.MaxValue;
                for (var i = 0; i < nodes.Count; i++)
                    Nearer(from, nodes[i].IsAlive ? nodes[i].transform : null, ref best, ref position);
                if (best < float.MaxValue)
                    return ObjectiveTarget.ShieldNode;

                position = warden.transform.position;
                return ObjectiveTarget.Warden;
            }

            var active = run.Factory.Active;
            var nearest = float.MaxValue;
            for (var i = 0; i < active.Count; i++)
            {
                EnemyBrain enemy = active[i];
                Nearer(from, enemy.transform, ref nearest, ref position);
            }

            return nearest < float.MaxValue ? ObjectiveTarget.Hostile : ObjectiveTarget.None;
        }

        public static int LiveNodes(WardenController warden)
        {
            if (warden == null)
                return 0;

            var count = 0;
            var nodes = warden.Nodes;
            for (var i = 0; i < nodes.Count; i++)
                count += nodes[i].IsAlive ? 1 : 0;
            return count;
        }

        private static void Nearer(Vector3 from, Transform candidate, ref float best, ref Vector3 position)
        {
            if (candidate == null)
                return;

            var distance = (candidate.position - from).sqrMagnitude;
            if (distance >= best)
                return;

            best = distance;
            position = candidate.position;
        }
    }
}
