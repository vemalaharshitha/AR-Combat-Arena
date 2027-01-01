using UnityEngine.UI;
using System.Linq;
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

        [UnityTest] public IEnumerator Menu_ShowsTheCity_AndItsPanelsWork()
        {
            yield return OpenMenu();
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            yield return new WaitForSecondsRealtime(3.5f);
            yield return Snapshot.Take("Menu_Main");
            var pages = new (Button button, MenuPage page, string name)[] { (menu.LoadoutButton, menu.Loadout, "Loadout"), (menu.ShopButton, menu.Shop, "Shop"), (menu.AchievementsButton, menu.AchievementList, "Achievements"),
                (menu.ProfileButton, menu.ProfileDetails, "Profile"), (menu.SettingsButton, menu.Settings, "Settings") };
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].button.onClick.Invoke();
                Assert.AreSame(pages[i].page, menu.Page);
                foreach (var other in pages) Assert.AreEqual(other.page == menu.Page, other.page.GetComponent<UiPanel>().IsOpen, "One panel at a time");
                yield return new WaitForSecondsRealtime(1.3f);
                yield return Snapshot.Take("Menu_" + pages[i].name);
                menu.CloseButtons[i].onClick.Invoke();
                Assert.IsNull(menu.Page);
            }
            menu.PlayButton.onClick.Invoke();
            yield return WaitFor(SceneId.ModeSelect);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Snapshot.Take("Menu_Modes");
        }

        [UnityTest] public IEnumerator Settings_ReallyChangeTheGame_AndAreKept()
        {
            yield return OpenMenu();
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            menu.SettingsButton.onClick.Invoke();
            var page = menu.Settings;
            var root = GameRoot.Instance;
            int before = QualitySettings.GetQualityLevel();
            while (page.Quality.Index > 0) page.Quality.Previous.onClick.Invoke();
            Assert.AreEqual(0, QualitySettings.GetQualityLevel());
            var low = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Assert.Less(low.renderScale, 1f, "Low really draws fewer pixels");
            for (int i = 1; i < 4; i++)
            {
                page.Quality.Next.onClick.Invoke();
                Assert.AreEqual(i, QualitySettings.GetQualityLevel());
                Assert.AreEqual(i, root.Save.Data.settings.quality);
                yield return null;
            }
            Assert.IsFalse(page.Quality.Next.interactable);

            page.Master.value = 1f; page.Music.value = 1f; page.Ambience.value = 1f;
            yield return new WaitForSecondsRealtime(2f);
            Assert.Greater(root.Sound.MusicVolume, 0.5f);
            Assert.Greater(root.Sound.AmbienceVolume, 0.5f);
            page.Music.value = 0f;
            yield return null; yield return null;
            Assert.AreEqual(0f, root.Sound.MusicVolume, "Music has its own volume");
            Assert.Greater(root.Sound.AmbienceVolume, 0.5f);
            page.Ambience.value = 0.5f; page.Master.value = 0.5f;
            yield return null; yield return null;
            Assert.AreEqual(0.25f, root.Sound.AmbienceVolume, 0.03f);
            page.Effects.value = 0.25f;
            page.Mouse.value = 2f; page.Touch.value = 0.5f;
            page.Invert.isOn = true; page.Vibration.isOn = false;
            menu.CloseButtons[4].onClick.Invoke();

            var kept = new SaveService(Application.persistentDataPath);
            kept.Load();
            var s = kept.Data.settings;
            Assert.AreEqual((3, 0.5f, 0f, 0.25f, 0.5f, 2f, 0.5f, true, false), (s.quality, s.masterVolume, s.musicVolume, s.sfxVolume, s.ambienceVolume, s.mouseSensitivity, s.touchSensitivity, s.invertLook, s.haptics));
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new GameSettings()), root.Save.Data.settings);
            QualitySettings.SetQualityLevel(before, true);
        }

        [UnityTest] public IEnumerator Shop_And_Loadout_ChangeWhatThePlayerCarries()
        {
            yield return OpenMenu();
            var menu = Object.FindFirstObjectByType<MainMenuController>();
            var profile = GameRoot.Instance.Save.Data.profile;
            string kept = JsonUtility.ToJson(profile);
            profile.weapons.Clear(); profile.finishes.Clear();
            profile.finish = 0; profile.primary = WeaponId.PulseRifle; profile.secondary = WeaponId.Sidearm;
            profile.totalXp = 0; profile.credits = 99999;
            menu.ShopButton.onClick.Invoke();
            var shop = menu.Shop;
            shop.Weapons[(int)WeaponId.Breacher].Button.onClick.Invoke();
            Assert.AreEqual((int)WeaponId.Breacher, menu.Stage.Weapon, "The weapon is shown in 3D");
            Assert.IsFalse(shop.Buy.interactable, "Level 1 is too low");
            profile.totalXp = Progression.XpFor(5); profile.credits = 1000;
            shop.Show((int)WeaponId.Breacher);
            Assert.IsFalse(shop.Buy.interactable, "Too few credits");
            profile.credits = 5000;
            shop.Show((int)WeaponId.Breacher);
            shop.Buy.onClick.Invoke();
            StringAssert.StartsWith("CONFIRM", shop.BuyText);
            Assert.IsFalse(profile.Owns(WeaponId.Breacher), "One press does not pay yet");
            shop.Buy.onClick.Invoke();
            Assert.IsTrue(profile.Owns(WeaponId.Breacher));
            Assert.AreEqual(3500, profile.credits);
            shop.Finishes[1].Button.onClick.Invoke();
            shop.Buy.onClick.Invoke(); shop.Buy.onClick.Invoke();
            Assert.AreEqual(2700, profile.credits);
            shop.Buy.onClick.Invoke();
            Assert.AreEqual(1, profile.finish);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Snapshot.Take("Menu_Finish");

            menu.OpenLoadout();
            menu.Loadout.Weapons[(int)WeaponId.Breacher].Button.onClick.Invoke();
            menu.Loadout.Equip.onClick.Invoke();
            Assert.AreEqual(WeaponId.Breacher, profile.primary);
            menu.Loadout.Slots[1].Button.onClick.Invoke();
            menu.Loadout.Weapons[(int)WeaponId.PulseRifle].Button.onClick.Invoke();
            menu.Loadout.Equip.onClick.Invoke();
            Assert.AreEqual(WeaponId.PulseRifle, profile.secondary);
            menu.Stage.Turn(120f);
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.AreEqual(120f, menu.Stage.Turned, 3f);
            yield return Snapshot.Take("Menu_LoadoutTurned");
            menu.Loadout.Weapons[(int)WeaponId.Longshot].Button.onClick.Invoke();
            menu.Loadout.Equip.onClick.Invoke();
            Assert.AreSame(menu.Shop, menu.Page, "A weapon that is not owned leads to the shop");

            GameRoot.Instance.Game.StartSession(GameModeId.PracticeArena, CombatExperience.Foundry);
            yield return WaitFor(SceneId.Foundry);
            var director = Object.FindFirstObjectByType<ARCombatArena.Combat.CombatDirector>();
            Assert.IsTrue(director.Begin(director.Variants.First(v => v.mode == GameModeId.PracticeArena)));
            Assert.AreEqual(WeaponId.Breacher, director.WeaponId, "The fight starts with what was equipped");
            JsonUtility.FromJsonOverwrite(kept, profile);
        }

        [UnityTest] public IEnumerator Multiplayer_OpensTheMatches_AndDifficultyIsRemembered()
        {
            yield return OpenMenu();
            GameRoot.Instance.Save.Data.lastMode = GameModeId.SoloSurvival;
            Object.FindFirstObjectByType<MainMenuController>().MultiplayerButton.onClick.Invoke();
            yield return WaitFor(SceneId.ModeSelect);
            var modes = Object.FindFirstObjectByType<ModeSelectController>();
            Assert.AreEqual(GameModeId.Duel1v1, modes.Mode);
            for (int i = 0; i < modes.ModeCards.Length; i++)
            {
                modes.ModeCards[i].Button.onClick.Invoke();
                Assert.AreEqual((GameModeId)i, modes.Mode);
                Assert.AreEqual(1, modes.ModeCards.Count(c => c.Selected));
            }
            modes.FoundryCard.Button.onClick.Invoke();
            modes.DifficultyCards[2].Button.onClick.Invoke();
            modes.DeployButton.onClick.Invoke();
            yield return WaitFor(SceneId.Foundry);
            Assert.AreEqual(Difficulty.Elite, GameRoot.Instance.Game.Session.Difficulty);
            Assert.AreEqual(Difficulty.Elite, GameRoot.Instance.Save.Data.lastDifficulty);
            var first = GameRoot.Instance.Game.Session;
            var shell = Object.FindFirstObjectByType<GameplayShellController>();
            shell.PauseButton.onClick.Invoke();
            yield return Snapshot.Take("Pause");
            shell.RestartButton.onClick.Invoke();
            yield return WaitFor(SceneId.Foundry);
            Assert.AreNotSame(first, GameRoot.Instance.Game.Session);
            Assert.AreEqual(Difficulty.Elite, GameRoot.Instance.Game.Session.Difficulty);
            Assert.AreEqual(1f, Time.timeScale);
            GameRoot.Instance.Save.Data.lastDifficulty = Difficulty.Veteran;
        }

        [UnityTest] public IEnumerator Boot_ContinuesToMenu()
        {
            SceneManager.LoadScene(nameof(SceneId.Boot));
            yield return null;
            yield return WaitFor(SceneId.MainMenu);
            Assert.IsNotNull(Object.FindFirstObjectByType<MainMenuController>());
        }

        [UnityTest] public IEnumerator EveryMode_RunsMenuToResultsAndBack([Values] CombatExperience experience)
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

        [UnityTest] public IEnumerator DoubleTap_IsRejected()
        {
            yield return OpenMenu();
            var root = GameRoot.Instance;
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
