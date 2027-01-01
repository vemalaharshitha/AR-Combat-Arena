using System;
using UnityEngine;

namespace ARCombatArena.Combat
{
    [Serializable]
    public struct PlayerStats
    {
        [Min(1f)] public float health;
        [Min(0f)] public float shield;
        [Min(0f)] public float shieldPerSecond;
        [Min(0f)] public float shieldDelay;
        [Min(0f)] public float healPerWave;

        public static PlayerStats Standard => new PlayerStats { health = 100f, shield = 50f, shieldPerSecond = 12f, shieldDelay = 4f, healPerWave = 25f };
    }
}
