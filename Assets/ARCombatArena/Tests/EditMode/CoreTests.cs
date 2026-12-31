using System;
using System.IO;
using ARCombatArena.Core;
using ARCombatArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace ARCombatArena.Tests
{
    public sealed class SaveServiceTests
    {
        private string dir;
        private string Main => Path.Combine(dir, "save.json");

        [SetUp] public void SetUp() => dir = Path.Combine(Path.GetTempPath(), "arca-" + Guid.NewGuid().ToString("N"));
        [TearDown] public void TearDown() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

        private SaveService Loaded() { var s = new SaveService(dir); s.Load(); return s; }

        [Test] public void MissingFile_LoadsDefaults()
        {
            Assert.AreEqual(0, Loaded().Data.profile.totalXp);
            Assert.IsTrue(Loaded().Data.settings.haptics);
        }

        [Test] public void SavedValues_SurviveReload()
        {
            var save = Loaded();
            save.Data.profile.totalXp = 1250;
            save.Data.settings.haptics = false;
            save.Data.lastMode = GameModeId.BossBattles;
            Assert.IsTrue(save.Save());
            var again = Loaded().Data;
            Assert.AreEqual(1250, again.profile.totalXp);
            Assert.IsFalse(again.settings.haptics);
            Assert.AreEqual(GameModeId.BossBattles, again.lastMode);
        }

        [TestCase("{ broken")]
        [TestCase("")]
        [TestCase("{\"version\":999}")]
        public void UnreadableMain_RestoresBackup_AndNextSaveKeepsIt(string corrupt)
        {
            var save = Loaded();
            save.Data.profile.totalXp = 100; save.Save();
            save.Data.profile.totalXp = 200; save.Save();
            File.WriteAllText(Main, corrupt);

            var recovered = Loaded();
            Assert.AreEqual(100, recovered.Data.profile.totalXp);
            recovered.Save();
            File.WriteAllText(Main, corrupt);
            Assert.AreEqual(100, Loaded().Data.profile.totalXp);
        }
    }

    public sealed class GameSessionTests
    {
        [Test] public void FirstOutcomeWins()
        {
            var mode = ScriptableObject.CreateInstance<GameModeDefinition>();
            var session = new GameSession(mode, CombatExperience.Foundry, 10);
            Assert.Throws<ArgumentException>(() => session.End(SessionOutcome.InProgress, 11));
            Assert.IsTrue(session.End(SessionOutcome.Defeated, 75));
            Assert.IsFalse(session.End(SessionOutcome.Completed, 90));
            Assert.AreEqual(SessionOutcome.Defeated, session.Outcome);
            Assert.AreEqual(65, session.DurationSeconds);
            UnityEngine.Object.DestroyImmediate(mode);
        }

        [Test] public void PausedTime_IsNotCounted()
        {
            var mode = ScriptableObject.CreateInstance<GameModeDefinition>();
            var session = new GameSession(mode, CombatExperience.Foundry, 0);
            session.Pause(10); session.Pause(12); session.Resume(30);
            session.Pause(40);
            session.End(SessionOutcome.Abandoned, 100);
            Assert.AreEqual(20, session.DurationSeconds);
            UnityEngine.Object.DestroyImmediate(mode);
        }

        [TestCase(0, "00:00")]
        [TestCase(65.9, "01:05")]
        [TestCase(3725, "62:05")]
        public void TimeFormatting(double seconds, string expected) => Assert.AreEqual(expected, ResultsController.FormatTime(seconds));
    }

    public sealed class GameStateTests
    {
        [Test] public void NormalRoute_IsAccepted_AndReported()
        {
            var states = new GameStateMachine();
            int changes = 0;
            states.Changed += (_, __) => changes++;
            var route = new[] { GameState.Loading, GameState.MainMenu, GameState.Loading, GameState.ModeSelect, GameState.Loading,
                GameState.Playing, GameState.Paused, GameState.Playing, GameState.Paused, GameState.Loading, GameState.Results };
            foreach (var next in route) Assert.IsTrue(states.TryChange(next), next.ToString());
            Assert.AreEqual(route.Length, changes);
        }

        [TestCase(GameState.MainMenu, GameState.Paused)]
        [TestCase(GameState.MainMenu, GameState.Playing)]
        [TestCase(GameState.Playing, GameState.Results)]
        [TestCase(GameState.Paused, GameState.Paused)]
        [TestCase(GameState.Loading, GameState.Loading)]
        [TestCase(GameState.Results, GameState.Booting)]
        public void InvalidChange_IsRejected(GameState from, GameState to) => Assert.IsFalse(GameStateMachine.CanChange(from, to));
    }

    public sealed class PlayerProfileTests
    {
        [TestCase("  Nova  ", "Nova")]
        [TestCase("", PlayerProfile.DefaultName)]
        [TestCase(null, PlayerProfile.DefaultName)]
        [TestCase("<b>X</b>", "bX/b")]
        [TestCase("ABCDEFGHIJKLMNOPQRST", "ABCDEFGHIJKLMNOP")]
        public void Rename_CleansInput(string input, string expected)
        {
            var profile = new PlayerProfile();
            profile.Rename(input);
            Assert.AreEqual(expected, profile.displayName);
        }

        [Test] public void OlderSave_WithoutNewFields_StillLoads()
        {
            var data = JsonUtility.FromJson<SaveData>("{\"version\":1,\"profile\":{\"displayName\":\"Nova\",\"totalXp\":5}}");
            Assert.AreEqual("Nova", data.profile.displayName);
            Assert.AreEqual(0, data.profile.sessionsPlayed);
        }
    }

    public sealed class SafeAreaTests
    {
        [Test] public void IPhone14ProMaxLandscape_ClearsIslandAndHomeIndicator()
        {
            // 59 pt side insets and a 21 pt bottom inset at 3x.
            SafeAreaFitter.Anchors(new Rect(177, 63, 2796 - 354, 1290 - 63), new Vector2Int(2796, 1290), out var min, out var max);
            Assert.AreEqual(177f / 2796f, min.x, 1e-4f);
            Assert.AreEqual(63f / 1290f, min.y, 1e-4f);
            Assert.AreEqual(1f - 177f / 2796f, max.x, 1e-4f);
            Assert.AreEqual(1f, max.y, 1e-4f);
        }
    }
}
