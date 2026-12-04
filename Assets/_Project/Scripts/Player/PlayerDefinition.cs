using UnityEngine;

namespace ProjectNexus.Player
{
    [CreateAssetMenu(menuName = "Project Nexus/Player", fileName = "PlayerDefinition")]
    public sealed class PlayerDefinition : ScriptableObject
    {
        [Min(1f)] public float maxHealth = 100f;
        [Min(0f)] public float walkSpeed = 6f;
        [Min(0f)] public float sprintSpeed = 8.5f;
        [Min(0f)] public float groundAcceleration = 60f;
        [Min(0f)] public float airAcceleration = 15f;
        [Min(0f)] public float jumpHeight = 1.2f;
        [Min(0f)] public float gravity = 20f;
        [Min(0f)] public float coyoteSeconds = 0.1f;
        [Range(60f, 89f)] public float maxPitch = 88f;
        [Min(0f)] public float recoilRecovery = 10f;
        [Tooltip("Seconds of immunity after a hit, so simultaneous hits cannot delete the player.")]
        [Min(0f)] public float damageGraceSeconds = 0.1f;
    }
}
