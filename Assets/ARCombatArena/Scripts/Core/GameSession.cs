using System;

namespace ARCombatArena.Core
{
    public sealed class SessionReport
    {
        public string Variant;
        public int Score;
        public int Kills;
        public int Wave;
        public int WaveCount;
        /// <summary>Length of the fight itself, without scanning and placing.</summary>
        public double Seconds;
        public bool IsBest;
        /// <summary>What the results screen shows for this kind of fight, such as "Cores recovered" and "3 of 5".</summary>
        public string ProgressLabel;
        public string Progress;
        /// <summary>Every side and its points, one on each line. Null outside matches.</summary>
        public string Standings;
        /// <summary>False for practice, which earns no XP and sets no record.</summary>
        public bool Ranked = true;
        public int Shots;
        public int Hits;
        public int Bosses;
        /// <summary>No health was lost. Shield does not count.</summary>
        public bool Untouched;
        public bool Match;

        // Reality Combat only.
        /// <summary>The mission's id in the save file. Null in every other mode.</summary>
        public string MissionId;
        public int BestCombo;
        public int PreciseHits;
        public int CriticalHits;
        public int WavesCleared;

        // Filled in when the session ends.
        public int XpEarned;
        public int CreditsEarned;
        /// <summary>Credits for completing a mission for the first time.</summary>
        public int MissionReward;
        public bool MissionBest;
        public int LevelReached;
        public System.Collections.Generic.List<Achievement> Unlocked = new System.Collections.Generic.List<Achievement>();
    }

    /// <summary>One play-through, from deployment to the results screen.</summary>
    public sealed class GameSession
    {
        private readonly double startTime;
        private double pausedTotal;
        private double? pausedAt;

        public GameModeDefinition Mode { get; }
        public CombatExperience Experience { get; }
        public Difficulty Difficulty { get; }
        /// <summary>The fight is all around a player who stands still.</summary>
        public bool Surrounded => Mode.Id == GameModeId.RealityCombat;
        /// <summary>Name of the battlefield for the player. Camera View replaces it on phones without AR.</summary>
        public string Place { get; set; }
        public SessionOutcome Outcome { get; private set; } = SessionOutcome.InProgress;
        public double DurationSeconds { get; private set; }

        /// <summary>How the fight went. Null when the session ended without one.</summary>
        public SessionReport Report { get; set; }

        /// <summary>Called when the session ends, so that the report holds the final numbers however it ended.</summary>
        public Action Reporting { get; set; }

        public GameSession(GameModeDefinition mode, CombatExperience experience, double now, Difficulty difficulty = Difficulty.Veteran)
        {
            Mode = mode != null ? mode : throw new ArgumentNullException(nameof(mode));
            Experience = experience;
            Place = experience == CombatExperience.RealWorldAR ? "Real-World AR" : "Foundry";
            Difficulty = difficulty;
            startTime = now;
        }

        /// <summary>Time spent paused does not count towards the session.</summary>
        public void Pause(double now) { if (Outcome == SessionOutcome.InProgress) pausedAt ??= now; }

        public void Resume(double now)
        {
            if (pausedAt.HasValue) pausedTotal += now - pausedAt.Value;
            pausedAt = null;
        }

        /// <summary>Records the first final outcome; later calls are ignored.</summary>
        public bool End(SessionOutcome outcome, double now)
        {
            if (outcome == SessionOutcome.InProgress) throw new ArgumentException("A session cannot end in progress.", nameof(outcome));
            if (Outcome != SessionOutcome.InProgress) return false;
            Resume(now);
            Reporting?.Invoke();
            Reporting = null;
            Outcome = outcome;
            DurationSeconds = Math.Max(0, now - startTime - pausedTotal);
            return true;
        }
    }
}
