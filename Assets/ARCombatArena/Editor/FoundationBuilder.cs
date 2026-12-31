using System.Collections.Generic;
using System.IO;
using System.Linq;
using ARCombatArena.Core;
using ARCombatArena.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ARCombatArena.EditorTools
{
    /// <summary>
    /// Creates the Phase 1 data assets, GameRoot prefab and scenes.
    /// It overwrites those scenes, so it asks first when run from the menu.
    /// </summary>
    public static class FoundationBuilder
    {
        private const string Root = "Assets/ARCombatArena";
        public const string ScenesDir = Root + "/Scenes";
        private const string ModesDir = Root + "/Data/GameModes";
        private const string CatalogPath = Root + "/Data/GameModeCatalog.asset";
        public const string GameRootPath = Root + "/Resources/" + GameRoot.ResourcePath + ".prefab";

        public static string ScenePath(SceneId id) => $"{ScenesDir}/{id}.unity";

        [MenuItem("AR Combat Arena/Rebuild Foundation")]
        private static void RebuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild Foundation",
                "This recreates the six foundation scenes and the GameRoot prefab. Manual edits to them will be lost.", "Rebuild", "Cancel")) Run();
        }

        /// <summary>Batch entry point: -executeMethod ARCombatArena.EditorTools.FoundationBuilder.Run</summary>
        public static void Run()
        {
            ProjectConfigurator.Apply();
            foreach (var dir in new[] { ScenesDir, ModesDir, Root + "/Resources" }) Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
            UiSprites.Generate();
            CombatBuilder.BuildAssets();

            BuildCatalog();
            BuildGameRoot();
            BuildBoot();
            BuildMainMenu();
            BuildModeSelect();
            BuildArCombat();
            BuildFoundry();
            BuildResults();

            EditorBuildSettings.scenes = System.Enum.GetValues(typeof(SceneId)).Cast<SceneId>()
                .Select(id => new EditorBuildSettingsScene(ScenePath(id), true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("[Foundation] Rebuild complete.");
        }

        private static void BuildCatalog()
        {
            var modes = new List<GameModeDefinition>
            {
                Mode(GameModeId.SoloSurvival, "Solo Survival", "Hold out against escalating waves of machines for as long as you can."),
                Mode(GameModeId.SoloMissions, "Solo Missions", "Complete objectives against scripted enemy deployments."),
                Mode(GameModeId.BossBattles, "Boss Battles", "Take on a single heavy machine with several phases and exposed weak points."),
                Mode(GameModeId.PracticeArena, "Practice Arena", "Test weapons and aim at your own pace, with nothing at stake."),
                Mode(GameModeId.Duel1v1, "1v1 Duel", "One opponent. One arena.", true),
                Mode(GameModeId.TeamBattle, "Team Battle", "Squad against squad.", true),
                Mode(GameModeId.FreeForAll, "Free-for-All", "Every player for themselves.", true)
            };
            
            var catalog = LoadOrCreate<GameModeCatalog>(CatalogPath);
            catalog.SetModes(modes);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        private static GameModeDefinition Mode(GameModeId id, string title, string description, bool multiplayer = false)
        {
            var mode = LoadOrCreate<GameModeDefinition>($"{ModesDir}/{id}.asset");
            mode.Configure(id, title, description, multiplayer, !multiplayer); // Multiplayer opens in Phase 9.
            EditorUtility.SetDirty(mode);
            return mode;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void BuildGameRoot()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Loaded after NewScene, which unloads assets that only a local variable refers to.
            var catalog = AssetDatabase.LoadAssetAtPath<GameModeCatalog>(CatalogPath);
            var go = new GameObject(GameRoot.ResourcePath);
            var flow = go.AddComponent<SceneFlow>();

            var canvas = UiFactory.Canvas("TransitionOverlay", 1000, go.transform);
            var group = canvas.gameObject.AddComponent<CanvasGroup>();
            var shade = UiFactory.Image(UiFactory.Rect("Shade", canvas, 0, 0, 1, 1), null, UiPalette.Void);
            shade.raycastTarget = true;
            UiFactory.Text("Label", canvas, 0.3f, 0.5f, 0.7f, 0.6f, "LOADING", 28, UiPalette.Cyan, TextAlignmentOptions.Center, true, 14);
            var track = UiFactory.Rect("Track", canvas, 0.36f, 0.47f, 0.64f, 0.47f);
            track.sizeDelta = new Vector2(0, 4);
            UiFactory.Image(track, null, UiPalette.Line);
            var fill = UiFactory.Rect("Fill", track, 0, 0, 0, 1);
            UiFactory.Image(fill, null, UiPalette.Cyan);
            UiFactory.Wire(flow, ("overlay", group), ("progressFill", fill));

            var root = go.AddComponent<GameRoot>();
            var game = go.AddComponent<GameManager>();
            UiFactory.Wire(root, ("modes", catalog), ("scenes", flow), ("game", game));
            PrefabUtility.SaveAsPrefabAsset(go, GameRootPath);
            Object.DestroyImmediate(go);
        }

        private static RectTransform NewScreen(out RectTransform safe)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UiPalette.Void;
            camera.GetUniversalAdditionalCameraData();
            UiFactory.EventSystem();
            var canvas = UiFactory.Canvas("Canvas", 0);
            UiFactory.Backdrop(canvas);
            safe = UiFactory.Safe(canvas);
            return canvas;
        }

        private static void SaveScene(SceneId id) =>
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath(id));

        private static void BuildBoot()
        {
            NewScreen(out var safe);
            var block = UiFactory.Rect("Title", safe, 0.1f, 0.3f, 0.9f, 0.75f);
            UiFactory.Text("Name", block, 0, 0.45f, 1, 1, "AR COMBAT ARENA", 104, UiPalette.Text, TextAlignmentOptions.Center, true, 10);
            UiFactory.Text("Tagline", block, 0, 0.12f, 1, 0.42f, "Enter Reality. Experience the Battle.", 34, UiPalette.Cyan, TextAlignmentOptions.Center, false, 3);
            UiFactory.Entrance(block, new Vector2(0, -24), 0);
            new GameObject("BootController", typeof(BootController));
            SaveScene(SceneId.Boot);
        }

        private static void BuildMainMenu()
        {
            NewScreen(out var safe);
            var hero = UiFactory.Rect("Hero", safe, 0, 0, 0.6f, 1);
            UiFactory.Text("Name", hero, 0, 0.6f, 1, 0.84f, "AR COMBAT ARENA", 92, UiPalette.Text, TextAlignmentOptions.BottomLeft, true, 6);
            UiFactory.Text("Tagline", hero, 0, 0.49f, 1, 0.59f, "Enter Reality. Experience the Battle.", 30, UiPalette.Cyan, TextAlignmentOptions.TopLeft, false, 2);
            var play = UiFactory.Button("Play", hero, 0, 0.2f, 0.52f, 0.37f, "PLAY", true);
            UiFactory.Entrance(hero, new Vector2(-50, 0), 0);

            var panel = UiFactory.Rect("Profile", safe, 0.65f, 0.16f, 1, 0.84f);
            UiFactory.Image(panel, UiSprites.Panel, UiPalette.Panel);
            UiFactory.Image(UiFactory.Rect("Outline", panel, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            UiFactory.Text("NameLabel", panel, 0.06f, 0.84f, 0.94f, 0.95f, "Operator name (tap to change)", 22, UiPalette.Muted);
            var nameInput = UiFactory.Input("NameInput", panel, 0.06f, 0.65f, 0.94f, 0.82f);
            var xp = Row(panel, "XP", 0.43f, 0.59f);
            var sessions = Row(panel, "Sessions", 0.25f, 0.41f);
            var time = Row(panel, "Time played", 0.07f, 0.23f);
            UiFactory.Entrance(panel, new Vector2(50, 0), 0.1f);

            var controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();
            UiFactory.Wire(controller, ("playButton", play), ("nameInput", nameInput), ("xpValue", xp), ("sessionsValue", sessions), ("timeValue", time));
            SaveScene(SceneId.MainMenu);
        }

        private static void BuildModeSelect()
        {
            NewScreen(out var safe);

            var header = UiFactory.Rect("Header", safe, 0, 0.86f, 1, 1);
            UiFactory.Text("Name", header, 0, 0.36f, 0.62f, 1, "SELECT MISSION", 56, UiPalette.Text, TextAlignmentOptions.Left, true, 5);
            UiFactory.Text("Hint", header, 0, 0, 0.62f, 0.36f, "Pick a battlefield and a mode, then deploy.", 22, UiPalette.Cyan);
            var back = UiFactory.Button("Back", header, 0.84f, 0.2f, 1, 0.95f, "BACK", false);

            var left = UiFactory.Rect("Experience", safe, 0, 0, 0.31f, 0.82f);
            UiFactory.Text("Heading", left, 0, 0.93f, 1, 1, "Choose your battlefield", 24, UiPalette.Muted);
            var arCard = UiFactory.Card("RealWorldAR", left, 0, 0.475f, 1, 0.91f, 38);
            var foundryCard = UiFactory.Card("Foundry", left, 0, 0, 1, 0.435f, 38);
            UiFactory.Entrance(left, new Vector2(-50, 0), 0.05f);

            var right = UiFactory.Rect("Modes", safe, 0.335f, 0, 1, 0.82f);
            UiFactory.Text("Heading", right, 0, 0.93f, 1, 1, "Choose a mode", 24, UiPalette.Muted);
            var cards = new Object[7];
            const float gap = 0.015f;
            for (int i = 0; i < cards.Length; i++)
            {
                bool solo = i < 4;
                int columns = solo ? 4 : 3, column = solo ? i : i - 4;
                float width = (1f - gap * (columns - 1)) / columns, x = column * (width + gap);
                cards[i] = UiFactory.Card(((GameModeId)i).ToString(), right, x, solo ? 0.62f : 0.33f, x + width, solo ? 0.91f : 0.59f, 27);
            }

            var detail = UiFactory.Rect("Detail", right, 0, 0, 1, 0.29f);
            UiFactory.Image(detail, UiSprites.Panel, UiPalette.Panel);
            var title = UiFactory.Text("ModeTitle", detail, 0.03f, 0.56f, 0.64f, 0.88f, "", 36, UiPalette.Text, TextAlignmentOptions.Left, true, 3);
            var description = UiFactory.Text("ModeDescription", detail, 0.03f, 0.12f, 0.64f, 0.54f, "", 23, UiPalette.Muted, TextAlignmentOptions.TopLeft);
            var deploy = UiFactory.Button("Deploy", detail, 0.68f, 0.2f, 0.97f, 0.8f, "DEPLOY", true);
            UiFactory.Entrance(right, new Vector2(50, 0), 0.12f);

            var controller = new GameObject("ModeSelectController").AddComponent<ModeSelectController>();
            UiFactory.Wire(controller, ("arCard", arCard), ("foundryCard", foundryCard), ("backButton", back),
                ("modeTitle", title), ("modeDescription", description), ("deployButton", deploy));
            UiFactory.WireArray(controller, "modeCards", cards);
            SaveScene(SceneId.ModeSelect);
        }

        private static void BuildArCombat()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = ArSceneBuilder.BuildRig();
            UiFactory.EventSystem();
            var safe = UiFactory.Safe(UiFactory.Canvas("Canvas", 0));
            CombatBuilder.BuildScene(rig, safe);
            BuildSessionControls(safe);
            SaveScene(SceneId.ARCombat);
        }

        private static void BuildFoundry()
        {
            NewScreen(out var safe);
            var block = UiFactory.Rect("Notice", safe, 0.15f, 0.36f, 0.85f, 0.72f);
            UiFactory.Text("Title", block, 0, 0.45f, 1, 1, "FOUNDRY", 84, UiPalette.Text, TextAlignmentOptions.Center, true, 8);
            UiFactory.Text("Note", block, 0, 0.1f, 1, 0.4f, "The Foundry combat level arrives in Phase 6.", 28, UiPalette.Muted, TextAlignmentOptions.Center);
            UiFactory.Entrance(block, new Vector2(0, -24), 0);
            BuildSessionControls(safe);
            SaveScene(SceneId.Foundry);
        }

        /// <summary>Mode name, pause button and pause menu, shared by both gameplay scenes.</summary>
        private static void BuildSessionControls(RectTransform safe)
        {
            var mode = UiFactory.Text("Mode", safe, 0, 0.9f, 0.34f, 1, "", 30, UiPalette.Cyan, TextAlignmentOptions.TopLeft, true, 4);
            var pause = UiFactory.Button("Pause", safe, 0.85f, 0.88f, 1, 1, "PAUSE", false);

            var overlay = UiFactory.Rect("PauseOverlay", safe.root, 0, 0, 1, 1);
            var group = overlay.gameObject.AddComponent<CanvasGroup>();
            var shade = UiPalette.Void; shade.a = 0.85f;
            UiFactory.Image(overlay, null, shade).raycastTarget = true;
            var box = UiFactory.Rect("Panel", overlay, 0.25f, 0.18f, 0.75f, 0.84f);
            UiFactory.Image(box, UiSprites.Panel, UiPalette.Void);
            UiFactory.Image(UiFactory.Rect("Outline", box, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            UiFactory.Text("Title", overlay, 0.2f, 0.62f, 0.8f, 0.8f, "PAUSED", 72, UiPalette.Text, TextAlignmentOptions.Center, true, 8);
            var resume = UiFactory.Button("Resume", overlay, 0.36f, 0.42f, 0.64f, 0.55f, "RESUME", true);
            var end = UiFactory.Button("EndSession", overlay, 0.36f, 0.25f, 0.64f, 0.38f, "END SESSION", false);
            var controller = new GameObject("GameplayShellController").AddComponent<GameplayShellController>();
            UiFactory.Wire(controller, ("modeLabel", mode), ("pauseButton", pause), ("pausePanel", group), ("resumeButton", resume), ("endButton", end));
        }

        private static void BuildResults()
        {
            NewScreen(out var safe);
            var heading = UiFactory.Text("Heading", safe, 0.1f, 0.74f, 0.9f, 0.94f, "NO SESSION", 80, UiPalette.Text, TextAlignmentOptions.Center, true, 8);
            var panel = UiFactory.Rect("Summary", safe, 0.24f, 0.27f, 0.76f, 0.73f);
            UiFactory.Image(panel, UiSprites.Panel, UiPalette.Panel);
            UiFactory.Image(UiFactory.Rect("Outline", panel, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            var mode = Row(panel, "Mode", 0.80f, 0.95f);
            var experience = Row(panel, "Battlefield", 0.65f, 0.80f);
            var score = Row(panel, "Score", 0.50f, 0.65f);
            var wave = Row(panel, "Wave reached", 0.35f, 0.50f);
            var kills = Row(panel, "Robots destroyed", 0.20f, 0.35f);
            var time = Row(panel, "Time", 0.05f, 0.20f);
            UiFactory.Entrance(panel, new Vector2(0, -30), 0.05f);
            var menu = UiFactory.Button("Menu", safe, 0.24f, 0.1f, 0.49f, 0.23f, "MAIN MENU", false);
            var replay = UiFactory.Button("Replay", safe, 0.51f, 0.1f, 0.76f, 0.23f, "PLAY AGAIN", true);
            var controller = new GameObject("ResultsController").AddComponent<ResultsController>();
            UiFactory.Wire(controller, ("heading", heading), ("modeValue", mode), ("experienceValue", experience), ("scoreValue", score), ("waveValue", wave), ("killsValue", kills),
                ("timeValue", time), ("menuButton", menu), ("replayButton", replay));
            SaveScene(SceneId.Results);
        }

        private static TMP_Text Row(Transform panel, string label, float y0, float y1)
        {
            UiFactory.Text(label + "Label", panel, 0.06f, y0, 0.45f, y1, label, 28, UiPalette.Muted);
            return UiFactory.Text(label + "Value", panel, 0.45f, y0, 0.94f, y1, "-", 30, UiPalette.Text, TextAlignmentOptions.Right, true);
        }
    }
}
