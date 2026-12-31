using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARCombatArena.AR;
using ARCombatArena.Combat;
using ARCombatArena.Core;
using ARCombatArena.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ARCombatArena.Tests
{
    /// <summary>Plays real matches in the ARCombat scene. A bot aims and shoots through the same code as a player.</summary>
    public sealed class CombatSceneTests
    {
        private const float Tick = 1f / 30f;

        private FakeArDevice phone;
        private CombatDirector director;
        private CombatHud hud;
        private readonly HashSet<string> animationsSeen = new HashSet<string>();
        private int mostActive;

        [SetUp] public void Reset()
        {
            UnityEngine.Random.InitState(7);
            animationsSeen.Clear();
            mostActive = 0;
            Time.timeScale = 1f;
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Time.timeScale = 1f;
            SceneManager.LoadScene(nameof(SceneId.Results));
            yield return null;
            yield return null;
            phone?.Dispose();
            phone = null;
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

        private IEnumerator OpenSession(GameModeId mode = GameModeId.SoloSurvival)
        {
            var game = GameRoot.Instance.Game;
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Assert.IsTrue(game.StartSession(mode, CombatExperience.RealWorldAR));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.ARCombat) && !GameRoot.Instance.Scenes.IsTransitioning, 20, "ARCombat scene");
            director = Object.FindFirstObjectByType<CombatDirector>();
            hud = Object.FindFirstObjectByType<CombatHud>();
        }

        private IEnumerator EnterRoom()
        {
            var session = Object.FindFirstObjectByType<ArSessionController>();
            yield return WaitFor(() => session.Phase == ArPhase.Unsupported, 5, "unsupported");
            yield return null;
            Assert.IsFalse(hud.BriefingVisible, "No fight before there is an arena");
            Object.FindFirstObjectByType<ArHud>().Action.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsTrue(hud.BriefingVisible);
        }

        /// <summary>Turns to the nearest visible robot and holds the trigger.</summary>
        private void Aim()
        {
            var eye = director.Space.Viewer.transform;
            Enemy best = null;
            float nearest = float.MaxValue;
            foreach (var enemy in director.Enemies)
            {
                if (!enemy.Alive) continue;
                float distance = Vector3.Distance(eye.position, enemy.Chest);
                if (distance < nearest) { nearest = distance; best = enemy; }
            }
            director.Triggered = best != null;
            if (best != null) eye.rotation = Quaternion.LookRotation(best.Chest - eye.position);
        }

        private void Observe()
        {
            int alive = director.Enemies.Count(e => e.Alive);
            mostActive = Mathf.Max(mostActive, alive);
            foreach (var enemy in director.Enemies)
            {
                animationsSeen.Add(enemy.Kind + "." + enemy.View.Playing);
                float reach = SafeSpawn.FlatDistance(enemy.transform.position, director.Space.Arena.position);
                Assert.LessOrEqual(reach, director.Config.arenaRadius + 0.05f, enemy.Kind + " left the arena");
            }
        }

        private IEnumerator Play(bool shoot, float limitMinutes)
        {
            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 8 && director.State == FightState.Fighting; i++)
                {
                    if (shoot) Aim();
                    director.Step(Tick);
                    Observe();
                }
                Assert.Less(director.Clock, limitMinutes * 60, $"The fight never ended: wave {director.Waves.Number}, {director.Waves.Remaining} left");
                yield return null;
            }
        }

        [UnityTest] public IEnumerator ProfessorDemo_IsWonFromStartToResults()
        {
            yield return OpenSession();
            yield return EnterRoom();
            var spawnGaps = new List<float>();
            int known = 0;
            hud.VariantButtons[1].onClick.Invoke();
            Assert.AreEqual(FightState.Fighting, director.State);
            Assert.AreEqual(3, director.Config.waveCount);
            yield return null;
            Assert.IsTrue(hud.FightVisible && !hud.BriefingVisible);
            int shot = 0;

            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 8 && director.State == FightState.Fighting; i++)
                {
                    Aim();
                    director.Step(Tick);
                    Observe();
                    foreach (var enemy in director.Enemies.Skip(known).Where(e => e.Brain.Act == EnemyAct.Appear))
                        spawnGaps.Add(SafeSpawn.FlatDistance(enemy.transform.position, director.Space.Viewer.transform.position));
                    known = director.Enemies.Count;
                    if (director.State != FightState.Fighting) continue;
                    Assert.IsFalse(director.Waves.Phase == WavePhase.Won);
                }
                Assert.Less(director.Clock, 600, "The demo should not take ten minutes");
                yield return null;
                bool boss = director.Enemies.Any(e => e.Alive && e.Kind == EnemyKind.Boss && e.Brain.Act == EnemyAct.WindUp);
                bool mixed = director.Enemies.Count(e => e.Alive && e.Brain.Act != EnemyAct.Appear) >= 2;
                if ((shot == 0 && mixed) || (shot == 1 && boss)) yield return Snapshot.Take(shot++ == 0 ? "Room_Fight" : "Room_Boss");
            }

            Debug.Log($"[Playtest] Demo {director.State} in {director.Clock:F0}s, health {director.Player.Health:F0}, score {director.Score}, kills {director.Kills}, most active {mostActive}");
            Assert.AreEqual(FightState.Won, director.State, "A careful player should win the demo");
            Assert.AreEqual(0, director.Waves.Remaining);
            Assert.AreEqual(0, director.Enemies.Count(e => e.Alive), "Victory needs every robot down");
            Assert.LessOrEqual(mostActive, 3);
            Assert.That(spawnGaps, Is.Not.Empty.And.All.GreaterThanOrEqualTo(SafeSpawn.MinFromPlayer - 0.1f));
            int expected = Enumerable.Range(1, 3).Sum(w => director.Config.PlanFor(w).Total);
            Assert.AreEqual(expected, director.Kills);
            int score = director.Score;
            Assert.Greater(score, 0);

            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results), 20, "results");
            var session = GameRoot.Instance.Game.Session;
            Assert.AreEqual(SessionOutcome.Completed, session.Outcome);
            Assert.AreEqual(score, session.Report.Score);
            Assert.AreEqual(3, session.Report.Wave);
            Assert.Greater(session.Report.Seconds, 15, "The results show the length of the fight");
            yield return WaitFor(() => !GameRoot.Instance.Scenes.IsTransitioning, 5, "fade");
            yield return new WaitForSeconds(0.6f);
            yield return Snapshot.Take("Results_Victory");
        }

        [UnityTest] public IEnumerator FullSurvival_TenWavesThenBoss_NeverMoreThanFive()
        {
            yield return OpenSession();
            yield return EnterRoom();
            var config = Object.Instantiate(director.Variants[0]);
            config.player.health = 100000f; // This checks the ten waves; the bot does not dodge.
            Assert.AreEqual(10, config.waveCount);
            var bossWaves = new HashSet<int>();
            Assert.IsTrue(director.Begin(config));
            director.Waves.Started += n => { if (director.Waves.Plan.Bosses > 0) bossWaves.Add(n); };
            yield return Play(true, 30);
            Debug.Log($"[Playtest] Full {director.State} in {director.Clock:F0}s, damage taken {100000 - director.Player.Health:F0}, kills {director.Kills}, most active {mostActive}, "
                + $"sounds {string.Join(" ", director.Audio.Played.Select(p => p.Key + "=" + p.Value))}");
            Debug.Log("[Playtest] Animations seen: " + string.Join(" ", animationsSeen.OrderBy(a => a)));
            Assert.AreEqual(FightState.Won, director.State);
            Assert.AreEqual(5, mostActive, "Late waves should fill the limit but never pass it");
            Assert.That(bossWaves, Is.EquivalentTo(new[] { 10 }));
            foreach (var kind in new[] { "Chaser", "Shooter" })
                foreach (var state in new[] { "Move", "WindUp", "Strike", "Hit", "Die", "Appear" })
                    Assert.IsTrue(animationsSeen.Contains(kind + "." + state), $"{kind} never played {state}");
            Assert.IsTrue(animationsSeen.Contains("Boss.Die") && animationsSeen.Contains("Boss.Appear"));
            foreach (var sound in new[] { CombatSound.PlayerShot, CombatSound.Reload, CombatSound.RobotHit, CombatSound.RobotDestroyed, CombatSound.RobotAppears,
                CombatSound.RobotWarning, CombatSound.RobotShot, CombatSound.PlayerHurt, CombatSound.WaveStart, CombatSound.WaveClear, CombatSound.ArenaPlaced })
                Assert.IsTrue(director.Audio.Played.ContainsKey(sound), sound + " was never played");
        }

        [UnityTest] public IEnumerator DoingNothing_LosesTheFight()
        {
            yield return OpenSession();
            yield return EnterRoom();
            hud.VariantButtons[0].onClick.Invoke();
            yield return Play(false, 5);
            Debug.Log($"[Playtest] Idle player lost after {director.Clock:F0}s in wave {director.Waves.Number}");
            Assert.AreEqual(FightState.Lost, director.State);
            Assert.AreEqual(0f, director.Player.Health);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results), 20, "results");
            Assert.AreEqual(SessionOutcome.Defeated, GameRoot.Instance.Game.Session.Outcome);
        }

        [UnityTest] public IEnumerator Warden_ReachesThePlayer_AndClaws()
        {
            yield return OpenSession();
            yield return EnterRoom();
            var config = Object.Instantiate(director.Variants[1]);
            config.waveCount = 1;
            config.player.health = 100000f; // Long enough to be reached.
            Assert.IsTrue(director.Begin(config));
            Enemy warden = null;
            float before = 0f;
            while (warden == null || warden.View.Playing != "Strike")
            {
                for (int i = 0; i < 8; i++)
                {
                    before = director.Player.Health + director.Player.Shield;
                    director.Step(Tick);
                    Observe();
                    warden = director.Enemies.FirstOrDefault(e => e.Kind == EnemyKind.Boss);
                    if (warden != null && warden.View.Playing == "Strike") break;
                }
                Assert.Less(director.Clock, 120, "The Warden never clawed");
                yield return null;
            }
            Assert.IsTrue(animationsSeen.Contains("Boss.WindUp"), "It warns first");
            Assert.Less(director.Player.Health + director.Player.Shield, before, "The claw hurts");
            var eye = director.Space.Viewer.transform;
            eye.rotation = Quaternion.LookRotation(warden.Chest - eye.position);
            yield return Snapshot.Take("Room_WardenClaw");
        }

        [UnityTest] public IEnumerator Ammo_RunsOut_Reloads_AndIsResupplied()
        {
            yield return OpenSession();
            yield return EnterRoom();
            var config = Object.Instantiate(director.Variants[1]);
            config.weapon.magazine = 3;
            config.weapon.reserve = 3;
            config.breakSeconds = 60f; // Nothing to shoot at.
            Assert.IsTrue(director.Begin(config));
            director.Triggered = true;
            for (int i = 0; i < 90; i++) { director.Triggered = true; director.Step(Tick); }
            Assert.AreEqual(0, director.Weapon.Reserve);
            Assert.AreEqual(1, director.Audio.Played[CombatSound.Reload]);
            for (int i = 0; i < 40; i++) { director.Triggered = true; director.Step(Tick); }
            Assert.IsTrue(director.Audio.Played.ContainsKey(CombatSound.EmptyMagazine));
            director.Triggered = false;
            for (int i = 0; i < 150; i++) director.Step(Tick);
            Assert.AreEqual(3, director.Weapon.Loaded, "An empty weapon is resupplied, so the game cannot get stuck");
        }

        [UnityTest] public IEnumerator Furniture_StopsShotsAndBolts()
        {
            yield return OpenSession();
            yield return EnterRoom();
            var config = Object.Instantiate(director.Variants[1]);
            config.breakSeconds = 0f;
            config.firstWaveEnemies = 1;
            Assert.IsTrue(director.Begin(config));
            for (int i = 0; i < 40 && director.Enemies.Count == 0; i++) director.Step(Tick);
            var enemy = director.Enemies[0];
            var eye = director.Space.Viewer.transform;
            enemy.transform.position = director.Space.Arena.position + new Vector3(0, 0, 1);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = Vector3.Lerp(eye.position, enemy.Chest, 0.5f);
            wall.transform.localScale = new Vector3(2, 2, 0.1f);
            float before = enemy.Vitals.Health;
            for (int i = 0; i < 10; i++)
            {
                eye.rotation = Quaternion.LookRotation(enemy.Chest - eye.position);
                director.Triggered = true;
                director.Step(Tick);
            }
            Assert.AreEqual(before, enemy.Vitals.Health, "A wall must stop shots");

            var bolt = Object.Instantiate(Resources.FindObjectsOfTypeAll<Bolt>()[0]);
            bolt.Launch(wall.transform.position + Vector3.forward, eye.position, 5);
            var result = Bolt.Result.Flying;
            for (int i = 0; i < 60 && result == Bolt.Result.Flying; i++) result = bolt.Tick(Tick, eye.position);
            Assert.AreEqual(Bolt.Result.Ended, result, "A wall must stop bolts");
            Object.DestroyImmediate(wall);
            Physics.SyncTransforms();
            bolt.Launch(eye.position + eye.forward * 2, eye.position, 5);
            result = Bolt.Result.Flying;
            for (int i = 0; i < 60 && result == Bolt.Result.Flying; i++) result = bolt.Tick(Tick, eye.position);
            Assert.AreEqual(Bolt.Result.HitPlayer, result);
            bolt.Launch(eye.position + eye.forward * 2, eye.position, 5);
            result = Bolt.Result.Flying;
            for (int i = 0; i < 60 && result == Bolt.Result.Flying; i++) result = bolt.Tick(Tick, eye.position + eye.right * 0.6f);
            Assert.AreEqual(Bolt.Result.Ended, result, "Stepping aside dodges a bolt");
            Object.Destroy(bolt.gameObject);
        }

        [UnityTest] public IEnumerator Pausing_StopsTheFight()
        {
            yield return OpenSession();
            yield return EnterRoom();
            hud.VariantButtons[1].onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            GameRoot.Instance.Game.Pause();
            yield return null;
            double clock = director.Clock;
            Assert.Greater(clock, 0);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(clock, director.Clock);
            GameRoot.Instance.Game.Resume();
            yield return new WaitForSeconds(0.2f);
            Assert.Greater(director.Clock, clock);
        }

        [UnityTest] public IEnumerator UnbuiltModes_SayWhatIsPlayable()
        {
            yield return OpenSession(GameModeId.SoloMissions);
            yield return EnterRoom();
            Assert.IsTrue(hud.VariantButtons.All(b => !b.gameObject.activeSelf), "Another mode must not pass itself off as survival");
        }

        [UnityTest] public IEnumerator ArArena_FightAroundFurniture_AndHoldWhenTrackingIsLost()
        {
            phone = new FakeArDevice();
            FakeArDevice.SurfacesVisible = true;
            yield return OpenSession();
            var session = Object.FindFirstObjectByType<ArSessionController>();
            var placer = Object.FindFirstObjectByType<ArenaPlacer>();
            var surfaces = Object.FindFirstObjectByType<ArSurfaces>();
            var arHud = Object.FindFirstObjectByType<ArHud>();
            phone.Hold(FakeArDevice.Eye, new Vector3(0, FakeArDevice.FloorY, 2));
            yield return WaitFor(() => placer.CanPlace, 10, "a valid spot");
            Assert.IsFalse(hud.BriefingVisible);
            arHud.Action.onClick.Invoke();
            yield return WaitFor(() => hud.BriefingVisible, 5, "briefing after placement");
            Assert.IsTrue(director.Audio.Played.ContainsKey(CombatSound.ArenaPlaced));
            foreach (var name in new[] { "Crosshair", "HitMarker", "DamageArrow", "EnemyArrow0" })
                Assert.IsFalse(IsShown(name), name + " belongs to the fight, not the briefing");
            yield return new WaitForSeconds(0.3f);
            yield return Snapshot.Take("Ar_Briefing");
            hud.VariantButtons[1].onClick.Invoke();
            Assert.IsFalse(arHud.Move.gameObject.activeInHierarchy && director.State == FightState.Waiting);

            // The whole demo is played around the table and in front of the wall.
            var inPlace = new HashSet<Enemy>();
            bool pictured = false;
            while (director.State == FightState.Fighting && director.Waves.Number < 3)
            {
                for (int i = 0; i < 6 && director.State == FightState.Fighting; i++)
                {
                    foreach (var enemy in director.Enemies)
                    {
                        if (!enemy.Alive) { inPlace.Remove(enemy); continue; }
                        if (inPlace.Add(enemy)) Assert.IsTrue(surfaces.IsClear(enemy.transform.position), enemy.Kind + " appeared inside furniture");
                        Assert.Less(enemy.transform.position.z, FakeArDevice.WallZ, enemy.Kind + " walked through the wall");
                        Assert.AreEqual(FakeArDevice.FloorY, enemy.transform.position.y, 0.02f, "Robots stand on the floor");
                    }
                    Aim();
                    director.Step(Tick);
                }
                Assert.Less(director.Clock, 600);
                yield return null;
                if (pictured || !director.Enemies.Any(e => e.Alive && e.Brain.Act != EnemyAct.Appear)) continue;
                pictured = true;
                yield return Snapshot.Take("Ar_Fight");
            }
            Assert.AreEqual(3, director.Waves.Number);

            FakeArDevice.Tracking = UnityEngine.XR.ARSubsystems.TrackingState.None;
            yield return WaitFor(() => session.Phase == ArPhase.TrackingLost, 5, "tracking lost");
            yield return null;
            yield return null;
            Assert.AreEqual(FightState.OnHold, director.State);
            Assert.AreEqual("TRACKING LOST", arHud.Title);
            double clock = director.Clock;
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(clock, director.Clock, "Robots wait while the arena cannot be seen");
            FakeArDevice.Tracking = UnityEngine.XR.ARSubsystems.TrackingState.Tracking;
            yield return WaitFor(() => director.State == FightState.Fighting, 10, "recovery");
        }

        private static bool IsShown(string name)
        {
            foreach (var image in Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (image.name == name || image.transform.parent.name == name) return image.isActiveAndEnabled;
            Assert.Fail("No image called " + name);
            return false;
        }
    }
}
