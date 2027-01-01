using System;
using System.Collections.Generic;
using System.Linq;
using ARCombatArena.AR;
using ARCombatArena.Combat;
using ARCombatArena.Core;
using NUnit.Framework;
using UnityEngine;

namespace ARCombatArena.Tests
{
    public sealed class DroneRuleTests
    {
        private static SurvivalConfig[] Missions() => new[]
        {
            SurvivalConfig.DroneInvasion(), SurvivalConfig.Defence360(), SurvivalConfig.PrecisionChallenge(),
            SurvivalConfig.HeavyAssault(), SurvivalConfig.SurvivalProtocol(), SurvivalConfig.BossHunter()
        };

        [Test] public void Combo_GrowsWithQuickEliminations_IsCapped_AndEnds()
        {
            var combo = new ComboScore();
            Assert.AreEqual(1f, combo.Kill(10));
            Assert.AreEqual(1.25f, combo.Kill(12));
            Assert.AreEqual(1.5f, combo.Kill(14));
            Assert.AreEqual(3, combo.Count);
            Assert.AreEqual(0.5f, combo.Left(14 + ComboScore.Window / 2), 1e-4f);
            combo.Tick(14 + ComboScore.Window);
            Assert.AreEqual(3, combo.Count, "Exactly at the limit it still counts");
            Assert.AreEqual(1f, combo.Kill(14 + ComboScore.Window + 0.01), "Too late: a new combo begins");
            Assert.AreEqual(3, combo.Best);
            for (int i = 0; i < 40; i++) combo.Kill(21 + i * 0.1);
            Assert.AreEqual(ComboScore.MaxMultiplier, combo.Multiplier);
            Assert.AreEqual("DOUBLE COMBO", ComboScore.Title(2));
            Assert.AreEqual("TRIPLE COMBO", ComboScore.Title(3));
            Assert.AreEqual("EXTREME COMBO", ComboScore.Title(5));
            Assert.IsNull(ComboScore.Title(1));
            Assert.IsNull(ComboScore.Title(4));
        }

        [Test] public void Points_AreAsPromised()
        {
            var config = SurvivalConfig.DroneInvasion();
            Assert.AreEqual(100, config.StatsFor(EnemyKind.Scout, 1).score);
            Assert.AreEqual(150, config.StatsFor(EnemyKind.Assault, 1).score);
            Assert.AreEqual(300, config.StatsFor(EnemyKind.Heavy, 1).score);
            Assert.AreEqual(250, config.StatsFor(EnemyKind.Stealth, 1).score);
            Assert.AreEqual(1000, config.StatsFor(EnemyKind.Overseer, 1).score);
            Assert.AreEqual(50, DroneScore.Hit(HitQuality.Precise));
            Assert.AreEqual(100, DroneScore.Hit(HitQuality.Critical));
            Assert.AreEqual(0, DroneScore.Hit(HitQuality.Body));
            Assert.AreEqual(100, DroneScore.Time(1));
            Assert.AreEqual(0, DroneScore.Time(8));
            Assert.Greater(DroneScore.Time(3), DroneScore.Time(5));
        }

        [Test] public void Missions_AreSix_WithTheirOwnIds_AndEveryWaveHasEveryDroneItPromises()
        {
            var missions = Missions();
            CollectionAssert.AllItemsAreUnique(missions.Select(m => m.missionId));
            CollectionAssert.AreEqual(new[] { "invasion", "defence", "precision", "heavy", "survival", "boss" }, missions.Select(m => m.missionId), "Save files hold these ids");
            foreach (var mission in missions)
            {
                Assert.AreEqual(GameModeId.RealityCombat, mission.mode);
                Assert.AreEqual(mission.squads.Length, mission.waveCount);
                for (int wave = 1; wave <= mission.waveCount; wave++)
                {
                    var squad = mission.squads[wave - 1];
                    var plan = mission.PlanFor(wave);
                    Assert.AreEqual(squad.scouts, plan.Order.Count(k => k == EnemyKind.Scout));
                    Assert.AreEqual(squad.assaults, plan.Order.Count(k => k == EnemyKind.Assault));
                    Assert.AreEqual(squad.heavies, plan.Order.Count(k => k == EnemyKind.Heavy));
                    Assert.AreEqual(squad.stealths, plan.Order.Count(k => k == EnemyKind.Stealth));
                    Assert.AreEqual(squad.boss ? 1 : 0, plan.Order.Count(k => k == EnemyKind.Overseer));
                    Assert.That(plan.MaxActive, Is.InRange(1, 5));
                }
            }
        }

        [Test] public void Waves_SendTheDronesInOrder_AndHelpAfterThem()
        {
            var waves = new WaveDirector(SurvivalConfig.BossHunter(), 0);
            double now = 100;
            waves.Tick(now);
            Assert.IsTrue(waves.WantsSpawn(now, out var kind));
            Assert.AreEqual(EnemyKind.Overseer, kind);
            Assert.Throws<InvalidOperationException>(() => waves.Spawned(EnemyKind.Scout, now));
            waves.Spawned(kind, now);
            Assert.IsFalse(waves.WantsSpawn(now + 60, out _));
            waves.Reinforce(2, 1);
            var help = new List<EnemyKind>();
            for (now += 60; waves.WantsSpawn(now, out kind); now += 60) { help.Add(kind); waves.Spawned(kind, now); waves.Destroyed(now); }
            CollectionAssert.AreEqual(new[] { EnemyKind.Scout, EnemyKind.Scout, EnemyKind.Assault }, help);
            Assert.AreEqual(WavePhase.Fighting, waves.Phase, "The boss is still there");
            waves.Destroyed(now);
            Assert.AreEqual(WavePhase.Won, waves.Phase);
        }

        [Test] public void Arrivals_AreAllAround_NeverClose_AndAwayFromEachOther()
        {
            var random = new System.Random(4);
            var eye = new Vector3(3, 1.5f, -2);
            var quarters = new int[4];
            var last = new List<float>();
            for (int i = 0; i < 400; i++)
            {
                Assert.IsTrue(DroneSpawn.TryPick(eye, 0, 360, 2.6f, 1f, 2.1f, last, () => (float)random.NextDouble(), _ => true, out var spot));
                Assert.GreaterOrEqual(SafeSpawn.FlatDistance(eye, spot), DroneSpawn.MinFromPlayer - 1e-3f);
                Assert.That(spot.y, Is.InRange(1f, 2.1f));
                float bearing = DroneSpawn.Bearing(eye, spot);
                foreach (float other in last) Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(other, bearing)), 60f, "From another side than the two before");
                quarters[Mathf.FloorToInt(Mathf.Repeat(bearing + 45f, 360f) / 90f) % 4]++;
                last.Add(bearing);
                if (last.Count > 2) last.RemoveAt(0);
            }
            foreach (int count in quarters) Assert.Greater(count, 60, "Front, right, behind and left");
        }

        [Test] public void Arrivals_KeepToTheArc_AndNeverEnterSolidThings()
        {
            var random = new System.Random(4);
            var none = new float[0];
            for (int i = 0; i < 200; i++)
            {
                Assert.IsTrue(DroneSpawn.TryPick(Vector3.zero, 90, 200, 2.6f, 0, 1, none, () => (float)random.NextDouble(), p => p.z < 1f, out var spot));
                Assert.Less(spot.z, 1f);
                Assert.LessOrEqual(Mathf.Abs(Mathf.DeltaAngle(90, DroneSpawn.Bearing(Vector3.zero, spot))), 100.1f);
            }
            Assert.IsFalse(DroneSpawn.TryPick(Vector3.zero, 0, 360, 2.6f, 0, 1, none, () => (float)random.NextDouble(), _ => false, out _), "No free air: it waits");
        }

        [Test] public void SurfacesBlockTheAir_OnlyWhereTheyAre()
        {
            const float floor = -1.4f, radius = 0.3f;
            var wall = Quaternion.FromToRotation(Vector3.up, Vector3.back);
            bool Wall(Vector3 spot) => SurfaceRules.BlocksAir(new Vector3(0, 0, 4), wall, new Vector2(2, 1.5f), true, spot, radius, floor);
            Assert.IsTrue(Wall(new Vector3(0, 0, 3.8f)));
            Assert.IsFalse(Wall(new Vector3(0, 0, 3.4f)));
            Assert.IsFalse(Wall(new Vector3(3, 0, 4)), "Beside the wall");
            bool Level(float height, float y) => SurfaceRules.BlocksAir(new Vector3(0, floor + height, 2), Quaternion.identity, Vector2.one, false, new Vector3(0, floor + y, 2), radius, floor);
            Assert.IsTrue(Level(0, 0.2f), "In the floor");
            Assert.IsFalse(Level(0, 0.5f));
            Assert.IsTrue(Level(0.75f, 0.5f), "Under a table");
            Assert.IsTrue(Level(0.75f, 0.9f));
            Assert.IsFalse(Level(0.75f, 1.2f), "Above a table");
            Assert.IsTrue(Level(2.4f, 2.3f), "In the ceiling");
            Assert.IsFalse(Level(2.4f, 1.8f));
        }

        [Test] public void AChargeCanBeInterrupted_OnlyWhileItCharges()
        {
            var brain = new EnemyBrain(EnemyTuning.For(EnemyKind.Scout), 0);
            Assert.IsFalse(brain.Interrupt(0.1));
            double now = 0;
            while (brain.Act != EnemyAct.WindUp && now < 20) { now += 0.05; brain.Tick(now, 2f, true, 1f); }
            Assert.AreEqual(EnemyAct.WindUp, brain.Act);
            Assert.IsTrue(brain.Interrupt(now));
            Assert.AreEqual(EnemyAct.Recover, brain.Act);
        }

        [Test] public void MissionRewards_ArePaidOnce_AndRecordsStay()
        {
            var profile = new SaveData().profile;
            var mode = ScriptableObject.CreateInstance<GameModeDefinition>();
            SessionReport Play(SessionOutcome outcome, int score)
            {
                var session = new GameSession(mode, CombatExperience.RealWorldAR, 0);
                session.End(outcome, 90);
                session.Report = new SessionReport { MissionId = "heavy", Score = score, Kills = 7, CriticalHits = 2, BestCombo = 4 };
                profile.RecordReport(session);
                return session.Report;
            }
            Assert.AreEqual(0, Play(SessionOutcome.Defeated, 500).MissionReward, "A lost mission is not complete");
            int before = profile.credits;
            var won = Play(SessionOutcome.Completed, 2000);
            Assert.AreEqual(PlayerProfile.MissionReward, won.MissionReward);
            Assert.IsTrue(won.MissionBest);
            Assert.AreEqual(2000 / 10 + PlayerProfile.MissionReward + won.Unlocked.Sum(a => a.Reward), won.CreditsEarned);
            Assert.AreEqual(before + won.CreditsEarned, profile.credits);
            var again = Play(SessionOutcome.Completed, 1000);
            Assert.AreEqual(0, again.MissionReward, "Paid already");
            Assert.IsFalse(again.MissionBest);
            Assert.AreEqual(2000, profile.BestIn("heavy"));
            Assert.AreEqual(1, profile.missions.Count);
            Assert.AreEqual(21, profile.drones);
            Assert.AreEqual(6, profile.criticals);
            Assert.AreEqual(4, profile.bestCombo);
        }

        [Test] public void AnOldSaveFile_KeepsEverything_AndStartsTheNewCountersAtZero()
        {
            var old = JsonUtility.FromJson<SaveData>("{\"profile\":{\"displayName\":\"Ada\",\"credits\":1234,\"totalXp\":777,\"wins\":3}}");
            old.profile.Repair();
            Assert.AreEqual(1234, old.profile.credits);
            Assert.AreEqual(777, old.profile.totalXp);
            Assert.AreEqual(3, old.profile.wins);
            Assert.AreEqual(0, old.profile.drones);
            Assert.IsEmpty(old.profile.missions);
            Assert.AreEqual(0, old.profile.BestIn("boss"));
        }
    }
}
