using System.IO;
using ARCombatArena.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Ring = ARCombatArena.EditorTools.MeshKit.Ring;

namespace ARCombatArena.EditorTools
{
    /// <summary>The 3D scene behind the menus: the operator in a battle-damaged city street at dusk, with the Arena gate at its end.</summary>
    internal static class StageBuilder
    {
        private const string Root = "Assets/ARCombatArena";
        private const string ModelDir = Root + "/Art/Models/Stage";

        private const int Wall = 0, Metal = 1, Dark = 2, Warm = 3, Cool = 4, Glass = 5, Mark = 6, Count = 7;
        private static Material[] city;

        public static MenuStage Build()
        {
            city = new[]
            {
                Surfaces.Material("StageFacade", "Facade", new Color(0.5f, 0.52f, 0.55f), 1f, 1f / 12f, 1f, new Color(1.1f, 1.1f, 1.1f)),
                Surfaces.Material("StageMetal", "Steel", new Color(0.36f, 0.385f, 0.41f), 0.8f, 0.45f, 0.8f),
                Surfaces.Material("StageDark", "Paint", new Color(0.25f, 0.275f, 0.305f), 0.68f, 0.22f, 0.9f),
                Surfaces.Material("StageWarm", null, new Color(0.35f, 0.24f, 0.15f), 0.5f, 1f, 1f, new Color(1.5f, 0.93f, 0.5f)),
                Surfaces.Material("StageCool", null, new Color(0.12f, 0.25f, 0.26f), 0.5f, 1f, 1f, new Color(0.14f, 0.62f, 0.64f)),
                Surfaces.Material("StageGlass", "Glass", new Color(0.4f, 0.45f, 0.5f), 0.9f, 1f / 12f, 0.7f, new Color(1f, 1f, 1f)),
                Surfaces.Material("StageMark", null, new Color(0.34f, 0.345f, 0.34f), 0.35f, 1f, 1f)
            };
            var ground = Surfaces.Material("StageGround", "Ground", new Color(0.4f, 0.42f, 0.445f), 1f, 0.25f, 1f);
            var stage = new GameObject("Stage").transform;

            Solid("Ground", stage, new MeshKit(1).Box(0, new Vector3(0, -0.5f, 90), new Vector3(150, 1f, 220), 0.01f), new[] { ground });
            Street(stage);
            Installations(stage);
            Towers(stage);
            Stadium(stage);
            var ships = new Object[] { Ship(stage, "ShipNear", new Vector3(-14, 46, 120), 97, 1.3f), Ship(stage, "ShipFar", new Vector3(10, 64, 170), -82, 1.7f) };

            var hero = HeroFactory.Spawn("Hero").transform;
            hero.SetParent(stage, false);
            hero.SetPositionAndRotation(new Vector3(0.78f, 0, 0), Quaternion.Euler(0, 199, 0));

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            camera.fieldOfView = 36f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 520f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.transform.position = new Vector3(-0.35f, 0.98f, -3.35f);
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.dithering = true;
            var focus = new GameObject("Focus").transform;
            focus.SetParent(stage, false);
            focus.position = new Vector3(-0.12f, 1.36f, 0);

            var stand = WeaponStand(stage, out var weapons);
            Lights(stage, stand.position);
            Grade();

            var menu = stage.gameObject.AddComponent<MenuStage>();
            UiFactory.Wire(menu, ("hero", hero), ("view", camera.transform), ("focus", focus), ("chest", hero.Find("Chest")), ("head", hero.Find("Chest/Head")), ("stand", stand));
            UiFactory.WireArray(menu, "ships", ships);
            UiFactory.WireArray(menu, "weapons", weapons);
            var views = new SerializedObject(menu);
            views.FindProperty("operatorView").vector3Value = new Vector3(-0.5f, 1.25f, -2.35f);
            views.FindProperty("operatorFocus").vector3Value = new Vector3(0.1f, 1.14f, 0);
            views.FindProperty("standView").vector3Value = stand.position + new Vector3(-0.72f, 0.14f, -1.85f);
            views.FindProperty("standFocus").vector3Value = stand.position + new Vector3(-0.72f, 0.02f, 0);
            views.ApplyModifiedPropertiesWithoutUndo();
            foreach (Transform piece in stage)
                if (piece != hero && piece != focus && piece != stand && !piece.name.StartsWith("Ship")) foreach (var t in piece.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return menu;
        }

        /// <summary>Holds each weapon level in the air beside the street, where the loadout and the shop look at it.</summary>
        private static Transform WeaponStand(Transform stage, out Object[] weapons)
        {
            var stand = new GameObject("WeaponStand").transform;
            stand.SetParent(stage, false);
            stand.SetPositionAndRotation(new Vector3(-3.3f, 1.35f, 1.2f), Quaternion.Euler(4, -78, 0));
            weapons = new Object[HeroFactory.Weapons.Length];
            for (int i = 0; i < weapons.Length; i++)
            {
                var weapon = HeroFactory.Spawn(HeroFactory.Weapons[i]).transform;
                weapon.SetParent(stand, false);
                var bounds = new Bounds();
                bool first = true;
                foreach (var part in weapon.GetComponentsInChildren<MeshRenderer>())
                {
                    var local = part.GetComponent<MeshFilter>().sharedMesh.bounds;
                    var middle = weapon.InverseTransformPoint(part.transform.TransformPoint(local.center));
                    if (first) { bounds = new Bounds(middle, local.size); first = false; } else bounds.Encapsulate(new Bounds(middle, local.size));
                }
                // Every weapon fills about the same width of the picture.
                float size = Mathf.Clamp(0.86f / bounds.size.z, 0.85f, 1.9f);
                weapon.localScale = Vector3.one * size;
                weapon.localPosition = -bounds.center * size;
                weapons[i] = weapon;
            }
            return stand;
        }

        /// <summary>Takes the pictures of the weapons that the loadout and the shop show.</summary>
        public static void PhotographWeapons()
        {
            ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.8f, 0.86f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.53f, 0.57f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.23f, 0.25f);
            var root = new GameObject("Photo").transform;
            var key = Lamp("Key", root, LightType.Directional, new Color(1f, 0.97f, 0.92f), 2.6f);
            key.transform.rotation = Quaternion.Euler(38, -62, 0);
            var camera = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
            camera.orthographic = true;
            camera.nearClipPlane = 0.01f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            for (int i = 0; i < HeroFactory.Weapons.Length; i++)
            {
                var weapon = HeroFactory.Spawn(HeroFactory.Weapons[i]);
                var bounds = weapon.GetComponentInChildren<MeshRenderer>().bounds;
                foreach (var part in weapon.GetComponentsInChildren<MeshRenderer>()) bounds.Encapsulate(part.bounds);
                camera.transform.SetPositionAndRotation(bounds.center + Vector3.left * 2f, Quaternion.LookRotation(Vector3.right));
                camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.z / 2f) * 1.06f;
                MenuArt.Cutout(camera, "Weapon" + HeroFactory.Weapons[i], 512, 256);
                Object.DestroyImmediate(weapon);
            }
        }

        // ---- City ----

        private static void Street(Transform stage)
        {
            var kit = new MeshKit(Count);
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Box(Metal, new Vector3(6.1f * s, 0.08f, 80), new Vector3(0.28f, 0.18f, 190), 0.03f) // Kerb.
                    .Box(Dark, new Vector3(8.4f * s, 0.07f, 80), new Vector3(4.4f, 0.16f, 190), 0.02f);
                for (int i = 0; i < 46; i++) kit.Box(Metal, new Vector3(8.4f * s, 0.152f, -6 + i * 4f), new Vector3(4.3f, 0.01f, 0.05f), 0.003f); // Joints of the pavement.
                for (int i = 0; i < 9; i++)
                {
                    // Street lamps: a tapered mast, an arm and a flat head.
                    float z = 5f + i * 14f;
                    kit.Box(Dark, new Vector3(6.6f * s, 0.35f, z), new Vector3(0.36f, 0.7f, 0.36f), 0.05f, default, 0.75f)
                        .Cylinder(Metal, new Vector3(6.6f * s, 3.9f, z), Vector3.zero, 0.07f, 7.2f, 10)
                        .Box(Metal, new Vector3(5.85f * s, 7.5f, z), new Vector3(1.7f, 0.07f, 0.1f), 0.02f, new Vector3(0, 0, -5 * s))
                        .Box(Dark, new Vector3(5.2f * s, 7.55f, z), new Vector3(0.95f, 0.1f, 0.34f), 0.03f, new Vector3(0, 0, -5 * s))
                        .Box(Warm, new Vector3(5.2f * s, 7.49f, z), new Vector3(0.7f, 0.02f, 0.2f), 0.005f, new Vector3(0, 0, -5 * s));
                }
                for (int i = 0; i < 12; i++) kit.Cylinder(Dark, new Vector3(6.55f * s, 0.55f, 9f + i * 2.1f), Vector3.zero, 0.09f, 0.95f, 12).Cylinder(Metal, new Vector3(6.55f * s, 0.93f, 9f + i * 2.1f), Vector3.zero, 0.095f, 0.06f, 12);
                for (int i = 0; i < 20; i++) kit.Box(Mark, new Vector3(5.7f * s, 0.003f, 2 + i * 8f), new Vector3(0.1f, 0.01f, 6.4f), 0.002f); // Edge line.
            }
            for (int i = 0; i < 24; i++) kit.Box(Mark, new Vector3(0, 0.003f, 8 + i * 6f), new Vector3(0.13f, 0.01f, 2.6f), 0.002f);
            for (int i = 0; i < 11; i++) kit.Box(Mark, new Vector3(-5f + i, 0.003f, 4.6f), new Vector3(0.5f, 0.01f, 2.4f), 0.002f); // Crossing.
            foreach (var (x, z) in new[] { (-2.9f, 7.6f), (3.2f, 14f) }) kit.Cylinder(Metal, new Vector3(x, 0.004f, z), Vector3.zero, 0.42f, 0.014f, 24);
            Solid("Street", stage, kit, city);

            // A transit line crosses the street on piers.
            var line = new MeshKit(Count);
            line.Box(Dark, new Vector3(0, 12.4f, 62), new Vector3(90, 1.3f, 5.4f), 0.2f).Box(Metal, new Vector3(0, 13.25f, 59.5f), new Vector3(90, 0.5f, 0.25f), 0.05f).Box(Metal, new Vector3(0, 13.25f, 64.5f), new Vector3(90, 0.5f, 0.25f), 0.05f)
                .Box(Metal, new Vector3(0, 11.65f, 62), new Vector3(90, 0.4f, 2.6f), 0.1f);
            foreach (float s in new[] { -1f, 1f })
                foreach (float x in new[] { 8.6f, 30f })
                    line.Box(Dark, new Vector3(x * s, 5.9f, 62), new Vector3(1.5f, 11.8f, 2.4f), 0.2f).Box(Dark, new Vector3(x * s, 11.1f, 62), new Vector3(4.6f, 1.1f, 4.4f), 0.3f, default, 1.15f);
            for (int i = 0; i < 3; i++)
                line.Box(Metal, new Vector3(-22f + i * 11.4f, 15.1f, 62), new Vector3(11, 3, 2.9f), 0.5f).Box(Glass, new Vector3(-22f + i * 11.4f, 15.5f, 60.52f), new Vector3(9.6f, 1.1f, 0.08f), 0.02f);
            Solid("Transit", stage, line, city);
        }

        private static float R01(int i) => Mathf.Repeat(Mathf.Sin(i * 78.233f + 1f) * 43758.5f, 1f);

        // A checkpoint held by the operator's side: barriers, a command cabin with a radar, a floodlight mast and supply cases.
        private static void Installations(Transform stage)
        {
            var kit = new MeshKit(Count);
            void Barrier(Vector3 at, float yaw)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                var euler = new Vector3(0, yaw, 0);
                kit.Box(Dark, at + Vector3.up * 0.16f, new Vector3(2f, 0.32f, 0.62f), 0.06f, euler).Box(Dark, at + Vector3.up * 0.6f, new Vector3(1.95f, 0.62f, 0.3f), 0.06f, euler, 0.95f)
                    .Box(Metal, at + Vector3.up * 0.95f, new Vector3(2f, 0.1f, 0.36f), 0.03f, euler);
                foreach (float x in new[] { -0.62f, 0.62f }) kit.Box(Metal, at + turn * new Vector3(x, 0.55f, -0.16f), new Vector3(0.1f, 0.5f, 0.05f), 0.015f, euler);
            }
            Barrier(new Vector3(-4.1f, 0, 8.2f), 12);
            Barrier(new Vector3(-1.9f, 0, 8.9f), 4);
            Barrier(new Vector3(4.3f, 0, 7.4f), -18);
            Barrier(new Vector3(4.6f, 0, 19f), 6);
            Barrier(new Vector3(-4.6f, 0, 22f), -6);

            // Command cabin.
            var cabin = new Vector3(-8.6f, 0.15f, 15.5f);
            kit.Box(Dark, cabin + new Vector3(0, 1.45f, 0), new Vector3(3.2f, 2.7f, 6f), 0.12f).Box(Metal, cabin + new Vector3(0, 2.86f, 0), new Vector3(3.4f, 0.16f, 6.2f), 0.04f)
                .Box(Metal, cabin + new Vector3(0, 0.12f, 0), new Vector3(3.3f, 0.24f, 6.1f), 0.05f).Box(Glass, cabin + new Vector3(1.62f, 1.9f, -0.9f), new Vector3(0.05f, 0.8f, 2.6f), 0.02f)
                .Box(Metal, cabin + new Vector3(1.63f, 1.25f, 1.9f), new Vector3(0.08f, 2.1f, 1f), 0.03f);
            for (int i = 0; i < 5; i++) kit.Box(Metal, cabin + new Vector3(1.62f, 0.7f + i * 0.09f, -0.9f), new Vector3(0.05f, 0.03f, 2.4f), 0.008f);
            kit.Cylinder(Metal, cabin + new Vector3(0, 3.7f, 1.6f), Vector3.zero, 0.09f, 1.7f, 12)
                .Lathe(Dark, cabin + new Vector3(0, 4.75f, 1.6f), new Vector3(62, 150, 0), 28, new Vector2(0, -0.28f), new Vector2(0.5f, -0.2f), new Vector2(0.95f, 0.02f), new Vector2(1f, 0.06f), new Vector2(0.92f, 0.06f), new Vector2(0.5f, -0.12f), new Vector2(0, -0.2f))
                .Cylinder(Metal, cabin + new Vector3(-1.1f, 4.9f, -2.3f), Vector3.zero, 0.025f, 4f, 8);

            // Floodlight mast.
            var mast = new Vector3(7.6f, 0.15f, 12f);
            foreach (float x in new[] { -0.28f, 0.28f })
                foreach (float z in new[] { -0.28f, 0.28f }) kit.Box(Metal, mast + new Vector3(x, 3.9f, z), new Vector3(0.07f, 7.8f, 0.07f), 0.015f);
            for (int i = 0; i < 9; i++)
                foreach (float z in new[] { -0.28f, 0.28f }) kit.Box(Metal, mast + new Vector3(0, 0.6f + i * 0.85f, z), new Vector3(0.82f, 0.05f, 0.05f), 0.01f, new Vector3(0, 0, i % 2 == 0 ? 44 : -44));
            kit.Box(Dark, mast + new Vector3(0, 8f, 0), new Vector3(1.9f, 0.9f, 0.3f), 0.05f, new Vector3(18, 20, 0));
            for (int i = 0; i < 6; i++) kit.Box(Warm, mast + Quaternion.Euler(18, 20, 0) * new Vector3(-0.6f + i % 3 * 0.6f, (i / 3 - 0.5f) * 0.4f, -0.16f) + Vector3.up * 8f, new Vector3(0.46f, 0.28f, 0.02f), 0.01f, new Vector3(18, 20, 0));

            void Case(Vector3 at, Vector3 size, float yaw)
            {
                var euler = new Vector3(0, yaw, 0);
                var turn = Quaternion.Euler(euler);
                kit.Box(Dark, at + Vector3.up * size.y / 2f, size, 0.04f, euler).Box(Metal, at + Vector3.up * size.y * 0.72f, new Vector3(size.x * 1.015f, 0.035f, size.z * 1.015f), 0.01f, euler);
                foreach (float x in new[] { -0.32f, 0.32f })
                {
                    kit.Box(Metal, at + turn * new Vector3(x * size.x, size.y * 0.7f, -size.z * 0.505f), new Vector3(0.09f, 0.13f, 0.03f), 0.01f, euler);
                    kit.Box(Metal, at + turn * new Vector3(x * size.x, size.y / 2f, 0), new Vector3(0.05f, size.y * 1.02f, size.z * 1.02f), 0.012f, euler);
                }
            }
            Case(new Vector3(3.5f, 0, 4.1f), new Vector3(1.5f, 0.62f, 0.8f), 18);
            Case(new Vector3(3.55f, 0.62f, 4.15f), new Vector3(1.05f, 0.42f, 0.62f), 27);
            Case(new Vector3(4.9f, 0, 3.5f), new Vector3(1.05f, 0.95f, 0.95f), -14);
            Case(new Vector3(-5.1f, 0, 10.8f), new Vector3(1.6f, 0.62f, 0.8f), 80);
            Solid("Installations", stage, kit, city);
        }

        private static void Towers(Transform stage)
        {
            var random = new System.Random(31);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            int index = 0;
            // Two rows on each side: the fronts of the street, and taller towers rising behind them.
            for (int row = 0; row < 2; row++)
                foreach (float s in new[] { -1f, 1f })
                {
                    float z = row == 0 ? -10f : 8f;
                    while (z < (row == 0 ? 150f : 190f))
                    {
                        float wide = R(13, 21), deep = R(12, 18), high = row == 0 ? R(20, 40) + z * 0.12f : R(62, 118);
                        float x = (row == 0 ? 10.9f + deep / 2f + R(0, 1.5f) : 34f + deep / 2f + R(0, 12)) * s;
                        var tower = Solid("Tower" + index, stage, Tower(random, index % 4, deep, high, wide, s, row == 0), city);
                        tower.position = new Vector3(x, 0, z + wide / 2f);
                        index++;
                        z += wide + (row == 0 ? R(0.8f, 4f) : R(4, 15));
                    }
                }
            // Skyline: only its outline shows through the haze.
            var far = new MeshKit(Count);
            for (int i = 0; i < 64; i++)
            {
                float x = R(-230, 230), high = R(50, 130), wide = R(13, 26);
                if (Mathf.Abs(x) < 46) high *= 0.3f;
                float z = R(250, 340);
                far.Box(i % 3 == 0 ? Glass : Wall, new Vector3(x, high / 2f, z), new Vector3(wide, high, 18), 0.1f, default, i % 4 == 0 ? 0.72f : 1f)
                    .Box(Wall, new Vector3(x, high * 1.08f, z), new Vector3(wide * 0.5f, high * 0.18f, 9), 0.1f);
                if (i % 2 == 0) far.Box(Metal, new Vector3(x, high * 1.25f, z), new Vector3(0.5f, high * 0.24f, 0.5f), 0.1f);
            }
            Solid("Skyline", stage, far, city);
        }

        /// <param name="s">The side of the street it stands on; its front faces the other way.</param>
        private static MeshKit Tower(System.Random random, int type, float deep, float high, float wide, float s, bool street)
        {
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var kit = new MeshKit(Count);
            int skin = type % 2 == 0 ? Wall : Glass;
            float front = -(deep / 2f) * s;
            if (street)
            {
                // Entrance level: columns, a canopy, deep glazing and plant behind louvres.
                kit.Box(Dark, new Vector3(0, 2.3f, 0), new Vector3(deep - 1.4f, 4.6f, wide), 0.1f).Box(Metal, new Vector3(0, 4.75f, 0), new Vector3(deep + 0.5f, 0.5f, wide + 0.3f), 0.08f)
                    .Box(Dark, new Vector3(front - 0.75f * s, 4.35f, 0), new Vector3(1.9f, 0.16f, wide * 0.6f), 0.04f);
                int bays = Mathf.RoundToInt(wide / 3.2f);
                for (int i = 0; i <= bays; i++) kit.Box(Dark, new Vector3(front + 0.3f * s, 2.3f, -wide / 2f + 0.3f + i * (wide - 0.6f) / bays), new Vector3(0.6f, 4.6f, 0.55f), 0.06f);
                for (int i = 0; i < bays; i++)
                {
                    float at = -wide / 2f + 0.3f + (i + 0.5f) * (wide - 0.6f) / bays;
                    if (i % 3 == 1) for (int k = 0; k < 9; k++) kit.Box(Metal, new Vector3(front + 0.66f * s, 0.7f + k * 0.38f, at), new Vector3(0.12f, 0.05f, 2.1f), 0.01f, new Vector3(0, 0, 25 * s));
                    else kit.Box(Glass, new Vector3(front + 0.68f * s, 2.1f, at), new Vector3(0.08f, 3.6f, 2.3f), 0.02f);
                }
            }
            float foot = street ? 5f : 0f;
            switch (type)
            {
                case 0: // Concrete frame with projecting bays and a set-back top.
                    kit.Box(Wall, new Vector3(0, foot + high * 0.39f, 0), new Vector3(deep, high * 0.78f, wide), 0.1f);
                    int fins = Mathf.RoundToInt(wide / 4f);
                    for (int i = 0; i <= fins; i++) kit.Box(Dark, new Vector3(front - 0.2f * s, foot + high * 0.39f, -wide / 2f + i * wide / fins), new Vector3(0.55f, high * 0.78f, 0.4f), 0.07f);
                    for (float y = foot + 9f; y < foot + high * 0.76f; y += 9f) kit.Box(Dark, new Vector3(0, y, 0), new Vector3(deep + 0.5f, 0.4f, wide + 0.3f), 0.07f);
                    kit.Box(Metal, new Vector3(0, foot + high * 0.79f, 0), new Vector3(deep + 0.5f, 0.5f, wide + 0.5f), 0.1f).Box(Glass, new Vector3(0.1f * deep * s, foot + high * 0.89f, 0), new Vector3(deep * 0.7f, high * 0.2f, wide * 0.72f), 0.1f);
                    break;
                case 1: // Glass shaft that narrows, with a spine up its front.
                    kit.Box(Glass, new Vector3(0, foot + high / 2f, 0), new Vector3(deep, high, wide), 0.12f, default, 0.8f)
                        .Box(Dark, new Vector3(front * 0.93f, foot + high * 0.51f, 0), new Vector3(1.1f, high * 1.04f, 1.7f), 0.15f, new Vector3(0, 0, -Mathf.Atan(deep * 0.1f / high) * Mathf.Rad2Deg * s));
                    for (float y = foot + 12f; y < foot + high; y += 15f)
                    {
                        float k = Mathf.Lerp(1f, 0.8f, (y - foot) / high);
                        kit.Box(Metal, new Vector3(0, y, 0), new Vector3(deep * k + 0.3f, 0.5f, wide * k + 0.3f), 0.06f);
                    }
                    break;
                case 2: // Three slabs of different heights.
                    kit.Box(Wall, new Vector3(0, foot + high * 0.5f, 0), new Vector3(deep * 0.8f, high, wide * 0.4f), 0.1f)
                        .Box(Wall, new Vector3(0, foot + high * 0.38f, wide * 0.33f), new Vector3(deep, high * 0.76f, wide * 0.33f), 0.1f).Box(Glass, new Vector3(0, foot + high * 0.31f, -wide * 0.33f), new Vector3(deep * 0.94f, high * 0.62f, wide * 0.33f), 0.1f)
                        .Box(Dark, new Vector3(front * 0.86f, foot + high * 0.5f, wide * 0.17f), new Vector3(0.9f, high * 1.02f, 0.7f), 0.1f).Box(Dark, new Vector3(front * 0.86f, foot + high * 0.48f, -wide * 0.17f), new Vector3(0.9f, high * 0.98f, 0.7f), 0.1f);
                    break;
                default: // Glass block in a steel cross-frame.
                    kit.Box(Glass, new Vector3(0, foot + high / 2f, 0), new Vector3(deep, high, wide), 0.1f);
                    int storeys = Mathf.Max(2, Mathf.RoundToInt(high / 12f));
                    float step = high / storeys, lean = Mathf.Atan2(wide, step) * Mathf.Rad2Deg, reach = Mathf.Sqrt(wide * wide + step * step);
                    for (int i = 0; i < storeys; i++)
                        kit.Box(Dark, new Vector3(front - 0.16f * s, foot + (i + 0.5f) * step, 0), new Vector3(0.35f, reach, 0.5f), 0.06f, new Vector3(i % 2 == 0 ? lean : -lean, 0, 0))
                            .Box(Dark, new Vector3(0, foot + i * step, 0), new Vector3(deep + 0.5f, 0.45f, wide + 0.4f), 0.07f);
                    foreach (float e in new[] { -1f, 1f }) kit.Box(Dark, new Vector3(front - 0.1f * s, foot + high / 2f, e * wide / 2f), new Vector3(0.6f, high, 0.6f), 0.08f);
                    break;
            }
            // Roofs: plant, a parapet, masts.
            float top = foot + high * (type == 0 ? 1f : 1f), roof = type == 1 ? 0.78f : type == 2 ? 0.38f : 0.68f;
            kit.Box(Metal, new Vector3(0, top + 0.25f, 0), new Vector3(deep * Mathf.Min(0.78f, roof + 0.1f), 0.5f, wide * roof), 0.08f)
                .Box(Dark, new Vector3(R(-1.5f, 1.5f), top + 1.5f, R(-1, 1)), new Vector3(deep * 0.34f, 2.4f, wide * roof * 0.42f), 0.15f)
                .Cylinder(Metal, new Vector3(R(-2, 2), top + 1.4f, wide * roof * 0.33f), Vector3.zero, 0.8f, 2f, 16);
            int masts = random.Next(1, 4);
            for (int i = 0; i < masts; i++) { float tall = R(3, 11); kit.Cylinder(Metal, new Vector3(R(-2, 2), top + 2f + tall / 2f, R(-2, 2)), Vector3.zero, 0.09f, tall, 8); }
            return kit;
        }

        // The Arena itself closes the street: a bowl of leaning ribs under a ring roof.
        private static void Stadium(Transform stage)
        {
            var kit = new MeshKit(Count);
            const float radius = 37f;
            kit.Lathe(Dark, Vector3.zero, Vector3.zero, 72, new Vector2(radius - 3, 0), new Vector2(radius - 3, 7), new Vector2(radius - 1, 8))
                .Lathe(Glass, Vector3.zero, Vector3.zero, 72, new Vector2(radius - 1, 8), new Vector2(radius + 3, 18))
                .Lathe(Metal, Vector3.zero, Vector3.zero, 72, new Vector2(radius + 3, 18), new Vector2(radius + 4.5f, 19), new Vector2(radius + 4.5f, 21), new Vector2(radius + 2, 23), new Vector2(radius - 12, 25.5f))
                .Lathe(Warm, Vector3.zero, Vector3.zero, 72, new Vector2(radius - 2.95f, 7.1f), new Vector2(radius - 2.9f, 7.35f));
            for (int i = 0; i < 48; i++)
            {
                float a = i * 7.5f;
                var turn = Quaternion.Euler(0, a, 0);
                kit.Box(Dark, turn * new Vector3(0, 10.5f, -(radius + 1.4f)), new Vector3(0.8f, 22f, 1.5f), 0.15f, (turn * Quaternion.Euler(-18, 0, 0)).eulerAngles);
            }
            foreach (float s in new[] { -1f, 1f }) kit.Box(Dark, new Vector3(7.5f * s, 6f, -radius - 2), new Vector3(3, 12, 6), 0.3f).Box(Metal, new Vector3(7.5f * s, 12.3f, -radius - 2), new Vector3(3.6f, 0.6f, 6.6f), 0.1f);
            kit.Box(Dark, new Vector3(0, 11f, -radius - 2), new Vector3(18, 1.8f, 5), 0.2f).Box(Warm, new Vector3(0, 9.95f, -radius - 2.6f), new Vector3(11, 0.06f, 0.5f), 0.01f);
            Solid("Stadium", stage, kit, city).position = new Vector3(0, 0, 196);
        }

        private static Object Ship(Transform stage, string name, Vector3 at, float yaw, float scale)
        {
            var kit = new MeshKit(Count)
                .Loft(Dark, Vector3.zero, new Vector3(90, 0, 0), new Ring(-4.4f, 0.7f, 0.5f), new Ring(-2, 1.5f, 1f, 0, 0, 3), new Ring(1.5f, 1.4f, 1f, 0, 0, 3), new Ring(4, 0.7f, 0.5f), new Ring(5.1f, 0.15f, 0.12f));
            foreach (float s in new[] { -1f, 1f })
                kit.Box(Metal, new Vector3(2.4f * s, 0.2f, -0.6f), new Vector3(3f, 0.18f, 1.7f), 0.05f, new Vector3(0, 12 * s, 5 * s))
                    .Cylinder(Dark, new Vector3(3.7f * s, 0.3f, -0.8f), new Vector3(90, 0, 0), 0.62f, 2.6f, 18).Cylinder(Cool, new Vector3(3.7f * s, 0.3f, -2.12f), new Vector3(90, 0, 0), 0.45f, 0.06f, 18)
                    .Box(Dark, new Vector3(0.7f * s, 1.1f, -3.4f), new Vector3(0.14f, 1.5f, 1.2f), 0.04f, new Vector3(-20, 0, -14 * s), 0.6f);
            kit.Box(Warm, new Vector3(0, -0.95f, 1f), new Vector3(0.2f, 0.1f, 0.2f), 0.03f);
            var ship = Solid(name, stage, kit, city);
            ship.SetPositionAndRotation(at, Quaternion.Euler(-3, yaw, 0));
            ship.localScale = Vector3.one * scale;
            return ship;
        }

        // ---- Light and air ----

        private static void Lights(Transform stage, Vector3 stand)
        {
            // A low sun behind the left row draws the edges; soft light from the open sky shows the armour.
            var sun = Lamp("Sun", stage, LightType.Directional, new Color(1f, 0.8f, 0.62f), 1.55f);
            sun.transform.rotation = Quaternion.Euler(17, 207, 0);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            Spot("Key", stage, new Vector3(-2.4f, 3.5f, -3.2f), new Vector3(0.8f, 1.2f, 0), new Color(0.9f, 0.94f, 1f), 58f, 48f, 9f);
            Spot("RimCool", stage, new Vector3(-1.2f, 2.5f, 2.3f), new Vector3(0.8f, 1.35f, 0), new Color(0.74f, 0.88f, 0.95f), 30f, 60f, 7f);
            Spot("RimWarm", stage, new Vector3(3f, 2.3f, 1.6f), new Vector3(0.8f, 1.2f, 0), new Color(1f, 0.78f, 0.56f), 34f, 60f, 7f);
            Spot("CaseLight", stage, new Vector3(1.9f, 3.9f, -0.5f), new Vector3(4f, 0.5f, 3.9f), new Color(0.9f, 0.93f, 1f), 46f, 60f, 10f);
            Spot("BarrierLight", stage, new Vector3(-1.5f, 4.6f, 2.8f), new Vector3(-3.4f, 0.5f, 8.4f), new Color(0.95f, 0.93f, 0.9f), 80f, 64f, 13f);
            // The weapon on the stand: one broad light, one along its top edge.
            Spot("StandKey", stage, stand + new Vector3(-1f, 1.1f, -1.7f), stand, new Color(0.95f, 0.97f, 1f), 24f, 50f, 5f);
            Spot("StandRim", stage, stand + new Vector3(0.9f, 1.2f, 1.1f), stand, new Color(1f, 0.84f, 0.66f), 20f, 55f, 4f);

            RenderSettings.skybox = Surfaces.Sky();
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.65f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.44f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.14f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.36f, 0.37f, 0.4f);
            RenderSettings.fogDensity = 0.0052f;

            var probe = new GameObject("Reflections").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(stage, false);
            probe.transform.position = new Vector3(0, 2.2f, 1f);
            probe.size = new Vector3(60, 60, 190);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 256;
            probe.hdr = true;
            probe.farClipPlane = 320f;
            probe.intensity = 1f;
        }

        private static Light Lamp(string name, Transform stage, LightType type, Color colour, float intensity)
        {
            var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.transform.SetParent(stage, false);
            light.type = type;
            light.color = colour;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        private static void Spot(string name, Transform stage, Vector3 from, Vector3 at, Color colour, float intensity, float angle, float range)
        {
            var light = Lamp(name, stage, LightType.Spot, colour, intensity);
            light.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.5f;
            light.range = range;
        }

        private static void Grade()
        {
            string path = Root + "/Settings/MenuGrade.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            T Add<T>() where T : VolumeComponent { var c = profile.Add<T>(true); AssetDatabase.AddObjectToAsset(c, profile); return c; }
            Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>();
            bloom.threshold.Override(1.25f);
            bloom.intensity.Override(0.22f);
            bloom.scatter.Override(0.55f);
            var colour = Add<ColorAdjustments>();
            colour.postExposure.Override(0.8f);
            colour.contrast.Override(10f);
            colour.saturation.Override(-8f);
            var balance = Add<ShadowsMidtonesHighlights>();
            balance.shadows.Override(new Vector4(0.97f, 1f, 1.04f, 0f));
            balance.highlights.Override(new Vector4(1.03f, 1f, 0.97f, 0f));
            var edge = Add<Vignette>();
            edge.intensity.Override(0.22f);
            edge.smoothness.Override(0.5f);
            var blur = Add<DepthOfField>();
            blur.mode.Override(DepthOfFieldMode.Gaussian);
            blur.gaussianStart.Override(30f);
            blur.gaussianEnd.Override(200f);
            blur.gaussianMaxRadius.Override(0.5f);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("MenuGrade").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        private static Transform Solid(string name, Transform parent, MeshKit kit, Material[] materials)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = RobotFactory.SaveAsset(kit.Build("Stage_" + name), $"{ModelDir}/{name}.asset");
            go.GetComponent<MeshRenderer>().sharedMaterials = materials;
            return go.transform;
        }

        // ---- Pictures for review ----

        /// <summary>Batch entry point: -executeMethod ARCombatArena.EditorTools.StageBuilder.Preview</summary>
        public static void Preview()
        {
            ShaderUtil.allowAsyncCompilation = false;
            QualitySettings.realtimeReflectionProbes = true;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            UiSprites.Generate();
            UiFactory.LoadFont();
            MenuArt.Generate();
            Surfaces.Generate();
            HeroFactory.BuildAssets();
            var menu = Build();
            Settle();
            var camera = Camera.main;
            Directory.CreateDirectory("TestResults/Shots");
            SetWeapons(false);
            camera.transform.LookAt(new Vector3(-0.12f, 1.36f, 0));
            Shoot(camera, 1864, 860, "Stage_Menu");
            camera.transform.position = new Vector3(-0.5f, 1.25f, -2.35f);
            camera.transform.LookAt(new Vector3(0.1f, 1.14f, 0));
            Shoot(camera, 1864, 860, "Stage_Operator");
            var stand = GameObject.Find("Stage").transform.Find("WeaponStand");
            camera.transform.position = stand.position + new Vector3(-0.72f, 0.14f, -1.85f);
            camera.transform.LookAt(stand.position + new Vector3(-0.72f, 0.02f, 0));
            foreach (Transform weapon in stand)
            {
                weapon.gameObject.SetActive(true);
                Shoot(camera, 1864, 860, "Stage_" + weapon.name);
                weapon.gameObject.SetActive(false);
            }
            Debug.Log("[Foundation] Stage preview complete.");
        }

        private static void Settle()
        {
            QualitySettings.realtimeReflectionProbes = true;
            foreach (var probe in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) probe.RenderProbe();
        }

        /// <summary>Photographs the open menu scene for the loading screen and the other menus.</summary>
        public static void TakeArt()
        {
            ShaderUtil.allowAsyncCompilation = false;
            Settle();
            var camera = Camera.main;
            var (position, turn, view) = (camera.transform.position, camera.transform.rotation, camera.fieldOfView);
            SetWeapons(false);
            camera.transform.position = new Vector3(-0.5f, 1.25f, -2.1f);
            camera.transform.LookAt(new Vector3(0.05f, 1.45f, 0));
            MenuArt.Art(camera, "Loading");
            var hero = GameObject.Find("Hero");
            hero.SetActive(false);
            camera.transform.position = new Vector3(0, 2.2f, -4);
            camera.transform.LookAt(new Vector3(0, 7.5f, 40));
            camera.fieldOfView = 44;
            MenuArt.Art(camera, "Backdrop");
            hero.SetActive(true);
            SetWeapons(true);
            camera.transform.SetPositionAndRotation(position, turn);
            camera.fieldOfView = view;
        }

        private static void SetWeapons(bool shown) { foreach (Transform weapon in GameObject.Find("WeaponStand").transform) weapon.gameObject.SetActive(shown); }

        private static void Shoot(Camera camera, int width, int height, string name)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            camera.aspect = (float)width / height;
            camera.Render();
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            File.WriteAllBytes($"TestResults/Shots/{name}.png", picture.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(target);
        }
    }
}
