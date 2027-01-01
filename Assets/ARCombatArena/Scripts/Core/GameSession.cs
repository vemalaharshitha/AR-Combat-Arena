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
        /// <summary>False for practice, which earns no XP and sets no record.</summary>
        public bool Ranked = true;
    }

    /// <summary>One play-through, from deployment to the results screen.</summary>
    public sealed class GameSession
    {
        private readonly double startTime;
        private double pausedTotal;
        private double? pausedAt;

        public GameModeDefinition Mode { get; }
        public CombatExperience Experience { get; }
        public SessionOutcome Outcome { get; private set; } = SessionOutcome.InProgress;
        public double DurationSeconds { get; private set; }

        /// <summary>How the fight went. Null when the session ended without one.</summary>
        public SessionReport Report { get; set; }

        public GameSession(GameModeDefinition mode, CombatExperience experience, double now)
        {
            Mode = mode != null ? mode : throw new ArgumentNullException(nameof(mode));
            Experience = experience;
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
            Outcome = outcome;
            DurationSeconds = Math.Max(0, now - startTime - pausedTotal);
            return true;
        }
    }
}
