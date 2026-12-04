using UnityEngine;

namespace ProjectNexus.Combat
{
    public static class BallisticsMath
    {
        /// <summary>1 up to <paramref name="start"/>, linear down to <paramref name="minFraction"/> at <paramref name="end"/>.</summary>
        public static float Falloff(float distance, float start, float end, float minFraction)
        {
            if (distance <= start || end <= start)
                return 1f;

            return Mathf.Lerp(1f, minFraction, Mathf.Clamp01((distance - start) / (end - start)));
        }

        /// <summary>
        /// A direction inside a cone of half angle <paramref name="degrees"/> around <paramref name="forward"/>.
        /// <paramref name="sample"/> is a point in the unit disc, so callers control randomness.
        /// </summary>
        public static Vector3 Spread(Vector3 forward, float degrees, Vector2 sample)
        {
            if (degrees <= 0f)
                return forward.normalized;

            var rotation = Quaternion.LookRotation(forward);
            var radius = Mathf.Tan(degrees * Mathf.Deg2Rad);
            var local = new Vector3(sample.x * radius, sample.y * radius, 1f);
            return (rotation * local).normalized;
        }
    }
}
