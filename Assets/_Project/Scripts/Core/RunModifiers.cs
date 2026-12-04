namespace ProjectNexus.Core
{
    /// <summary>Per-run multipliers granted by upgrades. Lives and dies with the arena scene.</summary>
    public sealed class RunModifiers
    {
        public float Damage { get; set; } = 1f;
        public float ReloadSpeed { get; set; } = 1f;
        public float PickupEfficiency { get; set; } = 1f;

        /// <summary>Multiplies spread and recoil: lower is better.</summary>
        public float Handling { get; set; } = 1f;
    }
}
