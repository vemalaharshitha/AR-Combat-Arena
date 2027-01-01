using System;
using System.Collections;
using System.Linq;
using ARCombatArena.AR;
using ARCombatArena.Combat;
using ARCombatArena.Core;
using ARCombatArena.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ARCombatArena.Tests
{
    /// <summary>Plays every boss, mission and drill in both battlefields, with a bot that uses the player's own controls.</summary>
    public sealed class SoloModeTests
    {
        private const float Tick = 1f / 30f;
        private CombatDirector director;
        private CombatHud hud;
        private Walker walker;
        private Objective aimedAt;

        [SetUp] public void Reset() => Repeatable.Start(11);

        [UnityTearDown] public IEnumerator TearDown()
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Time.timeScale = 1f;
            Repeatable.Stop();
            SceneManager.LoadScene(nameof(SceneId.Results));
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitFor(Func<bool> condition, float seconds, string what)
        {
            float limit = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, limit, "Timed out: " + what);
                yield return null;
            }
        }

        private IEnumerator Open(GameModeId mode, CombatExperience place)
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Assert.IsTrue(GameRoot.Instance.Game.StartSession(mode, place));
            string scene = place == CombatExperience.Foundry ? nameof(SceneId.Foundry) : nameof(SceneId.ARCombat);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == scene && !GameRoot.Instance.Scenes.IsTransitioning, 20, scene);
            director = Object.FindFirstObjectByType<CombatDirector>();
            hud = Object.FindFirstObjectByType<CombatHud>();
            if (place == CombatExperience.RealWorldAR)
            {
                var session = Object.FindFirstObjectByType<ArSessionController>();
                yield return WaitFor(() => session.Phase == ArPhase.Unsupported, 5, "unsupported");
                yield return null;
                Object.FindFirstObjectByType<ArHud>().Action.onClick.Invoke();
            }
            yield return WaitFor(() => hud.BriefingVisible, 5, "briefing");
            walker = new Walker(director, Tick);
            aimedAt = null;
            Repeatable.Seed(11);
        }

        private void Choose(string name)
        {
            var button = hud.VariantButtons.Single(b => b.gameObject.activeInHierarchy && b.GetComponentInChildren<TMP_Text>().text == name.ToUpperInvariant());
            button.onClick.Invoke();
            Assert.AreEqual(FightState.Fighting, director.State);
            Assert.AreEqual(name, director.Config.displayName);
        }

        private void Aim(bool objectivesFirst)
        {
            var eye = director.Space.Viewer.transform;
            Vector3? target = null;
            // It stays with one objective, rather than turning around whenever another one is nearer.
            if (aimedAt == null || !director.Objectives.Contains(aimedAt)) aimedAt = director.Objectives.OrderBy(o => Vector3.Distance(eye.position, o.Centre)).FirstOrDefault();
            var goal = aimedAt;
            var enemy = director.Enemies.Where(e => e.Alive).OrderBy(e => Vector3.Distance(eye.position, e.Chest)).FirstOrDefault();
            if (objectivesFirst && goal != null)
            {
                target = goal.Centre;
                if (!walker.Sees(walker.Floor, goal))
                {
                    // Around the pillar or crate on foot, as a player would.
                    if (!walker.Walking) Assert.IsTrue(walker.Plan(spot => walker.Sees(spot, goal)), "An objective cannot be seen from anywhere the player can walk");
                    walker.Step();
                }
                else walker.Stop();
            }
            else if (enemy != null) target = enemy.CoreOpen ? enemy.Core : enemy.Chest;
            director.Triggered = target.HasValue && !(objectivesFirst && goal != null && goal.Kind == ObjectiveKind.Core);
            if (target.HasValue) eye.rotation = Quaternion.LookRotation(target.Value - eye.position);
        }

        private IEnumerator Fight(Func<bool> objectivesFirst, string picture = null, Func<bool> pictureWhen = null, float limitSeconds = 600)
        {
            bool pictured = picture == null;
            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 8 && director.State == FightState.Fighting; i++)
                {
                    Aim(objectivesFirst());
                    director.Step(Tick);
                    Assert.LessOrEqual(director.Enemies.Count(e => e.Alive), 5);
                    foreach (var enemy in director.Enemies)
                        Assert.LessOrEqual(SafeSpawn.FlatDistance(enemy.transform.position, director.Space.Arena.position), director.Radius + 0.05f, "A robot left the arena");
                    if (!pictured && pictureWhen()) break;
                }
                Assert.Less(director.Clock, limitSeconds, "The fight never ended");
                yield return null;
                if (pictured || !pictureWhen()) continue;
                pictured = true;
                yield return Snapshot.Take(picture);
            }
            Assert.IsTrue(pictured, picture + " was never seen");
        }

        private IEnumerator Results(SessionOutcome outcome, string label)
        {
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results), 20, "results");
            var session = GameRoot.Instance.Game.Session;
            Assert.AreEqual(outcome, session.Outcome);
            Assert.AreEqual(label, session.Report.ProgressLabel);
            yield return null;
            Assert.IsTrue(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text == label), "The results show " + label);
            Debug.Log($"[Playtest] {session.Experience} {session.Report.Variant}: {outcome}, {label} {session.Report.Progress}, score {session.Report.Score}, kills {session.Report.Kills}, {session.Report.Seconds:F0}s");
        }

        [UnityTest] public IEnumerator EveryFight_HasOneButton([Values] CombatExperience place)
        {
            int offered = 0;
            foreach (var mode in GameRoot.Instance.Modes.Modes.Where(m => m.IsSelectable).ToArray())
            {
                yield return Open(mode.Id, place);
                var names = hud.VariantButtons.Where(b => b.gameObject.activeInHierarchy).Select(b => b.GetComponentInChildren<TMP_Text>().text).ToArray();
                CollectionAssert.AreEqual(director.Variants.Where(v => v.mode == mode.Id).Select(v => v.displayName.ToUpperInvariant()), names);
                Assert.IsNotEmpty(names, mode.Id + " must be playable");
                offered += names.Length;
                if (mode.Id == GameModeId.SoloMissions) yield return Snapshot.Take("Missions_" + place);
            }
            Assert.AreEqual(15, offered);
        }

        [UnityTest] public IEnumerator Boss_HasThreePhases_AndItsCoreHurtsMost([Values] CombatExperience place)
        {
            yield return Open(GameModeId.BossBattles, place);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "The Warden"));
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            int phases = 0, helpers = 0;
            bool opened = false;
            director.Announced += (title, _) => { if (title.StartsWith("PHASE")) phases++; };
            yield return Fight(() => { helpers = Mathf.Max(helpers, director.Enemies.Count(e => e.Kind != EnemyKind.Boss)); return false; }, "Boss_Core_" + place, () =>
            {
                var boss = director.Enemies.FirstOrDefault(e => e.Kind == EnemyKind.Boss);
                if (boss == null || !boss.CoreOpen) return false;
                opened = true;
                var eye = director.Space.Viewer.transform;
                Physics.SyncTransforms();
                Assert.IsTrue(Physics.Raycast(eye.position, boss.Core - eye.position, out var hit, 30f) && hit.collider.GetComponentInParent<Enemy>() != null);
                return boss.DamageShare(hit.collider) > 1f;
            });
            Assert.IsTrue(opened);
            Assert.AreEqual(FightState.Won, director.State);
            Assert.AreEqual(2, phases, "Two changes lead through three phases");
            Assert.AreEqual(3, director.BossPhase);
            Assert.Greater(helpers, 0, "It calls for help");
            Assert.AreEqual(1 + 2 * config.robotsPerBossPhase, director.Kills);
            yield return Results(SessionOutcome.Completed, "Boss phase");
        }

        // A boss once stood behind a barrier for a whole fight, never attacked, and so never opened its core.
        [UnityTest] public IEnumerator NoRobotGetsStuckBehindCover([Values(EnemyKind.Chaser, EnemyKind.Shooter, EnemyKind.Boss)] EnemyKind kind, [Values] CombatExperience place)
        {
            yield return Open(GameModeId.SoloSurvival, place);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "Full Survival"));
            config.player.health = 100000f;
            config.waveCount = config.firstWaveEnemies = config.shootersFromWave = 1;
            config.shooterShare = kind == EnemyKind.Shooter ? 1f : 0f;
            Assert.IsTrue(director.Begin(config));
            Enemy robot = null;
            for (int i = 0; i < 3000 && robot == null; i++)
            {
                if (kind == EnemyKind.Boss) Aim(false); // It comes once the rest of its wave is gone.
                director.Step(Tick);
                robot = director.Enemies.FirstOrDefault(e => e.Alive && e.Kind == kind);
            }
            director.Triggered = false;
            for (int i = 0; i < 90; i++) director.Step(Tick);
            Assert.IsNotNull(robot);
            var centre = director.Space.Arena.position;
            var eye = director.Space.Viewer.transform;
            int tried = 0;
            // The player stands still on one side; the robot starts from every open place around the arena.
            for (int angle = 0; angle < 360; angle += 30)
            {
                var start = centre + Quaternion.Euler(0, angle, 0) * Vector3.forward * (director.Radius * 0.92f);
                if (!director.Space.IsClear(start) || SafeSpawn.FlatDistance(start, eye.position) < 2f) continue;
                robot.transform.position = start;
                tried++;
                bool attacked = false;
                void Saw(EnemyAct act) => attacked |= act == EnemyAct.Strike;
                robot.Brain.ActChanged += Saw;
                float began = (float)director.Clock;
                while (!attacked && director.Clock - began < 25f) director.Step(Tick);
                robot.Brain.ActChanged -= Saw;
                Assert.IsTrue(attacked, $"{kind} from {angle} degrees never attacked; it is at {robot.transform.position - centre}");
                yield return null;
            }
            Assert.Greater(tried, 3);
        }

        // Thirty cores one after the other, wherever the game puts them: each must be findable, reachable and really scannable.
        [UnityTest] public IEnumerator EveryCore_CanBeSeen_Reached_AndScanned([Values] CombatExperience place)
        {
            yield return Open(GameModeId.SoloMissions, place);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "Data Recovery"));
            config.player.health = 1000000f;
            config.goalCount = 30;
            config.goalSeconds = 0f;
            Assert.IsTrue(director.Begin(config));
            var eye = director.Space.Viewer.transform;
            for (int done = 0; done < config.goalCount; done++)
            {
                for (int i = 0; i < 600 && director.Objectives.Count == 0; i++) director.Step(Tick);
                Assert.AreEqual(1, director.Objectives.Count, "A core appears");
                var core = director.Objectives[0];
                string where = $"Core {done + 1} at {core.transform.position - director.Space.Arena.position}";
                Assert.AreEqual(director.Space.Arena.position.y, core.transform.position.y, 0.01f, where + " stands on the floor");
                Assert.LessOrEqual(SafeSpawn.FlatDistance(core.transform.position, director.Space.Arena.position), director.Radius + 0.01f, where + " is inside the arena");
                Assert.IsTrue(core.GetComponentsInChildren<Renderer>().Any(r => r.enabled && r.gameObject.activeInHierarchy), where + " is drawn");
                Assert.IsTrue(walker.Plan(spot => SafeSpawn.FlatDistance(spot, core.transform.position) < Objective.TouchDistance), where + " can be reached on foot");
                Assert.IsTrue(walker.Plan(spot => walker.Sees(spot, core)), where + " can be seen from somewhere");
                for (int i = 0; i < 1500 && director.GoalsDone == done; i++)
                {
                    walker.Step();
                    eye.rotation = Quaternion.LookRotation(core.Centre - eye.position);
                    director.Step(Tick);
                    if (i % 60 == 0) yield return null;
                }
                Assert.AreEqual(done + 1, director.GoalsDone, where + " is recovered by looking at it");
            }
            Assert.AreEqual(FightState.Won, director.State);
        }

        // Measures the health that real shots take away, in every phase.
        [UnityTest] public IEnumerator RealShots_HurtTheBoss_AndItsOpenCoreSixTimesAsMuch([Values] CombatExperience place)
        {
            yield return Open(GameModeId.BossBattles, place);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "The Warden"));
            config.player.health = 1000000f;
            Assert.IsTrue(director.Begin(config));
            var eye = director.Space.Viewer.transform;
            int armourShots = 0;
            var corePhases = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; director.State == FightState.Fighting; i++)
            {
                var boss = director.Enemies.FirstOrDefault(e => e.Alive && e.Kind == EnemyKind.Boss);
                Aim(false);
                if (boss != null)
                {
                    eye.rotation = Quaternion.LookRotation((boss.CoreOpen ? boss.Core : boss.Chest) - eye.position);
                    // A few shots at its armour, then only at the open core.
                    director.Triggered = boss.CoreOpen || armourShots < 3;
                }
                Physics.SyncTransforms();
                bool onBoss = Physics.Raycast(eye.position, eye.forward, out var hit, 30f) && boss != null && hit.collider.GetComponentInParent<Enemy>() == boss;
                float before = boss != null ? boss.Vitals.Health : 0f, share = onBoss ? boss.DamageShare(hit.collider) : 0f;
                int hits = director.Hits, phase = director.BossPhase;
                director.Step(Tick);
                if (onBoss && director.Hits > hits)
                {
                    Assert.IsTrue(Mathf.Approximately(share, 0.5f) || Mathf.Approximately(share, 3f), "Armour halves a shot and the open core triples it");
                    Assert.AreEqual(Mathf.Max(0f, before - director.WeaponStats.damage * share), boss.Vitals.Health, 0.01f, "The boss loses exactly this much health");
                    Assert.Less(boss.Vitals.Health, before, "Every hit hurts");
                    if (share > 1f) corePhases.Add(phase); else armourShots++;
                }
                Assert.Less(director.Clock, 600, "The boss can be beaten through its core");
                if (i % 60 == 0) yield return null;
            }
            Assert.AreEqual(FightState.Won, director.State);
            Assert.GreaterOrEqual(armourShots, 3);
            CollectionAssert.AreEquivalent(new[] { 1, 2, 3 }, corePhases, "The core opens, and can be hurt, in every phase");
        }

        [UnityTest] public IEnumerator Sabotage_WinsWithTheLastReactor_AndNotBefore([Values] CombatExperience place)
        {
            yield return Open(GameModeId.SoloMissions, place);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "Sabotage"));
            config.player.health = 1000000f;
            Assert.IsTrue(director.Begin(config));
            float taken = 0f;
            int done = 0;
            for (int i = 0; director.State == FightState.Fighting; i++)
            {
                Aim(director.Objectives.Count > 0);
                var standing = director.Objectives.ToArray();
                float before = standing.Sum(o => o.Vitals.Health);
                director.Step(Tick);
                float lost = before - standing.Sum(o => o.Vitals.Health);
                Assert.LessOrEqual(lost, director.WeaponStats.damage + 0.01f, "One shot, one hit");
                taken += lost;
                if (director.GoalsDone > done)
                {
                    done++;
                    Assert.AreEqual(done, director.GoalsDone, "Reactors fall one at a time");
                    Assert.AreEqual(1, standing.Count(o => !o.Vitals.Alive));
                }
                Assert.AreEqual(done == config.goalCount ? FightState.Won : FightState.Fighting, director.State, $"{done} of {config.goalCount} reactors down");
                if (i % 60 != 0) continue;
                director.Triggered = false; // The game plays one frame of its own here; a shot in it would not be counted.
                yield return null;
            }
            Assert.AreEqual(config.goalCount, done);
            Assert.AreEqual(config.goalCount * 250f, taken, 0.1f, "All their health was shot away");
            yield return Results(SessionOutcome.Completed, "Reactors destroyed");
        }

        [UnityTest] public IEnumerator SwitchingWeapons_SoundsLikeASwitch_NotAReload()
        {
            yield return Open(GameModeId.SoloSurvival, CombatExperience.Foundry);
            Assert.IsTrue(director.Begin(director.Variants.Single(v => v.displayName == "Full Survival")));
            director.SwitchWeapon();
            Assert.AreEqual(1, director.Slot);
            Assert.AreEqual(1, director.Audio.Played[CombatSound.WeaponSwitch]);
            Assert.IsFalse(director.Audio.Played.TryGetValue(CombatSound.Reload, out int reloads) && reloads > 0, "Nothing was reloaded");
        }

        // The player has extra health: this proves that each fight can be finished and won, not that its difficulty is right.
        [UnityTest, Timeout(300000)] public IEnumerator TheHardestFights_CanBeWon([Values("Warden Prime", "Full Survival", "Champion", "Elimination", "Free-for-All")] string name, [Values] CombatExperience place)
        {
            var mode = name == "Warden Prime" ? GameModeId.BossBattles : name == "Full Survival" ? GameModeId.SoloSurvival : name == "Champion" ? GameModeId.Duel1v1 : name == "Elimination" ? GameModeId.TeamBattle : GameModeId.FreeForAll;
            yield return Open(mode, place);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == name));
            config.player.health = 1000000f;
            Assert.IsTrue(director.Begin(config));
            var eye = director.Space.Viewer.transform;
            for (int i = 0; director.State == FightState.Fighting; i++)
            {
                var foe = director.Enemies.Where(e => e.Alive && e.Side != 0).OrderBy(e => (e.Sees(eye.position) ? 0 : 50) + Vector3.Distance(eye.position, e.Chest)).FirstOrDefault();
                director.Triggered = foe != null;
                if (foe != null) eye.rotation = Quaternion.LookRotation((foe.CoreOpen ? foe.Core : foe.Chest) - eye.position);
                director.Step(Tick);
                Assert.Less(director.Clock, 900, "The fight never ended");
                if (i % 30 == 0) yield return null;
            }
            Assert.AreEqual(FightState.Won, director.State);
            Assert.Greater(director.Kills, 0);
            if (name == "Warden Prime") Assert.AreEqual(3, director.BossPhase);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results), 20, "results");
            Assert.AreEqual(SessionOutcome.Completed, GameRoot.Instance.Game.Session.Outcome);
            var report = GameRoot.Instance.Game.Session.Report;
            Debug.Log($"[Playtest] {place} {name}: won, {report.ProgressLabel} {report.Progress}, kills {report.Kills}, {report.Seconds:F0}s");
        }

        [UnityTest] public IEnumerator SurvivalWarden_HasNoArmour()
        {
            yield return Open(GameModeId.SoloSurvival, CombatExperience.Foundry);
            var config = Object.Instantiate(director.Variants[1]);
            config.waveCount = 1;
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            Enemy boss = null;
            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 8; i++)
                {
                    Aim(false);
                    director.Step(Tick);
                    boss = director.Enemies.FirstOrDefault(e => e.Kind == EnemyKind.Boss) ?? boss;
                    if (boss != null) Assert.IsFalse(boss.CoreOpen);
                }
                Assert.Less(director.Clock, 300);
                yield return null;
            }
            Assert.IsNotNull(boss);
            Assert.AreEqual(1f, boss.DamageShare(null));
        }

        [UnityTest] public IEnumerator HoldTheLine_EndsWhenTheTimeIsUp([Values] CombatExperience place)
        {
            yield return Open(GameModeId.SoloMissions, place);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "Hold the Line"));
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            yield return Fight(() => false, "Mission_Hold_" + place, () => director.Enemies.Count(e => e.Alive && e.Brain.Act != EnemyAct.Appear) >= 2);
            Assert.AreEqual(FightState.Won, director.State);
            Assert.AreEqual(90, director.GoalSeconds, 0.2);
            Assert.Greater(director.Kills, config.firstWaveEnemies, "Robots keep coming");
            Assert.AreEqual(0, director.Enemies.Count(e => e.Alive), "Every robot shuts down");
            yield return Results(SessionOutcome.Completed, "Time held");
        }

        [UnityTest] public IEnumerator DataRecovery_ByScanning_AndByWalking([Values] CombatExperience place)
        {
            yield return Open(GameModeId.SoloMissions, place);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "Data Recovery"));
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            bool walked = false;
            float highest = 0f;
            yield return Fight(() =>
            {
                var core = director.Objectives.FirstOrDefault();
                if (core != null) highest = Mathf.Max(highest, core.Scanned);
                if (!walked && director.GoalsDone == 2 && core != null)
                {
                    walked = true;
                    Assert.IsTrue(director.Space.IsClear(core.transform.position), "A core is never inside furniture");
                    var eye = director.Space.Viewer.transform;
                    Assert.IsTrue(walker.Plan(spot => SafeSpawn.FlatDistance(spot, core.transform.position) < 0.5f), "A core can always be reached on foot");
                    director.Triggered = false;
                    while (director.GoalsDone == 2 && walker.Walking)
                    {
                        walker.Step();
                        eye.rotation = Quaternion.LookRotation(eye.position - core.Centre); // Looking away, so this is not a scan.
                        director.Step(Tick);
                    }
                    Assert.AreEqual(3, director.GoalsDone, "Reaching a core recovers it at once");
                }
                return director.Clock % 8 > 3;
            }, "Mission_Cores_" + place, () => director.Objectives.Any(o => o.Scanned > 0.4f && o.Scanned < 0.9f));
            Assert.AreEqual(FightState.Won, director.State, $"{director.GoalsDone} cores after {director.Clock:F0}s");
            Assert.IsTrue(walked);
            Assert.AreEqual(5, director.GoalsDone);
            yield return Results(SessionOutcome.Completed, "Cores recovered");
        }

        [UnityTest] public IEnumerator Sabotage_IsWonByShootingEveryReactor([Values] CombatExperience place)
        {
            yield return Open(GameModeId.SoloMissions, place);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "Sabotage"));
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            yield return Fight(() => director.Clock % 6 > 3, "Mission_Reactors_" + place, () => director.Objectives.Count == 3 && director.Shots > 20);
            Assert.AreEqual(FightState.Won, director.State);
            Assert.AreEqual(3, director.GoalsDone);
            yield return Results(SessionOutcome.Completed, "Reactors destroyed");
        }

        [UnityTest] public IEnumerator Mission_IsLostWhenTimeRunsOut()
        {
            yield return Open(GameModeId.SoloMissions, CombatExperience.Foundry);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "Sabotage"));
            config.goalSeconds = 5f;
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            for (int i = 0; i < 400 && director.State == FightState.Fighting; i++) director.Step(Tick);
            Assert.AreEqual(FightState.Lost, director.State);
            Assert.AreEqual("OUT OF TIME", hud.Announcement);
            yield return Results(SessionOutcome.Defeated, "Reactors destroyed");
        }

        [UnityTest] public IEnumerator Drill_CountsAccuracy_NeverHurts_AndEarnsNothing([Values] CombatExperience place)
        {
            int best = GameRoot.Instance.Save.Data.profile.bestScore, xp = GameRoot.Instance.Save.Data.profile.totalXp;
            yield return Open(GameModeId.PracticeArena, place);
            Choose("60-Second Drill");
            int hits = 0;
            director.HitRobot += _ => hits++;
            yield return Fight(() => false, "Practice_" + place, () => director.Kills >= 2 && director.Enemies.Count(e => e.Alive) >= 2);
            Assert.AreEqual(FightState.Won, director.State);
            Assert.AreEqual(director.Player.MaxHealth, director.Player.Health);
            Assert.AreEqual(director.Player.MaxShield, director.Player.Shield, "Practice robots never attack");
            Assert.Greater(director.Kills, 8);
            // The bot also fires at robots behind pillars, so its accuracy varies; the counting must not.
            Assert.Greater(hits, 0);
            Assert.AreEqual(hits, director.Hits);
            Assert.AreEqual(director.Audio.Played[CombatSound.PlayerShot], director.Shots);
            Assert.Less(director.Hits, director.Shots, "Misses count as well");
            Assert.AreEqual((float)hits / director.Shots, director.Accuracy, 1e-5f);
            yield return Results(SessionOutcome.Completed, "Accuracy");
            Assert.AreEqual(best, GameRoot.Instance.Save.Data.profile.bestScore);
            Assert.AreEqual(xp, GameRoot.Instance.Save.Data.profile.totalXp);
        }

        [UnityTest] public IEnumerator FreePractice_RunsUntilThePlayerStops_AndStillShowsResults()
        {
            yield return Open(GameModeId.PracticeArena, CombatExperience.Foundry);
            Choose("Free Practice");
            for (int i = 0; i < 30 * 150; i++)
            {
                Aim(false);
                director.Step(Tick);
                if (i % 60 == 0) yield return null;
            }
            Assert.AreEqual(FightState.Fighting, director.State, "There is no time limit");
            Assert.Greater(director.Weapon.Loaded + director.Weapon.Reserve, 0, "Ammunition does not run out");
            // Shots into the air after the last hit, and the time, count in the results as well.
            director.Space.Viewer.transform.rotation = Quaternion.LookRotation(Vector3.up);
            int hits = director.Hits, before = director.Shots;
            director.Triggered = true;
            for (int i = 0; i < 90; i++) director.Step(Tick);
            director.Triggered = false;
            Assert.AreEqual(hits, director.Hits);
            Assert.Greater(director.Shots, before);
            int shots = director.Shots;
            double clock = director.Clock;
            Object.FindFirstObjectByType<GameplayShellController>().EndButton.onClick.Invoke();
            yield return Results(SessionOutcome.Abandoned, "Accuracy");
            var report = GameRoot.Instance.Game.Session.Report;
            Assert.AreEqual(shots, report.Shots);
            Assert.AreEqual(hits, report.Hits);
            Assert.AreEqual(clock, report.Seconds, 0.5);
        }

        // Follows the numbers of a real fight to the results screen, the profile and the saved file.
        [UnityTest] public IEnumerator AFight_PaysXpAndCredits_AndRecordsEveryShot([Values(true, false)] bool win)
        {
            yield return Open(GameModeId.SoloSurvival, CombatExperience.Foundry);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "Rapid Assault"));
            config.player.health = 100000f;
            if (!win) { config.goal = FightGoal.DestroyReactors; config.goalCount = 3; config.goalSeconds = 20f; } // Never shot at, so the time runs out.
            var profile = GameRoot.Instance.Save.Data.profile;
            int xp = profile.totalXp, credits = profile.credits, best = profile.bestScore, destroyed = profile.kills, shots = profile.shots, hits = profile.hits, wins = profile.wins, played = profile.sessionsPlayed;
            int fired = 0, hit = 0;
            director.HitRobot += _ => hit++;
            Assert.IsTrue(director.Begin(config));
            for (int i = 0; director.State == FightState.Fighting; i++)
            {
                Aim(false);
                int loaded = director.Shots;
                director.Step(Tick);
                fired += director.Shots - loaded;
                Assert.Less(director.Clock, 300);
                if (i % 60 != 0) continue;
                director.Triggered = false;
                yield return null;
            }
            Assert.AreEqual(win ? FightState.Won : FightState.Lost, director.State);
            int score = director.Score, kills = director.Kills;
            Assert.Greater(score, 0);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results), 20, "results");
            yield return null;
            var report = GameRoot.Instance.Game.Session.Report;
            Assert.AreEqual(win ? SessionOutcome.Completed : SessionOutcome.Defeated, GameRoot.Instance.Game.Session.Outcome);
            Assert.AreEqual(score, report.Score);
            Assert.AreEqual(kills, report.Kills);
            Assert.AreEqual(fired, report.Shots, "Every shot is counted");
            Assert.AreEqual(hit, report.Hits, "Every hit is counted");
            int rewards = report.Unlocked.Sum(u => u.Reward);
            Assert.AreEqual(score / 10, report.XpEarned);
            Assert.AreEqual(score / 10 + rewards, report.CreditsEarned);
            CollectionAssert.AreEqual(
                new[] { xp + score / 10, credits + score / 10 + rewards, Mathf.Max(best, score), destroyed + kills, shots + fired, hits + hit, wins + (win ? 1 : 0), played + 1 },
                new[] { profile.totalXp, profile.credits, profile.bestScore, profile.kills, profile.shots, profile.hits, profile.wins, profile.sessionsPlayed });
            var texts = Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Select(x => x.text).ToArray();
            foreach (string shown in new[] { score.ToString("N0"), "+" + report.XpEarned.ToString("N0"), "+" + report.CreditsEarned.ToString("N0"), kills.ToString(), $"{100f * hit / fired:0}%" })
                CollectionAssert.Contains(texts, shown, "The results screen shows it");
            StringAssert.Contains($"\"totalXp\": {profile.totalXp}", System.IO.File.ReadAllText(System.IO.Path.Combine(Application.persistentDataPath, "save.json")), "It is saved");
        }

        [UnityTest] public IEnumerator EndingAMissionEarly_ShowsWhatHappened_AndEarnsNothing()
        {
            yield return Open(GameModeId.SoloSurvival, CombatExperience.Foundry);
            var config = Object.Instantiate(director.Variants.Single(v => v.displayName == "Full Survival"));
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            for (int i = 0; i < 30 * 120 && director.Kills < 3; i++)
            {
                Aim(false);
                director.Step(Tick);
                if (i % 60 == 0) yield return null;
            }
            Assert.GreaterOrEqual(director.Kills, 3);
            director.Triggered = false;
            int kills = director.Kills, score = director.Score;
            var profile = GameRoot.Instance.Save.Data.profile;
            int xp = profile.totalXp, credits = profile.credits, best = profile.bestScore, destroyed = profile.kills;
            Object.FindFirstObjectByType<GameplayShellController>().EndButton.onClick.Invoke();
            yield return Results(SessionOutcome.Abandoned, "Wave reached");
            var report = GameRoot.Instance.Game.Session.Report;
            Assert.AreEqual(kills, report.Kills);
            Assert.AreEqual(score, report.Score);
            Assert.Greater(report.Seconds, 1);
            var results = Object.FindFirstObjectByType<ResultsController>();
            Assert.AreEqual("MISSION ENDED", results.Heading);
            StringAssert.Contains("ended this mission early", results.Details);
            CollectionAssert.AreEqual(new[] { xp, credits, best, destroyed }, new[] { profile.totalXp, profile.credits, profile.bestScore, profile.kills });
        }

        [UnityTest] public IEnumerator Foundry_IsPlayable_FromFirstWaveToTheWarden()
        {
            yield return Open(GameModeId.SoloSurvival, CombatExperience.Foundry);
            Assert.IsFalse(Object.FindObjectsByType<TouchStick>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single().gameObject.activeSelf, "The stick is for phones");
            var eye = director.Space.Viewer.transform;
            Assert.IsTrue(director.Space.IsClear(new Vector3(eye.position.x, 0, eye.position.z)), "The player starts in a free spot");
            var config = Object.Instantiate(director.Variants[1]);
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            var rifle = Object.FindFirstObjectByType<WeaponView>();
            Assert.IsNotNull(rifle, "The player holds a rifle in the Foundry");
            director.Triggered = true;
            float strongest = 0f;
            for (int i = 0; i < 5; i++) { director.Step(Tick); yield return null; strongest = Mathf.Max(strongest, rifle.Kick); }
            director.Triggered = false;
            Assert.Greater(director.Shots, 0);
            Assert.Greater(strongest, 0.5f, "The rifle kicks when it fires");
            for (int i = 0; i < 6; i++) yield return null;
            Assert.AreEqual(0f, rifle.Kick, "It comes to rest when the player stops firing");
            yield return Fight(() => false, "Foundry_Fight", () => director.Enemies.Count(e => e.Alive && e.Brain.Act != EnemyAct.Appear) >= 2);
            Assert.AreEqual(FightState.Won, director.State);
            yield return Results(SessionOutcome.Completed, "Wave reached");
        }

        // ---- When the camera or AR cannot be used ----

        private IEnumerator ExpectFoundry(GameModeId mode)
        {
            var hudAr = Object.FindFirstObjectByType<ArHud>();
            yield return WaitFor(() => hudAr.Foundry.gameObject.activeInHierarchy, 20, "the Foundry offer");
            yield return Snapshot.Take("Fallback_" + Object.FindFirstObjectByType<ArSessionController>().Phase);
            hudAr.Foundry.onClick.Invoke();
            hudAr.Foundry.onClick.Invoke(); // A double tap must not matter.
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Foundry) && !GameRoot.Instance.Scenes.IsTransitioning, 20, "the Foundry");
            var session = GameRoot.Instance.Game.Session;
            Assert.AreEqual(mode, session.Mode.Id, "The chosen mode is kept");
            Assert.AreEqual(CombatExperience.Foundry, session.Experience);
            Assert.AreEqual(GameState.Playing, GameRoot.Instance.Game.State);
            Assert.AreEqual(CombatExperience.RealWorldAR, GameRoot.Instance.Save.Data.lastExperience, "AR is still the player's choice next time");
            hud = Object.FindFirstObjectByType<CombatHud>();
            director = Object.FindFirstObjectByType<CombatDirector>();
            yield return WaitFor(() => hud.BriefingVisible, 5, "briefing");
            hud.VariantButtons.First(b => b.gameObject.activeInHierarchy).onClick.Invoke();
            Assert.AreEqual(FightState.Fighting, director.State);
        }

        private static IEnumerator OpenAr(GameModeId mode)
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Assert.IsTrue(GameRoot.Instance.Game.StartSession(mode, CombatExperience.RealWorldAR));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.ARCombat) && !GameRoot.Instance.Scenes.IsTransitioning, 20, "AR");
        }

        [UnityTest] public IEnumerator WithoutAr_TheModeContinuesInTheFoundry()
        {
            yield return OpenAr(GameModeId.BossBattles);
            yield return ExpectFoundry(GameModeId.BossBattles);
            Assert.IsFalse(GameRoot.Instance.Game.ContinueInFoundry(), "It is already there");
        }

        [UnityTest] public IEnumerator CameraRefused_TheModeContinuesInTheFoundry()
        {
            CameraPermission.Pretend = CameraAccess.Refused;
            var phone = new FakeArDevice();
            try
            {
                yield return OpenAr(GameModeId.SoloMissions);
                var session = Object.FindFirstObjectByType<ArSessionController>();
                yield return WaitFor(() => session.Phase == ArPhase.PermissionDenied, 5, "refusal");
                yield return ExpectFoundry(GameModeId.SoloMissions);
            }
            finally
            {
                CameraPermission.Pretend = null;
                phone.Dispose();
            }
        }
    }
}
