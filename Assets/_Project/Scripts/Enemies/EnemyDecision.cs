namespace ProjectNexus.Enemies
{
    public enum EnemyState
    {
        Inactive, Spawning, Chase, Windup, Attack, Recover, Reposition, Dead,
    }

    public enum EnemyIntent
    {
        Approach, Retreat, Hold, StartAttack,
    }

    /// <summary>Pure movement and attack choice, so archetype behaviour is testable without a NavMesh.</summary>
    public static class EnemyDecision
    {
        public static EnemyIntent Decide(float distance, bool lineOfSight, bool attackReady,
            float attackRange, float preferredMin, float preferredMax)
        {
            if (!lineOfSight)
                return EnemyIntent.Approach;

            var ranged = preferredMax > 0f;
            if (ranged && distance < preferredMin)
                return EnemyIntent.Retreat;

            if (distance <= attackRange && attackReady)
                return EnemyIntent.StartAttack;

            if (ranged)
                return distance > preferredMax ? EnemyIntent.Approach : EnemyIntent.Hold;

            return distance > attackRange * 0.8f ? EnemyIntent.Approach : EnemyIntent.Hold;
        }
    }
}
