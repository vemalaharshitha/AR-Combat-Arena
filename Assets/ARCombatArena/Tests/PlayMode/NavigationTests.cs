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
            GameRoot.Instance.Scenes.TryGo(SceneId.MainMenu);
            yield return WaitFor(SceneId.MainMenu);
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
                yield return OpenMenu();
                var menu = Object.FindFirstObjectByType<MainMenuController>();
                menu.Select(experience);
                menu.Select(mode.Id);
                menu.Deploy();
                yield return WaitFor(scene);
                Assert.AreEqual(mode.Id, GameRoot.Instance.Session.Mode.Id);

                Object.FindFirstObjectByType<GameplayShellController>().EndButton.onClick.Invoke();
                yield return WaitFor(SceneId.Results);
                Assert.AreEqual(SessionOutcome.Abandoned, GameRoot.Instance.Session.Outcome);
                Assert.Greater(GameRoot.Instance.Session.DurationSeconds, 0);

                Object.FindFirstObjectByType<ResultsController>().MenuButton.onClick.Invoke();
                yield return WaitFor(SceneId.MainMenu);
                menu = Object.FindFirstObjectByType<MainMenuController>();
                Assert.AreEqual(mode.Id, menu.Mode, "Menu should remember the last mode");
                Assert.AreEqual(experience, menu.Experience, "Menu should remember the last battlefield");
            }
        }

        [UnityTest] public IEnumerator PlayAgain_StartsFreshSession()
        {
            yield return OpenMenu();
            var root = GameRoot.Instance;
            Assert.IsTrue(root.StartSession(GameModeId.PracticeArena, CombatExperience.Foundry));
            yield return WaitFor(SceneId.Foundry);
            var first = root.Session;
            root.EndSession(SessionOutcome.Abandoned);
            yield return WaitFor(SceneId.Results);
            Object.FindFirstObjectByType<ResultsController>().ReplayButton.onClick.Invoke();
            yield return WaitFor(SceneId.Foundry);
            Assert.AreNotSame(first, root.Session);
            Assert.AreEqual(SessionOutcome.InProgress, root.Session.Outcome);
        }

        [UnityTest] public IEnumerator LockedMode_AndDoubleTap_AreRejected()
        {
            yield return OpenMenu();
            var root = GameRoot.Instance;
            Assert.IsFalse(root.StartSession(GameModeId.TeamBattle, CombatExperience.Foundry));
            Assert.IsFalse(root.Scenes.IsTransitioning);
            Assert.IsTrue(root.StartSession(GameModeId.SoloSurvival, CombatExperience.Foundry));
            var session = root.Session;
            Assert.IsFalse(root.StartSession(GameModeId.BossBattles, CombatExperience.RealWorldAR));
            Assert.AreSame(session, root.Session);
            yield return WaitFor(SceneId.Foundry);
        }

        [UnityTest] public IEnumerator GameRoot_StaysSingle_AcrossScenes()
        {
            yield return OpenMenu();
            Assert.AreEqual(1, Object.FindObjectsByType<GameRoot>(FindObjectsSortMode.None).Length);
        }
    }
}
