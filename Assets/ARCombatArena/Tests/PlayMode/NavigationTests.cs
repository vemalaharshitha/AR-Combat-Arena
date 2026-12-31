using System.Collections;
using System.Collections.Generic;
using System.IO;
using ARCombatArena.Core;
using ARCombatArena.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ARCombatArena.Tests
{
    public sealed class NavigationTests
    {
        // The tests run against the real save location, so the developer's own files are put back afterwards.
        private readonly Dictionary<string, string> originals = new Dictionary<string, string>();

        [OneTimeSetUp] public void KeepSave()
        {
            foreach (var name in new[] { "save.json", "save.json.bak" })
            {
                string path = Path.Combine(Application.persistentDataPath, name);
                originals[path] = File.Exists(path) ? File.ReadAllText(path) : null;
            }
        }

        [OneTimeTearDown] public void RestoreSave()
        {
            foreach (var pair in originals)
            {
                if (pair.Value != null) File.WriteAllText(pair.Key, pair.Value);
                else if (File.Exists(pair.Key)) File.Delete(pair.Key);
            }
            GameRoot.Instance.Save.Load(); // GameRoot saves again on exit, so it must hold the restored data.
        }

        private static IEnumerator WaitFor(SceneId id)
        {
            float limit = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != id.ToString() || GameRoot.Instance.Scenes.IsTransitioning)
            {
                if (Time.realtimeSinceStartup > limit) Assert.Fail($"Timed out waiting for {id}; active scene is {SceneManager.GetActiveScene().name}.");
                yield return null;
            }
            yield return null;
        }

        private static IEnumerator OpenMenu()
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            GameRoot.Instance.Game.OpenMainMenu();
            yield return WaitFor(SceneId.MainMenu);
        }

        private static IEnumerator OpenModes()
        {
            yield return OpenMenu();
            Object.FindFirstObjectByType<MainMenuController>().PlayButton.onClick.Invoke();
            yield return WaitFor(SceneId.ModeSelect);
            Assert.AreEqual(GameState.ModeSelect, GameRoot.Instance.Game.State);
        }

        [UnityTest] public IEnumerator Boot_ContinuesToMenu()
        {
            SceneManager.LoadScene(nameof(SceneId.Boot));
            yield return null;
            yield return WaitFor(SceneId.MainMenu);
            Assert.IsNotNull(Object.FindFirstObjectByType<MainMenuController>());
        }

        [UnityTest] public IEnumerator EverySoloMode_RunsMenuToResultsAndBack([Values] CombatExperience experience)
        {
            var scene = experience == CombatExperience.RealWorldAR ? SceneId.ARCombat : SceneId.Foundry;
            foreach (var mode in GameRoot.Instance.Modes.Modes)
            {
                if (!mode.IsSelectable) continue;
                yield return OpenModes();
                var menu = Object.FindFirstObjectByType<ModeSelectController>();
                menu.Select(experience);
                menu.Select(mode.Id);
                menu.Deploy();
                yield return WaitFor(scene);
                Assert.AreEqual(mode.Id, GameRoot.Instance.Game.Session.Mode.Id);

                Object.FindFirstObjectByType<GameplayShellController>().EndButton.onClick.Invoke();
                yield return WaitFor(SceneId.Results);
                Assert.AreEqual(SessionOutcome.Abandoned, GameRoot.Instance.Game.Session.Outcome);
                Assert.Greater(GameRoot.Instance.Game.Session.DurationSeconds, 0);

                Object.FindFirstObjectByType<ResultsController>().MenuButton.onClick.Invoke();
                yield return WaitFor(SceneId.MainMenu);
                yield return OpenModes();
                menu = Object.FindFirstObjectByType<ModeSelectController>();
                Assert.AreEqual(mode.Id, menu.Mode, "Menu should remember the last mode");
                Assert.AreEqual(experience, menu.Experience, "Menu should remember the last battlefield");
            }
        }

        [UnityTest] public IEnumerator Pause_StopsTime_AndResumeRestoresIt([Values] CombatExperience experience)
        {
            yield return OpenMenu();
            var game = GameRoot.Instance.Game;
            Assert.IsFalse(game.Pause(), "Menus cannot be paused");
            int played = GameRoot.Instance.Save.Data.profile.sessionsPlayed;
            game.StartSession(GameModeId.PracticeArena, experience);
            yield return WaitFor(experience == CombatExperience.RealWorldAR ? SceneId.ARCombat : SceneId.Foundry);
            var shell = Object.FindFirstObjectByType<GameplayShellController>();
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.IsFalse(shell.PausePanelVisible);

            shell.PauseButton.onClick.Invoke();
            Assert.AreEqual(GameState.Paused, game.State);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(shell.PausePanelVisible);

            shell.ResumeButton.onClick.Invoke();
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(shell.PausePanelVisible);

            shell.PauseButton.onClick.Invoke();
            shell.EndButton.onClick.Invoke();
            yield return WaitFor(SceneId.Results);
            Assert.AreEqual(GameState.Results, game.State);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(played + 1, GameRoot.Instance.Save.Data.profile.sessionsPlayed);
        }

        [UnityTest] public IEnumerator PlayAgain_StartsFreshSession()
        {
            yield return OpenMenu();
            var root = GameRoot.Instance;
            Assert.IsTrue(root.Game.StartSession(GameModeId.PracticeArena, CombatExperience.Foundry));
            yield return WaitFor(SceneId.Foundry);
            var first = root.Game.Session;
            root.Game.EndSession(SessionOutcome.Abandoned);
            yield return WaitFor(SceneId.Results);
            Object.FindFirstObjectByType<ResultsController>().ReplayButton.onClick.Invoke();
            yield return WaitFor(SceneId.Foundry);
            Assert.AreNotSame(first, root.Game.Session);
            Assert.AreEqual(SessionOutcome.InProgress, root.Game.Session.Outcome);
        }

        [UnityTest] public IEnumerator LockedMode_AndDoubleTap_AreRejected()
        {
            yield return OpenMenu();
            var root = GameRoot.Instance;
            Assert.IsFalse(root.Game.StartSession(GameModeId.TeamBattle, CombatExperience.Foundry));
            Assert.IsFalse(root.Scenes.IsTransitioning);
            Assert.IsTrue(root.Game.StartSession(GameModeId.SoloSurvival, CombatExperience.Foundry));
            var session = root.Game.Session;
            Assert.IsFalse(root.Game.StartSession(GameModeId.BossBattles, CombatExperience.RealWorldAR));
            Assert.AreSame(session, root.Game.Session);
            yield return WaitFor(SceneId.Foundry);
        }

        [UnityTest] public IEnumerator GameRoot_StaysSingle_AcrossScenes()
        {
            yield return OpenMenu();
            Assert.AreEqual(1, Object.FindObjectsByType<GameRoot>(FindObjectsSortMode.None).Length);
        }
    }
}
