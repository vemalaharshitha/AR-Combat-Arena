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
    public static partial class FoundationBuilder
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
            UiFactory.LoadFont();
            MenuArt.Generate();
            Surfaces.Generate();
            HeroFactory.BuildAssets();
            CombatBuilder.BuildAssets();

            BuildCatalog();
            StageBuilder.PhotographWeapons();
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
                Mode(GameModeId.SoloSurvival, "Solo Survival", "Waves and a final boss", "Hold out against escalating waves of machines for as long as you can."),
                Mode(GameModeId.SoloMissions, "Solo Missions", "Three objectives", "Three missions: hold out, recover data cores, or destroy reactors."),
                Mode(GameModeId.BossBattles, "Boss Battles", "The Warden", "Fight the Warden in three phases and hit its core when it opens."),
                Mode(GameModeId.PracticeArena, "Practice Arena", "Training and accuracy", "Basic training, free practice and a timed accuracy drill."),
                Mode(GameModeId.Duel1v1, "1v1 Duel", "One AI operator", "You against one AI operator. Every kill is a point.", true),
                Mode(GameModeId.TeamBattle, "Team Battle", "Three against three", "You and two AI allies against three rivals. Eliminate them or hold the zone.", true),
                Mode(GameModeId.FreeForAll, "Free-for-All", "Four operators", "Three AI operators who fight you and each other. The first to seven wins.", true),
                Mode(GameModeId.RealityCombat, "Reality Combat 360", "Six missions, drones on every side", "Flying drones surround you. Stand still, turn, lock on and shoot. Six missions, combos and a flying boss.")
            };
            
            var catalog = LoadOrCreate<GameModeCatalog>(CatalogPath);
            catalog.SetModes(modes);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        private static GameModeDefinition Mode(GameModeId id, string title, string tag, string description, bool multiplayer = false)
        {
            var mode = LoadOrCreate<GameModeDefinition>($"{ModesDir}/{id}.asset");
            mode.Configure(id, title, tag, description, multiplayer, true);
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

        private static void SaveScene(SceneId id) =>
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath(id));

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
    }
}
