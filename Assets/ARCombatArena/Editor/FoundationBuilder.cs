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
    /// Creates the data assets, GameRoot prefab and scenes.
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
            MenuArt.Generate();
            Surfaces.Generate();
            HeroFactory.BuildAssets();
            CombatBuilder.BuildAssets();

            BuildCatalog();
            BuildMainMenu(); // First: the other screens use pictures of its 3D scene.
            BuildGameRoot();
            BuildBoot();
            BuildArCombat();
            BuildFoundry();
            BuildModeSelect(); // After both battlefields, whose pictures it shows.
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
                Mode(GameModeId.SoloMissions, "Solo Missions", "Three missions: hold out, recover data cores, or destroy reactors."),
                Mode(GameModeId.BossBattles, "Boss Battles", "Fight the Warden in three phases and hit its core when it opens."),
                Mode(GameModeId.PracticeArena, "Practice Arena", "Basic training, free practice and a timed accuracy drill."),
                Mode(GameModeId.Duel1v1, "1v1 Duel", "You against one AI operator. Every kill is a point.", true),
                Mode(GameModeId.TeamBattle, "Team Battle", "You and two AI allies against three rivals. Eliminate them or hold the zone.", true),
                Mode(GameModeId.FreeForAll, "Free-for-All", "Three AI operators who fight you and each other. The first to seven wins.", true)
            };
            
            var catalog = LoadOrCreate<GameModeCatalog>(CatalogPath);
            catalog.SetModes(modes);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        private static GameModeDefinition Mode(GameModeId id, string title, string description, bool multiplayer = false)
        {
            var mode = LoadOrCreate<GameModeDefinition>($"{ModesDir}/{id}.asset");
            mode.Configure(id, title, description, multiplayer, true);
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
            UiFactory.Image(UiFactory.Rect("Shade", canvas, 0, 0, 1, 1), null, UiPalette.Void).raycastTarget = true;
            UiFactory.Art(canvas, MenuArt.Import("Loading", Vector4.zero, false, true));
            var dark = UiPalette.Void; dark.a = 0.9f;
            UiFactory.Image(UiFactory.Rect("LeftShade", canvas, 0, 0, 0.7f, 1), MenuArt.Fade, dark);
            var safe = UiFactory.Safe(canvas);
            UiFactory.Image(UiFactory.Rect("Logo", safe, 0.01f, 0.36f, 0.4f, 0.72f), MenuArt.Logo, Color.white).preserveAspect = true;
            UiFactory.Text("Label", safe, 0.02f, 0.14f, 0.3f, 0.19f, "LOADING", 24, UiPalette.Cyan, TextAlignmentOptions.Left, true, 12);
            var tip = UiFactory.Text("Tip", safe, 0.02f, 0.03f, 0.8f, 0.09f, "", 24, UiPalette.Text);
            UiFactory.Wire(tip.gameObject.AddComponent<LoadingTips>(), ("overlay", group));
            var track = UiFactory.Rect("Track", safe, 0.02f, 0.115f, 0.98f, 0.115f);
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
            var block = UiFactory.Rect("Title", safe, 0.2f, 0.25f, 0.8f, 0.8f);
            UiFactory.Image(UiFactory.Rect("Logo", block, 0, 0.2f, 1, 1), MenuArt.Logo, Color.white).preserveAspect = true;
            UiFactory.Text("Tagline", block, 0, 0, 1, 0.14f, "ENTER REALITY.  EXPERIENCE THE BATTLE.", 30, UiPalette.Cyan, TextAlignmentOptions.Center, false, 8);
            UiFactory.Entrance(block, new Vector2(0, -24), 0);
            new GameObject("BootController", typeof(BootController));
            SaveScene(SceneId.Boot);
        }

        private static void BuildMainMenu()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageBuilder.Build();
            StageBuilder.TakeArt();
            UiFactory.EventSystem();
            var canvas = UiFactory.Canvas("Canvas", 0);
            var shade = UiPalette.Void; shade.a = 0.82f;
            UiFactory.Image(UiFactory.Rect("LeftShade", canvas, 0, 0, 0.56f, 1), MenuArt.Fade, shade);
            var bar = UiFactory.Rect("BarShade", canvas, 0, 0, 1, 0.155f);
            shade.a = 0.72f;
            UiFactory.Image(bar, null, shade);
            var line = UiFactory.Rect("BarLine", canvas, 0, 0.155f, 1, 0.155f);
            line.sizeDelta = new Vector2(0, 2);
            UiFactory.Image(line, MenuArt.Fade, UiPalette.Cyan);
            var safe = UiFactory.Safe(canvas);

            var front = UiFactory.Rect("Front", safe, 0, 0, 1, 1);
            var frontGroup = front.gameObject.AddComponent<CanvasGroup>();
            var title = UiFactory.Rect("Title", front, 0, 0, 0.5f, 1);
            UiFactory.Image(UiFactory.Rect("Logo", title, 0, 0.575f, 0.92f, 1), MenuArt.Logo, Color.white).preserveAspect = true;
            UiFactory.Text("Tagline", title, 0.02f, 0.49f, 1, 0.56f, "ENTER REALITY.  EXPERIENCE THE BATTLE.", 25, UiPalette.Cyan, TextAlignmentOptions.Left, false, 7);
            UiFactory.Entrance(title, new Vector2(-60, 0), 0.15f);
            var action = UiFactory.Rect("Action", front, 0, 0.24f, 0.5f, 0.45f);
            var play = UiFactory.Button("Play", action, 0, 0.12f, 0.58f, 0.9f, "PLAY", true, 62);
            UiFactory.Text("PlayHint", action, 0.61f, 0.5f, 1, 0.8f, "REAL-WORLD AR", 23, UiPalette.Text, TextAlignmentOptions.BottomLeft, true, 3);
            UiFactory.Text("PlayHint2", action, 0.61f, 0.2f, 1, 0.5f, "or the virtual Foundry", 21, UiPalette.Muted, TextAlignmentOptions.TopLeft);
            UiFactory.Entrance(action, new Vector2(-60, 0), 0.3f);

            var nav = UiFactory.Rect("Navigation", front, 0, -0.03f, 1, 0.125f);
            const float w = 1f / 6f;
            UiFactory.NavItem("Multiplayer", nav, 0, w, MenuArt.Squad, "MULTIPLAYER", false);
            var loadoutButton = UiFactory.NavItem("LoadoutButton", nav, w, 2 * w, MenuArt.Weapon, "LOADOUT", true);
            UiFactory.NavItem("Shop", nav, 2 * w, 3 * w, MenuArt.Shop, "SHOP", false);
            UiFactory.NavItem("Achievements", nav, 3 * w, 4 * w, MenuArt.Trophy, "ACHIEVEMENTS", false);
            var profileButton = UiFactory.NavItem("ProfileButton", nav, 4 * w, 5 * w, MenuArt.Person, "PROFILE", true);
            var settingsButton = UiFactory.NavItem("SettingsButton", nav, 5 * w, 1, MenuArt.Gear, "SETTINGS", true);
            UiFactory.Entrance(nav, new Vector2(0, -40), 0.45f);

            var chip = UiFactory.Button("ProfileChip", front, 0.82f, 0.885f, 1, 1, "", false);
            var icon = UiFactory.Image(UiFactory.Rect("Icon", chip.transform, 0, 0.5f, 0, 0.5f), MenuArt.Person, UiPalette.Cyan);
            icon.rectTransform.sizeDelta = new Vector2(48, 48);
            icon.rectTransform.anchoredPosition = new Vector2(62, 0);
            var chipName = UiFactory.Text("Name", chip.transform, 0.3f, 0.46f, 0.9f, 0.88f, "", 24, UiPalette.Text, TextAlignmentOptions.Left, true, 2);
            var chipXp = UiFactory.Text("Xp", chip.transform, 0.3f, 0.12f, 0.9f, 0.46f, "", 19, UiPalette.Cyan);

            var profile = MenuPanel(safe, "ProfilePanel", "PROFILE", out var profileClose);
            UiFactory.Text("NameLabel", profile.transform, 0.06f, 0.73f, 0.93f, 0.79f, "Your name (tap to change)", 21, UiPalette.Muted);
            var nameInput = UiFactory.Input("NameInput", profile.transform, 0.06f, 0.58f, 0.93f, 0.72f);
            var xp = Row(profile.transform, "XP", 0.42f, 0.54f);
            var best = Row(profile.transform, "Best score", 0.3f, 0.42f);
            var sessions = Row(profile.transform, "Sessions", 0.18f, 0.3f);
            var time = Row(profile.transform, "Time played", 0.06f, 0.18f);

            var settings = MenuPanel(safe, "SettingsPanel", "SETTINGS", out var settingsClose);
            UiFactory.Text("MasterLabel", settings.transform, 0.06f, 0.62f, 0.5f, 0.74f, "Overall volume", 27, UiPalette.Text);
            var master = UiFactory.Slider("Master", settings.transform, 0.5f, 0.62f, 0.9f, 0.74f);
            UiFactory.Text("EffectsLabel", settings.transform, 0.06f, 0.44f, 0.5f, 0.56f, "Sound effects", 27, UiPalette.Text);
            var effects = UiFactory.Slider("Effects", settings.transform, 0.5f, 0.44f, 0.9f, 0.56f);
            UiFactory.Text("VibrationLabel", settings.transform, 0.06f, 0.26f, 0.5f, 0.38f, "Vibration", 27, UiPalette.Text);
            var vibrationState = UiFactory.Text("VibrationState", settings.transform, 0.5f, 0.26f, 0.68f, 0.38f, "", 27, UiPalette.Cyan, TextAlignmentOptions.Left, true);
            var vibration = UiFactory.Toggle("Vibration", settings.transform, 0.7f, 0.27f, 0.92f, 0.37f);

            // Dragging over the hero turns them; the panel lies on the other half of the screen.
            var turn = UiFactory.Rect("TurnArea", canvas, 0.48f, 0, 1, 1);
            UiFactory.Image(turn, null, Color.clear).raycastTarget = true;
            var stage = Object.FindFirstObjectByType<MenuStage>();
            UiFactory.Wire(turn.gameObject.AddComponent<TurnArea>(), ("stage", stage));
            UiFactory.Text("TurnHint", turn, 0.1f, 0.03f, 0.95f, 0.1f, "Drag to turn", 24, UiPalette.Text, TextAlignmentOptions.Center);

            var loadout = MenuPanel(safe, "LoadoutPanel", "LOADOUT", out var loadoutClose);
            // The numbers come from the fight settings, so they are always the real ones.
            var fight = AssetDatabase.LoadAssetAtPath<Combat.SurvivalConfig>(CombatBuilder.DataDir + "/FullSurvival.asset");
            var rifle = fight.weapon;
            UiFactory.Text("Weapon", loadout.transform, 0.06f, 0.72f, 0.95f, 0.81f, "PULSE RIFLE", 32, UiPalette.Cyan, TextAlignmentOptions.Left, true, 3);
            Row(loadout.transform, "Damage per shot", 0.635f, 0.715f).text = rifle.damage.ToString("0");
            Row(loadout.transform, "Shots per minute", 0.555f, 0.635f).text = (60f / rifle.fireInterval).ToString("0");
            Row(loadout.transform, "Magazine / reserve", 0.475f, 0.555f).text = $"{rifle.magazine} / {rifle.reserve}";
            Row(loadout.transform, "Reload", 0.395f, 0.475f).text = rifle.reloadSeconds.ToString("0.0") + " s";
            UiFactory.Text("Armour", loadout.transform, 0.06f, 0.28f, 0.95f, 0.37f, "OPERATOR ARMOUR", 32, UiPalette.Cyan, TextAlignmentOptions.Left, true, 3);
            Row(loadout.transform, "Health", 0.195f, 0.275f).text = fight.player.health.ToString("0");
            Row(loadout.transform, "Shield", 0.115f, 0.195f).text = fight.player.shield.ToString("0");
            UiFactory.Text("More", loadout.transform, 0.06f, 0.03f, 0.95f, 0.1f, "Press Q, or tap the weapon name, to switch in a fight.", 20, UiPalette.Muted);

            var controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();
            UiFactory.Wire(controller, ("playButton", play), ("front", frontGroup), ("profileButton", profileButton), ("profileChip", chip), ("chipName", chipName), ("chipXp", chipXp),
                ("profilePanel", profile), ("profileClose", profileClose), ("nameInput", nameInput), ("xpValue", xp), ("bestValue", best), ("sessionsValue", sessions), ("timeValue", time),
                ("settingsButton", settingsButton), ("settingsPanel", settings), ("settingsClose", settingsClose), ("masterVolume", master), ("effectsVolume", effects), ("vibration", vibration), ("vibrationState", vibrationState),
                ("loadoutButton", loadoutButton), ("loadoutPanel", loadout), ("loadoutClose", loadoutClose), ("turnArea", turn.gameObject), ("stage", stage));
            SaveScene(SceneId.MainMenu);
        }

        private static UiPanel MenuPanel(RectTransform safe, string name, string heading, out Button close)
        {
            var box = UiFactory.Rect(name, safe, 0, 0.19f, 0.47f, 0.98f);
            box.gameObject.AddComponent<CanvasGroup>();
            var fill = UiPalette.Void; fill.a = 0.9f;
            UiFactory.Image(box, UiSprites.Panel, fill).raycastTarget = true;
            UiFactory.Image(UiFactory.Rect("Outline", box, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            UiFactory.Text("Heading", box, 0.06f, 0.83f, 0.8f, 0.95f, heading, 44, UiPalette.Text, TextAlignmentOptions.Left, true, 6);
            close = UiFactory.Button("Close", box, 0.83f, 0.84f, 0.96f, 0.95f, "", false);
            var cross = UiFactory.Image(UiFactory.Rect("Icon", close.transform, 0.5f, 0.5f, 0.5f, 0.5f), MenuArt.Close, UiPalette.Text);
            cross.rectTransform.sizeDelta = new Vector2(46, 46);
            return box.gameObject.AddComponent<UiPanel>();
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
            var arCard = UiFactory.Card("RealWorldAR", left, 0, 0.475f, 1, 0.91f, 38, MenuArt.Import("CardAr", Vector4.zero, false, true));
            var foundryCard = UiFactory.Card("Foundry", left, 0, 0, 1, 0.435f, 38, MenuArt.Import("CardFoundry", Vector4.zero, false, true));
            UiFactory.Entrance(left, new Vector2(-50, 0), 0.05f);

            var right = UiFactory.Rect("Modes", safe, 0.335f, 0, 1, 0.82f);
            UiFactory.Text("Heading", right, 0, 0.93f, 1, 1, "Choose a mode", 24, UiPalette.Muted);
            var cards = new Object[7];
            var icons = new[] { MenuArt.Solo, MenuArt.Flag, MenuArt.Boss, MenuArt.Weapon, MenuArt.Person, MenuArt.Squad, MenuArt.Trophy };
            const float gap = 0.015f;
            for (int i = 0; i < cards.Length; i++)
            {
                bool solo = i < 4;
                int columns = solo ? 4 : 3, column = solo ? i : i - 4;
                float width = (1f - gap * (columns - 1)) / columns, x = column * (width + gap);
                cards[i] = UiFactory.Card(((GameModeId)i).ToString(), right, x, solo ? 0.62f : 0.33f, x + width, solo ? 0.91f : 0.59f, 27, null, icons[i]);
                if (!solo) ((SelectableCard)cards[i]).transform.Find("Icon").GetComponent<UnityEngine.UI.Image>().color = UiPalette.Muted;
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
            CombatBuilder.TakeArt("CardAr", false);
            BuildSessionControls(safe);
            SaveScene(SceneId.ARCombat);
        }

        private static void BuildFoundry()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiFactory.EventSystem();
            var safe = UiFactory.Safe(UiFactory.Canvas("Canvas", 0));
            CombatBuilder.BuildFoundryScene(safe);
            CombatBuilder.TakeArt("CardFoundry", true);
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
            var heading = UiFactory.Text("Heading", safe, 0.1f, 0.74f, 0.9f, 0.94f, "RESULTS", 80, UiPalette.Text, TextAlignmentOptions.Center, true, 8);
            var panel = UiFactory.Rect("Summary", safe, 0.24f, 0.27f, 0.76f, 0.73f);
            UiFactory.Image(panel, UiSprites.Panel, UiPalette.Panel);
            UiFactory.Image(UiFactory.Rect("Outline", panel, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            var mode = Row(panel, "Mode", 0.80f, 0.95f);
            var experience = Row(panel, "Battlefield", 0.65f, 0.80f);
            var score = Row(panel, "Score", 0.50f, 0.65f);
            var wave = Row(panel, "Wave reached", 0.35f, 0.50f);
            var waveLabel = panel.Find("Wave reachedLabel").GetComponent<TMP_Text>();
            var kills = Row(panel, "Robots destroyed", 0.20f, 0.35f);
            var time = Row(panel, "Time", 0.05f, 0.20f);
            UiFactory.Entrance(panel, new Vector2(0, -30), 0.05f);
            var menu = UiFactory.Button("Menu", safe, 0.24f, 0.1f, 0.49f, 0.23f, "MAIN MENU", false);
            var replay = UiFactory.Button("Replay", safe, 0.51f, 0.1f, 0.76f, 0.23f, "PLAY AGAIN", true);
            var controller = new GameObject("ResultsController").AddComponent<ResultsController>();
            UiFactory.Wire(controller, ("heading", heading), ("modeValue", mode), ("experienceValue", experience), ("scoreValue", score), ("waveLabel", waveLabel), ("waveValue", wave), ("killsValue", kills),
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
