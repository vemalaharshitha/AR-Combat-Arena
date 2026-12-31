using System;

namespace ARCombatArena.Core
{
    /// <summary>One play-through, from deployment to the results screen.</summary>
    public sealed class GameSession
    {
        private readonly double startTime;

        public GameModeDefinition Mode { get; }
        public CombatExperience Experience { get; }
        public SessionOutcome Outcome { get; private set; } = SessionOutcome.InProgress;
        public double DurationSeconds { get; private set; }

        public GameSession(GameModeDefinition mode, CombatExperience experience, double now)
        {
            Mode = mode != null ? mode : throw new ArgumentNullException(nameof(mode));
            Experience = experience;
            startTime = now;
        }

        /// <summary>Records the first final outcome; later calls are ignored.</summary>
        public bool End(SessionOutcome outcome, double now)
        {
            if (outcome == SessionOutcome.InProgress) throw new ArgumentException("A session cannot end in progress.", nameof(outcome));
            if (Outcome != SessionOutcome.InProgress) return false;
            Outcome = outcome;
            DurationSeconds = Math.Max(0, now - startTime);
            return true;
        }
    }
}
