using System;
using System.Collections.Generic;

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
        public Difficulty lastDifficulty = Difficulty.Veteran;
        public GameModeId lastMode = GameModeId.SoloSurvival;
    }

    [Serializable]
    public sealed class PlayerProfile
    {
        public const string DefaultName = "Operator";
        public const int MaxNameLength = 16;
        public const int MissionReward = 500;

        public string displayName = DefaultName;
        public int totalXp;
        public int bestScore;
        public int sessionsPlayed;
        public double secondsPlayed;

        // Added later. A save without these fields keeps the values given here.
        /// <summary>Below zero in a save from before the shop: it then starts with one credit for each XP.</summary>
        public int credits = -1;
        public int wins, kills, shots, hits, bosses, matchWins, missionWins, flawless, eliteWins, arWins, foundryWins;
        public WeaponId primary = WeaponId.PulseRifle;
        public WeaponId secondary = WeaponId.Sidearm;
        public int finish;
        public List<WeaponId> weapons = new List<WeaponId>();
        public List<int> finishes = new List<int>();
        public List<string> achievements = new List<string>();
        public int drones, criticals, bestCombo;
        /// <summary>Reality Combat missions that were completed, and the best score in each.</summary>
        public List<string> missions = new List<string>();
        public List<MissionRecord> missionScores = new List<MissionRecord>();

        public int Level => Progression.Level(totalXp);
        public bool Owns(WeaponId id) => Arsenal.Find(id).Price == 0 || weapons.Contains(id);
        public bool OwnsFinish(int index) => Arsenal.Finishes[index].Price == 0 || finishes.Contains(index);

        /// <summary>Makes a loaded profile safe to use: no missing lists, and nothing equipped that is not owned.</summary>
        public void Repair()
        {
            if (credits < 0) credits = totalXp;
            weapons ??= new List<WeaponId>();
            finishes ??= new List<int>();
            achievements ??= new List<string>();
            missions ??= new List<string>();
            missionScores ??= new List<MissionRecord>();
            if (finish < 0 || finish >= Arsenal.Finishes.Length || !OwnsFinish(finish)) finish = 0;
            if (!Enum.IsDefined(typeof(WeaponId), primary) || !Owns(primary)) primary = WeaponId.PulseRifle;
            if (!Enum.IsDefined(typeof(WeaponId), secondary) || !Owns(secondary) || secondary == primary)
                secondary = primary == WeaponId.Sidearm ? WeaponId.PulseRifle : WeaponId.Sidearm;
        }

        public bool Buy(WeaponId id)
        {
            var weapon = Arsenal.Find(id);
            if (Owns(id) || Level < weapon.Level || credits < weapon.Price) return false;
            credits -= weapon.Price;
            weapons.Add(id);
            return true;
        }

        public bool BuyFinish(int index)
        {
            if (OwnsFinish(index) || credits < Arsenal.Finishes[index].Price) return false;
            credits -= Arsenal.Finishes[index].Price;
            finishes.Add(index);
            return true;
        }

        /// <summary>Puts a weapon in a slot. When the other slot already holds it, the two change places.</summary>
        public bool Equip(WeaponId id, bool first)
        {
            if (!Owns(id)) return false;
            if (first) { if (secondary == id) secondary = primary; primary = id; }
            else { if (primary == id) primary = secondary; secondary = id; }
            return true;
        }

        /// <summary>Adds a finished fight to the record. Practice earns nothing.</summary>
        public void RecordReport(GameSession session)
        {
            var report = session.Report;
            if (report == null || !report.Ranked || session.Outcome == SessionOutcome.Abandoned) return; // Leaving early earns nothing.
            int xpBefore = totalXp, creditsBefore = credits;
            report.IsBest = RecordScore(report.Score);
            credits += totalXp - xpBefore;
            kills += report.Kills;
            shots += report.Shots;
            hits += report.Hits;
            bosses += report.Bosses;
            if (session.Outcome == SessionOutcome.Completed)
            {
                wins++;
                if (report.Match) matchWins++;
                if (session.Mode.Id == GameModeId.SoloMissions) missionWins++;
                if (report.Untouched) flawless++;
                if (session.Difficulty == Difficulty.Elite) eliteWins++;
                if (session.Experience == CombatExperience.RealWorldAR) arWins++; else foundryWins++;
            }
            if (report.MissionId != null) RecordMission(report, session.Outcome == SessionOutcome.Completed);
            report.Unlocked = Achievements.Award(this);
            report.XpEarned = totalXp - xpBefore;
            report.CreditsEarned = credits - creditsBefore;
            report.LevelReached = Level > Progression.Level(xpBefore) ? Level : 0;
        }

        /// <summary>The reward is paid once for each mission, however often it is won.</summary>
        private void RecordMission(SessionReport report, bool won)
        {
            drones += report.Kills;
            criticals += report.CriticalHits;
            bestCombo = Math.Max(bestCombo, report.BestCombo);
            var record = missionScores.Find(m => m.id == report.MissionId);
            if (record == null) missionScores.Add(record = new MissionRecord { id = report.MissionId });
            report.MissionBest = report.Score > record.best;
            record.best = Math.Max(record.best, report.Score);
            if (!won || missions.Contains(report.MissionId)) return;
            missions.Add(report.MissionId);
            report.MissionReward = MissionReward;
            credits += MissionReward;
        }

        public int BestIn(string mission) => missionScores.Find(m => m.id == mission)?.best ?? 0;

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
    public sealed class MissionRecord
    {
        public string id;
        public int best;
    }

    [Serializable]
    public sealed class GameSettings
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.7f;
        public float sfxVolume = 1f;
        public float ambienceVolume = 0.8f;
        /// <summary>1 is the standard turning speed.</summary>
        public float mouseSensitivity = 1f;
        public float touchSensitivity = 1f;
        public bool invertLook;
        /// <summary>0 low, 1 medium, 2 high, 3 ultra. -1 until the game has chosen one for the device.</summary>
        public int quality = -1;
        /// <summary>0 means the size of the screen.</summary>
        public int resolutionWidth, resolutionHeight;
        public bool fullScreen = true;
        public bool haptics = true;
    }
}
