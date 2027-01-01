using System;
using ARCombatArena.Core;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>What ends a fight in victory.</summary>
    public enum FightGoal { ClearWaves, Survive, RecoverCores, DestroyReactors, Practice, Match, Training, Precision }

    /// <summary>Everything that shapes one fight: a survival variant, boss, mission or drill. Each is an asset, tuned in the Inspector.</summary>
    [CreateAssetMenu(menuName = "AR Combat Arena/Survival Config")]
    public sealed class SurvivalConfig : ScriptableObject
    {
        public string displayName = "Full Survival";
        [TextArea] public string description = "";

        [Header("Mode")]
        [Tooltip("The menu entry that offers this fight.")]
        public GameModeId mode = GameModeId.SoloSurvival;
        public FightGoal goal = FightGoal.ClearWaves;
        [Tooltip("Cores to recover or reactors to destroy.")]
        [Min(0)] public int goalCount;
        [Tooltip("Time to hold out or practise, or the time limit of a mission. 0 means no limit.")]
        [Min(0f)] public float goalSeconds;
        [Tooltip("More than 1 gives the boss armour, an exposed core and reinforcements.")]
        [Range(1, 3)] public int bossPhases = 1;
        [Min(0)] public int robotsPerBossPhase = 2;

        [Header("Match against AI operators")]
        [Range(0, 2)] public int allies;
        [Range(1, 4)] public int rivals = 1;
        [Tooltip("Points that win: one for each opponent, or one for each second in the zone.")]
        [Min(1)] public int targetScore = 5;
        public bool everyoneAlone;
        public bool holdZone;
        [Min(0.5f)] public float respawnSeconds = 3f;
        public EnemyStats rival = new EnemyStats { health = 100f, damage = 9f, speed = 1.15f, score = 200 };

        [Header("Waves")]
        [Min(1)] public int waveCount = 10;
        [Min(1)] public int firstWaveEnemies = 3;
        [Min(0)] public int extraEnemiesPerWave = 2;
        [Min(1)] public int maxEnemiesPerWave = 20;
        [Tooltip("First wave that contains hovering gunners.")]
        [Min(1)] public int shootersFromWave = 2;
        [Range(0f, 1f)] public float shooterShare = 0.33f;
        public bool bossInFinalWave = true;
        [Tooltip("The boss starts without an escort.")]
        public bool bossAlone;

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

        [Header("Reality Combat")]
        [Tooltip("The mission's id in save files: never rename it.")]
        public string missionId = "";
        [Tooltip("Flying robots, wave by wave. When there are any, the wave settings above are not used.")]
        public DroneWave[] squads = new DroneWave[0];
        [Tooltip("How much of the circle around the player they come from, in degrees.")]
        [Range(60f, 360f)] public float spawnArc = 360f;
        public EnemyStats scout = new EnemyStats { health = 40f, damage = 4f, speed = 1.5f, score = 100 };
        public EnemyStats assault = new EnemyStats { health = 75f, damage = 4f, speed = 1.1f, score = 150 };
        public EnemyStats heavy = new EnemyStats { health = 190f, damage = 9f, speed = 0.6f, score = 300 };
        public EnemyStats stealth = new EnemyStats { health = 60f, damage = 7f, speed = 1.3f, score = 250 };
        public EnemyStats overseer = new EnemyStats { health = 1200f, damage = 10f, speed = 0.7f, score = 1000 };

        [Header("Player")]
        public PlayerStats player = PlayerStats.Standard;
        public WeaponSettings weapon = WeaponSettings.Rifle;

        [Header("Room")]
        [Tooltip("How far from the arena centre robots may go, in metres.")]
        [Range(1.5f, 5f)] public float arenaRadius = 2.6f;

        /// <summary>Robots keep coming until the goal is reached.</summary>
        public bool Endless => goal != FightGoal.ClearWaves;
        public bool Drones => squads != null && squads.Length > 0;

        public EnemyStats StatsFor(EnemyKind kind, int wave)
        {
            if (kind == EnemyKind.Rival) return rival;
            var stats = BaseStats(kind);
            // The boss appears in one wave only, so its numbers are used exactly as set.
            if (kind == EnemyKind.Boss || kind == EnemyKind.Overseer) return stats;
            stats.health *= 1f + healthGrowthPerWave * (wave - 1);
            stats.damage *= 1f + damageGrowthPerWave * (wave - 1);
            return stats;
        }

        private EnemyStats BaseStats(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Boss: return boss;
                case EnemyKind.Shooter: return shooter;
                case EnemyKind.Scout: return scout;
                case EnemyKind.Assault: return assault;
                case EnemyKind.Heavy: return heavy;
                case EnemyKind.Stealth: return stealth;
                case EnemyKind.Overseer: return overseer;
                default: return chaser;
            }
        }

        public WavePlan PlanFor(int wave)
        {
            if (wave < 1 || wave > waveCount) throw new ArgumentOutOfRangeException(nameof(wave));
            if (Drones)
                return new WavePlan
                {
                    Order = squads[wave - 1].Order(),
                    MaxActive = Mathf.Clamp(firstWaveMaxActive + (wave - 1) / 2, 1, Mathf.Clamp(maxActive, 1, 5)),
                    SpawnInterval = spawnInterval * Mathf.Pow(spawnIntervalPerWave, wave - 1)
                };
            bool hasBoss = bossInFinalWave && wave == waveCount;
            int total = Mathf.Min(firstWaveEnemies + extraEnemiesPerWave * (wave - 1), maxEnemiesPerWave);
            if (hasBoss) total = bossAlone ? 0 : Mathf.Max(1, total / 2); // The boss is the main threat of its wave.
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

        /// <summary>A short run with every kind of robot.</summary>
        public static SurvivalConfig RapidAssault()
        {
            var config = CreateInstance<SurvivalConfig>();
            config.displayName = "Rapid Assault";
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

        private static SurvivalConfig Make(GameModeId mode, string name, string description, Action<SurvivalConfig> set)
        {
            var config = CreateInstance<SurvivalConfig>();
            config.mode = mode;
            config.displayName = name;
            config.description = description;
            config.waveCount = 1;
            config.bossInFinalWave = false;
            config.shootersFromWave = 1;
            config.breakSeconds = 4f;
            config.chaser.damage = 8f;
            config.shooter.damage = 6f;
            set(config);
            return config;
        }

        public static SurvivalConfig Warden() => Make(GameModeId.BossBattles, "The Warden", "Three phases. Hit the green core after each attack.", c =>
        {
            c.bossInFinalWave = c.bossAlone = true;
            c.bossPhases = 3;
            c.firstWaveMaxActive = 3;
            c.boss = new EnemyStats { health = 700f, damage = 14f, speed = 0.6f, score = 3000 };
        });

        public static SurvivalConfig WardenPrime() => Make(GameModeId.BossBattles, "Warden Prime", "Faster, tougher and with more help.", c =>
        {
            c.bossInFinalWave = c.bossAlone = true;
            c.bossPhases = 3;
            c.robotsPerBossPhase = 4;
            c.firstWaveMaxActive = 4;
            c.boss = new EnemyStats { health = 1100f, damage = 20f, speed = 0.8f, score = 6000 };
        });

        public static SurvivalConfig HoldTheLine() => Make(GameModeId.SoloMissions, "Hold the Line", "Stay alive for 90 seconds.", c =>
        {
            c.goal = FightGoal.Survive;
            c.goalSeconds = 90f;
            c.firstWaveEnemies = 6;
            c.firstWaveMaxActive = 3;
        });

        public static SurvivalConfig DataRecovery() => Make(GameModeId.SoloMissions, "Data Recovery", "Recover 5 cores in 3 minutes: walk to them, or aim to scan.", c =>
        {
            c.goal = FightGoal.RecoverCores;
            c.goalCount = 5;
            c.goalSeconds = 180f;
            c.firstWaveEnemies = 5;
            c.spawnInterval = 3f;
        });

        public static SurvivalConfig Sabotage() => Make(GameModeId.SoloMissions, "Sabotage", "Shoot down 3 reactors in 3 minutes.", c =>
        {
            c.goal = FightGoal.DestroyReactors;
            c.goalCount = 3;
            c.goalSeconds = 180f;
            c.firstWaveEnemies = 5;
            c.firstWaveMaxActive = 3;
            c.spawnInterval = 3f;
        });

        private static SurvivalConfig MakeMatch(GameModeId mode, string name, string description, Action<SurvivalConfig> set) => Make(mode, name, description, c =>
        {
            c.goal = FightGoal.Match;
            c.breakSeconds = 3f;
            c.waveClearScore = 0;
            c.goalSeconds = 240f;
            set(c);
        });

        public static SurvivalConfig Duel() => MakeMatch(GameModeId.Duel1v1, "First to Five", "One AI operator, as well armed as you.", c => { c.targetScore = 5; c.rival.health = 140f; });

        public static SurvivalConfig Champion() => MakeMatch(GameModeId.Duel1v1, "Champion", "Kestrel at full strength: faster, tougher, sharper.", c =>
        {
            c.targetScore = 5;
            c.rival = new EnemyStats { health = 220f, damage = 14f, speed = 1.4f, score = 400 };
        });

        public static SurvivalConfig SquadBattle() => MakeMatch(GameModeId.TeamBattle, "Elimination", "You and two AI allies against three. First squad to 12.", c => { c.allies = 2; c.rivals = 3; c.targetScore = 12; });

        public static SurvivalConfig HoldTheZone() => MakeMatch(GameModeId.TeamBattle, "Hold the Zone", "Keep your squad in the ring. 40 seconds wins.", c => { c.allies = 2; c.rivals = 3; c.targetScore = 40; c.holdZone = true; });

        public static SurvivalConfig LastOperator() => MakeMatch(GameModeId.FreeForAll, "Free-for-All", "Three AI operators who also fight each other. First to 7.", c => { c.rivals = 3; c.targetScore = 7; c.everyoneAlone = true; });

        private static SurvivalConfig MakeReality(string id, string name, string description, DroneWave[] squads, Action<SurvivalConfig> set = null) => Make(GameModeId.RealityCombat, name, description, c =>
        {
            c.missionId = id;
            c.squads = squads;
            c.waveCount = squads.Length;
            c.breakSeconds = 4f;
            c.waveClearScore = 200;
            c.healthGrowthPerWave = 0.05f;
            c.player.healPerWave = 35f; // A player who stands still cannot step out of the way.
            c.player.shieldDelay = 6f; // Longer than the pause between two attacks of a single drone, or one enemy alone could never win.
            c.firstWaveMaxActive = 3;
            set?.Invoke(c);
        });

        public static SurvivalConfig DroneInvasion() => MakeReality("invasion", "Drone Invasion", "Destroy three waves of scout drones.",
            new[] { new DroneWave(4), new DroneWave(6), new DroneWave(8) }, c => c.spawnArc = 200f);

        public static SurvivalConfig Defence360() => MakeReality("defence", "360 Defence", "They come from every side. Turn and find them.",
            new[] { new DroneWave(4), new DroneWave(4, 2), new DroneWave(5, 3), new DroneWave(4, 4) });

        public static SurvivalConfig PrecisionChallenge() => MakeReality("precision", "Precision Challenge", "Hit 20 drone eyes in two minutes.",
            new[] { new DroneWave(4, 2) }, c =>
            {
                c.goal = FightGoal.Precision;
                c.goalCount = 20;
                c.goalSeconds = 120f;
            });

        public static SurvivalConfig HeavyAssault() => MakeReality("heavy", "Heavy Assault", "Break through heavily armoured gunships.",
            new[] { new DroneWave(2, 0, 1), new DroneWave(2, 1, 2), new DroneWave(0, 2, 3) });

        public static SurvivalConfig SurvivalProtocol() => MakeReality("survival", "Survival Protocol", "Eight waves, each harder than the last.",
            new[]
            {
                new DroneWave(3), new DroneWave(4, 1), new DroneWave(3, 2), new DroneWave(3, 1, 0, 1),
                new DroneWave(3, 2, 1), new DroneWave(3, 2, 0, 2), new DroneWave(3, 3, 1, 1), new DroneWave(3, 3, 2, 2)
            }, c => c.firstWaveMaxActive = 2);

        public static SurvivalConfig BossHunter() => MakeReality("boss", "Boss Hunter", "Find the Overseer. Hit its core when it opens.",
            new[] { new DroneWave(0, 0, 0, 0, true) }, c => { c.bossPhases = 3; c.robotsPerBossPhase = 3; });

        public static SurvivalConfig BasicTraining() => Make(GameModeId.PracticeArena, "Basic Training", "Learn to move, shoot, reload and switch weapons.", c =>
        {
            c.goal = FightGoal.Training;
            c.firstWaveEnemies = 6;
            c.firstWaveMaxActive = 2;
            c.breakSeconds = 1.5f;
        });

        public static SurvivalConfig FreePractice() => Make(GameModeId.PracticeArena, "Free Practice", "Robots that never attack. Pause to finish.", c =>
        {
            c.goal = FightGoal.Practice;
            c.firstWaveEnemies = 6;
            c.firstWaveMaxActive = 3;
            c.breakSeconds = 2f;
        });

        public static SurvivalConfig TargetDrill() => Make(GameModeId.PracticeArena, "60-Second Drill", "How many can you hit in one minute?", c =>
        {
            c.goal = FightGoal.Practice;
            c.goalSeconds = 60f;
            c.firstWaveEnemies = 6;
            c.firstWaveMaxActive = 4;
            c.spawnInterval = 0.6f;
            c.breakSeconds = 3f;
            c.chaser.health = 42f;
            c.shooter.health = 28f;
        });
    }

    [Serializable]
    public struct EnemyStats
    {
        [Min(1f)] public float health;
        [Min(0f)] public float damage;
        [Min(0f)] public float speed;
        [Min(0)] public int score;

        public EnemyStats At(Difficulty difficulty)
        {
            var stats = this;
            stats.health *= DifficultyRules.Health(difficulty);
            stats.damage *= DifficultyRules.Damage(difficulty);
            return stats;
        }
    }

    public struct WavePlan
    {
        public int Chasers;
        public int Shooters;
        public int Bosses;
        public int MaxActive;
        public float SpawnInterval;
        /// <summary>Every flying robot of the wave, in the order of arrival. Null for waves that only count their robots.</summary>
        public EnemyKind[] Order;
        public int Total => Order != null ? Order.Length : Chasers + Shooters + Bosses;
    }
}
