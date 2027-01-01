using System;
using System.Collections.Generic;

namespace ARCombatArena.Combat
{
    /// <summary>Keeps the score of a match between sides. Side 0 is always the player's.</summary>
    public sealed class MatchScore
    {
        private readonly string[] names;
        private readonly float[] points;

        public int Target { get; }
        public int Sides => names.Length;
        /// <summary>The side that reached the target first, or that led when time ran out. -1 while the match is open.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>Time ran out with a shared lead: the next point wins.</summary>
        public bool SuddenDeath { get; private set; }

        public MatchScore(int target, params string[] sideNames)
        {
            if (target < 1) throw new ArgumentOutOfRangeException(nameof(target));
            if (sideNames == null || sideNames.Length < 2) throw new ArgumentException("A match needs two sides.", nameof(sideNames));
            Target = target;
            names = sideNames;
            points = new float[names.Length];
        }

        public string Name(int side) => names[side];
        public int Points(int side) => (int)points[side];

        public void Add(int side, float amount)
        {
            if (Winner >= 0 || !(amount > 0f)) return;
            points[side] += amount;
            if (points[side] >= Target || (SuddenDeath && Leader() == side)) Winner = side;
        }

        public void TimeUp()
        {
            if (Winner >= 0 || SuddenDeath) return;
            int leader = Leader();
            if (leader >= 0) Winner = leader;
            else SuddenDeath = true;
        }

        /// <summary>1 for the best side. Sides with equal points share a place.</summary>
        public int Place(int side)
        {
            int place = 1;
            for (int i = 0; i < points.Length; i++) if (Points(i) > Points(side)) place++;
            return place;
        }

        /// <summary>The best score of any side but the player's.</summary>
        public int BestRival()
        {
            int best = 0;
            for (int i = 1; i < points.Length; i++) best = Math.Max(best, Points(i));
            return best;
        }

        /// <summary>One line for each side, the best first.</summary>
        public string Standings()
        {
            var order = new List<int>();
            for (int i = 0; i < names.Length; i++) order.Add(i);
            order.Sort((a, b) => a == Winner ? -1 : b == Winner ? 1 : Points(b) != Points(a) ? Points(b).CompareTo(Points(a)) : a.CompareTo(b));
            return string.Join("\n", order.ConvertAll(i => $"{names[i]}  {Points(i)}"));
        }

        private int Leader()
        {
            int best = 0;
            bool shared = false;
            for (int i = 1; i < points.Length; i++)
            {
                if (Points(i) == Points(best)) shared = true;
                else if (Points(i) > Points(best)) { best = i; shared = false; }
            }
            return shared ? -1 : best;
        }
    }
}
