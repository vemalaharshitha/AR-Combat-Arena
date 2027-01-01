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

        private const int Wall = 0, Metal = 1, Dark = 2, Warm = 3, Cool = 4;
        private static Material[] city;

        public static MenuStage Build()
        {
            city = new[]
            {
                Surfaces.Material("StageFacade", "Facade", new Color(0.3f, 0.4f, 0.55f), 1f, 1f / 12f, 1f, new Color(1.5f, 1.5f, 1.5f)),
                Surfaces.Material("StageMetal", "Steel", new Color(0.3f, 0.33f, 0.38f), 0.85f, 0.45f, 0.9f),
                Surfaces.Material("StageDark", "Paint", new Color(0.2f, 0.235f, 0.29f), 0.78f, 0.22f, 1f),
                Surfaces.Material("StageWarm", null, new Color(0.4f, 0.16f, 0.04f), 0.5f, 1f, 1f, new Color(1.7f, 0.3f, 0.015f)),
                Surfaces.Material("StageCool", null, new Color(0.05f, 0.25f, 0.35f), 0.5f, 1f, 1f, new Color(0.02f, 0.5f, 1.5f))
            };
            var ground = Surfaces.Material("StageGround", "Ground", new Color(0.42f, 0.45f, 0.5f), 1f, 0.25f, 1.1f);
            var stage = new GameObject("Stage").transform;

            Solid("Ground", stage, new MeshKit(1).Box(0, new Vector3(0, -0.5f, 70), new Vector3(90, 1f, 170), 0.01f), new[] { ground });
            Street(stage);
            Towers(stage);
            var ring = Gate(stage);
            Foreground(stage);
            var ships = new Object[] { Ship(stage, "ShipNear", new Vector3(-6, 19, 62), 96, 1f), Ship(stage, "ShipFar", new Vector3(4, 34, 105), -82, 1.5f) };

            var hero = HeroFactory.Spawn("Hero").transform;
            hero.SetParent(stage, false);
            hero.SetPositionAndRotation(new Vector3(0.74f, 0, 0), Quaternion.Euler(0, 197, 0));

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            camera.fieldOfView = 31f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 420f;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.transform.position = new Vector3(-0.1f, 1.02f, -3.1f);
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            data.dithering = true;
            var focus = new GameObject("Focus").transform;
            focus.SetParent(stage, false);
            focus.position = new Vector3(0.0f, 1.28f, 0);

            var flicker = Lights(stage);
            Air(stage);
            Grade();

            var menu = stage.gameObject.AddComponent<MenuStage>();
            UiFactory.Wire(menu, ("hero", hero), ("view", camera.transform), ("focus", focus), ("chest", hero.Find("Chest")), ("head", hero.Find("Chest/Head")), ("ring", ring));
            UiFactory.WireArray(menu, "ships", ships);
            UiFactory.WireArray(menu, "flickering", new Object[] { flicker });
            foreach (Transform piece in stage)
                if (piece != hero && piece != focus && !piece.name.StartsWith("Ship") && piece != ring) foreach (var t in piece.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return menu;
        }

        // ---- City ----

        private static void Street(Transform stage)
        {
            var kit = new MeshKit(5);
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Box(Dark, new Vector3(5.6f * s, 0.07f, 60), new Vector3(0.3f, 0.16f, 130), 0.03f); // Kerb.
                kit.Box(Dark, new Vector3(7.6f * s, 0.05f, 60), new Vector3(3.8f, 0.14f, 130), 0.02f);
                for (int i = 0; i < 7; i++)
                {
                    // Street lamps: a leaning mast with a light bar.
                    float z = 4f + i * 9f;
                    kit.Box(Metal, new Vector3(5.9f * s, 0.25f, z), new Vector3(0.34f, 0.5f, 0.34f), 0.05f, default, 0.7f)
                        .Box(Metal, new Vector3(5.75f * s, 2.9f, z), new Vector3(0.11f, 5.4f, 0.16f), 0.03f, new Vector3(0, 0, 3.5f * s))
                        .Box(Metal, new Vector3(4.9f * s, 5.55f, z), new Vector3(1.7f, 0.09f, 0.16f), 0.03f, new Vector3(0, 0, -7 * s))
                        .Box(Cool, new Vector3(4.75f * s, 5.48f, z), new Vector3(1.15f, 0.03f, 0.08f), 0.01f, new Vector3(0, 0, -7 * s));
                }
                for (int i = 0; i < 26; i++) kit.Box(Cool, new Vector3(5.43f * s, 0.11f, 1 + i * 4f), new Vector3(0.02f, 0.025f, 1.5f), 0.005f);
            }
            for (int i = 0; i < 16; i++) kit.Box(Metal, new Vector3(0, 0.004f, 3 + i * 6f), new Vector3(0.14f, 0.012f, 2.4f), 0.003f);
            Solid("Street", stage, kit, city);

            // A destroyed footbridge gives the middle distance some scale.
            var bridge = new MeshKit(5)
                .Box(Dark, new Vector3(8.6f, 8.6f, 31), new Vector3(7, 0.7f, 3.2f), 0.12f, new Vector3(0, 0, 4))
                .Box(Dark, new Vector3(-9.6f, 8.8f, 31), new Vector3(5, 0.7f, 3.2f), 0.12f, new Vector3(0, 3, -3))
                .Box(Dark, new Vector3(4.6f, 1.2f, 31.5f), new Vector3(5.5f, 0.7f, 3.2f), 0.12f, new Vector3(6, 12, -24)) // The span that fell.
                .Box(Cool, new Vector3(8.6f, 8.55f, 29.38f), new Vector3(6, 0.05f, 0.03f), 0.01f, new Vector3(0, 0, 4));
            for (int i = 0; i < 9; i++) bridge.Box(Metal, new Vector3(5.1f - i * 0.02f, 8.3f + i * 0.14f, 29.8f + i * 0.3f), new Vector3(R01(i) * 1.6f, 0.035f, 0.035f), 0.01f, new Vector3(0, R01(i + 20) * 30 - 15, R01(i + 9) * 40)); // Bare steel rods.
            foreach (float s in new[] { -1f, 1f })
                bridge.Box(Dark, new Vector3(7.2f * s, 4.2f, 31), new Vector3(1.1f, 8.4f, 1.6f), 0.15f, default, 0.72f).Box(Warm, new Vector3(6.72f * s, 3.4f, 30.2f), new Vector3(0.05f, 2.6f, 0.05f), 0.01f);
            Solid("Bridge", stage, bridge, city);
        }

        private static float R01(int i) => Mathf.Repeat(Mathf.Sin(i * 78.233f + 1f) * 43758.5f, 1f);

        private static void Towers(Transform stage)
        {
            var random = new System.Random(19);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            int index = 0;
            foreach (float s in new[] { -1f, 1f })
            {
                float z = -6f;
                while (z < 128f)
                {
                    float wide = R(9, 15), deep = R(9, 14), high = R(16, 34) + z * 0.16f, x = (10.2f + z * 0.055f + deep / 2f + R(0, 2.5f)) * s;
                    var kit = new MeshKit(5);
                    float centre = z + wide / 2f;
                    kit.Box(Dark, new Vector3(0, 1.9f, 0), new Vector3(deep + 0.5f, 3.8f, wide + 0.3f), 0.15f)
                        .Box(Metal, new Vector3(0, 3.95f, 0), new Vector3(deep + 0.9f, 0.3f, wide + 0.6f), 0.06f)
                        .Box(Wall, new Vector3(0, 4f + high / 2f, 0), new Vector3(deep, high, wide), 0.08f);
                    for (int i = 0; i < 3; i++) // Closed shop fronts at street level; one sign in three still works.
                        kit.Box(i == index % 3 ? Cool : Metal, new Vector3(-(deep / 2f + 0.27f) * s, 2.9f, (i - 1) * wide * 0.3f), new Vector3(0.05f, 0.07f, wide * 0.22f), 0.01f)
                            .Box(Metal, new Vector3(-(deep / 2f + 0.25f) * s, 1.4f, (i - 1) * wide * 0.3f), new Vector3(0.12f, 2.4f, wide * 0.24f), 0.03f);
                    // Fins, ledges and a set-back top break up the box.
                    int fins = random.Next(2, 5);
                    for (int i = 0; i <= fins; i++) kit.Box(Dark, new Vector3(-(deep / 2f + 0.15f) * s, 4f + high / 2f, -wide / 2f + i * wide / fins), new Vector3(0.5f, high + 1f, 0.42f), 0.08f);
                    for (float y = 10f; y < high; y += R(7, 12)) kit.Box(Metal, new Vector3(0, y, 0), new Vector3(deep + 0.7f, 0.35f, wide + 0.5f), 0.06f);
                    float top = 4f + high, upper = R(5, 12);
                    kit.Box(Metal, new Vector3(0, top + 0.2f, 0), new Vector3(deep + 0.5f, 0.5f, wide + 0.5f), 0.1f)
                        .Box(Wall, new Vector3(R(-1, 1), top + upper / 2f, R(-1, 1)), new Vector3(deep * 0.6f, upper, wide * 0.6f), 0.08f)
                        .Box(Metal, new Vector3(R(-2, 2), top + upper + 2f, R(-2, 2)), new Vector3(0.14f, 5f, 0.14f), 0.03f)
                        .Box(Dark, new Vector3(R(-3, 3), top + 1.2f, wide * 0.32f), new Vector3(2.4f, 2f, 2f), 0.15f);
                    if (random.NextDouble() < 0.35) kit.Box(Cool, new Vector3(-(deep / 2f + 0.42f) * s, 4f + high * 0.55f, -wide / 2f), new Vector3(0.05f, high * 0.7f, 0.1f), 0.01f);
                    var tower = Solid("Tower" + index++, stage, kit, city);
                    tower.position = new Vector3(x, 0, centre);
                    z += wide + R(0.6f, 2.6f);
                }
            }
            // Skyline: only its outline shows through the haze.
            var far = new MeshKit(5);
            for (int i = 0; i < 46; i++)
            {
                float x = R(-150, 150), high = R(35, 80) + Mathf.Max(0, 40 - Mathf.Abs(Mathf.Abs(x) - 60)) * 0.7f;
                if (Mathf.Abs(x) < 34) high *= 0.16f;
                far.Box(Wall, new Vector3(x, high / 2f, R(165, 230)), new Vector3(R(9, 20), high, 14), 0.1f, default, R(0.75f, 1f));
            }
            Solid("Skyline", stage, far, city);
        }

        // The Arena gate: a broken ring of armour plates, the same shape the player places on the floor in AR.
        private static Transform Gate(Transform stage)
        {
            const float radius = 12.5f;
            var kit = new MeshKit(5);
            for (int i = 0; i < 24; i++)
            {
                if (i == 5 || i == 6 || i == 14) continue; // Damage.
                float angle = i * 15f, a = angle * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0);
                var turn = new Vector3(0, 0, angle);
                kit.Box(Dark, at, new Vector3(2.1f, 3f, 2.6f), 0.25f, turn).Box(Metal, at * 1.07f, new Vector3(0.7f, 2.6f, 1.7f), 0.15f, turn)
                    .Box(i % 6 == 2 ? Warm : Cool, at * 0.915f, new Vector3(0.12f, 2.3f, 0.8f), 0.03f, turn).Box(Cool, at + Vector3.back * 1.33f, new Vector3(0.22f, 2.2f, 0.08f), 0.02f, turn);
            }
            var ring = Solid("GateRing", stage, kit, city);
            ring.position = new Vector3(0, 13.4f, 88);
            var stand = new MeshKit(5);
            foreach (float s in new[] { -1f, 1f })
                stand.Box(Dark, new Vector3(12f * s, 4, 88), new Vector3(4.5f, 9, 5.5f), 0.4f, new Vector3(0, 0, 9 * s), 0.55f).Box(Warm, new Vector3(10.2f * s, 3.4f, 85.3f), new Vector3(0.16f, 5, 0.16f), 0.04f, new Vector3(0, 0, 9 * s));
            stand.Box(Dark, new Vector3(0, 0.5f, 88), new Vector3(26, 1f, 8), 0.3f);
            Solid("GateStand", stage, stand, city);
            return ring;
        }

        private static void Foreground(Transform stage)
        {
            var kit = new MeshKit(5);
            void Barrier(Vector3 at, float yaw)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                var euler = new Vector3(0, yaw, 0);
                kit.Box(Dark, at + Vector3.up * 0.16f, new Vector3(2f, 0.32f, 0.62f), 0.06f, euler).Box(Dark, at + Vector3.up * 0.6f, new Vector3(1.95f, 0.62f, 0.3f), 0.06f, euler, 0.95f)
                    .Box(Metal, at + Vector3.up * 0.95f, new Vector3(2f, 0.1f, 0.36f), 0.03f, euler).Box(Warm, at + turn * new Vector3(0, 0.66f, -0.17f), new Vector3(1.3f, 0.035f, 0.02f), 0.006f, euler);
            }
            Barrier(new Vector3(-3.4f, 0, 5.2f), 14);
            Barrier(new Vector3(3.9f, 0, 5.6f), -20);
            Barrier(new Vector3(-3.6f, 0, 11f), -8);
            void Crate(Vector3 at, float size, float yaw)
            {
                var euler = new Vector3(0, yaw, 0);
                kit.Box(Dark, at + Vector3.up * size / 2f, Vector3.one * size, 0.06f, euler).Box(Metal, at + Vector3.up * size * 0.86f, new Vector3(size * 1.05f, size * 0.1f, size * 1.05f), 0.02f, euler)
                    .Box(Metal, at + Vector3.up * size * 0.14f, new Vector3(size * 1.05f, size * 0.1f, size * 1.05f), 0.02f, euler)
                    .Box(Cool, at + Quaternion.Euler(euler) * new Vector3(0, size * 0.5f, -size * 0.505f), new Vector3(size * 0.3f, 0.03f, 0.01f), 0.004f, euler);
            }
            Crate(new Vector3(3.1f, 0, 3.2f), 0.9f, 24);
            Crate(new Vector3(3.9f, 0, 2.7f), 0.7f, -12);
            Crate(new Vector3(3.2f, 0.9f, 3.25f), 0.55f, 50);
            Crate(new Vector3(-4.5f, 0, 6.4f), 1f, 10);
            // Rubble.
            var random = new System.Random(5);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            for (int i = 0; i < 90; i++)
            {
                float side = random.NextDouble() < 0.5 ? -1 : 1, size = Mathf.Pow(R(0.25f, 0.75f), 2.2f);
                kit.Box(random.NextDouble() < 0.75 ? Dark : Metal, new Vector3(side * R(2.3f, 6.8f), size * 0.25f, R(0.5f, 26f)), new Vector3(size, size * 0.7f, size * R(0.6f, 1.6f)), size * 0.16f,
                    new Vector3(R(-25, 25), R(0, 360), R(-25, 25)), R(0.6f, 1f));
            }
            Solid("Foreground", stage, kit, city);
        }

        private static Object Ship(Transform stage, string name, Vector3 at, float yaw, float scale)
        {
            var kit = new MeshKit(5)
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

        private static Object Lights(Transform stage)
        {
            // Low sun behind the hero draws the edges; cooler lights in front show the armour.
            var sun = Lamp("Sun", stage, LightType.Directional, new Color(1f, 0.68f, 0.46f), 1.7f);
            sun.transform.rotation = Quaternion.Euler(20, 214, 0);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            Spot("Key", stage, new Vector3(-2.2f, 3.3f, -3f), new Vector3(0.8f, 1.25f, 0), new Color(0.78f, 0.88f, 1f), 62f, 46f, 9f);
            Spot("RimCool", stage, new Vector3(-1.3f, 2.3f, 2.2f), new Vector3(0.8f, 1.3f, 0), new Color(0.2f, 0.75f, 1f), 60f, 60f, 7f);
            Spot("RimWarm", stage, new Vector3(2.9f, 2.2f, 1.5f), new Vector3(0.8f, 1.2f, 0), new Color(1f, 0.5f, 0.2f), 55f, 60f, 7f);
            Spot("FillLeft", stage, new Vector3(-1.2f, 4f, -1f), new Vector3(-3.4f, 0.5f, 5.2f), new Color(0.72f, 0.82f, 1f), 95f, 62f, 13f);
            Spot("FillRight", stage, new Vector3(1.4f, 3.6f, -1.5f), new Vector3(3.5f, 0.6f, 3.4f), new Color(0.72f, 0.82f, 1f), 42f, 60f, 10f);
            var lamp = Lamp("Flicker", stage, LightType.Point, new Color(1f, 0.45f, 0.18f), 5f);
            lamp.transform.position = new Vector3(-3.1f, 1.3f, 4.6f);
            lamp.range = 7f;

            RenderSettings.skybox = Surfaces.Sky();
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.25f, 0.35f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.25f, 0.27f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.07f, 0.075f, 0.09f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.2f, 0.215f, 0.3f);
            RenderSettings.fogDensity = 0.0088f;

            var probe = new GameObject("Reflections").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(stage, false);
            probe.transform.position = new Vector3(0, 2.2f, 1f);
            probe.size = new Vector3(60, 40, 160);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.resolution = 256;
            probe.hdr = true;
            probe.farClipPlane = 260f;
            probe.intensity = 1.05f;
            return lamp;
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

        private static void Air(Transform stage)
        {
            // Layers of haze between the rows of buildings.
            var haze = ArSceneBuilder.Unlit("StageHaze", UiSprites.Glow.texture, new Color(0.85f, 0.56f, 0.46f, 0.12f));
            foreach (var (z, wide, high, y) in new[] { (24f, 46f, 9f, 2f), (48f, 74f, 16f, 4f), (84f, 110f, 30f, 8f), (150f, 260f, 70f, 14f) })
            {
                var layer = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(layer.GetComponent<Collider>());
                layer.name = "Haze";
                layer.transform.SetParent(stage, false);
                layer.transform.position = new Vector3(0, y, z);
                layer.transform.localScale = new Vector3(wide, high, 1);
                layer.GetComponent<MeshRenderer>().sharedMaterial = haze;
                layer.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            Motes("Embers", stage, new Vector3(0, 1.2f, 2.5f), new Vector3(7, 3, 5), new Color(1f, 0.55f, 0.22f, 0.9f), 46, 0.008f, 0.02f, 0.22f);
            Motes("Dust", stage, new Vector3(0, 1.3f, 0.5f), new Vector3(6, 3, 4), new Color(0.75f, 0.85f, 1f, 0.28f), 60, 0.006f, 0.016f, 0.06f);
        }

        private static void Motes(string name, Transform stage, Vector3 at, Vector3 area, Color colour, int count, float small, float large, float speed)
        {
            var system = new GameObject(name, typeof(ParticleSystem)).GetComponent<ParticleSystem>();
            system.transform.SetParent(stage, false);
            system.transform.position = at;
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(small, large);
            main.startColor = colour;
            main.maxParticles = count;
            main.prewarm = true;
            main.loop = true;
            main.useUnscaledTime = true;
            var emission = system.emission;
            emission.rateOverTime = count / 7f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
            var drift = system.velocityOverLifetime;
            drift.enabled = true;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(-speed, speed * 0.3f);
            drift.y = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed * 1.4f);
            drift.z = new ParticleSystem.MinMaxCurve(-speed, speed * 0.2f);
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = CombatBuilder.ParticleMaterial(true);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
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
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.5f);
            bloom.scatter.Override(0.62f);
            var colour = Add<ColorAdjustments>();
            colour.postExposure.Override(0.35f);
            colour.contrast.Override(14f);
            colour.saturation.Override(6f);
            var balance = Add<ShadowsMidtonesHighlights>();
            balance.shadows.Override(new Vector4(0.9f, 0.98f, 1.12f, 0f));
            balance.highlights.Override(new Vector4(1.06f, 1f, 0.94f, 0f));
            var edge = Add<Vignette>();
            edge.intensity.Override(0.22f);
            edge.smoothness.Override(0.5f);
            var blur = Add<DepthOfField>();
            blur.mode.Override(DepthOfFieldMode.Gaussian);
            blur.gaussianStart.Override(9f);
            blur.gaussianEnd.Override(60f);
            blur.gaussianMaxRadius.Override(0.75f);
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
            MenuArt.Generate();
            Surfaces.Generate();
            HeroFactory.BuildAssets();
            var menu = Build();
            Settle();
            var camera = Camera.main;
            Directory.CreateDirectory("TestResults/Shots");
            Shoot(camera, 1864, 860, "Stage_Menu");
            camera.transform.position = new Vector3(-0.1f, 1.45f, -1.7f);
            camera.transform.LookAt(new Vector3(0.78f, 1.35f, 0));
            Shoot(camera, 1000, 1000, "Stage_HeroClose");
            camera.transform.position = new Vector3(0.3f, 1.1f, -4.4f);
            camera.transform.LookAt(new Vector3(0.82f, 0.95f, 0));
            Shoot(camera, 800, 1000, "Stage_HeroFull");
            Debug.Log("[Foundation] Stage preview complete.");
        }

        private static void Settle()
        {
            QualitySettings.realtimeReflectionProbes = true;
            foreach (var probe in Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None)) probe.RenderProbe();
            foreach (var particles in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) particles.Simulate(6f, true, true);
        }

        /// <summary>Photographs the open menu scene for the loading screen and the other menus.</summary>
        public static void TakeArt()
        {
            ShaderUtil.allowAsyncCompilation = false;
            Settle();
            var camera = Camera.main;
            var (position, turn, view) = (camera.transform.position, camera.transform.rotation, camera.fieldOfView);
            camera.transform.position = new Vector3(-0.5f, 1.3f, -1.95f);
            camera.transform.LookAt(new Vector3(0.2f, 1.42f, 0));
            MenuArt.Art(camera, "Loading");
            var hero = GameObject.Find("Hero");
            hero.SetActive(false);
            camera.transform.position = new Vector3(0, 2.2f, -4);
            camera.transform.LookAt(new Vector3(0, 6.2f, 40));
            camera.fieldOfView = 40;
            MenuArt.Art(camera, "Backdrop");
            hero.SetActive(true);
            camera.transform.SetPositionAndRotation(position, turn);
            camera.fieldOfView = view;
        }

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
