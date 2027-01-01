using System;
using UnityEngine;

namespace ARCombatArena.Core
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
        [Tooltip("Projectiles in one shot. 0 and 1 both mean a single one.")]
        [Min(0)] public int pellets;
        [Tooltip("How far pellets stray from the aim, in degrees.")]
        [Min(0f)] public float spread;
        [Tooltip("Share of the damage that jumps to a second robot nearby.")]
        [Range(0f, 1f)] public float chain;

        public static WeaponSettings Rifle => new WeaponSettings
            { damage = 14f, magazine = 24, reserve = 96, fireInterval = 0.14f, reloadSeconds = 1.5f, roundsPerKill = 10, roundsPerWave = 36 };
    }
}
