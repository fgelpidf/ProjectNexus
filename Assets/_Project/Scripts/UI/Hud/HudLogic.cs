using ProjectNexus.Core;
using UnityEngine;

namespace ProjectNexus.UI
{
    /// <summary>Angles of the compass. North is world +Z and bearings grow clockwise, like a camera yaw.</summary>
    public static class CompassMath
    {
        public static float Bearing(Vector3 from, Vector3 to) =>
            Mathf.Repeat(Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg, 360f);

        /// <summary>Signed angle from the heading to the bearing, in the range -180..180.</summary>
        public static float Offset(float heading, float bearing) => Mathf.DeltaAngle(heading, bearing);

        /// <summary>Horizontal position on a strip that shows <paramref name="halfArc"/> degrees to each side.</summary>
        public static float StripPosition(float offset, float halfArc, float width, out bool outside)
        {
            outside = Mathf.Abs(offset) > halfArc;
            return Mathf.Clamp(offset / halfArc, -1f, 1f) * width * 0.5f;
        }
    }

    /// <summary>Projects the world onto a heading-up radar.</summary>
    public static class RadarMath
    {
        /// <param name="offset">Contact position minus player position, in metres.</param>
        /// <param name="clamped">True when the contact is beyond the range and was held on the rim.</param>
        public static Vector2 Project(Vector3 offset, float yaw, float range, float radius, out bool clamped)
        {
            var radians = yaw * Mathf.Deg2Rad;
            var cos = Mathf.Cos(radians);
            var sin = Mathf.Sin(radians);
            var point = new Vector2(offset.x * cos - offset.z * sin, offset.x * sin + offset.z * cos) * (radius / Mathf.Max(1f, range));
            clamped = point.sqrMagnitude > radius * radius;
            return clamped ? point.normalized * radius : point;
        }
    }

    public enum ObjectiveKind
    {
        Standby, Prepare, ChooseUpgrade, Survive, DestroyNodes, KillWarden,
    }

    /// <summary>Derives the current objective from the run state. The game has no mission system of its own.</summary>
    public static class ObjectiveRules
    {
        public static ObjectiveKind Evaluate(GameState state, bool awaitingUpgrade, int wave, bool bossPresent, bool bossShielded)
        {
            if (awaitingUpgrade)
                return ObjectiveKind.ChooseUpgrade;

            switch (state)
            {
                case GameState.WaveActive:
                    if (!bossPresent)
                        return ObjectiveKind.Survive;
                    return bossShielded ? ObjectiveKind.DestroyNodes : ObjectiveKind.KillWarden;
                case GameState.Intermission:
                    return ObjectiveKind.Prepare;
                default:
                    return wave > 0 ? ObjectiveKind.Survive : ObjectiveKind.Standby;
            }
        }
    }
}
