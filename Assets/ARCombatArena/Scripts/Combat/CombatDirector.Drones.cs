using System;
using System.Collections.Generic;
using ARCombatArena.Core;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>Reality Combat: flying robots all around the player, target lock, combos and missions.</summary>
    public sealed partial class CombatDirector
    {
        private const float LockDegrees = 11f, KeepLockDegrees = 16f, LockSeconds = 0.35f;
        private const float LockedAssist = 0.09f;
        private const float ArcReach = 2f;
        private const float SlowBolt = 3.2f;

        private static readonly WeaponId[] FieldKit = { WeaponId.PulseRifle, WeaponId.Longshot, WeaponId.Breacher, WeaponId.ArcCaster };

        private readonly List<float> bearings = new List<float>();
        private readonly Queue<float> arrivals = new Queue<float>();
        private readonly List<(double at, Enemy from, int shots)> volleys = new List<(double, Enemy, int)>();
        private float lockTime;
        private bool waveHurt;

        public bool Drones => Config != null && Config.Drones;
        public ComboScore Combo { get; private set; } = new ComboScore();
        /// <summary>The flying robot nearest to the crosshair that the player can see.</summary>
        public Enemy Target { get; private set; }
        /// <summary>From 0 to 1. A full lock makes near misses count.</summary>
        public float Lock => Target == null ? 0f : Mathf.Clamp01(lockTime / LockSeconds);
        public bool Locked => Lock >= 1f;
        public int PreciseHits { get; private set; }
        public int CriticalHits { get; private set; }
        public int WavesCleared { get; private set; }

        /// <summary>Points that were just earned, and what for.</summary>
        public event Action<int, string> Scored;
        public event Action<HitQuality> HitPlaced;

        private void BeginDrones()
        {
            Combo = new ComboScore();
            Target = null;
            lockTime = 0f;
            PreciseHits = CriticalHits = WavesCleared = 0;
            waveHurt = false;
            arrivals.Clear();
            volleys.Clear();
        }

        private void TickDrones(float deltaTime)
        {
            if (!Drones) return;
            Combo.Tick(Clock);
            FindTarget(deltaTime);
            for (int i = volleys.Count - 1; i >= 0; i--)
            {
                if (!volleys[i].from.Alive) { volleys.RemoveAt(i); continue; }
                if (Clock < volleys[i].at) continue;
                Volley(volleys[i].from, volleys[i].shots);
                volleys.RemoveAt(i);
            }
        }

        private void FindTarget(float deltaTime)
        {
            var eye = space.Viewer.transform;
            Enemy best = null;
            float nearest = float.MaxValue;
            foreach (var enemy in active)
            {
                if (!enemy.Alive || enemy.Cloaked || enemy.Brain.Act == EnemyAct.Appear) continue;
                float angle = Vector3.Angle(eye.forward, enemy.Chest - eye.position);
                // The current target keeps its lock a little longer, or two close drones would fight over it.
                if (angle > (enemy == Target ? KeepLockDegrees : LockDegrees)) continue;
                float rank = enemy == Target ? angle - 3f : angle;
                if (rank >= nearest || !enemy.Sees(eye.position)) continue;
                nearest = rank;
                best = enemy;
            }
            if (best != Target) { Target = best; lockTime = 0f; }
            if (Target == null) return;
            bool before = Locked;
            lockTime += deltaTime;
            if (Locked && !before) sounds.Play(CombatSound.TargetLock);
        }

        private void TrySpawnDrone(EnemyKind kind)
        {
            var eye = space.Viewer.transform;
            var flight = Array.Find(enemyPrefabs, p => p.Kind == kind).Flight;
            bearings.Clear();
            foreach (var other in active) if (other.Alive) bearings.Add(DroneSpawn.Bearing(eye.position, other.transform.position));
            bearings.AddRange(arrivals);
            float floor = space.Arena.position.y, facing = eye.eulerAngles.y, arc = Config.spawnArc;
            // The hunted boss arrives behind the player: it has to be found.
            if (kind == EnemyKind.Overseer) { facing += 180f; arc = 150f; }
            float low = Mathf.Max(floor + flight.Radius + 0.4f, eye.position.y + flight.Lowest), high = Mathf.Max(low, eye.position.y + flight.Highest);
            if (!DroneSpawn.TryPick(eye.position, facing, arc, flight.Range + 0.4f, low, high, bearings, () => UnityEngine.Random.value, p => fightSpace.IsClearAir(p, flight.Radius), out var spot)) return;

            var drone = Take(kind);
            drone.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(eye.position - spot));
            var stats = Config.StatsFor(kind, Waves.Number).At(Difficulty);
            drone.Begin(stats, Clock, UnityEngine.Random.value > 0.5f, kind == EnemyKind.Overseer ? EnemyRole.PhasedBoss : EnemyRole.Normal);
            drone.TakeOff(eye.position, Clock);
            active.Add(drone);
            arrivals.Enqueue(DroneSpawn.Bearing(eye.position, spot));
            while (arrivals.Count > 2) arrivals.Dequeue();
            Waves.Spawned(kind, Clock);
            sounds.Play(CombatSound.RobotAppears, drone.Chest);
            if (kind == EnemyKind.Overseer) Announced?.Invoke("OVERSEER INBOUND", "Turn around and find it.");
        }

        /// <summary>Bonus for a well-placed shot. Called once for each shot that hit, whatever it was fired from.</summary>
        private void Reward(HitQuality quality)
        {
            HitPlaced?.Invoke(quality);
            if (quality == HitQuality.Body) return;
            PreciseHits++;
            if (quality == HitQuality.Critical)
            {
                CriticalHits++;
                sounds.Play(CombatSound.CriticalHit);
            }
            Earn(DroneScore.Hit(quality), quality == HitQuality.Critical ? "CRITICAL" : "PRECISION");
            if (Config.goal != FightGoal.Precision || State != FightState.Fighting) return;
            GoalsDone = Mathf.Min(PreciseHits, Config.goalCount);
            if (GoalsDone >= Config.goalCount) Win("MISSION COMPLETE", $"{Progress()} precision hits.");
        }

        private void Earn(int points, string what)
        {
            if (points <= 0) return;
            int before = Score;
            AddScore(points);
            Scored?.Invoke(Score - before, what);
        }

        private void OnDroneDestroyed(Enemy drone)
        {
            float multiplier = Combo.Kill(Clock);
            Earn(Mathf.RoundToInt(drone.Stats.score * multiplier), multiplier > 1f ? $"{drone.Title} x{multiplier:0.##}" : drone.Title);
            Earn(DroneScore.Time(Clock - drone.ArrivedAt), "FAST");
            if (ComboScore.Title(Combo.Count) != null) sounds.Play(CombatSound.ComboUp);
        }

        private void OnDroneWaveCleared()
        {
            WavesCleared++;
            if (!waveHurt) Earn(DroneScore.UntouchedWave, "NO DAMAGE");
            waveHurt = false;
        }

        // ---- Attacks ----

        private void DroneAttack(Enemy drone)
        {
            switch (drone.Kind)
            {
                case EnemyKind.Overseer:
                    Volley(drone, BossPhase >= 2 ? 5 : 2);
                    if (BossPhase >= 3) volleys.Add((Clock + 0.45, drone, 3));
                    break;
                case EnemyKind.Assault:
                    Volley(drone, 2);
                    volleys.Add((Clock + 0.25, drone, 2));
                    break;
                default: Volley(drone, 2); break;
            }
        }

        /// <summary>Bolts side by side: the middle ones are aimed at the player, and the outermost pass beside them.</summary>
        private void Volley(Enemy drone, int shots)
        {
            if (State != FightState.Fighting) return;
            sounds.Play(CombatSound.RobotShot, drone.Chest);
            Vector3 target = space.Viewer.transform.position;
            Vector3 side = Vector3.Cross(Vector3.up, target - drone.Chest).normalized;
            for (int i = 0; i < shots; i++)
            {
                float offset = shots <= 2 ? 0f : (i - (shots - 1) * 0.5f) * 0.26f;
                var bolt = spareBolts.Count > 0 ? spareBolts.Pop() : Instantiate(boltPrefab, transform);
                bolt.Launch(drone.Muzzles[i % drone.Muzzles.Count].position, target + side * offset, drone.Stats.damage / 2f, drone.Side,
                    drone.Kind == EnemyKind.Heavy ? SlowBolt : Bolt.Speed);
                bolts.Add(bolt);
            }
        }

        /// <summary>The Arc Caster's charge jumps on to the nearest other robot.</summary>
        private void Chain(Enemy from)
        {
            if (WeaponStats.chain <= 0f) return;
            Enemy next = null;
            float nearest = ArcReach;
            foreach (var other in active)
            {
                if (other == from || !other.Alive || other.Side == 0) continue;
                float gap = Vector3.Distance(other.Chest, from.Chest);
                if (gap < nearest) { nearest = gap; next = other; }
            }
            if (next == null) return;
            effects.Jump(from.Chest, next.Chest);
            bool destroyed = next.Hit(WeaponStats.damage * WeaponStats.chain * next.ArmourOnly, next.Chest, Vector3.up, Clock);
            if (next.IsBoss && !destroyed) CheckBossPhase(next);
            if (destroyed) OnDestroyed(next);
        }
    }
}
