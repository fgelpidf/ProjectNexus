namespace ProjectNexus.Core
{
    /// <summary>Layer indices and masks. The layers are written to TagManager by the project setup script.</summary>
    public static class GameLayers
    {
        public const int Default = 0;
        public const int Environment = 8;
        public const int Player = 9;
        public const int Enemy = 10;
        public const int Pickup = 11;

        public const int EnvironmentMask = 1 << Environment;
        public const int PlayerMask = 1 << Player;
        public const int EnemyMask = 1 << Enemy;

        /// <summary>What player weapons can hit: never the player itself, never pickups.</summary>
        public const int PlayerShotMask = EnvironmentMask | EnemyMask | (1 << Default);

        /// <summary>What enemy shots and sight checks can hit.</summary>
        public const int EnemyShotMask = EnvironmentMask | PlayerMask | (1 << Default);
    }
}
