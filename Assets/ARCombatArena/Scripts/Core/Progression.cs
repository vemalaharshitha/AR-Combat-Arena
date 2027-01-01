using System;
using System.Collections.Generic;

namespace ARCombatArena.Core
{
    /// <summary>Turns experience into a level and a rank.</summary>
    public static class Progression
    {
        private static readonly (int level, string title)[] Ranks =
            { (1, "RECRUIT"), (3, "OPERATIVE"), (6, "SPECIALIST"), (10, "VANGUARD"), (15, "COMMANDER"), (20, "WARMASTER"), (30, "LEGEND") };

        /// <summary>The experience at which a level starts. Every level takes a little longer than the one before.</summary>
        public static int XpFor(int level) => 250 * level * (level - 1);

        public static int Level(int xp)
        {
            int level = 1;
            while (level < 99 && xp >= XpFor(level + 1)) level++;
            return level;
        }

        /// <summary>How much of the current level is done, from 0 to 1.</summary>
        public static float Share(int xp)
        {
            int level = Level(xp);
            return Math.Min(1f, (xp - XpFor(level)) / (float)(XpFor(level + 1) - XpFor(level)));
        }

        public static string Rank(int level)
        {
            string title = Ranks[0].title;
            foreach (var rank in Ranks) if (level >= rank.level) title = rank.title;
            return title;
        }
    }

    public sealed class Achievement
    {
        public string Id;
        public string Title;
        public string Text;
        public int Target;
        public int Reward;
        public Func<PlayerProfile, int> Count;
        public int Progress(PlayerProfile profile) => Math.Max(0, Math.Min(Target, Count(profile)));
        public bool Done(PlayerProfile profile) => Count(profile) >= Target;
    }

    public static class Achievements
    {
        // Ids are persisted in save files: never rename them.
        public static readonly Achievement[] All =
        {
            Make("first_win", "FIRST BLOOD", "Win a fight", 1, 200, p => p.wins),
            Make("kills_50", "SCRAP METAL", "Destroy 50 robots", 50, 300, p => p.kills),
            Make("kills_500", "FOUNDRY CLEANER", "Destroy 500 robots", 500, 1200, p => p.kills),
            Make("boss_1", "WARDEN DOWN", "Defeat a boss", 1, 400, p => p.bosses),
            Make("boss_10", "WARDEN HUNTER", "Defeat 10 bosses", 10, 1000, p => p.bosses),
            Make("match_1", "RIVALRY", "Win a match against AI operators", 1, 300, p => p.matchWins),
            Make("match_10", "UNDISPUTED", "Win 10 matches against AI operators", 10, 1000, p => p.matchWins),
            Make("missions_5", "FIELD AGENT", "Complete 5 missions", 5, 500, p => p.missionWins),
            Make("flawless", "UNTOUCHED", "Win without losing any health", 1, 600, p => p.flawless),
            Make("elite", "ELITE", "Win a fight on Elite", 1, 600, p => p.eliteWins),
            Make("level_10", "VANGUARD", "Reach level 10", 10, 800, p => Progression.Level(p.totalXp)),
            Make("both_worlds", "TWO WORLDS", "Win in Real-World AR and in the Foundry", 2, 400, p => (p.arWins > 0 ? 1 : 0) + (p.foundryWins > 0 ? 1 : 0)),
            Make("drones_50", "CLEAR SKIES", "Destroy 50 drones in Reality Combat", 50, 400, p => p.drones),
            Make("combo_5", "CHAIN REACTION", "Reach a combo of 5", 5, 400, p => p.bestCombo),
            Make("criticals_25", "EYE SURGEON", "Land 25 critical hits", 25, 500, p => p.criticals),
            Make("reality_6", "REALITY SECURED", "Complete all six Reality Combat missions", 6, 1500, p => p.missions.Count)
        };

        /// <summary>Unlocks everything that is newly earned and pays its reward.</summary>
        public static List<Achievement> Award(PlayerProfile profile)
        {
            var fresh = new List<Achievement>();
            foreach (var achievement in All)
            {
                if (profile.achievements.Contains(achievement.Id) || !achievement.Done(profile)) continue;
                profile.achievements.Add(achievement.Id);
                profile.credits += achievement.Reward;
                fresh.Add(achievement);
            }
            return fresh;
        }

        private static Achievement Make(string id, string title, string text, int target, int reward, Func<PlayerProfile, int> count) =>
            new Achievement { Id = id, Title = title, Text = text, Target = target, Reward = reward, Count = count };
    }
}
