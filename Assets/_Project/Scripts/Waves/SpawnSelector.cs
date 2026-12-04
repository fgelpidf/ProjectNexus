using System.Collections.Generic;
using UnityEngine;

namespace ProjectNexus.Waves
{
    public readonly struct SpawnCandidate
    {
        public SpawnCandidate(Vector3 position, bool visibleToPlayer)
        {
            Position = position;
            VisibleToPlayer = visibleToPlayer;
        }

        public Vector3 Position { get; }
        public bool VisibleToPlayer { get; }
    }

    public static class SpawnSelector
    {
        /// <summary>
        /// Prefers gates that are far enough, out of sight and not the previous one. Returns -1 only when every
        /// gate is closer than <paramref name="minDistance"/>, so a spawn never lands on the player.
        /// </summary>
        public static int Choose(IReadOnlyList<SpawnCandidate> candidates, Vector3 player, Vector3 playerForward,
            float minDistance, int previous, float roll)
        {
            var best = new List<int>();
            var bestScore = float.NegativeInfinity;
            for (var i = 0; i < candidates.Count; i++)
            {
                var offset = candidates[i].Position - player;
                offset.y = 0f;
                if (offset.magnitude < minDistance)
                    continue;

                var score = 0f;
                if (!candidates[i].VisibleToPlayer)
                    score += 4f;
                if (Vector3.Dot(offset.normalized, playerForward) < 0.5f)
                    score += 2f;
                if (i != previous)
                    score += 1f;

                if (score > bestScore)
                {
                    bestScore = score;
                    best.Clear();
                }

                if (Mathf.Approximately(score, bestScore))
                    best.Add(i);
            }

            return best.Count == 0 ? -1 : best[Mathf.Min(best.Count - 1, (int)(Mathf.Clamp01(roll) * best.Count))];
        }
    }
}
