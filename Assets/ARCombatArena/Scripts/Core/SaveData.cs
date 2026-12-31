using System;

namespace ARCombatArena.Core
{
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public PlayerProfile profile = new PlayerProfile();
        public GameSettings settings = new GameSettings();
        public CombatExperience lastExperience = CombatExperience.RealWorldAR;
        public GameModeId lastMode = GameModeId.SoloSurvival;
    }

    [Serializable]
    public sealed class PlayerProfile
    {
        public const string DefaultName = "Operator";
        public const int MaxNameLength = 16;

        public string displayName = DefaultName;
        public int totalXp;
        public int bestScore;
        public int sessionsPlayed;
        public double secondsPlayed;

        /// <summary>Trims the name; an empty one becomes the default. '<' and '>' would be read as text formatting.</summary>
        public void Rename(string value)
        {
            string clean = (value ?? "").Replace("<", "").Replace(">", "").Trim();
            if (clean.Length > MaxNameLength) clean = clean.Substring(0, MaxNameLength).TrimEnd();
            displayName = clean.Length == 0 ? DefaultName : clean;
        }

        /// <returns>True when this beats the previous best score.</returns>
        public bool RecordScore(int score)
        {
            if (score <= 0) return false;
            totalXp += score / 10;
            if (score <= bestScore) return false;
            bestScore = score;
            return true;
        }

        public void RecordSession(double seconds)
        {
            sessionsPlayed++;
            secondsPlayed += Math.Max(0, seconds);
        }
    }

    [Serializable]
    public sealed class GameSettings
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 1f;
        public bool haptics = true;
    }
}
