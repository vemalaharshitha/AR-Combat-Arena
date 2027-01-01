using System.Linq;
using ARCombatArena.Core;
using ARCombatArena.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ARCombatArena.EditorTools
{
    /// <summary>The flat part of every screen outside the fights.</summary>
    public static partial class FoundationBuilder
    {
        private const TextAlignmentOptions Left = TextAlignmentOptions.Left, Right = TextAlignmentOptions.Right, Middle = TextAlignmentOptions.Center;

        // ---- Shared ----

        private static RectTransform NewScreen(out RectTransform safe)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UiPalette.Void;
            UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera);
            UiFactory.EventSystem();
            var canvas = UiFactory.Canvas("Canvas", 0);
            UiFactory.Backdrop(canvas);
            safe = UiFactory.Safe(canvas);
            return canvas;
        }

        private static AudioClip Clip(string path)
        {
            string file = $"{Root}/Audio/{path}.wav";
            var importer = (AudioImporter)AssetImporter.GetAtPath(file) ?? throw new System.InvalidOperationException("Missing sound: " + path);
            var settings = importer.defaultSampleSettings;
            bool large = !path.StartsWith("Interface");
            var load = large ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            if (settings.loadType != load || Mathf.Abs(settings.quality - 0.6f) > 0.01f)
            {
                settings.loadType = load;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = 0.6f;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = large;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(file);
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
            UiFactory.Image(UiFactory.Rect("LeftShade", canvas, 0, 0, 0.75f, 1), MenuArt.Fade, UiPalette.Fade(UiPalette.Void, 0.92f));
            UiFactory.Image(UiFactory.Rect("LowShade", canvas, 0, 0, 1, 0.3f), MenuArt.Rise, UiPalette.Fade(UiPalette.Void, 0.95f));
            var safe = UiFactory.Safe(canvas);
            UiFactory.Image(UiFactory.Rect("Logo", safe, 0, 0.7f, 0.36f, 1), MenuArt.Logo, Color.white).preserveAspect = true;
            UiFactory.Text("Label", safe, 0, 0.1f, 0.3f, 0.15f, "DEPLOYING", 22, UiPalette.Muted, Left, true, 4);
            var tip = UiFactory.Text("Tip", safe, 0, 0, 0.8f, 0.055f, "", 22, UiPalette.Text);
            UiFactory.Wire(tip.gameObject.AddComponent<LoadingTips>(), ("overlay", group));
            var fill = UiFactory.Meter("Track", safe, 0, 0.08f, 1, 4, UiPalette.Teal);
            fill.anchorMax = new Vector2(0, 1);
            UiFactory.Wire(flow, ("overlay", group), ("progressFill", fill));

            var sound = go.AddComponent<SoundStage>();
            UiFactory.Wire(sound, ("menuMusic", Clip("Music/Menu")), ("fightMusic", Clip("Music/Fight")), ("victory", Clip("Music/Victory")), ("defeat", Clip("Music/Defeat")),
                ("cityAmbience", Clip("Ambience/City")), ("foundryAmbience", Clip("Ambience/Foundry")));
            UiFactory.WireArray(sound, "cues", System.Enum.GetNames(typeof(UiCue)).Select(n => (Object)Clip("Interface/" + n)).ToArray());

            var root = go.AddComponent<GameRoot>();
            var game = go.AddComponent<GameManager>();
            UiFactory.Wire(root, ("modes", catalog), ("scenes", flow), ("game", game), ("sound", sound));
            PrefabUtility.SaveAsPrefabAsset(go, GameRootPath);
            Object.DestroyImmediate(go);
        }

        private static void BuildBoot()
        {
            NewScreen(out var safe);
            var block = UiFactory.Rect("Title", safe, 0.2f, 0.25f, 0.8f, 0.8f);
            UiFactory.Image(UiFactory.Rect("Logo", block, 0, 0.2f, 1, 1), MenuArt.Logo, Color.white).preserveAspect = true;
            UiFactory.Text("Tagline", block, 0, 0, 1, 0.14f, "ENTER REALITY. EXPERIENCE THE BATTLE.", 24, UiPalette.Muted, Middle, true, 5);
            UiFactory.Entrance(block, new Vector2(0, -16), 0);
            new GameObject("BootController", typeof(BootController));
            SaveScene(SceneId.Boot);
        }

        // ---- Main menu ----

        private static void BuildMainMenu()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            StageBuilder.Build();
            StageBuilder.TakeArt();
            UiFactory.EventSystem();
            var stage = Object.FindFirstObjectByType<MenuStage>();
            var canvas = UiFactory.Canvas("Canvas", 0);

            // Dragging over the picture turns what it shows; the panels lie in front of it.
            var turn = UiFactory.Rect("TurnArea", canvas, 0, 0, 1, 1);
            UiFactory.Image(turn, null, Color.clear).raycastTarget = true;
            UiFactory.Wire(turn.gameObject.AddComponent<TurnArea>(), ("stage", stage));
            UiFactory.Text("TurnHint", turn, 0.6f, 0.03f, 0.98f, 0.08f, "DRAG TO TURN", 20, UiPalette.Muted, Middle, true, 3);

            var shades = UiFactory.Rect("Shades", canvas, 0, 0, 1, 1);
            UiFactory.Image(UiFactory.Rect("LeftShade", shades, 0, 0, 0.56f, 1), MenuArt.Fade, UiPalette.Fade(UiPalette.Void, 0.92f));

            var front = UiFactory.Rect("Front", canvas, 0, 0, 1, 1);
            var frontGroup = front.gameObject.AddComponent<CanvasGroup>();
            UiFactory.Image(UiFactory.Rect("BarShade", front, 0, 0, 1, 0.155f), null, UiPalette.Fade(UiPalette.Void, 0.9f));
            UiFactory.Rule(front, 0, 1, 0.155f, UiPalette.Line);
            var face = UiFactory.Safe(front);

            var title = UiFactory.Rect("Title", face, 0, 0.62f, 0.5f, 1);
            UiFactory.Image(UiFactory.Rect("Logo", title, 0, 0.22f, 0.72f, 1), MenuArt.Logo, Color.white).preserveAspect = true;
            UiFactory.Text("Tagline", title, 0.01f, 0.06f, 0.9f, 0.18f, "ENTER REALITY. EXPERIENCE THE BATTLE.", 21, UiPalette.Muted, Left, true, 4);
            UiFactory.Entrance(title, new Vector2(-40, 0), 0.15f);

            var action = UiFactory.Rect("Action", face, 0, 0.215f, 0.29f, 0.53f);
            var play = UiFactory.Button("Play", action, 0, 0.42f, 1, 1, "PLAY", true, 64);
            var playLabel = play.transform.Find("Label").GetComponent<TMP_Text>();
            playLabel.alignment = Left;
            playLabel.margin = new Vector4(16, 0, 0, 0);
            UiFactory.Text("Go", play.transform, 0.7f, 0, 0.94f, 1, ">", 56, UiPalette.Void, Right, true);
            UiFactory.Text("NextLabel", action, 0, 0.2f, 1, 0.36f, "LAST MISSION", 17, UiPalette.Muted, Left, true, 3);
            var next = UiFactory.Text("Next", action, 0, 0.02f, 1.2f, 0.2f, "", 21, UiPalette.Text, Left, true, 2);
            UiFactory.Entrance(action, new Vector2(-40, 0), 0.28f);

            // Operator card.
            var card = UiFactory.Button("OperatorCard", face, 0.745f, 0.78f, 1, 1, "", false);
            card.GetComponent<Image>().color = UiPalette.Fade(UiPalette.Panel, 0.92f);
            UiFactory.Image(UiFactory.Rect("Outline", card.transform, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            var badge = UiFactory.Rect("Badge", card.transform, 0.04f, 0.3f, 0.235f, 0.88f);
            UiFactory.Image(badge, UiSprites.Panel, UiPalette.Line);
            var level = UiFactory.Text("Level", badge, 0, 0.28f, 1, 0.95f, "", 46, UiPalette.Text, Middle, true);
            UiFactory.Text("LevelLabel", badge, 0, 0.06f, 1, 0.3f, "LEVEL", 15, UiPalette.Muted, Middle, true, 2);
            var name = UiFactory.Text("Name", card.transform, 0.28f, 0.64f, 0.96f, 0.9f, "", 30, UiPalette.Text, Left, true, 2);
            var rank = UiFactory.Text("Rank", card.transform, 0.28f, 0.46f, 0.64f, 0.64f, "", 20, UiPalette.Teal, Left, true, 2);
            var credits = UiFactory.Text("Credits", card.transform, 0.6f, 0.46f, 0.96f, 0.64f, "", 20, UiPalette.Amber, Right, true, 1);
            var fill = UiFactory.Meter("XpBar", card.transform, 0.28f, 0.37f, 0.96f, 6, UiPalette.Teal);
            var xp = UiFactory.Text("Xp", card.transform, 0.28f, 0.08f, 0.96f, 0.3f, "", 17, UiPalette.Muted, Right, true, 1);
            UiFactory.Text("Status", card.transform, 0.04f, 0.08f, 0.5f, 0.24f, "READY", 17, UiPalette.Muted, Left, true, 2);
            UiFactory.Entrance((RectTransform)card.transform, new Vector2(40, 0), 0.3f);

            // The bar reaches the edges of the safe area, so its six places are equally wide.
            var nav = UiFactory.Rect("Navigation", face, 0, -0.04f, 1, 0.125f);
            const float w = 1f / 6f;
            var multiplayer = UiFactory.NavItem("MultiplayerButton", nav, 0, w, MenuArt.Squad, "MULTIPLAYER");
            var loadoutButton = UiFactory.NavItem("LoadoutButton", nav, w, 2 * w, MenuArt.Weapon, "LOADOUT");
            var shopButton = UiFactory.NavItem("ShopButton", nav, 2 * w, 3 * w, MenuArt.Shop, "SHOP");
            var achievementsButton = UiFactory.NavItem("AchievementsButton", nav, 3 * w, 4 * w, MenuArt.Trophy, "ACHIEVEMENTS");
            var profileButton = UiFactory.NavItem("ProfileButton", nav, 4 * w, 5 * w, MenuArt.Person, "PROFILE");
            var settingsButton = UiFactory.NavItem("SettingsButton", nav, 5 * w, 1, MenuArt.Gear, "SETTINGS");
            UiFactory.Entrance(nav, new Vector2(0, -30), 0.4f);

            var safe = UiFactory.Safe(canvas);
            var loadout = BuildLoadout(safe, out var close0);
            var shop = BuildShop(safe, out var close1);
            var achievements = BuildAchievements(safe, out var close2);
            var profile = BuildProfile(safe, out var close3);
            var settings = BuildSettings(safe, out var close4);

            var controller = new GameObject("MainMenuController").AddComponent<MainMenuController>();
            UiFactory.Wire(controller, ("front", frontGroup), ("playButton", play), ("nextMission", next), ("operatorCard", card), ("operatorName", name), ("operatorRank", rank), ("operatorLevel", level),
                ("operatorXp", xp), ("operatorFill", fill), ("operatorCredits", credits), ("multiplayerButton", multiplayer), ("loadoutButton", loadoutButton), ("shopButton", shopButton),
                ("achievementsButton", achievementsButton), ("profileButton", profileButton), ("settingsButton", settingsButton), ("loadout", loadout), ("shop", shop), ("achievements", achievements),
                ("profile", profile), ("settings", settings), ("turnArea", turn.gameObject), ("stage", stage));
            UiFactory.WireArray(controller, "closeButtons", new Object[] { close0, close1, close2, close3, close4 });
            SaveScene(SceneId.MainMenu);
        }

        private static RectTransform Panel(RectTransform safe, string name, string heading, float width, out Button close, out TMP_Text note)
        {
            var box = UiFactory.Surface(name, safe, 0, 0, width, 1, 0.96f);
            box.GetComponent<Image>().raycastTarget = true;
            box.gameObject.AddComponent<CanvasGroup>();
            box.gameObject.AddComponent<UiPanel>();
            // Distances inside a panel are in units, so wide and narrow panels look alike.
            UiFactory.Text("Heading", Area("HeadingArea", box, 32, -84, -420, -20), 0, 0, 1, 1, heading, 42, UiPalette.Text, Left, true, 4);
            note = UiFactory.Text("Note", Area("NoteArea", box, 420, -84, -104, -20), 0, 0, 1, 1, "", 22, UiPalette.Amber, Right, true, 2);
            var corner = UiFactory.Rect("CloseArea", box, 1, 1, 1, 1);
            corner.sizeDelta = new Vector2(64, 56);
            corner.anchoredPosition = new Vector2(-54, -52);
            close = UiFactory.IconButton("Close", corner, 0, 0, 1, 1, MenuArt.Close, UiCue.Back);
            var rule = UiFactory.Rule(Area("RuleArea", box, 32, -96, -32, -94), 0, 1, 0.5f, UiPalette.Line);
            rule.raycastTarget = false;
            return Inner(box);
        }

        private static RectTransform Area(string name, RectTransform box, float left, float bottom, float right, float top)
        {
            var area = UiFactory.Rect(name, box, 0, 1, 1, 1);
            area.offsetMin = new Vector2(left, bottom);
            area.offsetMax = new Vector2(right, top);
            return area;
        }

        private static RectTransform Inner(RectTransform box)
        {
            var inner = UiFactory.Rect("Body", box, 0, 0, 1, 1);
            inner.offsetMin = new Vector2(32, 28);
            inner.offsetMax = new Vector2(-32, -116);
            return inner;
        }

        private static readonly string[] WeaponPictures = { "WeaponRifle", "WeaponSidearm", "WeaponBreacher", "WeaponLongshot", "WeaponArcCaster" };
        private static Object[] Pictures() => WeaponPictures.Select(n => (Object)MenuArt.Import(n, Vector4.zero, true)).ToArray();

        private static LoadoutPage BuildLoadout(RectTransform safe, out Button close)
        {
            var body = Panel(safe, "LoadoutPanel", "LOADOUT", 0.56f, out close, out _);
            var page = body.parent.gameObject.AddComponent<LoadoutPage>();
            var slots = new Object[2];
            for (int i = 0; i < 2; i++) slots[i] = UiFactory.Card(i == 0 ? "Primary" : "Secondary", body, i * 0.51f, 0.8f, i * 0.51f + 0.49f, 1, 25, UiFactory.CardStyle.Line, MenuArt.Weapon);
            foreach (SelectableCard slot in slots) ((RectTransform)slot.transform.Find("Icon")).sizeDelta = new Vector2(64, 40);
            UiFactory.Text("ArmouryLabel", body, 0, 0.72f, 1, 0.78f, "ARMOURY", 18, UiPalette.Muted, Left, true, 3);
            var weapons = new Object[Arsenal.Weapons.Length];
            for (int i = 0; i < weapons.Length; i++) weapons[i] = UiFactory.Card(((WeaponId)i).ToString(), body, i * 0.2025f, 0.4f, i * 0.2025f + 0.19f, 0.71f, 19, UiFactory.CardStyle.Tile, MenuArt.Weapon);
            foreach (SelectableCard weapon in weapons) StackCaption(weapon);

            var title = UiFactory.Text("Weapon", body, 0, 0.27f, 0.42f, 0.36f, "", 30, UiPalette.Text, Left, true, 2);
            var description = UiFactory.Text("Description", body, 0, 0.14f, 0.4f, 0.27f, "", 21, UiPalette.Muted, TextAlignmentOptions.TopLeft);
            var equip = UiFactory.Button("Equip", body, 0, 0, 0.4f, 0.115f, "", true, 24);
            var bars = new Object[4];
            var values = new Object[4];
            var names = new[] { "DAMAGE", "RATE OF FIRE", "AMMUNITION", "RELOAD" };
            for (int i = 0; i < 4; i++)
            {
                float y = 0.27f - i * 0.09f;
                UiFactory.Text(names[i], body, 0.46f, y, 0.66f, y + 0.08f, names[i], 18, UiPalette.Muted, Left, true, 2);
                bars[i] = UiFactory.Meter(names[i] + "Bar", body, 0.66f, y + 0.04f, 0.84f, 8, UiPalette.Text);
                values[i] = UiFactory.Text(names[i] + "Value", body, 0.85f, y, 1, y + 0.08f, "", 19, UiPalette.Text, Right, true, 1);
            }
            UiFactory.Wire(page, ("title", title), ("description", description), ("equip", equip), ("equipLabel", equip.GetComponentInChildren<TextMeshProUGUI>()));
            UiFactory.WireArray(page, "slots", slots);
            UiFactory.WireArray(page, "weapons", weapons);
            UiFactory.WireArray(page, "pictures", Pictures());
            UiFactory.WireArray(page, "bars", bars);
            UiFactory.WireArray(page, "values", values);
            return page;
        }

        // In a narrow tile the state stands under the name, in place of the caption.
        private static void StackCaption(SelectableCard card)
        {
            card.transform.Find("Caption").GetComponent<TMP_Text>().enabled = false;
            var state = (RectTransform)card.transform.Find("State");
            state.anchorMin = new Vector2(0, state.anchorMin.y);
            var text = state.GetComponent<TMP_Text>();
            text.alignment = Left;
            text.margin = new Vector4(22, 0, 8, 0);
        }

        private static ShopPage BuildShop(RectTransform safe, out Button close)
        {
            var body = Panel(safe, "ShopPanel", "SHOP", 0.56f, out close, out var credits);
            var page = body.parent.gameObject.AddComponent<ShopPage>();
            UiFactory.Text("WeaponsLabel", body, 0, 0.94f, 1, 1, "WEAPONS", 18, UiPalette.Muted, Left, true, 3);
            var weapons = new Object[Arsenal.Weapons.Length];
            for (int i = 0; i < weapons.Length; i++) weapons[i] = UiFactory.Card(((WeaponId)i).ToString(), body, i * 0.2025f, 0.62f, i * 0.2025f + 0.19f, 0.93f, 19, UiFactory.CardStyle.Tile, MenuArt.Weapon);
            UiFactory.Text("FinishesLabel", body, 0, 0.54f, 1, 0.6f, "ARMOUR FINISHES", 18, UiPalette.Muted, Left, true, 3);
            var finishes = new Object[Arsenal.Finishes.Length];
            for (int i = 0; i < finishes.Length; i++)
            {
                var card = UiFactory.Card("Finish" + i, body, i * 0.2025f, 0.25f, i * 0.2025f + 0.19f, 0.53f, 19, UiFactory.CardStyle.Tile, UiSprites.Panel);
                var swatch = card.transform.Find("Icon").GetComponent<Image>();
                swatch.preserveAspect = false;
                swatch.type = Image.Type.Sliced;
                swatch.rectTransform.anchorMin = new Vector2(0.11f, 0.5f);
                swatch.rectTransform.anchorMax = new Vector2(0.89f, 0.88f);
                finishes[i] = card;
            }
            foreach (SelectableCard card in weapons.Concat(finishes)) StackCaption(card);
            var title = UiFactory.Text("Item", body, 0, 0.11f, 0.56f, 0.21f, "", 30, UiPalette.Text, Left, true, 2);
            var description = UiFactory.Text("Description", body, 0, 0, 0.56f, 0.11f, "", 21, UiPalette.Muted, TextAlignmentOptions.TopLeft);
            var buy = UiFactory.Button("Buy", body, 0.6f, 0.02f, 1, 0.19f, "", true, 24);
            UiFactory.Wire(page, ("credits", credits), ("swatch", UiSprites.Panel), ("title", title), ("description", description), ("buy", buy), ("buyLabel", buy.GetComponentInChildren<TextMeshProUGUI>()));
            UiFactory.WireArray(page, "weapons", weapons);
            UiFactory.WireArray(page, "finishes", finishes);
            UiFactory.WireArray(page, "pictures", Pictures());
            return page;
        }

        private static AchievementsPage BuildAchievements(RectTransform safe, out Button close)
        {
            var body = Panel(safe, "AchievementsPanel", "ACHIEVEMENTS", 0.82f, out close, out var count);
            var page = body.parent.gameObject.AddComponent<AchievementsPage>();
            var rows = new Object[Achievements.All.Length];
            int lines = (rows.Length + 1) / 2;
            float high = 1f / lines;
            for (int i = 0; i < rows.Length; i++)
            {
                float x = i % 2 * 0.506f, y = 1f - (i / 2 + 1) * high;
                rows[i] = UiFactory.Card(Achievements.All[i].Id, body, x, y + 0.012f, x + 0.494f, y + high - 0.004f, 24, UiFactory.CardStyle.Line, MenuArt.Trophy);
            }
            UiFactory.Wire(page, ("count", count), ("trophy", MenuArt.Trophy));
            UiFactory.WireArray(page, "rows", rows);
            return page;
        }

        private static ProfilePage BuildProfile(RectTransform safe, out Button close)
        {
            var body = Panel(safe, "ProfilePanel", "PROFILE", 0.56f, out close, out _);
            var page = body.parent.gameObject.AddComponent<ProfilePage>();
            UiFactory.Text("NameLabel", body, 0, 0.94f, 0.5f, 1, "CALL SIGN", 18, UiPalette.Muted, Left, true, 3);
            var input = UiFactory.Input("NameInput", body, 0, 0.81f, 0.46f, 0.93f);
            var rank = UiFactory.Text("Rank", body, 0.5f, 0.89f, 1, 0.99f, "", 25, UiPalette.Teal, Left, true, 2);
            var fill = UiFactory.Meter("XpBar", body, 0.5f, 0.87f, 1, 8, UiPalette.Teal);
            var xp = UiFactory.Text("Xp", body, 0.5f, 0.79f, 1, 0.85f, "", 19, UiPalette.Muted, Left, true, 1);
            UiFactory.Rule(body, 0, 1, 0.755f, UiPalette.Line);
            var names = new[] { "Best score", "Credits", "Missions played", "Time in the field", "Victories", "Robots destroyed", "Accuracy", "Bosses defeated", "Missions completed", "Matches won" };
            var values = new Object[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                float x = i / 5 * 0.53f, y = 0.74f - (i % 5 + 1) * 0.145f;
                values[i] = Row(body, names[i], x, x + 0.47f, y, y + 0.14f);
            }
            UiFactory.Wire(page, ("nameInput", input), ("rank", rank), ("xp", xp), ("xpFill", fill));
            UiFactory.WireArray(page, "values", values);
            return page;
        }

        private static SettingsPage BuildSettings(RectTransform safe, out Button close)
        {
            var body = Panel(safe, "SettingsPanel", "SETTINGS", 0.82f, out close, out _);
            var page = body.parent.gameObject.AddComponent<SettingsPage>();
            void Head(string text, float x, float y) => UiFactory.Text(text + "Head", body, x, y, x + 0.45f, y + 0.07f, text, 20, UiPalette.Teal, Left, true, 3);
            const float h = 0.092f, right = 0.53f;
            void Label(Transform parent, string text, float x, float y) => UiFactory.Text(text + "Label", parent, x, y, x + 0.2f, y + h, text, 23, UiPalette.Text);

            Head("GRAPHICS", 0, 0.93f);
            Label(body, "Quality", 0, 0.83f);
            var quality = UiFactory.Stepper("Quality", body, 0.19f, 0.84f, 0.47f, 0.915f);
            var window = UiFactory.Rect("ScreenRows", body, 0, 0.63f, 0.47f, 0.82f);
            var windowGroup = window.gameObject.AddComponent<CanvasGroup>();
            UiFactory.Text("ResolutionLabel", window, 0, 0.5f, 0.4f, 1, "Resolution", 23, UiPalette.Text);
            var resolution = UiFactory.Stepper("Resolution", window, 0.404f, 0.55f, 1, 0.95f);
            UiFactory.Text("DisplayLabel", window, 0, 0, 0.4f, 0.5f, "Display mode", 23, UiPalette.Text);
            var display = UiFactory.Stepper("Display", window, 0.404f, 0.05f, 1, 0.45f);
            var note = UiFactory.Text("ScreenNote", body, 0, 0.63f, 0.47f, 0.82f, "On a phone the game always fills the screen at its own resolution.", 21, UiPalette.Muted);

            var numbers = new Object[6];
            Slider Level(string text, int number, float x, float y)
            {
                Label(body, text, x, y);
                var slider = UiFactory.Slider(text, body, x + 0.19f, y, x + 0.4f, y + h);
                numbers[number] = UiFactory.Text(text + "Value", body, x + 0.41f, y, x + 0.47f, y + h, "", 19, UiPalette.Muted, Right, true);
                return slider;
            }
            Head("AUDIO", 0, 0.5f);
            var master = Level("Overall", 0, 0, 0.4f);
            var music = Level("Music", 1, 0, 0.3f);
            var effects = Level("Effects", 2, 0, 0.2f);
            var ambience = Level("Ambience", 3, 0, 0.1f);

            Head("CONTROLS", right, 0.93f);
            var mouse = Level("Mouse speed", 4, right, 0.83f);
            var touch = Level("Camera speed", 5, right, 0.73f);
            foreach (var slider in new[] { mouse, touch }) { slider.minValue = 0.25f; slider.maxValue = 2.5f; }
            Label(body, "Invert look", right, 0.63f);
            var invert = UiFactory.Toggle("Invert", body, right + 0.19f, 0.648f, right + 0.25f, 0.704f);
            Label(body, "Vibration", right, 0.53f);
            var vibration = UiFactory.Toggle("Vibration", body, right + 0.19f, 0.548f, right + 0.25f, 0.604f);
            UiFactory.Rule(body, right, 1, 0.5f, UiPalette.Line);
            var controls = UiFactory.Text("Keys", body, right, 0, 1, 0.47f, "", 22, UiPalette.Muted, TextAlignmentOptions.TopLeft);
            controls.lineSpacing = 22;

            UiFactory.Wire(page, ("quality", quality), ("resolution", resolution), ("display", display), ("screenRows", windowGroup), ("screenNote", note), ("master", master), ("music", music), ("effects", effects),
                ("ambience", ambience), ("mouse", mouse), ("touch", touch), ("invert", invert), ("vibration", vibration), ("controls", controls));
            UiFactory.WireArray(page, "numbers", numbers);
            return page;
        }

        // ---- Mission selection ----

        private static void BuildModeSelect()
        {
            NewScreen(out var safe);
            UiFactory.Text("Heading", safe, 0, 0.9f, 0.6f, 1, "SELECT MISSION", 50, UiPalette.Text, Left, true, 4);
            var back = UiFactory.Button("Back", safe, 0.87f, 0.915f, 1, 0.995f, "BACK", false, 22, UiCue.Back);
            UiFactory.Rule(safe, 0, 1, 0.885f, UiPalette.Line);

            var list = UiFactory.Rect("Modes", safe, 0, 0, 0.3f, 0.865f);
            var icons = new[] { MenuArt.Solo, MenuArt.Flag, MenuArt.Boss, MenuArt.Weapon, MenuArt.Person, MenuArt.Squad, MenuArt.Trophy, MenuArt.Boss };
            var cards = new Object[icons.Length];
            UiFactory.Text("RealityLabel", list, 0, 0.962f, 1, 1, "ALL AROUND YOU", 18, UiPalette.Muted, Left, true, 3);
            UiFactory.Text("SoloLabel", list, 0, 0.811f, 1, 0.849f, "SOLO OPERATIONS", 18, UiPalette.Muted, Left, true, 3);
            UiFactory.Text("VersusLabel", list, 0, 0.333f, 1, 0.371f, "MULTIPLAYER MODES  /  AI OPERATORS", 18, UiPalette.Muted, Left, true, 3);
            for (int i = 0; i < cards.Length; i++)
            {
                float top = i == 7 ? 0.958f : i < 4 ? 0.807f - i * 0.109f : 0.329f - (i - 4) * 0.109f;
                cards[i] = UiFactory.Card(((GameModeId)i).ToString(), list, 0, top - 0.103f, 1, top, 24, UiFactory.CardStyle.Line, icons[i]);
            }
            UiFactory.Entrance(list, new Vector2(-30, 0), 0.05f);

            var right = UiFactory.Rect("Mission", safe, 0.325f, 0, 1, 0.865f);
            UiFactory.Text("BattlefieldLabel", right, 0, 0.945f, 1, 1, "BATTLEFIELD", 18, UiPalette.Muted, Left, true, 3);
            var ar = UiFactory.Card("RealWorldAR", right, 0, 0.44f, 0.494f, 0.94f, 32, UiFactory.CardStyle.Picture, null, MenuArt.Import("CardAr", Vector4.zero, false, true));
            var foundry = UiFactory.Card("Foundry", right, 0.506f, 0.44f, 1, 0.94f, 32, UiFactory.CardStyle.Picture, null, MenuArt.Import("CardFoundry", Vector4.zero, false, true));

            var brief = UiFactory.Surface("Briefing", right, 0, 0, 1, 0.415f);
            var title = UiFactory.Text("ModeTitle", brief, 0.025f, 0.74f, 0.5f, 0.94f, "", 34, UiPalette.Text, Left, true, 2);
            var description = UiFactory.Text("ModeDescription", brief, 0.025f, 0.4f, 0.47f, 0.73f, "", 22, UiPalette.Muted, TextAlignmentOptions.TopLeft);
            UiFactory.Text("DifficultyLabel", brief, 0.5f, 0.78f, 0.975f, 0.93f, "DIFFICULTY", 18, UiPalette.Muted, Left, true, 3);
            var levels = new Object[3];
            for (int i = 0; i < 3; i++)
            {
                var card = UiFactory.Card(((Difficulty)i).ToString(), brief, 0.5f + i * 0.161f, 0.55f, 0.653f + i * 0.161f, 0.77f, 21, UiFactory.CardStyle.Tile, null);
                var label = (RectTransform)card.transform.Find("Title");
                label.anchorMin = Vector2.zero;
                label.anchorMax = Vector2.one;
                label.GetComponent<TMP_Text>().alignment = Middle;
                label.GetComponent<TMP_Text>().margin = Vector4.zero;
                levels[i] = card;
            }
            var note = UiFactory.Text("DifficultyNote", brief, 0.5f, 0.4f, 0.975f, 0.53f, "", 20, UiPalette.Muted);
            var deploy = UiFactory.Button("Deploy", brief, 0.5f, 0.08f, 0.975f, 0.35f, "DEPLOY", true, 38, UiCue.Deploy);
            UiFactory.Text("Hint", brief, 0.025f, 0.08f, 0.47f, 0.35f, "You choose the exact fight when you arrive.", 20, UiPalette.Muted, TextAlignmentOptions.BottomLeft);
            UiFactory.Entrance(right, new Vector2(30, 0), 0.12f);

            var controller = new GameObject("ModeSelectController").AddComponent<ModeSelectController>();
            UiFactory.Wire(controller, ("arCard", ar), ("foundryCard", foundry), ("backButton", back), ("modeTitle", title), ("modeDescription", description), ("difficultyNote", note), ("deployButton", deploy));
            UiFactory.WireArray(controller, "modeCards", cards);
            UiFactory.WireArray(controller, "difficultyCards", levels);
            SaveScene(SceneId.ModeSelect);
        }

        // ---- In a fight ----

        /// <summary>Mode name, pause button and pause menu, shared by both gameplay scenes.</summary>
        private static void BuildSessionControls(RectTransform safe)
        {
            var mode = UiFactory.Text("Mode", safe, 0, 0.93f, 0.34f, 1, "", 24, UiPalette.Text, TextAlignmentOptions.TopLeft, true, 3);
            var pause = UiFactory.Button("Pause", safe, 0.89f, 0.915f, 1, 1, "PAUSE", false, 21);

            var overlay = UiFactory.Rect("PauseOverlay", safe.root, 0, 0, 1, 1);
            var group = overlay.gameObject.AddComponent<CanvasGroup>();
            UiFactory.Image(overlay, null, UiPalette.Fade(UiPalette.Void, 0.9f)).raycastTarget = true;
            var box = UiFactory.Surface("Panel", overlay, 0.34f, 0.16f, 0.66f, 0.84f, 1f);
            UiFactory.Text("Title", box, 0.1f, 0.8f, 0.9f, 0.94f, "PAUSED", 46, UiPalette.Text, Left, true, 4);
            UiFactory.Rule(box, 0.1f, 0.9f, 0.77f, UiPalette.Line);
            var resume = UiFactory.Button("Resume", box, 0.1f, 0.55f, 0.9f, 0.71f, "RESUME", true, 28);
            var restart = UiFactory.Button("Restart", box, 0.1f, 0.34f, 0.9f, 0.5f, "RESTART", false);
            var end = UiFactory.Button("EndSession", box, 0.1f, 0.13f, 0.9f, 0.29f, "END MISSION", false, 26, UiCue.Back);
            var controller = new GameObject("GameplayShellController").AddComponent<GameplayShellController>();
            UiFactory.Wire(controller, ("modeLabel", mode), ("pauseButton", pause), ("pausePanel", group), ("resumeButton", resume), ("restartButton", restart), ("endButton", end));
        }

        // ---- Results ----

        private static void BuildResults()
        {
            NewScreen(out var safe);
            var mark = UiFactory.Image(UiFactory.Rect("HeadingMark", safe, 0, 0.84f, 0.006f, 1), null, UiPalette.Muted);
            var heading = UiFactory.Text("Heading", safe, 0.022f, 0.885f, 0.9f, 1, "RESULTS", 66, UiPalette.Text, Left, true, 5);
            var subheading = UiFactory.Text("Subheading", safe, 0.022f, 0.83f, 0.9f, 0.885f, "", 23, UiPalette.Muted);

            var panel = UiFactory.Surface("Summary", safe, 0, 0.17f, 0.49f, 0.78f);
            UiFactory.Text("ScoreLabel", panel, 0.05f, 0.85f, 0.5f, 0.95f, "SCORE", 18, UiPalette.Muted, Left, true, 3);
            var score = UiFactory.Text("Score", panel, 0.05f, 0.62f, 0.95f, 0.86f, "0", 80, UiPalette.Text, Left, true, 1);
            var best = UiFactory.Text("Best", panel, 0.5f, 0.85f, 0.95f, 0.95f, "", 20, UiPalette.Amber, Right, true, 2);
            UiFactory.Rule(panel, 0.05f, 0.95f, 0.59f, UiPalette.Line);
            var names = new[] { "Progress", "Robots destroyed", "Accuracy", "Time" };
            var labels = new Object[4];
            var values = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                float y = 0.445f - i * 0.135f;
                values[i] = Row(panel, names[i], 0.05f, 0.95f, y, y + 0.13f);
                labels[i] = panel.Find(names[i] + "Label").GetComponent<TMP_Text>();
            }
            UiFactory.Entrance(panel, new Vector2(-24, 0), 0.05f);

            var reward = UiFactory.Surface("Rewards", safe, 0.51f, 0.17f, 1, 0.78f);
            var rewardHeading = UiFactory.Text("RewardHeading", reward, 0.05f, 0.85f, 0.95f, 0.95f, "EARNED", 18, UiPalette.Muted, Left, true, 3);
            var xp = UiFactory.Text("Xp", reward, 0.05f, 0.67f, 0.33f, 0.86f, "+0", 50, UiPalette.Teal, Left, true);
            UiFactory.Text("XpLabel", reward, 0.05f, 0.6f, 0.33f, 0.68f, "XP", 18, UiPalette.Muted, Left, true, 3);
            var credits = UiFactory.Text("Credits", reward, 0.36f, 0.67f, 0.68f, 0.86f, "+0", 50, UiPalette.Amber, Left, true);
            UiFactory.Text("CreditsLabel", reward, 0.36f, 0.6f, 0.68f, 0.68f, "CREDITS", 18, UiPalette.Muted, Left, true, 3);
            var level = UiFactory.Text("Level", reward, 0.05f, 0.48f, 0.95f, 0.57f, "", 22, UiPalette.Text, Left, true, 2);
            var fill = UiFactory.Meter("LevelBar", reward, 0.05f, 0.455f, 0.95f, 8, UiPalette.Teal);
            var details = UiFactory.Text("Details", reward, 0.05f, 0.04f, 0.95f, 0.42f, "", 23, UiPalette.Text, TextAlignmentOptions.TopLeft);
            details.lineSpacing = 12;
            UiFactory.Entrance(reward, new Vector2(24, 0), 0.15f);

            var menu = UiFactory.Button("Menu", safe, 0, 0, 0.235f, 0.125f, "MAIN MENU", false, 26, UiCue.Back);
            var missions = UiFactory.Button("Missions", safe, 0.255f, 0, 0.49f, 0.125f, "CHANGE MISSION", false);
            var replay = UiFactory.Button("Replay", safe, 0.51f, 0, 1, 0.125f, "PLAY AGAIN", true, 34, UiCue.Deploy);
            var controller = new GameObject("ResultsController").AddComponent<ResultsController>();
            UiFactory.Wire(controller, ("heading", heading), ("subheading", subheading), ("headingMark", mark), ("scoreValue", score), ("bestNote", best), ("rewardHeading", rewardHeading), ("xpEarned", xp),
                ("creditsEarned", credits), ("level", level), ("levelFill", fill), ("details", details), ("replayButton", replay), ("missionsButton", missions), ("menuButton", menu));
            UiFactory.WireArray(controller, "labels", labels);
            UiFactory.WireArray(controller, "values", values);
            SaveScene(SceneId.Results);
        }

        private static TMP_Text Row(Transform panel, string label, float x0, float x1, float y0, float y1)
        {
            float middle = Mathf.Lerp(x0, x1, 0.6f);
            UiFactory.Text(label + "Label", panel, x0, y0, middle, y1, label, 23, UiPalette.Muted);
            UiFactory.Rule(panel, x0, x1, y0, UiPalette.Fade(UiPalette.Line, 0.55f), 1);
            return UiFactory.Text(label + "Value", panel, middle, y0, x1, y1, "-", 25, UiPalette.Text, Right, true, 1);
        }
    }
}
