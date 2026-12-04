using UnityEngine;

namespace ProjectNexus.Player
{
    /// <summary>Per-frame player intent. Implemented by the Input System reader, tests and the smoke autopilot.</summary>
    public interface IPlayerInput
    {
        Vector2 Move { get; }

        /// <summary>Look delta of this frame in mouse pixels (x right, y up).</summary>
        Vector2 Look { get; }

        bool SprintHeld { get; }
        bool JumpPressed { get; }
        bool FireHeld { get; }
        bool FirePressed { get; }
        bool ReloadPressed { get; }

        /// <summary>Zero-based weapon slot pressed this frame, or -1.</summary>
        int WeaponSlotPressed { get; }

        /// <summary>-1, 0 or 1 from the scroll wheel.</summary>
        int WeaponCycle { get; }

        bool PausePressed { get; }
    }
}
