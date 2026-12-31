using System;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>Everything that shapes one survival variant. Each variant is an asset, tuned in the Inspector.</summary>
    [CreateAssetMenu(menuName = "AR Combat Arena/Survival Config")]
    public sealed class SurvivalConfig : ScriptableObject
    {
        public string displayName = "Full Survival";
        [TextArea] public string description = "";

        [Header("Waves")]
        [Min(1)] public int waveCount = 10;
        [Min(1)] public int firstWaveEnemies = 3;
        [Min(0)] public int extraEnemiesPerWave = 2;
        [Min(1)] public int maxEnemiesPerWave = 20;
        [Tooltip("First wave that contains hovering gunners.")]
        [Min(1)] public int shootersFromWave = 2;
        [Range(0f, 1f)] public float shooterShare = 0.33f;
        public bool bossInFinalWave = true;

        [Header("Pacing")]
        [Min(0f)] public float breakSeconds = 6f;
        [Min(0f)] public float spawnInterval = 1.5f;
        [Tooltip("The spawn interval is multiplied by this after every wave.")]
        [Range(0.5f, 1f)] public float spawnIntervalPerWave = 0.94f;
        [Range(1, 5)] public int firstWaveMaxActive = 2;
        [Tooltip("Never more than five: rooms are small and each robot costs frame time.")]
        [Range(1, 5)] public int maxActive = 5;

        [Header("Difficulty")]
        public EnemyStats chaser = new EnemyStats { health = 60f, damage = 12f, speed = 0.9f, score = 100 };
        public EnemyStats shooter = new EnemyStats { health = 45f, damage = 9f, speed = 0.7f, score = 150 };
        public EnemyStats boss = new EnemyStats { health = 600f, damage = 20f, speed = 0.55f, score = 2000 };
        [Min(0f)] public float healthGrowthPerWave = 0.12f;
        [Min(0f)] public float damageGrowthPerWave = 0.05f;
        [Min(0)] public int waveClearScore = 250;

        [Header("Player")]
        public PlayerStats player = PlayerStats.Standard;
        public WeaponSettings weapon = WeaponSettings.Rifle;

        [Header("Room")]
        [Tooltip("How far from the arena centre robots may go, in metres.")]
        [Range(1.5f, 5f)] public float arenaRadius = 2.6f;

        public EnemyStats StatsFor(EnemyKind kind, int wave)
        {
            var stats = kind == EnemyKind.Boss ? boss : kind == EnemyKind.Shooter ? shooter : chaser;
            // The boss appears in one wave only, so its numbers are used exactly as set.
            if (kind == EnemyKind.Boss) return stats;
            stats.health *= 1f + healthGrowthPerWave * (wave - 1);
            stats.damage *= 1f + damageGrowthPerWave * (wave - 1);
            return stats;
        }

        public WavePlan PlanFor(int wave)
        {
            if (wave < 1 || wave > waveCount) throw new ArgumentOutOfRangeException(nameof(wave));
            bool hasBoss = bossInFinalWave && wave == waveCount;
            int total = Mathf.Min(firstWaveEnemies + extraEnemiesPerWave * (wave - 1), maxEnemiesPerWave);
            if (hasBoss) total = Mathf.Max(1, total / 2); // The boss is the main threat of its wave.
            int shooters = wave < shootersFromWave ? 0 : Mathf.RoundToInt(total * shooterShare);
            return new WavePlan
            {
                Chasers = total - shooters,
                Shooters = shooters,
                Bosses = hasBoss ? 1 : 0,
                MaxActive = Mathf.Clamp(firstWaveMaxActive + wave / 2, 1, Mathf.Clamp(maxActive, 1, 5)),
                SpawnInterval = spawnInterval * Mathf.Pow(spawnIntervalPerWave, wave - 1)
            };
        }

        public static SurvivalConfig Full()
        {
            var config = CreateInstance<SurvivalConfig>();
            config.description = "Ten waves, with the Warden in the last.";
            return config;
        }

        /// <summary>Short and gentler, and it shows every robot and the boss within a few minutes.</summary>
        public static SurvivalConfig ProfessorDemo()
        {
            var config = CreateInstance<SurvivalConfig>();
            config.displayName = "Professor Demo";
            config.description = "Three short waves, with the Warden in the last.";
            config.waveCount = 3;
            config.firstWaveEnemies = 2;
            config.extraEnemiesPerWave = 1;
            config.shootersFromWave = 2;
            config.shooterShare = 0.5f;
            config.breakSeconds = 4f;
            config.maxActive = 3;
            config.chaser.damage = 8f;
            config.shooter.damage = 6f;
            config.boss.health = 300f;
            config.boss.damage = 12f;
            return config;
        }
    }

    [Serializable]
    public struct EnemyStats
    {
        [Min(1f)] public float health;
        [Min(0f)] public float damage;
        [Min(0f)] public float speed;
        [Min(0)] public int score;
    }

    public struct WavePlan
    {
        public int Chasers;
        public int Shooters;
        public int Bosses;
        public int MaxActive;
        public float SpawnInterval;
        public int Total => Chasers + Shooters + Bosses;
    }
}
