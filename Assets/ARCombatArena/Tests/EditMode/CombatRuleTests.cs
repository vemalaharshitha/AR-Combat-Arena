using System;
using System.Collections.Generic;
using ARCombatArena.Combat;
using NUnit.Framework;
using UnityEngine;

namespace ARCombatArena.Tests
{
    public sealed class CombatRuleTests
    {
        private static void Is(bool ok, string what) => Assert.IsTrue(ok, what);

        [Test] public void SafeSpawn_NeverCrowdsPlayerOrEnemies()
        {
            var rng = new System.Random(7);
            Func<float> random = () => (float)rng.NextDouble();
            var player = new Vector3(0.5f, 1.6f, 0f);
            int spawned = 0;
            for (int round = 0; round < 3000; round++)
            {
                var enemies = new List<Vector3>();
                for (int i = 0; i < 4; i++)
                {
                    if (!SafeSpawn.TryPick(Vector3.zero, 2.5f, player, enemies, random, null, out var p)) continue;
                    spawned++;
                    if (SafeSpawn.FlatDistance(p, player) < SafeSpawn.MinFromPlayer) Assert.Fail("Too close to the player");
                    if (SafeSpawn.FlatDistance(p, Vector3.zero) > 2.5001f) Assert.Fail("Outside the arena");
                    foreach (var other in enemies)
                        if (SafeSpawn.FlatDistance(p, other) < SafeSpawn.MinBetweenEnemies) Assert.Fail("Robots overlap");
                    enemies.Add(p);
                }
            }
            Assert.Greater(spawned, 11000);
            Assert.IsFalse(SafeSpawn.TryPick(Vector3.zero, 1f, Vector3.zero, new List<Vector3>(), random, null, out _), "No room around the player");
            Assert.IsFalse(SafeSpawn.TryPick(Vector3.zero, 3f, player, new List<Vector3>(), random, _ => false, out _), "Everything is blocked");
        }

        [Test] public void SafeSpawn_KeepsOutOfTheNextRoomAndFurniture_AndFindsTheOnlyFreePlace()
        {
            var rng = new System.Random(5);
            Func<float> random = () => (float)rng.NextDouble();
            var none = new List<Vector3>();
            var player = new Vector3(0, 1.5f, -1.5f);
            var wall = Quaternion.FromToRotation(Vector3.up, Vector3.back);
            Vector3 wallCentre = new Vector3(0, 1.4f, 1f), table = new Vector3(1.2f, 0.7f, 0f);
            bool Clear(Vector3 p) => !ARCombatArena.AR.SurfaceRules.Blocks(wallCentre, wall, new Vector2(3, 1), true, p)
                && !ARCombatArena.AR.SurfaceRules.Blocks(table, Quaternion.identity, new Vector2(0.5f, 0.5f), false, p)
                && !ARCombatArena.AR.SurfaceRules.Separates(wallCentre, wall, new Vector2(3, 1), Vector3.zero, p);
            int found = 0;
            for (int i = 0; i < 5000; i++)
            {
                if (!SafeSpawn.TryPick(Vector3.zero, 2.5f, player, none, random, Clear, out var p)) continue;
                found++;
                if (p.z > 0.6001f) Assert.Fail("Behind or inside the wall: " + p);
                if (Mathf.Abs(p.x - 1.2f) < 0.9f && Mathf.Abs(p.z) < 0.9f) Assert.Fail("Inside the table: " + p);
            }
            Assert.Greater(found, 4900);

            // Only one small place is free. A try may miss it, but the game tries again on every tick.
            var free = new Vector3(-1f, 0, 1.2f);
            int tries = 0;
            Vector3 spot;
            while (!SafeSpawn.TryPick(Vector3.zero, 2.5f, player, none, random, p => SafeSpawn.FlatDistance(p, free) < 0.3f, out spot)) Assert.Less(++tries, 60);
            Assert.Less(SafeSpawn.FlatDistance(spot, free), 0.3f);
        }

        [Test] public void Magazine_FireRateReloadAndReserve()
        {
            var m=new Magazine(3,4,0.2,1);
            Is(!m.TryReload(0),"full reload");
            Is(m.TryFire(0)&&!m.TryFire(.1)&&m.TryFire(.2)&&m.TryFire(.4),"rate");
            Is(!m.TryFire(1)&&m.Loaded==0,"empty");
            Is(m.TryReload(1)&&!m.TryFire(1.5),"reloading");
            Is(m.TryFire(2)&&m.Loaded==2&&m.Reserve==1,"reloaded");
            m.TryFire(3);
            m.TryFire(4);
            m.TryReload(4);
            m.Tick(5);
            Is(m.Loaded==1&&m.Reserve==0,"partial");
            m.TryFire(6);
            Is(!m.TryReload(6),"no reserve");
        }

        [Test] public void Vitals_ShieldDamageAndDeath()
        {
            var v=new Vitals(100,50,10,3);
            int died=0;
            v.Died+=()=>died++;
            v.Damage(70,0);
            Is(v.Shield==0&&v.Health==80,"overflow");
            v.Tick(2,1);
            Is(v.Shield==0,"delay");
            v.Tick(3,1);
            Is(v.Shield==10,"regen");
            v.Heal(999);
            Is(v.Health==100,"heal cap");
            Is(!v.Damage(-5,4)&&!v.Damage(float.NaN,4),"bad damage");
            v.Damage(500,5);
            Is(!v.Alive&&v.Health==0&&died==1,"dead");
            Is(!v.Damage(1,6)&&died==1,"dead once");
            v.Heal(10);
            v.Tick(99,1);
            Is(v.Health==0&&v.Shield==0,"stays dead");
        }

        [Test] public void Waves_SpawnEverything_AndWinOnlyWhenTheFinalWaveIsEmpty([Values(true, false)] bool brief)
        {
            var config = brief ? SurvivalConfig.RapidAssault() : SurvivalConfig.Full();
            Assert.AreEqual(brief ? 3 : 10, config.waveCount);
            double now = 0;
            var waves = new WaveDirector(config, now);
            Assert.IsFalse(waves.WantsSpawn(now, out _));
            for (int number = 1; number <= config.waveCount; number++)
            {
                now += config.breakSeconds;
                waves.Tick(now);
                Assert.AreEqual(number, waves.Number);
                var seen = new int[3];
                while (waves.Phase == WavePhase.Fighting)
                {
                    while (waves.WantsSpawn(now, out var kind))
                    {
                        waves.Spawned(kind, now);
                        seen[(int)kind]++;
                        Assert.IsFalse(waves.WantsSpawn(now + waves.Plan.SpawnInterval * 0.9, out _), "Spawns must be spaced out");
                        now += waves.Plan.SpawnInterval;
                    }
                    Assert.That(waves.Alive, NUnit.Framework.Is.InRange(1, Mathf.Min(5, config.maxActive)));
                    int before = waves.Remaining;
                    waves.Destroyed(now);
                    Assert.AreEqual(before == 1, waves.Phase != WavePhase.Fighting, "A wave ends exactly when nothing remains");
                }
                Assert.AreEqual(waves.Plan.Chasers, seen[0]);
                Assert.AreEqual(waves.Plan.Shooters, seen[1]);
                Assert.AreEqual(number == config.waveCount ? 1 : 0, seen[2], "The boss belongs to the final wave only");
                Assert.AreEqual(number < config.waveCount ? WavePhase.Break : WavePhase.Won, waves.Phase);
            }
            waves.Destroyed(now);
            waves.Tick(now + 1000);
            Assert.AreEqual(config.waveCount, waves.Number, "Nothing starts after victory");
            Assert.AreEqual(WavePhase.Won, waves.Phase);
        }

        [Test] public void Config_ChangesHealthPacingAndDifficulty()
        {
            var config = SurvivalConfig.Full();
            config.chaser.health = 100f;
            config.healthGrowthPerWave = 0.5f;
            Assert.AreEqual(100f, config.StatsFor(EnemyKind.Chaser, 1).health);
            Assert.AreEqual(200f, config.StatsFor(EnemyKind.Chaser, 3).health);
            Assert.AreEqual(config.boss.health, config.StatsFor(EnemyKind.Boss, 10).health);
            Assert.Less(config.PlanFor(5).SpawnInterval, config.PlanFor(1).SpawnInterval);
            config.maxActive = 99;
            Assert.LessOrEqual(config.PlanFor(10).MaxActive, 5);
            Assert.Throws<ArgumentOutOfRangeException>(() => config.PlanFor(11));
        }

        [Test] public void Chaser_WarnsBeforeAttacking_AndCanBeDodged()
        {
            var brain = new EnemyBrain(EnemyTuning.For(EnemyKind.Chaser), 0);
            Assert.IsFalse(brain.Tick(0.5, 0.5f, true, 1));
            Assert.AreEqual(EnemyAct.Appear, brain.Act);
            brain.Tick(0.8, 3f, true, 1);
            brain.Tick(0.9, 3f, true, 1);
            Assert.AreEqual(EnemyAct.Approach, brain.Act, "Has no cannons, so it must come closer");
            Assert.AreEqual(1f, brain.Advance(3f));
            brain.Tick(1, 1f, true, 1);
            Assert.AreEqual(EnemyAct.WindUp, brain.Act);
            Assert.AreEqual(0f, brain.Advance(1f));
            Assert.IsFalse(brain.Tick(1.5, 1f, true, 1));
            Assert.IsTrue(brain.Tick(1.7, 1f, true, 1), "The attack lands once");
            Assert.IsFalse(brain.Shooting);
            Assert.IsFalse(brain.Tick(1.8, 1f, true, 1));
            brain.Tick(2.2, 1f, true, 1);
            brain.Tick(3.2, 1f, true, 1);
            brain.Tick(3.3, 1f, true, 1);
            Assert.AreEqual(EnemyAct.WindUp, brain.Act);
            Assert.IsFalse(brain.Tick(4, 2f, true, 1), "Stepping back avoids the hit");
        }

        [Test] public void Shooter_NeedsClearView_ShootsAndStrafes()
        {
            var brain = new EnemyBrain(EnemyTuning.For(EnemyKind.Shooter), 0);
            brain.Tick(1, 3f, false, 1);
            brain.Tick(1.1, 3f, false, 1);
            Assert.AreEqual(EnemyAct.Approach, brain.Act);
            Assert.AreEqual(-1f, brain.Advance(0.5f), "Backs away from the player");
            brain.Tick(1.2, 3f, true, 1);
            Assert.IsTrue(brain.Tick(2.1, 3f, true, 1) && brain.Shooting);
            brain.Tick(2.5, 3f, true, 1);
            Assert.Greater(brain.Strafe, 0f);
            brain.Die(2.6);
            Assert.IsFalse(brain.Tick(9, 1f, true, 1));
            Assert.AreEqual(EnemyAct.Dead, brain.Act);
            Assert.AreEqual(0f, brain.Advance(0.5f));
        }

        [Test] public void Boss_ClawsUpClose_ShootsFromAfar_AndSpeedsUpWhenHurt()
        {
            var brain = new EnemyBrain(EnemyTuning.For(EnemyKind.Boss), 0);
            brain.Tick(1.65, 4f, true, 1);
            brain.Tick(1.7, 4f, true, 1);
            Assert.IsFalse(brain.Tick(2.4, 4f, true, 1));
            Assert.IsTrue(brain.Tick(2.8, 4f, true, 1) && brain.Shooting);
            brain.Tick(3.4, 1f, true, 0.4f);
            Assert.IsTrue(brain.Enraged);
            brain.Tick(4.3, 1f, true, 0.4f);
            brain.Tick(4.4, 1f, true, 0.4f);
            Assert.IsTrue(brain.Tick(5.05, 1f, true, 0.4f) && !brain.Shooting, "Shorter warning once enraged");
        }

        [Test] public void Missions_KeepSendingRobots_AndNeverWinByClearingThem()
        {
            var config = SurvivalConfig.HoldTheLine();
            var waves = new WaveDirector(config, 0);
            double now = config.breakSeconds;
            int sent = 0;
            for (int i = 0; i < 2000; i++, now += 0.1)
            {
                waves.Tick(now);
                if (waves.WantsSpawn(now, out var kind)) { waves.Spawned(kind, now); sent++; }
                if (waves.Alive > 0) waves.Destroyed(now);
                Assert.AreNotEqual(WavePhase.Won, waves.Phase);
            }
            Assert.Greater(sent, config.firstWaveEnemies * 3);
            Assert.AreEqual(1, waves.Number);
        }

        [Test] public void Boss_ClosesInBetweenShots_UntilItCanClaw([Values] bool phased)
        {
            var brain = new EnemyBrain(EnemyTuning.For(EnemyKind.Boss).As(phased ? EnemyRole.PhasedBoss : EnemyRole.Normal), 0);
            const double tick = 1 / 30.0;
            float distance = 4.5f;
            int shots = 0;
            bool clawed = false;
            for (double now = tick; now < 60 && !clawed; now += tick)
            {
                if (brain.Tick(now, distance, true, 1f)) { if (brain.Shooting) shots++; else clawed = true; }
                distance -= brain.Advance(distance) * 0.55f * (float)tick;
            }
            Is(shots > 0, "It shoots on the way");
            Is(clawed, "It reaches the player");
            Is(distance > 1f, "It does not walk into the player");
        }

        [Test] public void Boss_StartsAlone_AndHelpMustAlsoBeDefeated()
        {
            var config = SurvivalConfig.Warden();
            var waves = new WaveDirector(config, 0);
            double now = config.breakSeconds;
            waves.Tick(now);
            Assert.AreEqual(1, waves.Remaining);
            Assert.IsTrue(waves.WantsSpawn(now, out var first));
            Assert.AreEqual(EnemyKind.Boss, first);
            waves.Spawned(first, now);
            waves.Reinforce(1, 1);
            waves.Destroyed(now);
            Assert.AreEqual(WavePhase.Fighting, waves.Phase, "Its helpers are still on the way");
            for (int i = 0; i < 2; i++)
            {
                now += 10;
                Assert.IsTrue(waves.WantsSpawn(now, out var kind));
                waves.Spawned(kind, now);
                waves.Destroyed(now);
            }
            Assert.AreEqual(WavePhase.Won, waves.Phase);
        }

        [Test] public void PracticeRobots_MoveButNeverAttack([Values] EnemyKind kind)
        {
            var brain = new EnemyBrain(EnemyTuning.For(kind).As(EnemyRole.Passive), 0);
            bool moved = false;
            for (double now = 0; now < 60; now += 0.05)
            {
                Assert.IsFalse(brain.Tick(now, (float)(now % 5), true, 0.2f));
                Assert.IsTrue(brain.Act == EnemyAct.Appear || brain.Act == EnemyAct.Approach, "It attacked");
                moved |= brain.Strafe > 0f;
            }
            Assert.IsTrue(moved);
        }

        [Test] public void EverySound_HasItsOwnClip()
        {
            var clips = new HashSet<string>();
            foreach (CombatSound sound in Enum.GetValues(typeof(CombatSound)))
            {
                var entry = CombatSounds.Default(sound);
                Assert.IsTrue(clips.Add(entry.clip), entry.clip + " is used twice");
                Assert.Greater(entry.volume, 0f);
            }
            Assert.AreEqual(16, clips.Count);
        }

        [Test] public void Animations_MatchTheAct_AndNeverHideAWarning()
        {
            Assert.AreEqual("Move", RobotAnimation.StateFor(EnemyAct.Approach, true, false, false));
            Assert.AreEqual("Idle", RobotAnimation.StateFor(EnemyAct.Recover, false, false, false));
            Assert.AreEqual("Strike", RobotAnimation.StateFor(EnemyAct.Strike, false, true, false), "The gunner has one attack animation");
            Assert.AreEqual("StrikeShot", RobotAnimation.StateFor(EnemyAct.Strike, false, true, true));
            Assert.AreEqual("Strike", RobotAnimation.StateFor(EnemyAct.Strike, false, false, true));
            foreach (var act in new[] { EnemyAct.Appear, EnemyAct.WindUp, EnemyAct.Strike, EnemyAct.Dead })
                Assert.IsFalse(RobotAnimation.CanFlinch(act), act.ToString());
            Assert.AreEqual(2f, RobotAnimation.Speed(1f, 0.5f));
            Assert.AreEqual(1f, RobotAnimation.Speed(1f, 0f));
        }

        [Test] public void EdgeArrows_PointTheShortWayRound()
        {
            Assert.IsFalse(ScreenEdge.TryPlace(new Vector3(0.5f, 0.5f, 2), 2, out _, out _), "On screen");
            Assert.IsTrue(ScreenEdge.TryPlace(new Vector3(1.4f, 0.5f, 2), 2, out var right, out float angle));
            Assert.Greater(right.x, 0.5f);
            Assert.AreEqual(0f, angle, 0.1f);
            // Behind and to the right projects to the left half of the screen.
            Assert.IsTrue(ScreenEdge.TryPlace(new Vector3(0.2f, 0.5f, -2), 2, out var behind, out _));
            Assert.Greater(behind.x, 0.5f);
            Assert.IsTrue(ScreenEdge.TryPlace(new Vector3(0.5f, 0.5f, -2), 2, out var straight, out _));
            Assert.Greater(Mathf.Abs(straight.x - 0.5f), 0.1f, "Directly behind still needs a direction");
        }

        [Test] public void GeneratedCombatAssets_AreComplete()
        {
            const string root = "Assets/ARCombatArena/";
            var sounds = UnityEditor.AssetDatabase.LoadAssetAtPath<CombatSounds>(root + "Data/Combat/CombatSounds.asset");
            foreach (CombatSound sound in Enum.GetValues(typeof(CombatSound))) Assert.IsTrue(sounds.TryGet(sound, out _), sound + " has no clip");
            foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{root}Prefabs/Combat/{kind}.prefab");
                Assert.AreEqual(kind, prefab.GetComponent<Enemy>().Kind);
                Assert.IsNotEmpty(prefab.GetComponentsInChildren<Collider>());
                Assert.AreEqual(kind == EnemyKind.Chaser ? 0 : kind == EnemyKind.Rival ? 1 : 2, prefab.GetComponent<Enemy>().Muzzles.Count, "Twin cannons on gunner and boss");
                var glow = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>($"{root}Art/Materials/{(kind == EnemyKind.Rival ? "Stage" : "Robots")}/{kind}Glow.mat");
                Assert.IsTrue(glow.IsKeywordEnabled("_EMISSION"), glow.name + " does not glow");
                var clips = prefab.GetComponent<Animator>().runtimeAnimatorController.animationClips;
                foreach (var state in RobotAnimation.Required)
                {
                    var clip = Array.Find(clips, c => c.name == kind + "_" + state);
                    Assert.IsNotNull(clip, $"{kind} has no {state} animation");
                    Assert.AreEqual(state == "Idle" || state == "Move", clip.isLooping, clip.name);
                }
            }
            Assert.AreEqual(10, UnityEditor.AssetDatabase.LoadAssetAtPath<SurvivalConfig>(root + "Data/Combat/FullSurvival.asset").waveCount);
            Assert.AreEqual(3, UnityEditor.AssetDatabase.LoadAssetAtPath<SurvivalConfig>(root + "Data/Combat/RapidAssault.asset").waveCount);
        }
    }
}
