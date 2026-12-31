using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>Picks enemy positions that never crowd the player, who may be walking around a real room.</summary>
    public static class SafeSpawn
    {
        public const float MinFromPlayer = 1.5f;
        public const float MinBetweenEnemies = 0.8f;
        private const int Attempts = 24;

        /// <param name="random">Returns values from 0 to 1.</param>
        /// <param name="isClear">Extra check, such as obstacles in the room. May be null.</param>
        /// <returns>False when no safe place was found; the caller should wait and try again.</returns>
        public static bool TryPick(Vector3 centre, float radius, Vector3 player, IReadOnlyList<Vector3> enemies,
            Func<float> random, Func<Vector3, bool> isClear, out Vector3 position)
        {
            for (int i = 0; i < Attempts; i++)
            {
                float angle = random() * Mathf.PI * 2f;
                float reach = Mathf.Sqrt(random()) * radius; // Square root keeps the spread even over the disc.
                position = centre + new Vector3(Mathf.Cos(angle) * reach, 0f, Mathf.Sin(angle) * reach);
                if (FlatDistance(position, player) < MinFromPlayer) continue;
                if (Crowded(position, enemies)) continue;
                if (isClear != null && !isClear(position)) continue;
                return true;
            }
            position = default;
            return false;
        }

        // Height is ignored: the phone is held above the floor the enemies stand on.
        public static float FlatDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        private static bool Crowded(Vector3 position, IReadOnlyList<Vector3> enemies)
        {
            for (int i = 0; i < enemies.Count; i++)
                if (FlatDistance(position, enemies[i]) < MinBetweenEnemies) return true;
            return false;
        }
    }
}
