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
        public string displayName = "Operator";
        public int totalXp;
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
