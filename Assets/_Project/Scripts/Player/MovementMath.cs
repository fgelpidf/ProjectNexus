using UnityEngine;

namespace ProjectNexus.Player
{
    public static class MovementMath
    {
        /// <summary>Sprint only applies to forward movement, and stops as soon as the player strafes backwards or fires.</summary>
        public static bool CanSprint(Vector2 move, bool sprintHeld, bool firing) => sprintHeld && !firing && move.y > 0.1f;

        public static float JumpVelocity(float height, float gravity) => Mathf.Sqrt(2f * Mathf.Max(0f, gravity) * Mathf.Max(0f, height));

        /// <summary>World-space wish velocity relative to the body yaw. Diagonals are never faster.</summary>
        public static Vector3 WishVelocity(Vector2 move, Quaternion yaw, float speed)
        {
            var input = Vector2.ClampMagnitude(move, 1f);
            return yaw * new Vector3(input.x, 0f, input.y) * speed;
        }
    }
}
