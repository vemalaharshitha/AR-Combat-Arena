using System;
using UnityEngine;

namespace ARCombatArena.Combat
{
    [Serializable]
    public struct WeaponSettings
    {
        [Min(1f)] public float damage;
        [Min(1)] public int magazine;
        [Min(0)] public int reserve;
        [Min(0.02f)] public float fireInterval;
        [Min(0f)] public float reloadSeconds;
        [Tooltip("Rounds gained for each robot destroyed.")]
        [Min(0)] public int roundsPerKill;
        [Tooltip("Rounds gained for each wave cleared.")]
        [Min(0)] public int roundsPerWave;

        public static WeaponSettings Rifle => new WeaponSettings
            { damage = 14f, magazine = 24, reserve = 96, fireInterval = 0.14f, reloadSeconds = 1.5f, roundsPerKill = 10, roundsPerWave = 36 };
    }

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
