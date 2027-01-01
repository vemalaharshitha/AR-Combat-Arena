using UnityEditor;
using UnityEngine;
using Ring = ARCombatArena.EditorTools.MeshKit.Ring;

namespace ARCombatArena.EditorTools
{
    /// <summary>Models the player's armoured operator and the assault rifle. The hero faces +Z and is 1.85 m tall.</summary>
    internal static partial class HeroFactory
    {
        private const string ModelDir = "Assets/ARCombatArena/Art/Models/Hero";
        private const string PrefabDir = "Assets/ARCombatArena/Prefabs/Hero";

        private const int Paint = 0, Steel = 1, Suit = 2, Glow = 3, Accent = 4, Visor = 5, Plate = 6, Count = 7;

        private static Material[] materials;

        private static MeshKit Kit => new MeshKit(Count);

        public static void BuildAssets()
        {
            materials = new[]
            {
                Surfaces.Material("HeroPaint", "Paint", new Color(0.075f, 0.088f, 0.105f), 0.82f, 2.2f, 0.8f),
                Surfaces.Material("HeroSteel", "Steel", new Color(0.34f, 0.365f, 0.41f), 0.9f, 3f, 0.6f),
                Surfaces.Material("HeroSuit", "Cloth", new Color(0.05f, 0.056f, 0.068f), 0.75f, 9f, 1f),
                Surfaces.Material("HeroGlow", null, new Color(0.1f, 0.3f, 0.3f), 0.6f, 1f, 1f, new Color(0.13f, 0.62f, 0.64f)),
                Surfaces.Material("HeroAccent", "Paint", new Color(0.72f, 0.36f, 0.12f), 0.9f, 2.2f, 0.6f),
                Surfaces.Material("HeroVisor", null, new Color(0.02f, 0.07f, 0.12f), 0.97f, 1f, 1f, new Color(0.002f, 0.018f, 0.04f)),
                Surfaces.Material("HeroPlate", "Paint", new Color(0.17f, 0.195f, 0.22f), 0.84f, 2.6f, 0.8f)
            };
            materials[Visor].SetFloat("_Metallic", 0.85f);
            System.IO.Directory.CreateDirectory(PrefabDir);

            for (int i = 0; i < Weapons.Length; i++)
            {
                var weapon = new GameObject(Weapons[i]);
                if (i == 0) BuildRifle(weapon.transform);
                else if (i == 1) BuildSidearm(weapon.transform);
                else if (i == 2) BuildBreacher(weapon.transform);
                else if (i == 3) BuildLongshot(weapon.transform);
                else BuildArcCaster(weapon.transform);
                SavePrefab(weapon, Weapons[i]);
            }
            SavePrefab(BuildHero(), "Hero");
        }

        private static void SavePrefab(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            Object.DestroyImmediate(go);
        }

        public static GameObject Spawn(string name) =>
            (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab"));

        private static Transform Part(string name, Transform parent, Vector3 position, Quaternion rotation, MeshKit kit)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            if (kit == null) return go.transform;
            go.AddComponent<MeshFilter>().sharedMesh = RobotFactory.SaveAsset(kit.Build("Hero_" + name), $"{ModelDir}/{name}.asset");
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go.transform;
        }

        // ---- Hero ----

        private static GameObject BuildHero()
        {
            var hero = new GameObject("Hero");
            var root = hero.transform;

            // Weight on the right leg, left foot forward.
            Leg(root, 1f, new Vector3(0.105f, 0.95f, 0), new Vector3(0.17f, 0.115f, -0.07f));
            Leg(root, -1f, new Vector3(-0.105f, 0.95f, 0), new Vector3(-0.2f, 0.115f, 0.13f));

            Part("Hips", root, new Vector3(0, 0.95f, 0), Quaternion.identity, Kit
                .Loft(Suit, Vector3.zero, Vector3.zero, new Ring(-0.1f, 0.1f, 0.085f), new Ring(-0.03f, 0.175f, 0.125f), new Ring(0.05f, 0.172f, 0.12f), new Ring(0.13f, 0.148f, 0.105f))
                .Plate(Plate, Steel, Vector3.zero, Vector3.zero, 66, 114, 0.014f, new Ring(-0.12f, 0.06f, 0.118f, 0, 0, 3.2f), new Ring(-0.04f, 0.13f, 0.143f, 0, 0, 3.2f), new Ring(0.045f, 0.17f, 0.14f, 0, 0, 3))
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, 215, 325, 0.014f, new Ring(-0.07f, 0.16f, 0.15f), new Ring(0.045f, 0.185f, 0.142f))
                .Loft(Steel, Vector3.zero, Vector3.zero, new Ring(0.045f, 0.182f, 0.134f, 0, 0, 2.8f), new Ring(0.06f, 0.187f, 0.138f, 0, 0, 2.8f), new Ring(0.085f, 0.186f, 0.137f, 0, 0, 2.8f), new Ring(0.1f, 0.178f, 0.13f, 0, 0, 2.8f))
                .Box(Paint, new Vector3(0, 0.072f, 0.142f), new Vector3(0.085f, 0.062f, 0.026f), 0.01f)
                .Box(Glow, new Vector3(0, 0.072f, 0.157f), new Vector3(0.045f, 0.009f, 0.006f), 0.002f)
                .Box(Suit, new Vector3(-0.125f, 0.045f, 0.118f), new Vector3(0.07f, 0.09f, 0.045f), 0.014f, new Vector3(0, -38, 0))
                .Box(Steel, new Vector3(-0.131f, 0.065f, 0.137f), new Vector3(0.05f, 0.012f, 0.012f), 0.004f, new Vector3(0, -38, 0))
                .Box(Suit, new Vector3(0.125f, 0.045f, 0.118f), new Vector3(0.07f, 0.09f, 0.045f), 0.014f, new Vector3(0, 38, 0))
                .Box(Steel, new Vector3(0.131f, 0.065f, 0.137f), new Vector3(0.05f, 0.012f, 0.012f), 0.004f, new Vector3(0, 38, 0))
                .Box(Suit, new Vector3(-0.185f, 0.03f, -0.03f), new Vector3(0.05f, 0.12f, 0.1f), 0.014f));

            // Everything above the waist breathes together.
            var chest = Part("Chest", root, new Vector3(0, 1.04f, 0), Quaternion.Euler(0, 6, 0), Torso());
            Part("Pack", chest, new Vector3(0, 0.3f, -0.17f), Quaternion.identity, Kit
                .Box(Paint, new Vector3(0, 0, -0.035f), new Vector3(0.27f, 0.32f, 0.11f), 0.03f, new Vector3(4, 0, 0), 0.9f)
                .Box(Steel, new Vector3(0, 0.03f, -0.095f), new Vector3(0.12f, 0.2f, 0.03f), 0.01f)
                .Cylinder(Steel, new Vector3(-0.11f, 0.02f, -0.1f), new Vector3(4, 0, 0), 0.034f, 0.28f, 20)
                .Cylinder(Steel, new Vector3(0.11f, 0.02f, -0.1f), new Vector3(4, 0, 0), 0.034f, 0.28f, 20)
                .Box(Glow, new Vector3(0, 0.03f, -0.112f), new Vector3(0.014f, 0.15f, 0.006f), 0.002f)
                .Cylinder(Steel, new Vector3(-0.1f, 0.27f, -0.05f), new Vector3(-8, 0, 6), 0.005f, 0.3f, 8));
            var neck = Part("Head", chest, new Vector3(0, 0.508f, 0.012f), Quaternion.Euler(4, 10, 0), Helmet());

            // The rifle rests across the body; both hands are solved to reach it.
            Vector3 along = new Vector3(-0.84f, -0.42f, 0.34f).normalized;
            var rifle = new GameObject("Rifle").transform;
            rifle.SetParent(chest, false);
            rifle.localPosition = new Vector3(0.135f, 0.115f, 0.3f);
            rifle.localRotation = Quaternion.LookRotation(along, new Vector3(-0.35f, 0.9f, 0.1f));
            BuildRifle(rifle);
            Arm(chest, 1f, rifle.localPosition + rifle.localRotation * new Vector3(0, -0.035f, -0.01f), new Vector3(0.9f, -0.5f, -0.55f), rifle.localRotation, false);
            Arm(chest, -1f, rifle.localPosition + rifle.localRotation * new Vector3(0, -0.03f, 0.27f), new Vector3(-0.9f, -0.75f, 0.1f), rifle.localRotation, true);
            return hero;
        }

        private static MeshKit Torso()
        {
            var kit = Kit
                .Loft(Suit, Vector3.zero, Vector3.zero, new Ring(-0.05f, 0.15f, 0.107f), new Ring(0.07f, 0.138f, 0.1f), new Ring(0.2f, 0.158f, 0.112f), new Ring(0.34f, 0.19f, 0.128f),
                    new Ring(0.43f, 0.185f, 0.118f), new Ring(0.485f, 0.13f, 0.095f), new Ring(0.53f, 0.07f, 0.07f), new Ring(0.6f, 0.06f, 0.062f));
            // Chest: two heavy plates around a steel keel, over a second layer.
            var upper = new[] { new Ring(0.19f, 0.166f, 0.124f, 0, 0, 3.4f), new Ring(0.24f, 0.19f, 0.146f, 0, 0, 3.6f), new Ring(0.395f, 0.212f, 0.162f, 0, 0, 3.6f), new Ring(0.465f, 0.168f, 0.118f, 0, 0, 3.2f) };
            kit.Plate(Paint, Steel, Vector3.zero, Vector3.zero, 6, 81, 0.018f, upper).Plate(Paint, Steel, Vector3.zero, Vector3.zero, 99, 174, 0.018f, upper);
            kit.Plate(Paint, Steel, Vector3.zero, Vector3.zero, 70, 110, 0.012f, new Ring(0.17f, 0.15f, 0.122f), new Ring(0.3f, 0.18f, 0.156f), new Ring(0.44f, 0.16f, 0.13f));
            kit.Cylinder(Steel, new Vector3(0, 0.345f, 0.158f), new Vector3(90, 0, 0), 0.03f, 0.03f, 6).Cylinder(Suit, new Vector3(0, 0.345f, 0.17f), new Vector3(90, 0, 0), 0.023f, 0.012f, 6).Cylinder(Glow, new Vector3(0, 0.345f, 0.174f), new Vector3(90, 0, 0), 0.011f, 0.012f, 6);
            // Ribs and belly: overlapping bands.
            for (int i = 0; i < 3; i++)
            {
                float y = 0.145f - i * 0.058f, wide = 0.158f - i * 0.006f, deep = 0.127f - i * 0.003f;
                kit.Plate(Paint, Steel, Vector3.zero, Vector3.zero, 50, 130, 0.012f, new Ring(y - 0.03f, wide, deep), new Ring(y + 0.026f, wide + 0.006f, deep + 0.007f));
                kit.Plate(Steel, Steel, Vector3.zero, Vector3.zero, 4, 42, 0.01f, new Ring(y - 0.026f, wide, deep - 0.006f), new Ring(y + 0.02f, wide + 0.005f, deep));
                kit.Plate(Steel, Steel, Vector3.zero, Vector3.zero, 138, 176, 0.01f, new Ring(y - 0.026f, wide, deep - 0.006f), new Ring(y + 0.02f, wide + 0.005f, deep));
            }
            kit.Plate(Paint, Steel, Vector3.zero, Vector3.zero, 190, 350, 0.016f, new Ring(0.06f, 0.15f, 0.118f), new Ring(0.25f, 0.19f, 0.145f), new Ring(0.44f, 0.185f, 0.14f));
            // Collar.
            kit.Plate(Paint, Steel, Vector3.zero, new Vector3(-7, 0, 0), 118, 422, 0.014f, new Ring(0.445f, 0.145f, 0.115f), new Ring(0.5f, 0.122f, 0.114f), new Ring(0.55f, 0.118f, 0.122f));
            kit.Plate(Plate, Steel, Vector3.zero, Vector3.zero, 28, 152, 0.014f, new Ring(0.425f, 0.155f, 0.136f), new Ring(0.47f, 0.118f, 0.116f), new Ring(0.51f, 0.096f, 0.108f));
            // A second, lighter layer on the upper chest gives the front some depth.
            var layer = new[] { new Ring(0.335f, 0.208f, 0.166f, 0, 0, 3.6f), new Ring(0.395f, 0.222f, 0.174f, 0, 0, 3.6f), new Ring(0.45f, 0.186f, 0.14f, 0, 0, 3.3f) };
            kit.Plate(Plate, Steel, Vector3.zero, Vector3.zero, 24, 72, 0.014f, layer).Plate(Plate, Steel, Vector3.zero, Vector3.zero, 108, 156, 0.014f, layer);
            foreach (float s in new[] { -1f, 1f })
                kit.Box(Accent, new Vector3(0.1f * s, 0.372f, 0.168f), new Vector3(0.046f, 0.01f, 0.012f), 0.003f, new Vector3(-4, 8 * s, 0))
                    .Box(Glow, new Vector3(0.1f * s, 0.262f, 0.1445f), new Vector3(0.05f, 0.006f, 0.008f), 0.002f, new Vector3(4, 7 * s, 8 * s))
                    .Box(Suit, new Vector3(0.1f * s, 0.475f, 0.03f), new Vector3(0.05f, 0.022f, 0.2f), 0.008f, new Vector3(0, 0, -18 * s));
            return kit;
        }

        private static MeshKit Helmet()
        {
            var kit = Kit
                .Loft(Suit, Vector3.zero, Vector3.zero, new Ring(-0.02f, 0.06f, 0.064f), new Ring(0.04f, 0.068f, 0.078f, 0, 0.01f), new Ring(0.08f, 0.082f, 0.1f, 0, 0.012f))
                // Skull shell: flat-sided and long, not a ball.
                .Loft(Paint, Vector3.zero, Vector3.zero, new Ring(0.02f, 0.078f, 0.088f, 0, -0.018f, 3.4f), new Ring(0.085f, 0.096f, 0.116f, 0, -0.01f, 3.4f), new Ring(0.15f, 0.101f, 0.13f, 0, -0.01f, 3.4f), new Ring(0.205f, 0.096f, 0.13f, 0, -0.014f, 3.2f),
                    new Ring(0.238f, 0.078f, 0.108f, 0, -0.022f, 3f), new Ring(0.256f, 0.044f, 0.066f, 0, -0.028f, 2.8f))
                // One tall sheet of dark glass.
                .Plate(Visor, Visor, Vector3.zero, Vector3.zero, 24, 156, 0.01f, new Ring(0.07f, 0.09f, 0.126f, 0, 0.006f, 3.2f), new Ring(0.125f, 0.105f, 0.14f, 0, 0.004f, 3.2f), new Ring(0.19f, 0.104f, 0.134f, 0, 0, 3.2f))
                // Brow: a sharp peak over the glass.
                .Plate(Plate, Steel, Vector3.zero, new Vector3(3, 0, 0), 8, 172, 0.016f, new Ring(0.178f, 0.113f, 0.156f, 0, 0.002f, 3.4f), new Ring(0.208f, 0.107f, 0.142f, 0, -0.004f, 3.2f), new Ring(0.24f, 0.08f, 0.108f, 0, -0.016f, 3f))
                // Cheek guards leave a gap for the breathing filter.
                .Plate(Plate, Steel, Vector3.zero, Vector3.zero, 4, 64, 0.015f, new Ring(-0.012f, 0.07f, 0.098f, 0, 0.012f, 3.6f), new Ring(0.04f, 0.098f, 0.13f, 0, 0.008f, 3.4f), new Ring(0.092f, 0.112f, 0.144f, 0, 0.002f, 3.2f))
                .Plate(Plate, Steel, Vector3.zero, Vector3.zero, 116, 176, 0.015f, new Ring(-0.012f, 0.07f, 0.098f, 0, 0.012f, 3.6f), new Ring(0.04f, 0.098f, 0.13f, 0, 0.008f, 3.4f), new Ring(0.092f, 0.112f, 0.144f, 0, 0.002f, 3.2f))
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, 62, 118, 0.014f, new Ring(-0.006f, 0.07f, 0.104f, 0, 0.012f, 3f), new Ring(0.035f, 0.09f, 0.132f, 0, 0.01f, 3f), new Ring(0.07f, 0.098f, 0.138f, 0, 0.006f, 3f))
                .Box(Suit, new Vector3(0, 0.052f, 0.15f), new Vector3(0.056f, 0.007f, 0.012f), 0.002f, new Vector3(-12, 0, 0))
                .Box(Suit, new Vector3(0, 0.036f, 0.148f), new Vector3(0.048f, 0.007f, 0.012f), 0.002f, new Vector3(-12, 0, 0))
                .Box(Suit, new Vector3(0, 0.02f, 0.142f), new Vector3(0.04f, 0.007f, 0.012f), 0.002f, new Vector3(-16, 0, 0))
                // Crest.
                .Box(Plate, new Vector3(0, 0.246f, -0.02f), new Vector3(0.03f, 0.03f, 0.2f), 0.009f, new Vector3(-5, 0, 0), 0.6f);
            // Two light lines, one on each side of the glass.
            foreach (var (left, right) in new[] { (40f, 78f), (102f, 140f) })
                kit.Plate(Glow, Glow, Vector3.zero, Vector3.zero, left, right, 0.003f, new Ring(0.131f, 0.1065f, 0.1415f, 0, 0.004f, 3.2f), new Ring(0.136f, 0.1065f, 0.1415f, 0, 0.004f, 3.2f));
            foreach (float s in new[] { -1f, 1f })
                kit.Cylinder(Steel, new Vector3(0.106f * s, 0.14f, -0.01f), new Vector3(0, 0, 90), 0.04f, 0.03f, 24).Cylinder(Paint, new Vector3(0.118f * s, 0.14f, -0.01f), new Vector3(0, 0, 90), 0.029f, 0.022f, 24)
                    .Box(Glow, new Vector3(0.13f * s, 0.14f, -0.01f), new Vector3(0.004f, 0.006f, 0.032f), 0.001f)
                    .Box(Steel, new Vector3(0.118f * s, 0.2f, -0.03f), new Vector3(0.01f, 0.09f, 0.02f), 0.004f, new Vector3(-18, 0, -4 * s));
            return kit;
        }

        private static void Leg(Transform root, float s, Vector3 hip, Vector3 ankle)
        {
            string side = s < 0 ? "L" : "R";
            const float thighLength = 0.435f, shinLength = 0.425f;
            Vector3 knee = Bend(hip, ankle, thighLength, shinLength, new Vector3(0.25f * s, 0, 1));
            var forward = new Vector3(0.3f * s, 0, 1);
            Part("Thigh" + side, root, hip, Down(knee - hip, forward), Kit
                .Loft(Suit, Vector3.zero, Vector3.zero, new Ring(-0.45f, 0.058f, 0.062f), new Ring(-0.34f, 0.07f, 0.076f), new Ring(-0.18f, 0.09f, 0.098f), new Ring(-0.04f, 0.1f, 0.11f), new Ring(0.05f, 0.085f, 0.1f))
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, 20, 160, 0.014f, new Ring(-0.35f, 0.082f, 0.09f), new Ring(-0.22f, 0.101f, 0.114f), new Ring(-0.085f, 0.108f, 0.126f))
                .Plate(Plate, Steel, Vector3.zero, Vector3.zero, s > 0 ? -62 : 118, s > 0 ? 62 : 242, 0.016f, new Ring(-0.235f, 0.12f, 0.11f, 0, 0, 3.4f), new Ring(-0.1f, 0.136f, 0.13f, 0, 0, 3.4f), new Ring(0.035f, 0.122f, 0.122f, 0, 0, 3.2f))
                .Box(Accent, new Vector3(0.137f * s, -0.09f, 0.0f), new Vector3(0.008f, 0.1f, 0.022f), 0.002f, new Vector3(0, 0, 2 * s))
                .Box(Steel, new Vector3(0, -0.22f, 0.113f), new Vector3(0.03f, 0.13f, 0.018f), 0.005f, new Vector3(4, 0, 0)));
            Part("Shin" + side, root, knee, Down(ankle - knee, forward), Kit
                .Loft(Suit, Vector3.zero, Vector3.zero, new Ring(-0.45f, 0.048f, 0.055f), new Ring(-0.3f, 0.056f, 0.064f, 0, -0.008f), new Ring(-0.13f, 0.068f, 0.08f, 0, -0.014f), new Ring(0.03f, 0.06f, 0.064f))
                // Knee cap in two layers.
                .Plate(Steel, Steel, Vector3.zero, Vector3.zero, 28, 152, 0.012f, new Ring(-0.085f, 0.064f, 0.084f), new Ring(0, 0.08f, 0.104f), new Ring(0.085f, 0.064f, 0.088f))
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, 50, 130, 0.012f, new Ring(-0.055f, 0.062f, 0.1f), new Ring(0.005f, 0.076f, 0.12f), new Ring(0.06f, 0.06f, 0.102f))
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, 14, 166, 0.014f, new Ring(-0.39f, 0.07f, 0.078f), new Ring(-0.25f, 0.078f, 0.09f), new Ring(-0.095f, 0.086f, 0.1f))
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, 205, 335, 0.013f, new Ring(-0.37f, 0.066f, 0.078f), new Ring(-0.16f, 0.086f, 0.108f), new Ring(-0.07f, 0.08f, 0.098f))
                .Box(Steel, new Vector3(0, -0.24f, 0.094f), new Vector3(0.024f, 0.2f, 0.016f), 0.005f, new Vector3(-3, 0, 0))
                .Box(Glow, new Vector3(0.075f * s, -0.23f, 0.03f), new Vector3(0.008f, 0.12f, 0.008f), 0.002f));
            Part("Foot" + side, root, ankle, Quaternion.Euler(0, 16 * s, 0), Kit
                .Loft(Suit, Vector3.zero, Vector3.zero, new Ring(-0.05f, 0.056f, 0.075f), new Ring(0.01f, 0.054f, 0.064f), new Ring(0.07f, 0.054f, 0.058f))
                .Box(Suit, new Vector3(0, -0.1f, 0.045f), new Vector3(0.13f, 0.032f, 0.33f), 0.012f)
                .Box(Paint, new Vector3(0, -0.05f, 0.05f), new Vector3(0.122f, 0.085f, 0.29f), 0.03f, default, 0.84f)
                .Box(Steel, new Vector3(0, -0.063f, 0.17f), new Vector3(0.124f, 0.06f, 0.085f), 0.018f, new Vector3(8, 0, 0), 0.9f)
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, 10, 170, 0.012f, new Ring(-0.035f, 0.066f, 0.095f), new Ring(0.05f, 0.068f, 0.078f)));
        }

        private static void Arm(Transform chest, float s, Vector3 hand, Vector3 elbowSide, Quaternion grip, bool under)
        {
            string side = s < 0 ? "L" : "R";
            const float upperLength = 0.3f, foreLength = 0.275f;
            var shoulder = new Vector3(0.226f * s, 0.408f, -0.005f);
            Vector3 elbow = Bend(shoulder, hand, upperLength, foreLength, elbowSide);
            float from = s > 0 ? -115 : 65, to = s > 0 ? 115 : 295;
            Part("UpperArm" + side, chest, shoulder, Down(elbow - shoulder, Vector3.forward), Kit
                .Loft(Suit, Vector3.zero, Vector3.zero, new Ring(-0.3f, 0.046f, 0.05f), new Ring(-0.16f, 0.055f, 0.062f), new Ring(-0.03f, 0.065f, 0.072f), new Ring(0.055f, 0.045f, 0.05f))
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, from * 0.8f + (s > 0 ? 0 : 36), to * 0.8f + (s > 0 ? 0 : 36), 0.012f, new Ring(-0.245f, 0.066f, 0.072f), new Ring(-0.1f, 0.078f, 0.086f)));
            // Shoulder guard: three overlapping shells that do not turn with the arm.
            Part("Shoulder" + side, chest, shoulder + new Vector3(0.012f * s, 0.012f, 0), Quaternion.Euler(0, 0, 13 * s), Kit
                .Plate(Steel, Steel, Vector3.zero, Vector3.zero, from, to, 0.012f, new Ring(-0.15f, 0.08f, 0.092f, 0, 0, 3.2f), new Ring(-0.095f, 0.088f, 0.1f, 0, 0, 3.2f))
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, from, to, 0.014f, new Ring(-0.11f, 0.092f, 0.106f, 0, 0, 3.4f), new Ring(-0.05f, 0.1f, 0.114f, 0, 0, 3.4f))
                .Plate(Plate, Steel, Vector3.zero, Vector3.zero, from - 15, to + 15, 0.018f, new Ring(-0.065f, 0.112f, 0.124f, 0, 0, 3.8f), new Ring(-0.01f, 0.114f, 0.126f, 0, 0, 3.8f), new Ring(0.04f, 0.1f, 0.112f, 0, 0, 3.6f), new Ring(0.062f, 0.074f, 0.086f, 0, 0, 3.4f), new Ring(0.07f, 0.02f, 0.024f, 0, 0, 3))
                .Box(Paint, new Vector3(0.03f * s, 0.072f, 0), new Vector3(0.1f, 0.022f, 0.12f), 0.008f, new Vector3(0, 0, -10 * s), 0.85f)
                .Box(Accent, new Vector3(0.113f * s, -0.01f, 0), new Vector3(0.01f, 0.07f, 0.02f), 0.003f)
                .Box(Glow, new Vector3(0.1f * s, -0.082f, 0), new Vector3(0.006f, 0.006f, 0.05f), 0.002f));
            var forearm = Part("Forearm" + side, chest, elbow, Down(hand - elbow, new Vector3(0, 0.6f, 1)), Kit
                .Loft(Suit, Vector3.zero, Vector3.zero, new Ring(-0.27f, 0.034f, 0.038f), new Ring(-0.14f, 0.046f, 0.05f), new Ring(-0.03f, 0.054f, 0.058f), new Ring(0.04f, 0.045f, 0.048f))
                .Plate(Paint, Steel, Vector3.zero, Vector3.zero, from, to, 0.012f, new Ring(-0.235f, 0.052f, 0.058f), new Ring(-0.12f, 0.064f, 0.07f), new Ring(-0.02f, 0.073f, 0.08f))
                .Plate(Steel, Steel, Vector3.zero, Vector3.zero, from * 0.5f + (s > 0 ? 0 : 90), to * 0.5f + (s > 0 ? 0 : 90), 0.01f, new Ring(-0.05f, 0.072f, 0.078f), new Ring(0.005f, 0.083f, 0.088f), new Ring(0.055f, 0.066f, 0.07f))
                .Box(Glow, new Vector3(0.0675f * s, -0.14f, 0), new Vector3(0.007f, 0.07f, 0.007f), 0.002f));
            Hand("Hand" + side, chest, hand, grip, s, under);
        }

        // A closed fist around the grip or under the barrel guard. The rifle points along local Z.
        private static void Hand(string name, Transform chest, Vector3 position, Quaternion grip, float s, bool under)
        {
            var kit = Kit;
            if (under)
            {
                kit.Box(Suit, new Vector3(0, -0.018f, 0), new Vector3(0.085f, 0.03f, 0.095f), 0.012f).Box(Paint, new Vector3(0, -0.037f, 0), new Vector3(0.07f, 0.016f, 0.08f), 0.006f);
                for (int i = 0; i < 4; i++)
                    kit.Box(Suit, new Vector3(0.043f, 0.008f, -0.034f + i * 0.0225f), new Vector3(0.02f, 0.052f, 0.02f), 0.007f, new Vector3(0, 0, 8)).Box(Steel, new Vector3(0.053f, 0.0f, -0.034f + i * 0.0225f), new Vector3(0.006f, 0.022f, 0.016f), 0.002f, new Vector3(0, 0, 8));
                kit.Box(Suit, new Vector3(-0.043f, 0.006f, 0.022f), new Vector3(0.022f, 0.05f, 0.024f), 0.008f, new Vector3(20, 0, -8));
            }
            else
            {
                kit.Box(Suit, new Vector3(0.012f, -0.03f, -0.018f), new Vector3(0.05f, 0.085f, 0.05f), 0.014f, new Vector3(14, 0, 0)).Box(Paint, new Vector3(0.036f, -0.025f, -0.02f), new Vector3(0.014f, 0.062f, 0.045f), 0.005f, new Vector3(14, 0, 0));
                for (int i = 0; i < 4; i++)
                    kit.Box(Suit, new Vector3(-0.004f, -0.004f - i * 0.0205f, 0.02f - i * 0.005f), new Vector3(0.062f, 0.019f, 0.032f), 0.007f).Box(Steel, new Vector3(0.016f, -0.004f - i * 0.0205f, 0.036f - i * 0.005f), new Vector3(0.02f, 0.013f, 0.006f), 0.002f);
            }
            Part(name, chest, position, grip, kit);
        }

        // ---- Rifle ----

        /// <summary>The weapons as the player holds it, attached to the camera of a virtual arena.</summary>
        public static void Hold(Camera camera, Object director, Object effects)
        {
            var hands = new GameObject("WeaponView").transform;
            hands.SetParent(camera.transform, false);
            var models = new Object[Weapons.Length];
            for (int i = 0; i < models.Length; i++)
            {
                var weapon = Spawn(Weapons[i]).transform;
                weapon.SetParent(hands, false);
                weapon.localPosition = i == 1 ? new Vector3(0.13f, -0.15f, 0.4f) : new Vector3(0.15f, -0.17f, 0.34f);
                weapon.localRotation = Quaternion.Euler(-2f, -5f, 0);
                weapon.localScale = Vector3.one * 0.85f;
                foreach (var r in weapon.GetComponentsInChildren<MeshRenderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var barrel = new GameObject("Barrel").transform;
                barrel.SetParent(weapon, false);
                barrel.localPosition = new Vector3(0, 0.045f, BarrelLength(i));
                models[i] = weapon;
            }
            // A lamp under the barrel: robots stay easy to see against the dark hall.
            var lamp = new GameObject("RifleLamp", typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(hands, false);
            lamp.transform.localPosition = new Vector3(0, 0.05f, -0.15f);
            lamp.type = LightType.Spot;
            lamp.color = new Color(0.86f, 0.93f, 1f);
            lamp.intensity = 14f;
            lamp.range = 14f;
            lamp.spotAngle = 75f;
            lamp.innerSpotAngle = 30f;
            lamp.shadows = LightShadows.None;
            var view = hands.gameObject.AddComponent<Combat.WeaponView>();
            UiFactory.Wire(view, ("director", director), ("effects", effects));
            UiFactory.WireArray(view, "models", models);
        }

        /// <summary>The grip is at the origin and the barrel points along +Z. About 0.85 m long.</summary>
        private static void BuildRifle(Transform parent)
        {
            var kit = Kit
                // Receiver and top rail.
                .Box(Paint, new Vector3(0, 0.035f, 0.05f), new Vector3(0.05f, 0.075f, 0.3f), 0.012f)
                .Box(Steel, new Vector3(0, 0.06f, 0.02f), new Vector3(0.056f, 0.018f, 0.2f), 0.005f)
                .Box(Steel, new Vector3(0, 0.08f, 0.1f), new Vector3(0.026f, 0.016f, 0.46f), 0.004f)
                // Grip, trigger guard, magazine.
                .Box(Suit, new Vector3(0, -0.045f, -0.02f), new Vector3(0.034f, 0.1f, 0.046f), 0.01f, new Vector3(14, 0, 0))
                .Box(Steel, new Vector3(0, -0.032f, 0.045f), new Vector3(0.012f, 0.006f, 0.07f), 0.002f)
                .Box(Suit, new Vector3(0, -0.06f, 0.115f), new Vector3(0.032f, 0.15f, 0.06f), 0.008f, new Vector3(-12, 0, 0))
                .Box(Steel, new Vector3(0, -0.132f, 0.131f), new Vector3(0.036f, 0.014f, 0.064f), 0.004f, new Vector3(-12, 0, 0))
                .Box(Glow, new Vector3(0.0175f, -0.06f, 0.116f), new Vector3(0.003f, 0.07f, 0.01f), 0.001f, new Vector3(-12, 0, 0))
                .Box(Glow, new Vector3(-0.0175f, -0.06f, 0.116f), new Vector3(0.003f, 0.07f, 0.01f), 0.001f, new Vector3(-12, 0, 0))
                // Barrel guard with vents.
                .Box(Paint, new Vector3(0, 0.035f, 0.31f), new Vector3(0.05f, 0.062f, 0.24f), 0.014f, default, 0.86f)
                .Box(Steel, new Vector3(0, 0.006f, 0.31f), new Vector3(0.034f, 0.014f, 0.22f), 0.004f)
                .Cylinder(Steel, new Vector3(0, 0.04f, 0.47f), new Vector3(90, 0, 0), 0.013f, 0.16f, 18)
                .Cylinder(Steel, new Vector3(0, 0.04f, 0.55f), new Vector3(90, 0, 0), 0.021f, 0.075f, 18)
                .Cylinder(Suit, new Vector3(0, 0.04f, 0.588f), new Vector3(90, 0, 0), 0.011f, 0.004f, 18)
                // Sight.
                .Box(Paint, new Vector3(0, 0.115f, 0.03f), new Vector3(0.042f, 0.05f, 0.11f), 0.012f)
                .Cylinder(Steel, new Vector3(0, 0.118f, 0.09f), new Vector3(90, 0, 0), 0.022f, 0.02f, 20)
                .Cylinder(Visor, new Vector3(0, 0.118f, 0.101f), new Vector3(90, 0, 0), 0.017f, 0.004f, 20)
                // Stock.
                .Box(Steel, new Vector3(0, 0.045f, -0.15f), new Vector3(0.022f, 0.022f, 0.14f), 0.005f)
                .Box(Paint, new Vector3(0, 0.025f, -0.235f), new Vector3(0.042f, 0.105f, 0.11f), 0.014f, new Vector3(-4, 0, 0))
                .Box(Suit, new Vector3(0, 0.022f, -0.297f), new Vector3(0.04f, 0.115f, 0.018f), 0.006f, new Vector3(-4, 0, 0))
                .Box(Accent, new Vector3(0, 0.0735f, -0.06f), new Vector3(0.052f, 0.008f, 0.05f), 0.002f);
            foreach (float s in new[] { -1f, 1f })
            {
                kit.Box(Glow, new Vector3(0.0262f * s, 0.045f, 0.1f), new Vector3(0.003f, 0.006f, 0.12f), 0.001f).Box(Steel, new Vector3(0.0265f * s, 0.018f, 0.02f), new Vector3(0.005f, 0.026f, 0.09f), 0.002f);
                for (int i = 0; i < 5; i++) kit.Box(Suit, new Vector3(0.0235f * s, 0.038f, 0.225f + i * 0.042f), new Vector3(0.006f, 0.022f, 0.024f), 0.002f, new Vector3(24, 0, 0));
            }
            for (int i = 0; i < 12; i++) kit.Box(Suit, new Vector3(0, 0.089f, -0.1f + i * 0.036f), new Vector3(0.027f, 0.006f, 0.014f), 0.001f);
            Part("RifleBody", parent, Vector3.zero, Quaternion.identity, kit);
        }

        // ---- Limbs ----

        /// <summary>Where the knee or elbow goes, so that both bones reach the target and the joint points towards "side".</summary>
        private static Vector3 Bend(Vector3 from, Vector3 to, float first, float second, Vector3 side)
        {
            Vector3 line = to - from;
            float length = Mathf.Min(line.magnitude, (first + second) * 0.999f);
            float along = (first * first - second * second + length * length) / (2f * length);
            Vector3 direction = line.normalized, outward = Vector3.ProjectOnPlane(side, direction).normalized;
            return from + direction * along + outward * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
        }

        // Limbs are modelled hanging down, so -Y follows the bone.
        private static Quaternion Down(Vector3 bone, Vector3 forward) => Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, bone), -bone);
    }
}
