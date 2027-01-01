using System;
using System.Collections;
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
    /// <summary>Plays every match against AI operators, the training and the weapons, in both battlefields.</summary>
    public sealed class MatchModeTests
    {
        private const float Tick = 1f / 30f;
        private CombatDirector director;
        private CombatHud hud;

        [SetUp] public void Reset() => Repeatable.Start(23);

        [UnityTearDown] public IEnumerator TearDown()
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Time.timeScale = 1f;
            Repeatable.Stop();
            SceneManager.LoadScene(nameof(SceneId.Results));
            yield return null;
            yield return null;
        }

        private static IEnumerator WaitFor(Func<bool> condition, string what)
        {
            float limit = Time.realtimeSinceStartup + 20f;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, limit, "Timed out: " + what);
                yield return null;
            }
        }

        private IEnumerator Open(GameModeId mode, CombatExperience place, Difficulty difficulty = Difficulty.Veteran)
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Assert.IsTrue(GameRoot.Instance.Game.StartSession(mode, place, difficulty));
            string scene = place == CombatExperience.Foundry ? nameof(SceneId.Foundry) : nameof(SceneId.ARCombat);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == scene && !GameRoot.Instance.Scenes.IsTransitioning, scene);
            director = Object.FindFirstObjectByType<CombatDirector>();
            hud = Object.FindFirstObjectByType<CombatHud>();
            if (place == CombatExperience.RealWorldAR)
            {
                var session = Object.FindFirstObjectByType<ArSessionController>();
                yield return WaitFor(() => session.Phase == ArPhase.Unsupported, "unsupported");
                yield return null;
                Object.FindFirstObjectByType<ArHud>().Action.onClick.Invoke();
            }
            yield return WaitFor(() => hud.BriefingVisible, "briefing");
            Repeatable.Seed(23);
        }

        private SurvivalConfig Fight(string name) => Object.Instantiate(director.Variants.Single(v => v.displayName == name));

        private void Aim(bool shoot)
        {
            var eye = director.Space.Viewer.transform;
            var foe = director.Enemies.Where(e => e.Alive && e.Side != 0).OrderBy(e => (e.Sees(eye.position) ? 0 : 50) + Vector3.Distance(eye.position, e.Chest)).FirstOrDefault();
            director.Triggered = shoot && foe != null;
            if (foe != null) eye.rotation = Quaternion.LookRotation(foe.Chest - eye.position);
        }

        private IEnumerator Play(bool shoot, string picture = null, Func<bool> when = null)
        {
            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 8 && director.State == FightState.Fighting; i++)
                {
                    Aim(shoot);
                    director.Step(Tick);
                    Assert.LessOrEqual(director.Enemies.Count(e => e.Alive), 5);
                    foreach (var body in director.Enemies)
                        Assert.LessOrEqual(SafeSpawn.FlatDistance(body.transform.position, director.Space.Arena.position), director.Radius + 0.05f, body.Name + " left the arena");
                }
                Assert.Less(director.Clock, 500, "The match never ended");
                yield return null;
                if (picture == null || !when()) continue;
                yield return Snapshot.Take(picture);
                picture = null;
            }
            Assert.IsNull(picture, picture + " was never seen");
        }

        private IEnumerator Results(SessionOutcome outcome)
        {
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results), "results");
            var session = GameRoot.Instance.Game.Session;
            Assert.AreEqual(outcome, session.Outcome);
            Debug.Log($"[Playtest] {session.Experience} {session.Report.Variant}: {outcome}, {session.Report.Progress}, kills {session.Report.Kills}, {session.Report.Seconds:F0}s, {session.Report.Standings.Replace("\n", " | ")}");
        }

        [UnityTest] public IEnumerator Duel_IsFoughtToFivePoints_AndTheRivalComesBack([Values] CombatExperience place)
        {
            yield return Open(GameModeId.Duel1v1, place);
            var config = Fight("First to Five");
            config.player.health = 3000f;
            Assert.IsTrue(director.Begin(config));
            yield return Play(true, "Duel_" + place, () => director.Enemies.Any(e => e.Alive && e.Brain.Act != EnemyAct.Appear) && director.Match.Points(0) >= 1);
            Assert.AreEqual(FightState.Won, director.State);
            Assert.AreEqual(5, director.Match.Points(0));
            Assert.AreEqual(5, director.Kills);
            yield return Results(SessionOutcome.Completed);
        }

        [UnityTest] public IEnumerator Duel_IsLost_WhenThePlayerDoesNotFight([Values] CombatExperience place)
        {
            yield return Open(GameModeId.Duel1v1, place);
            bool downed = false, returned = false;
            director.Announced += (title, _) => { if (title == "YOU ARE DOWN") downed = true; if (title == "BACK IN THE FIGHT") returned = true; };
            Assert.IsTrue(director.Begin(Fight("Champion")));
            yield return Play(false);
            Assert.AreEqual(FightState.Lost, director.State);
            Assert.AreEqual(5, director.Match.Points(1), "The rival really hits and scores");
            Assert.IsTrue(downed && returned, "The player comes back between points");
            yield return Results(SessionOutcome.Defeated);
        }

        [UnityTest] public IEnumerator TeamBattle_AlliesAndRivalsReallyFightEachOther([Values] CombatExperience place)
        {
            yield return Open(GameModeId.TeamBattle, place);
            var config = Fight("Elimination");
            Assert.IsTrue(director.Begin(config));
            // The player does nothing: every point comes from the two squads.
            bool ally = false;
            yield return Play(false, "Team_" + place, () => { ally |= director.Enemies.Any(e => e.Alive && e.Side == 0); return director.Enemies.Count(e => e.Alive) >= 4; });
            Assert.IsTrue(ally);
            Assert.AreEqual(0, director.Kills);
            Assert.Greater(director.Match.Points(0), 0, "Allies score on their own");
            Assert.Greater(director.Match.Points(1), 0);
            Assert.AreNotEqual(FightState.Fighting, director.State);
            yield return Results(director.State == FightState.Won ? SessionOutcome.Completed : SessionOutcome.Defeated);
        }

        [UnityTest] public IEnumerator HoldTheZone_IsWonBySecondsInTheRing([Values] CombatExperience place)
        {
            yield return Open(GameModeId.TeamBattle, place);
            var config = Fight("Hold the Zone");
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            var eye = director.Space.Viewer.transform;
            var centre = director.Space.Arena.position;
            eye.position = new Vector3(centre.x, eye.position.y, centre.z);
            int seen = 0;
            yield return Play(true, "Zone_" + place, () => { if (director.ZoneHolder == 0) seen++; return seen > 3; });
            Assert.AreEqual(FightState.Won, director.State);
            Assert.AreEqual(40, director.Match.Points(0));
            yield return Results(SessionOutcome.Completed);
        }

        [UnityTest] public IEnumerator FreeForAll_EveryoneFightsEveryone([Values] CombatExperience place)
        {
            yield return Open(GameModeId.FreeForAll, place);
            var config = Fight("Free-for-All");
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            Assert.AreEqual(4, director.Match.Sides);
            yield return Play(false, "FreeForAll_" + place, () => director.Enemies.Count(e => e.Alive && e.Brain.Act != EnemyAct.Appear) == 3);
            Assert.AreEqual(FightState.Lost, director.State);
            Assert.AreEqual(0, director.Kills);
            // A match ends at the target, or with whoever leads when the time is up.
            Assert.IsTrue(director.Match.BestRival() == config.targetScore || director.Clock >= config.goalSeconds, "The match ended by its own rules");
            Assert.GreaterOrEqual(director.Match.BestRival(), 3, "Rivals score on each other");
            Assert.AreEqual(0, director.Match.Points(0));
            yield return Results(SessionOutcome.Defeated);
            Assert.AreEqual(4, GameRoot.Instance.Game.Session.Report.Standings.Split('\n').Length);
        }

        [UnityTest] public IEnumerator Training_IsFinishedByReallyDoingEachStep()
        {
            yield return Open(GameModeId.PracticeArena, CombatExperience.Foundry);
            int xp = GameRoot.Instance.Save.Data.profile.totalXp;
            Assert.IsTrue(director.Begin(Fight("Basic Training")));
            var eye = director.Space.Viewer.transform;
            void Run(float seconds, bool shoot) { for (float t = 0; t < seconds; t += Tick) { Aim(shoot); director.Step(Tick); } }
            Run(4f, false);
            Assert.AreEqual(0, director.GoalsDone);
            for (int i = 0; i < 40 && director.GoalsDone == 0; i++) { eye.position += Vector3.forward * 0.06f; director.Step(Tick); }
            Assert.AreEqual(1, director.GoalsDone);
            for (int i = 0; i < 40 && director.GoalsDone == 1; i++) Run(0.5f, true);
            Assert.AreEqual(2, director.GoalsDone);
            yield return null;
            yield return Snapshot.Take("Training");
            Run(0.2f, true);
            if (!director.Weapon.Reloading && director.Weapon.Loaded == director.Weapon.Capacity) Run(1f, true);
            director.Triggered = false;
            director.Reload();
            director.Step(Tick);
            Assert.AreEqual(3, director.GoalsDone);
            director.SwitchWeapon();
            director.Step(Tick);
            Assert.AreEqual(4, director.GoalsDone);
            for (int i = 0; i < 120 && director.State == FightState.Fighting; i++) Run(0.5f, true);
            Assert.AreEqual(FightState.Won, director.State);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results), "results");
            Assert.AreEqual(xp, GameRoot.Instance.Save.Data.profile.totalXp, "Training earns nothing");
        }

        [UnityTest] public IEnumerator EveryWeapon_FiresReloadsAndHurts()
        {
            var profile = GameRoot.Instance.Save.Data.profile;
            foreach (var pair in new[] { (WeaponId.PulseRifle, WeaponId.Sidearm), (WeaponId.Breacher, WeaponId.Longshot) })
            {
                profile.primary = pair.Item1;
                profile.secondary = pair.Item2;
                yield return Open(GameModeId.PracticeArena, CombatExperience.Foundry);
                var config = Fight("Free Practice");
                config.chaser.health = config.shooter.health = 100000f;
                Assert.IsTrue(director.Begin(config));
                for (float t = 0; t < 5f; t += Tick) { Aim(false); director.Step(Tick); }
                foreach (var id in new[] { pair.Item1, pair.Item2 })
                {
                    if (director.WeaponId != id) hud.SwitchButton.onClick.Invoke();
                    Assert.AreEqual(id, director.WeaponId);
                    int shots = director.Shots, hits = director.Hits, loaded = director.Weapon.Loaded;
                    float health = director.Enemies.Sum(e => e.Vitals.Health);
                    for (float t = 0; t < 3f; t += Tick) { Aim(true); director.Step(Tick); }
                    director.Triggered = false;
                    Assert.Greater(director.Shots, shots, id + " fires");
                    Assert.Greater(director.Hits, hits, id + " hits");
                    Assert.Less(director.Weapon.Loaded, loaded, id + " uses ammunition");
                    Assert.Less(director.Enemies.Sum(e => e.Vitals.Health), health, id + " causes real damage");
                    if (!director.Weapon.Reloading) { director.Reload(); Assert.IsTrue(director.Weapon.Reloading); }
                    for (float t = 0; t < 2.5f; t += Tick) director.Step(Tick);
                    Assert.AreEqual(director.Weapon.Capacity, director.Weapon.Loaded, id + " reloads");
                    yield return new WaitForSeconds(0.6f);
                    Assert.AreEqual(id, Object.FindFirstObjectByType<WeaponView>().Shown, "The right weapon is in the player's hands");
                    yield return Snapshot.Take("Weapon_" + id);
                }
            }
            profile.primary = WeaponId.PulseRifle;
            profile.secondary = WeaponId.Sidearm;
        }

        [UnityTest] public IEnumerator Difficulty_ReallyChangesTheRobots()
        {
            float Health() => director.Enemies.First(e => e.Alive).Vitals.MaxHealth;
            var found = new float[3];
            foreach (Difficulty level in Enum.GetValues(typeof(Difficulty)))
            {
                yield return Open(GameModeId.SoloSurvival, CombatExperience.Foundry, level);
                Assert.IsTrue(director.Begin(Fight("Full Survival")));
                for (int i = 0; i < 600 && director.Enemies.Count == 0; i++) director.Step(Tick);
                found[(int)level] = Health();
            }
            Assert.Less(found[0], found[1]);
            Assert.Less(found[1], found[2]);
        }
    }
}
