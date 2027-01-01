using System;
using System.Collections.Generic;
using System.Linq;

namespace ARCombatArena.Combat
{
    public enum WavePhase { Break, Fighting, Won }

    /// <summary>Counts robots through each wave of a <see cref="SurvivalConfig"/>. The caller spawns them and reports back.</summary>
    public sealed class WaveDirector
    {
        private readonly SurvivalConfig config;
        private readonly int[] left = new int[3];
        private readonly Queue<EnemyKind> order = new Queue<EnemyKind>(); // Used instead of the counts when a wave has a fixed order.
        private double breakEndsAt;
        private double nextSpawnAt;

        public int Number { get; private set; }
        public WavePlan Plan { get; private set; }
        public int Alive { get; private set; }
        public WavePhase Phase { get; private set; } = WavePhase.Break;
        public bool IsFinalWave => Number == config.waveCount;
        public int Remaining => Waiting + Alive;

        private int Waiting => order.Count + left[0] + left[1] + left[2];

        public event Action<int> Started;
        public event Action<int> Cleared;

        public WaveDirector(SurvivalConfig config, double now)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            breakEndsAt = now + config.breakSeconds;
        }

        public double BreakLeft(double now) => Phase == WavePhase.Break ? Math.Max(0, breakEndsAt - now) : 0;

        public void Tick(double now)
        {
            if (Phase == WavePhase.Fighting && config.Endless && Waiting == 0) Load();
            if (Phase != WavePhase.Break || now < breakEndsAt) return;
            Number++;
            Plan = config.PlanFor(Number);
            Load();
            nextSpawnAt = now;
            Phase = WavePhase.Fighting;
            Started?.Invoke(Number);
        }

        private void Load()
        {
            if (Plan.Order != null) { foreach (var kind in Plan.Order) order.Enqueue(kind); return; }
            left[(int)EnemyKind.Chaser] = Plan.Chasers;
            left[(int)EnemyKind.Shooter] = Plan.Shooters;
            left[(int)EnemyKind.Boss] = Plan.Bosses;
        }

        /// <summary>Adds robots to the running wave, such as the help a boss calls for.</summary>
        public void Reinforce(int chasers, int shooters)
        {
            if (Phase != WavePhase.Fighting) return;
            var plan = Plan;
            if (plan.Order != null)
            {
                var help = Enumerable.Repeat(EnemyKind.Scout, chasers).Concat(Enumerable.Repeat(EnemyKind.Assault, shooters)).ToArray();
                plan.Order = plan.Order.Concat(help).ToArray();
                Plan = plan;
                foreach (var kind in help) order.Enqueue(kind);
                return;
            }
            plan.Chasers += chasers;
            plan.Shooters += shooters;
            Plan = plan;
            left[(int)EnemyKind.Chaser] += chasers;
            left[(int)EnemyKind.Shooter] += shooters;
        }

        /// <summary>Whether a robot is due, and which kind. Nothing is counted until <see cref="Spawned"/>, so a blocked spawn is simply retried.</summary>
        public bool WantsSpawn(double now, out EnemyKind kind)
        {
            kind = EnemyKind.Chaser;
            if (Phase != WavePhase.Fighting || Waiting == 0 || Alive >= Plan.MaxActive || now < nextSpawnAt) return false;
            if (order.Count > 0) { kind = order.Peek(); return true; }
            int chasers = left[(int)EnemyKind.Chaser], shooters = left[(int)EnemyKind.Shooter], minions = chasers + shooters;
            // The boss arrives once half of its escort has been sent.
            if (left[(int)EnemyKind.Boss] > 0 && minions * 2 <= Plan.Chasers + Plan.Shooters) kind = EnemyKind.Boss;
            // Gunners are mixed in instead of all arriving at the end.
            else if (shooters > 0 && shooters * (Plan.Chasers + Plan.Shooters) >= Plan.Shooters * minions) kind = EnemyKind.Shooter;
            return true;
        }

        public void Spawned(EnemyKind kind, double now)
        {
            bool due = order.Count > 0 ? order.Peek() == kind : (int)kind < left.Length && left[(int)kind] > 0;
            if (!due) throw new InvalidOperationException($"No {kind} is due.");
            if (order.Count > 0) order.Dequeue(); else left[(int)kind]--;
            Alive++;
            nextSpawnAt = now + Plan.SpawnInterval;
        }

        /// <summary>The final wave is won only here, when nothing is alive and nothing is still waiting to appear.</summary>
        public void Destroyed(double now)
        {
            if (Phase != WavePhase.Fighting || Alive == 0) return;
            Alive--;
            if (Remaining > 0 || config.Endless) return;
            Phase = IsFinalWave ? WavePhase.Won : WavePhase.Break;
            breakEndsAt = now + config.breakSeconds;
            Cleared?.Invoke(Number);
        }
    }
}
