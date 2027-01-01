using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>How well a shot was placed.</summary>
    public enum HitQuality { Body, Precise, Critical }

    /// <summary>One wave of flying robots, or the squad that keeps coming in a timed mission.</summary>
    [Serializable]
    public struct DroneWave
    {
        [Min(0)] public int scouts, assaults, heavies, stealths;
        public bool boss;

        public DroneWave(int scouts, int assaults = 0, int heavies = 0, int stealths = 0, bool boss = false)
        {
            this.scouts = scouts;
            this.assaults = assaults;
            this.heavies = heavies;
            this.stealths = stealths;
            this.boss = boss;
        }

        /// <summary>The boss first, then the others mixed evenly, so no kind waits until the end.</summary>
        public EnemyKind[] Order()
        {
            var order = new List<(float at, EnemyKind kind)>();
            void Spread(EnemyKind kind, int count) { for (int i = 0; i < count; i++) order.Add(((i + 0.5f) / count, kind)); }
            Spread(EnemyKind.Scout, scouts);
            Spread(EnemyKind.Assault, assaults);
            Spread(EnemyKind.Heavy, heavies);
            Spread(EnemyKind.Stealth, stealths);
            order.Sort((a, b) => a.at != b.at ? a.at.CompareTo(b.at) : a.kind.CompareTo(b.kind));
            if (boss) order.Insert(0, (0, EnemyKind.Overseer));
            return order.ConvertAll(o => o.kind).ToArray();
        }
    }

    /// <summary>Counts eliminations that follow each other quickly. It uses the clock of the fight, so a pause does not end a combo.</summary>
    public sealed class ComboScore
    {
        public const double Window = 6.0;
        public const float MaxMultiplier = 3f;
        private const float PerKill = 0.25f;

        private double lastKill = double.MinValue;

        public int Count { get; private set; }
        public int Best { get; private set; }
        public float Multiplier => For(Count);

        public static float For(int count) => Mathf.Min(MaxMultiplier, 1f + PerKill * Mathf.Max(0, count - 1));

        /// <returns>The multiplier for this elimination.</returns>
        public float Kill(double now)
        {
            Tick(now);
            Count++;
            lastKill = now;
            Best = Math.Max(Best, Count);
            return Multiplier;
        }

        public void Tick(double now) { if (Count > 0 && now - lastKill > Window) Count = 0; }

        /// <summary>From 1 just after an elimination to 0 when the combo ends.</summary>
        public float Left(double now) => Count == 0 ? 0f : Mathf.Clamp01((float)(1.0 - (now - lastKill) / Window));

        /// <summary>The announcement for reaching this count, or null.</summary>
        public static string Title(int count)
        {
            switch (count)
            {
                case 2: return "DOUBLE COMBO";
                case 3: return "TRIPLE COMBO";
                case 5: return "EXTREME COMBO";
                case 9: return "MAXIMUM COMBO";
                default: return null;
            }
        }
    }

    public static class DroneScore
    {
        public const int Precise = 50, Critical = 100, UntouchedWave = 300;
        private const int FastBonus = 100;
        private const float FastSeconds = 2f, SlowSeconds = 7f;

        /// <summary>Bonus for destroying a drone soon after it arrived.</summary>
        public static int Time(double secondsAlive) =>
            Mathf.RoundToInt(FastBonus * Mathf.InverseLerp(SlowSeconds, FastSeconds, (float)secondsAlive) / 5f) * 5;

        public static int Hit(HitQuality quality) => quality == HitQuality.Critical ? Critical : quality == HitQuality.Precise ? Precise : 0;
    }

    /// <summary>Chooses where a flying robot arrives: around the player, away from the others, never close and never inside something.</summary>
    public static class DroneSpawn
    {
        public const float MinFromPlayer = 1.6f;
        private const int Attempts = 36;

        /// <param name="arc">How much of the circle around the player is used, in degrees, centred on <paramref name="facing"/>.</param>
        /// <param name="taken">Bearings of other drones and of the latest arrivals.</param>
        /// <param name="random">Returns values from 0 to 1.</param>
        public static bool TryPick(Vector3 eye, float facing, float arc, float range, float lowest, float highest, IReadOnlyList<float> taken,
            Func<float> random, Func<Vector3, bool> isClear, out Vector3 position)
        {
            position = default;
            float best = -1f;
            for (int i = 0; i < Attempts; i++)
            {
                float bearing = facing + (random() - 0.5f) * arc;
                // Small rooms have no space at the full range, so later attempts come closer.
                float reach = Mathf.Lerp(range, MinFromPlayer, i / (Attempts - 1f) * random());
                float height = Mathf.Lerp(lowest, highest, random());
                Vector3 spot = eye + Quaternion.Euler(0, bearing, 0) * Vector3.forward * reach;
                spot.y = height;
                if (!isClear(spot)) continue;
                float gap = 180f;
                foreach (float other in taken) gap = Mathf.Min(gap, Mathf.Abs(Mathf.DeltaAngle(other, bearing)));
                if (gap <= best) continue;
                best = gap;
                position = spot;
            }
            return best >= 0f;
        }

        public static float Bearing(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
    }
}
