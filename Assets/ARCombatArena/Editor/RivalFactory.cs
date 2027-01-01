using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ARCombatArena.EditorTools
{
    /// <summary>The computer-controlled operator of Duel, Team Battle and Free-for-All, and the weapons beside the rifle.</summary>
    internal static partial class HeroFactory
    {
        /// <summary>The weapon prefabs, in the order of WeaponId.</summary>
        public static readonly string[] Weapons = { "Rifle", "Sidearm", "Breacher", "Longshot", "ArcCaster" };

        private static Material[] RivalMaterials() => new[]
        {
            Surfaces.Material("RivalPaint", "Paint", new Color(0.13f, 0.135f, 0.14f), 0.8f, 2.2f, 0.9f),
            Surfaces.Material("HeroSteel", "Steel", new Color(0.34f, 0.365f, 0.41f), 0.9f, 3f, 0.6f),
            Surfaces.Material("HeroSuit", "Cloth", new Color(0.05f, 0.056f, 0.068f), 0.75f, 9f, 1f),
            Surfaces.Material("RivalGlow", null, new Color(0.3f, 0.2f, 0.1f), 0.6f, 1f, 1f, new Color(1.6f, 0.65f, 0.12f)),
            Surfaces.Material("RivalAccent", "Paint", new Color(0.3f, 0.29f, 0.27f), 0.8f, 2.2f, 0.6f),
            Surfaces.Material("HeroVisor", null, new Color(0.02f, 0.07f, 0.12f), 0.97f, 1f, 1f, new Color(0.002f, 0.018f, 0.04f)),
            Surfaces.Material("RivalPlate", "Paint", new Color(0.25f, 0.255f, 0.255f), 0.78f, 2.6f, 0.9f)
        };

        /// <summary>The same suit as the hero, jointed for walking, with the upper body merged into one mesh so five of them stay cheap to draw.</summary>
        public static GameObject BuildRival()
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>($"{ModelDir}/Chest.asset") == null) BuildAssets();
            materials = RivalMaterials();
            var root = new GameObject("Rival");
            Transform Joint(string name, Transform parent, Vector3 at)
            {
                var joint = new GameObject(name).transform;
                joint.SetParent(parent, false);
                joint.localPosition = at;
                return joint;
            }
            void Skin(Transform joint, string model)
            {
                var source = AssetDatabase.LoadAssetAtPath<Mesh>($"{ModelDir}/{model}.asset");
                Merge(joint, new[] { (source, Matrix4x4.identity) }, "Rival_" + joint.name);
            }
            var body = Joint("Body", root.transform, new Vector3(0, 0.97f, 0));
            var hips = Joint("Hips", body, Vector3.zero);
            Skin(hips, "Hips");
            foreach (string side in new[] { "L", "R" })
            {
                var thigh = Joint("Thigh" + side, hips, new Vector3(side == "L" ? -0.105f : 0.105f, 0, 0));
                Skin(thigh, "Thigh" + side);
                var shin = Joint("Shin" + side, thigh, new Vector3(0, -0.435f, 0));
                Skin(shin, "Shin" + side);
                Skin(Joint("Foot" + side, shin, new Vector3(0, -0.425f, 0)), "Foot" + side);
            }
            var torso = Joint("Torso", hips, new Vector3(0, 0.09f, 0));
            Skin(Joint("Head", torso, new Vector3(0, 0.508f, 0.012f)), "Head");

            // Posed once with the rifle at the shoulder, then merged.
            var pose = new GameObject("Pose").transform;
            void Place(string model, Vector3 at, Quaternion turn)
            {
                var part = new GameObject(model, typeof(MeshFilter)).transform;
                part.SetParent(pose, false);
                part.SetLocalPositionAndRotation(at, turn);
                part.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{ModelDir}/{model}.asset");
            }
            Place("Chest", Vector3.zero, Quaternion.identity);
            Place("Pack", new Vector3(0, 0.3f, -0.17f), Quaternion.identity);
            var grip = new Vector3(0.09f, 0.34f, 0.24f);
            Place("RifleBody", grip, Quaternion.identity);
            foreach (float s in new[] { -1f, 1f })
            {
                string side = s < 0 ? "L" : "R";
                var shoulder = new Vector3(0.226f * s, 0.408f, -0.005f);
                Vector3 hand = grip + (s > 0 ? new Vector3(0, -0.035f, -0.01f) : new Vector3(0, -0.03f, 0.19f));
                Vector3 elbow = Bend(shoulder, hand, 0.3f, 0.275f, new Vector3(0.75f * s, -0.9f, -0.1f));
                Place("UpperArm" + side, shoulder, Down(elbow - shoulder, Vector3.forward));
                Place("Shoulder" + side, shoulder + new Vector3(0.012f * s, 0.012f, 0), Quaternion.Euler(0, 0, 13 * s));
                Place("Forearm" + side, elbow, Down(hand - elbow, new Vector3(0, 0.6f, 1)));
                Place("Hand" + side, hand, Quaternion.identity);
            }
            Merge(torso, pose.GetComponentsInChildren<MeshFilter>().Select(f => (f.sharedMesh, f.transform.localToWorldMatrix)).ToArray(), "Rival_Torso");
            Object.DestroyImmediate(pose.gameObject);
            var muzzle = Joint("Muzzle", torso, grip + new Vector3(0, 0.04f, 0.61f));
            muzzle.localRotation = Quaternion.identity;

            const string T = "Body/Hips/Torso", TL = "Body/Hips/ThighL", TR = "Body/Hips/ThighR";
            RobotFactory.Animate(root, "Rival", new Dictionary<string, RobotFactory.ClipMaker>
            {
                ["Idle"] = new RobotFactory.ClipMaker(2.4f, true).Move("Body", 1, 0.945f, 0.94f, 0.945f).Turn(T, 0, 4, 5.5f, 4).Turn(T + "/Head", 1, -6, 7, -6)
                    .Turn(TL, 0, -16, -16).Turn(TL + "/ShinL", 0, 24, 24).Turn(TL + "/ShinL/FootL", 0, -8, -8).Turn(TR, 0, 4, 4).Turn(TR + "/ShinR", 0, 14, 14).Turn(TR + "/ShinR/FootR", 0, -18, -18),
                ["Move"] = new RobotFactory.ClipMaker(0.78f, true).Move("Body", 1, 0.93f, 0.955f, 0.93f, 0.955f, 0.93f).Turn(T, 0, 8, 7, 8, 7, 8).Turn("Body/Hips", 1, 6, 0, -6, 0, 6).Turn(T, 1, -6, 0, 6, 0, -6)
                    .Turn(TL, 0, -30, -2, 24, -8, -30).Turn(TR, 0, 24, -8, -30, -2, 24)
                    .Turn(TL + "/ShinL", 0, 10, 12, 24, 62, 10).Turn(TR + "/ShinR", 0, 24, 62, 10, 12, 24)
                    .Turn(TL + "/ShinL/FootL", 0, 12, -8, -18, 6, 12).Turn(TR + "/ShinR/FootR", 0, -18, 6, 12, -8, -18),
                ["WindUp"] = new RobotFactory.ClipMaker(0.5f, false).Move("Body", 1, 0.945f, 0.9f, 0.89f).Turn(T, 0, 4, 8, 6).Turn(T + "/Head", 0, 0, 5, 7)
                    .Turn(TL, 0, -16, -34, -36).Turn(TL + "/ShinL", 0, 24, 46, 48).Turn(TL + "/ShinL/FootL", 0, -8, -12, -12).Turn(TR, 0, 4, 10, 10).Turn(TR + "/ShinR", 0, 14, 28, 30).Turn(TR + "/ShinR/FootR", 0, -18, -36, -38),
                ["Strike"] = new RobotFactory.ClipMaker(0.25f, false).Move("Body", 1, 0.89f, 0.89f, 0.94f).Move("Body", 2, 0f, -0.05f, 0f).Turn(T, 0, 6, -6, 4)
                    .Turn(TL, 0, -36, -36, -16).Turn(TL + "/ShinL", 0, 48, 48, 24).Turn(TL + "/ShinL/FootL", 0, -12, -12, -8).Turn(TR, 0, 10, 10, 4).Turn(TR + "/ShinR", 0, 30, 30, 14).Turn(TR + "/ShinR/FootR", 0, -38, -38, -18),
                ["Hit"] = new RobotFactory.ClipMaker(0.28f, false).Move("Body", 1, 0.945f, 0.92f, 0.945f).Move("Body", 2, 0f, -0.05f, 0f).Turn(T, 0, 4, -13, 4).Turn(T, 1, 0, 16, 0).Turn(T + "/Head", 0, 0, -14, 0)
                    .Turn(TL, 0, -16, -24, -16).Turn(TL + "/ShinL", 0, 24, 36, 24).Turn(TR, 0, 4, 8, 4).Turn(TR + "/ShinR", 0, 14, 24, 14),
                ["Die"] = new RobotFactory.ClipMaker(0.7f, false).Move("Body", 1, 0.945f, 0.6f, 0.2f).Turn("Body", 0, 0, -24, -82).Turn(T, 1, 0, 14, 24).Turn(T + "/Head", 0, 0, -12, 16)
                    .Turn(TL, 0, -16, -70, -36).Turn(TL + "/ShinL", 0, 24, 96, 54).Turn(TR, 0, 4, -46, -14).Turn(TR + "/ShinR", 0, 14, 84, 30),
                ["Appear"] = new RobotFactory.ClipMaker(0.8f, false).Move("Body", 1, 0.52f, 0.68f, 0.945f).Turn(T, 0, 30, 24, 4).Turn(T + "/Head", 0, 24, 6, 0)
                    .Turn(TL, 0, -88, -68, -16).Turn(TL + "/ShinL", 0, 112, 90, 24).Turn(TR, 0, -18, -14, 4).Turn(TR + "/ShinR", 0, 104, 74, 14).Turn(TR + "/ShinR/FootR", 0, -10, -20, -18)
            });
            return root;
        }

        /// <summary>One mesh from several, with one submesh for each material that is really used.</summary>
        private static void Merge(Transform joint, (Mesh mesh, Matrix4x4 at)[] parts, string name)
        {
            var layers = new List<CombineInstance>();
            var used = new List<Material>();
            for (int i = 0; i < Count; i++)
            {
                var same = parts.Where(p => i < p.mesh.subMeshCount && p.mesh.GetIndexCount(i) > 0).Select(p => new CombineInstance { mesh = p.mesh, subMeshIndex = i, transform = p.at }).ToArray();
                if (same.Length == 0) continue;
                var layer = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                layer.CombineMeshes(same, true, true);
                layers.Add(new CombineInstance { mesh = layer, transform = Matrix4x4.identity });
                used.Add(materials[i]);
            }
            var merged = new Mesh { name = name, indexFormat = layers.Sum(l => l.mesh.vertexCount) > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            merged.CombineMeshes(layers.ToArray(), false, false);
            merged.RecalculateBounds();
            foreach (var layer in layers) Object.DestroyImmediate(layer.mesh);
            joint.gameObject.AddComponent<MeshFilter>().sharedMesh = RobotFactory.SaveAsset(merged, $"{ModelDir}/{name}.asset");
            joint.gameObject.AddComponent<MeshRenderer>().sharedMaterials = used.ToArray();
        }

        // ---- Weapons ----

        private static float BarrelLength(int weapon) => weapon == 0 ? 0.61f : weapon == 1 ? 0.19f : weapon == 2 ? 0.5f : weapon == 3 ? 0.86f : 0.5f;

        private static void BuildSidearm(Transform parent)
        {
            var kit = Kit
                .Box(Paint, new Vector3(0, 0.046f, 0.055f), new Vector3(0.032f, 0.036f, 0.205f), 0.007f, default, 0.9f)
                .Box(Steel, new Vector3(0, 0.022f, 0.06f), new Vector3(0.028f, 0.018f, 0.18f), 0.004f)
                .Cylinder(Steel, new Vector3(0, 0.046f, 0.165f), new Vector3(90, 0, 0), 0.01f, 0.03f, 18)
                .Cylinder(Suit, new Vector3(0, 0.046f, 0.1805f), new Vector3(90, 0, 0), 0.006f, 0.002f, 14)
                .Box(Suit, new Vector3(0, -0.035f, -0.02f), new Vector3(0.03f, 0.105f, 0.045f), 0.009f, new Vector3(13, 0, 0))
                .Box(Steel, new Vector3(0, -0.089f, -0.033f), new Vector3(0.033f, 0.012f, 0.05f), 0.004f, new Vector3(13, 0, 0))
                .Box(Steel, new Vector3(0, -0.018f, 0.04f), new Vector3(0.009f, 0.005f, 0.05f), 0.002f)
                .Box(Steel, new Vector3(0, -0.002f, 0.064f), new Vector3(0.009f, 0.03f, 0.005f), 0.002f)
                .Box(Plate, new Vector3(0, 0.07f, 0.0f), new Vector3(0.03f, 0.018f, 0.045f), 0.004f)
                .Box(Visor, new Vector3(0, 0.082f, 0.006f), new Vector3(0.024f, 0.018f, 0.004f), 0.001f)
                .Box(Steel, new Vector3(0, 0.067f, 0.14f), new Vector3(0.005f, 0.01f, 0.01f), 0.001f);
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 6; i++) kit.Box(Steel, new Vector3(0.0165f * s, 0.048f, -0.04f + i * 0.008f), new Vector3(0.002f, 0.026f, 0.004f), 0.0005f, new Vector3(16, 0, 0));
                kit.Box(Glow, new Vector3(0.0166f * s, 0.05f, 0.075f), new Vector3(0.002f, 0.004f, 0.05f), 0.0005f).Box(Accent, new Vector3(0.0145f * s, 0.024f, 0.11f), new Vector3(0.002f, 0.008f, 0.03f), 0.0005f);
            }
            Part("SidearmBody", parent, Vector3.zero, Quaternion.identity, kit);
        }

        private static void BuildBreacher(Transform parent)
        {
            var kit = Kit
                .Box(Paint, new Vector3(0, 0.03f, 0.06f), new Vector3(0.062f, 0.09f, 0.27f), 0.014f)
                .Box(Steel, new Vector3(0, 0.078f, 0.06f), new Vector3(0.04f, 0.014f, 0.25f), 0.004f)
                .Cylinder(Steel, new Vector3(0, 0.05f, 0.34f), new Vector3(90, 0, 0), 0.021f, 0.32f, 22)
                .Cylinder(Suit, new Vector3(0, 0.05f, 0.5005f), new Vector3(90, 0, 0), 0.016f, 0.003f, 18)
                .Cylinder(Steel, new Vector3(0, 0.05f, 0.48f), new Vector3(90, 0, 0), 0.027f, 0.035f, 22)
                .Cylinder(Plate, new Vector3(0, 0.008f, 0.32f), new Vector3(90, 0, 0), 0.016f, 0.26f, 18)
                .Box(Suit, new Vector3(0, 0.006f, 0.32f), new Vector3(0.056f, 0.046f, 0.13f), 0.012f)
                .Box(Suit, new Vector3(0, -0.045f, -0.03f), new Vector3(0.036f, 0.105f, 0.048f), 0.01f, new Vector3(16, 0, 0))
                .Box(Steel, new Vector3(0, -0.03f, 0.04f), new Vector3(0.012f, 0.006f, 0.075f), 0.002f)
                .Box(Paint, new Vector3(0, 0.012f, -0.17f), new Vector3(0.042f, 0.07f, 0.18f), 0.014f, new Vector3(-7, 0, 0))
                .Box(Suit, new Vector3(0, 0.0f, -0.268f), new Vector3(0.044f, 0.1f, 0.02f), 0.006f, new Vector3(-7, 0, 0))
                .Box(Accent, new Vector3(0, 0.0865f, 0.15f), new Vector3(0.03f, 0.004f, 0.04f), 0.001f);
            for (int i = 0; i < 5; i++) kit.Box(Steel, new Vector3(0, 0.006f, 0.275f + i * 0.0225f), new Vector3(0.06f, 0.05f, 0.006f), 0.002f);
            foreach (float s in new[] { -1f, 1f })
            {
                // Spare shells on the side.
                for (int i = 0; i < 4; i++) kit.Cylinder(i == 3 ? Steel : Accent, new Vector3(0.038f * s, 0.036f, 0.0f + i * 0.03f), Vector3.zero, 0.0105f, 0.05f, 14);
                kit.Box(Glow, new Vector3(0.0322f * s, 0.055f, 0.16f), new Vector3(0.002f, 0.005f, 0.05f), 0.0005f);
            }
            Part("BreacherBody", parent, Vector3.zero, Quaternion.identity, kit);
        }

        /// <summary>Three open prongs around a charged core, fed by a large cell.</summary>
        private static void BuildArcCaster(Transform parent)
        {
            var kit = Kit
                .Box(Paint, new Vector3(0, 0.03f, 0.05f), new Vector3(0.068f, 0.1f, 0.24f), 0.018f, default, 0.9f)
                .Box(Plate, new Vector3(0, 0.082f, 0.03f), new Vector3(0.044f, 0.026f, 0.2f), 0.008f)
                .Cylinder(Steel, new Vector3(0, 0.045f, 0.2f), new Vector3(90, 0, 0), 0.036f, 0.07f, 24)
                .Cylinder(Plate, new Vector3(0, 0.045f, 0.245f), new Vector3(90, 0, 0), 0.03f, 0.03f, 24)
                .Cylinder(Glow, new Vector3(0, 0.045f, 0.33f), new Vector3(90, 0, 0), 0.01f, 0.2f, 18)
                .Cylinder(Plate, new Vector3(0, -0.028f, 0.13f), new Vector3(90, 0, 0), 0.03f, 0.12f, 24)
                .Cylinder(Glow, new Vector3(0, -0.028f, 0.13f), new Vector3(90, 0, 0), 0.0306f, 0.03f, 24)
                .Box(Suit, new Vector3(0, -0.05f, -0.035f), new Vector3(0.036f, 0.105f, 0.048f), 0.01f, new Vector3(16, 0, 0))
                .Box(Steel, new Vector3(0, -0.034f, 0.03f), new Vector3(0.012f, 0.006f, 0.07f), 0.002f)
                .Box(Paint, new Vector3(0, 0.02f, -0.15f), new Vector3(0.044f, 0.07f, 0.17f), 0.016f, new Vector3(-5, 0, 0))
                .Box(Suit, new Vector3(0, 0.01f, -0.243f), new Vector3(0.046f, 0.1f, 0.02f), 0.006f, new Vector3(-5, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                var way = Quaternion.Euler(0, 0, i * 120f);
                Vector3 away = way * Vector3.up;
                kit.Box(Steel, new Vector3(0, 0.045f, 0.35f) + away * 0.036f, new Vector3(0.014f, 0.01f, 0.24f), 0.003f, new Vector3(0, 0, i * 120f))
                    .Box(Plate, new Vector3(0, 0.045f, 0.475f) + away * 0.03f, new Vector3(0.018f, 0.022f, 0.035f), 0.005f, new Vector3(0, 0, i * 120f));
            }
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 4; i++) kit.Box(Steel, new Vector3(0.035f * s, 0.045f, 0.0f + i * 0.026f), new Vector3(0.004f, 0.05f, 0.01f), 0.0015f);
                kit.Box(Accent, new Vector3(0.0345f * s, 0.005f, 0.13f), new Vector3(0.003f, 0.01f, 0.05f), 0.001f);
            }
            Part("ArcCasterBody", parent, Vector3.zero, Quaternion.identity, kit);
        }

        private static void BuildLongshot(Transform parent)
        {
            var kit = Kit
                .Box(Paint, new Vector3(0, 0.032f, 0.08f), new Vector3(0.05f, 0.075f, 0.36f), 0.013f)
                .Box(Steel, new Vector3(0, 0.076f, 0.1f), new Vector3(0.026f, 0.014f, 0.38f), 0.003f)
                .Box(Plate, new Vector3(0, 0.03f, 0.36f), new Vector3(0.044f, 0.05f, 0.22f), 0.012f, default, 0.86f)
                .Cylinder(Steel, new Vector3(0, 0.042f, 0.6f), new Vector3(90, 0, 0), 0.0125f, 0.42f, 20)
                .Box(Steel, new Vector3(0, 0.042f, 0.81f), new Vector3(0.036f, 0.032f, 0.08f), 0.006f)
                .Box(Suit, new Vector3(0, 0.042f, 0.81f), new Vector3(0.039f, 0.014f, 0.012f), 0.002f).Box(Suit, new Vector3(0, 0.042f, 0.832f), new Vector3(0.039f, 0.014f, 0.012f), 0.002f)
                .Cylinder(Suit, new Vector3(0, 0.042f, 0.851f), new Vector3(90, 0, 0), 0.008f, 0.003f, 14)
                // Telescopic sight.
                .Cylinder(Paint, new Vector3(0, 0.125f, 0.08f), new Vector3(90, 0, 0), 0.02f, 0.2f, 22)
                .Cylinder(Paint, new Vector3(0, 0.125f, 0.2f), new Vector3(90, 0, 0), 0.029f, 0.07f, 22).Cylinder(Visor, new Vector3(0, 0.125f, 0.236f), new Vector3(90, 0, 0), 0.024f, 0.003f, 22)
                .Cylinder(Paint, new Vector3(0, 0.125f, -0.03f), new Vector3(90, 0, 0), 0.025f, 0.05f, 22).Cylinder(Visor, new Vector3(0, 0.125f, -0.0565f), new Vector3(90, 0, 0), 0.019f, 0.003f, 22)
                .Cylinder(Steel, new Vector3(0, 0.15f, 0.08f), Vector3.zero, 0.011f, 0.022f, 16)
                .Box(Steel, new Vector3(0, 0.095f, 0.03f), new Vector3(0.02f, 0.03f, 0.022f), 0.003f).Box(Steel, new Vector3(0, 0.095f, 0.135f), new Vector3(0.02f, 0.03f, 0.022f), 0.003f)
                .Box(Suit, new Vector3(0, -0.045f, -0.03f), new Vector3(0.034f, 0.105f, 0.046f), 0.01f, new Vector3(14, 0, 0))
                .Box(Steel, new Vector3(0, -0.032f, 0.04f), new Vector3(0.012f, 0.006f, 0.07f), 0.002f)
                .Box(Steel, new Vector3(0, -0.035f, 0.13f), new Vector3(0.032f, 0.07f, 0.075f), 0.006f)
                .Box(Paint, new Vector3(0, 0.02f, -0.2f), new Vector3(0.04f, 0.085f, 0.22f), 0.014f, new Vector3(-3, 0, 0))
                .Box(Plate, new Vector3(0, 0.07f, -0.18f), new Vector3(0.032f, 0.02f, 0.12f), 0.006f)
                .Box(Suit, new Vector3(0, 0.016f, -0.318f), new Vector3(0.042f, 0.12f, 0.02f), 0.006f);
            foreach (float s in new[] { -1f, 1f })
                kit.Box(Steel, new Vector3(0.016f * s, -0.01f, 0.42f), new Vector3(0.011f, 0.011f, 0.2f), 0.003f, new Vector3(-3, 0, 0))
                    .Box(Glow, new Vector3(0.0262f * s, 0.045f, 0.16f), new Vector3(0.002f, 0.005f, 0.14f), 0.0005f)
                    .Box(Accent, new Vector3(0.0262f * s, 0.02f, 0.0f), new Vector3(0.002f, 0.014f, 0.04f), 0.0005f);
            Part("LongshotBody", parent, Vector3.zero, Quaternion.identity, kit);
        }
    }
}
