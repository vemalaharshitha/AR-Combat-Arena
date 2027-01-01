using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ARCombatArena.EditorTools
{
    /// <summary>
    /// Builds the original robot models: jointed parts, meshes, materials and animation clips.
    /// All face +Z with their feet, or hover point, at the origin.
    /// </summary>
    public static partial class RobotFactory
    {
        private const string ModelDir = "Assets/ARCombatArena/Art/Models/Robots";
        private const string MaterialDir = "Assets/ARCombatArena/Art/Materials/Robots";
        private const string AnimationDir = "Assets/ARCombatArena/Art/Animations/Robots";

        private const int Armour = 0, Metal = 1, Glow = 2;

        /// <returns>An unsaved model in the open scene, with an Animator on its root.</returns>
        public static GameObject BuildChaser() => BuildWalker("Chaser", new Color(0.13f, 0.15f, 0.19f), new Color(1f, 0.36f, 0.08f), false);

        /// <summary>The Warden: a larger armoured walker with shoulder cannons, for the final wave.</summary>
        /// <inheritdoc cref="BuildChaser"/>
        public static GameObject BuildBoss()
        {
            var boss = BuildWalker("Boss", new Color(0.2f, 0.05f, 0.07f), new Color(1f, 0.08f, 0.16f), true);
            boss.transform.localScale = Vector3.one * 1.6f; // About 1.9 m tall.
            return boss;
        }

        private static GameObject BuildWalker(string name, Color armour, Color glow, bool heavy)
        {
            var materials = Materials(name, armour, glow);
            var root = new GameObject(name);
            var body = Part("Body", root.transform, new Vector3(0, 0.62f, 0), null, null);

            var hips = Part("Hips", body, Vector3.zero, materials, new MeshKit(3)
                .Box(Armour, new Vector3(0, 0, 0), new Vector3(0.24f, 0.13f, 0.18f), 0.025f)
                .Cylinder(Metal, Vector3.zero, new Vector3(0, 0, 90), 0.05f, 0.34f));
            var torso = Part("Torso", hips, new Vector3(0, 0.08f, 0), materials, new MeshKit(3)
                .Cylinder(Metal, new Vector3(0, 0.03f, 0), Vector3.zero, 0.06f, 0.1f)
                .Box(Armour, new Vector3(0, 0.21f, 0.01f), new Vector3(0.36f, 0.28f, 0.24f), 0.045f, new Vector3(6, 0, 0), 1.18f)
                .Box(Metal, new Vector3(0, 0.12f, 0.12f), new Vector3(0.16f, 0.1f, 0.06f), 0.015f)
                .Box(Glow, new Vector3(0, 0.25f, 0.135f), new Vector3(0.11f, 0.05f, 0.03f), 0.01f)
                .Box(Armour, new Vector3(-0.11f, 0.25f, 0.135f), new Vector3(0.09f, 0.13f, 0.05f), 0.015f, new Vector3(0, -14, 0))
                .Box(Armour, new Vector3(0.11f, 0.25f, 0.135f), new Vector3(0.09f, 0.13f, 0.05f), 0.015f, new Vector3(0, 14, 0))
                .Box(Metal, new Vector3(0, 0.24f, -0.15f), new Vector3(0.2f, 0.18f, 0.09f), 0.02f)
                .Cylinder(Glow, new Vector3(-0.06f, 0.3f, -0.18f), new Vector3(20, 0, 0), 0.022f, 0.09f)
                .Cylinder(Glow, new Vector3(0.06f, 0.3f, -0.18f), new Vector3(20, 0, 0), 0.022f, 0.09f));
            Part("Head", torso, new Vector3(0, 0.4f, 0.04f), materials, new MeshKit(3)
                .Cylinder(Metal, new Vector3(0, -0.02f, -0.02f), Vector3.zero, 0.04f, 0.08f)
                .Box(Armour, new Vector3(0, 0.06f, 0.02f), new Vector3(0.17f, 0.12f, 0.2f), 0.03f, default, 0.82f)
                .Box(Metal, new Vector3(0, 0.0f, 0.1f), new Vector3(0.1f, 0.05f, 0.07f), 0.012f)
                .Box(Glow, new Vector3(0, 0.06f, 0.12f), new Vector3(0.13f, 0.024f, 0.03f), 0.007f)
                .Box(Armour, new Vector3(0, 0.13f, -0.02f), new Vector3(0.03f, 0.06f, 0.16f), 0.01f, new Vector3(-12, 0, 0)));

            if (heavy)
            {
                Part("Mantle", torso, new Vector3(0, 0.3f, 0), materials, new MeshKit(3)
                    .Box(Armour, new Vector3(0, 0.04f, -0.06f), new Vector3(0.5f, 0.1f, 0.26f), 0.03f, new Vector3(-8, 0, 0), 0.8f)
                    .Box(Armour, new Vector3(-0.13f, 0.2f, 0.03f), new Vector3(0.025f, 0.2f, 0.05f), 0.008f, new Vector3(-20, 0, 24), 0.3f)
                    .Box(Armour, new Vector3(0.13f, 0.2f, 0.03f), new Vector3(0.025f, 0.2f, 0.05f), 0.008f, new Vector3(-20, 0, -24), 0.3f)
                    .Cylinder(Glow, new Vector3(0, -0.05f, 0.155f), new Vector3(90, 0, 0), 0.05f, 0.04f, 18));
                foreach (float side in new[] { -1f, 1f })
                    Part("Cannon" + (side < 0 ? "L" : "R"), torso, new Vector3(0.25f * side, 0.46f, -0.02f), materials, new MeshKit(3)
                        .Box(Armour, new Vector3(0, 0, -0.03f), new Vector3(0.11f, 0.11f, 0.2f), 0.025f)
                        .Cylinder(Metal, new Vector3(0, 0, 0.16f), new Vector3(90, 0, 0), 0.036f, 0.22f)
                        .Cylinder(Metal, new Vector3(0, 0, 0.25f), new Vector3(90, 0, 0), 0.046f, 0.05f)
                        .Cylinder(Glow, new Vector3(0, 0, 0.278f), new Vector3(90, 0, 0), 0.03f, 0.012f));
            }

            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "L" : "R";
                var arm = Part("Arm" + s, torso, new Vector3(0.23f * side, 0.3f, 0), materials, new MeshKit(3)
                    .Sphere(Metal, Vector3.zero, 0.055f)
                    .Box(Armour, new Vector3(0.035f * side, 0.03f, 0), new Vector3(0.13f, 0.11f, 0.17f), 0.03f, new Vector3(0, 0, -14 * side))
                    .Cylinder(Metal, new Vector3(0.01f * side, -0.13f, 0), Vector3.zero, 0.035f, 0.2f));
                var forearm = Part("Forearm" + s, arm, new Vector3(0.01f * side, -0.25f, 0), materials, new MeshKit(3)
                    .Cylinder(Metal, Vector3.zero, new Vector3(0, 0, 90), 0.045f, 0.09f)
                    .Box(Armour, new Vector3(0, -0.13f, 0.01f), new Vector3(0.1f, 0.2f, 0.12f), 0.025f, default, 0.85f)
                    .Box(Glow, new Vector3(0.05f * side, -0.13f, 0.01f), new Vector3(0.012f, 0.12f, 0.03f), 0.004f));
                var claw = new MeshKit(3).Box(Metal, new Vector3(0, -0.02f, 0), new Vector3(0.08f, 0.05f, 0.09f), 0.012f);
                for (int i = -1; i <= 1; i++)
                    claw.Box(Metal, new Vector3(0.036f * i, -0.135f, 0.03f), new Vector3(0.022f, 0.22f, 0.05f), 0.008f, new Vector3(-16, 0, 9 * i), 1.9f)
                        .Box(Glow, new Vector3(0.036f * i, -0.115f, 0.062f), new Vector3(0.007f, 0.13f, 0.01f), 0.002f, new Vector3(-16, 0, 9 * i), 1.6f);
                Part("Claw" + s, forearm, new Vector3(0, -0.25f, 0.01f), materials, claw);

                var thigh = Part("Thigh" + s, hips, new Vector3(0.12f * side, -0.02f, 0), materials, new MeshKit(3)
                    .Sphere(Metal, Vector3.zero, 0.055f)
                    .Box(Armour, new Vector3(0.01f * side, -0.13f, 0.02f), new Vector3(0.11f, 0.22f, 0.14f), 0.03f, default, 1.15f));
                var shin = Part("Shin" + s, thigh, new Vector3(0, -0.27f, 0.02f), materials, new MeshKit(3)
                    .Cylinder(Metal, Vector3.zero, new Vector3(0, 0, 90), 0.045f, 0.11f)
                    .Box(Armour, new Vector3(0, -0.13f, 0), new Vector3(0.09f, 0.22f, 0.1f), 0.022f, default, 1.2f)
                    .Box(Glow, new Vector3(0, -0.1f, 0.055f), new Vector3(0.018f, 0.1f, 0.012f), 0.004f));
                Part("Foot" + s, shin, new Vector3(0, -0.27f, 0), materials, new MeshKit(3)
                    .Box(Metal, new Vector3(0, 0.01f, 0), new Vector3(0.07f, 0.06f, 0.08f), 0.015f)
                    .Box(Armour, new Vector3(0, -0.03f, 0.05f), new Vector3(0.11f, 0.05f, 0.22f), 0.015f, default, 0.85f));
            }

            var clips = new Dictionary<string, ClipMaker>
            {
                ["Idle"] = new ClipMaker(1.8f, true).Move("Body", 1, 0.62f, 0.605f, 0.62f).Turn("Body/Hips/Torso", 0, 6, 9, 6).Turn("Body/Hips/Torso/ArmL", 2, -8, -11, -8).Turn("Body/Hips/Torso/ArmR", 2, 8, 11, 8),
                ["Move"] = new ClipMaker(0.7f, true).Move("Body", 1, 0.60f, 0.64f, 0.60f, 0.64f, 0.60f).Turn("Body/Hips/Torso", 0, 16, 13, 16, 13, 16).Turn("Body/Hips", 1, 7, 0, -7, 0, 7)
                    .Turn("Body/Hips/ThighL", 0, -34, 0, 30, 0, -34).Turn("Body/Hips/ThighR", 0, 30, 0, -34, 0, 30)
                    .Turn("Body/Hips/ThighL/ShinL", 0, 14, 6, 26, 58, 14).Turn("Body/Hips/ThighR/ShinR", 0, 26, 58, 14, 6, 26)
                    .Turn("Body/Hips/Torso/ArmL", 0, 30, 0, -36, 0, 30).Turn("Body/Hips/Torso/ArmR", 0, -36, 0, 30, 0, -36)
                    .Turn("Body/Hips/Torso/ArmL/ForearmL", 0, -40, -46, -58, -46, -40).Turn("Body/Hips/Torso/ArmR/ForearmR", 0, -58, -46, -40, -46, -58),
                ["WindUp"] = new ClipMaker(0.6f, false).Move("Body", 1, 0.62f, 0.54f, 0.52f).Turn("Body/Hips/Torso", 0, 6, -8, -12)
                    .Turn("Body/Hips/Torso/ArmL", 0, 0, -120, -150).Turn("Body/Hips/Torso/ArmR", 0, 0, -120, -150).Turn("Body/Hips/Torso/ArmL/ForearmL", 0, 0, -40, -50).Turn("Body/Hips/Torso/ArmR/ForearmR", 0, 0, -40, -50)
                    .Turn("Body/Hips/ThighL", 0, 0, -26, -30).Turn("Body/Hips/ThighR", 0, 0, -26, -30).Turn("Body/Hips/ThighL/ShinL", 0, 0, 48, 56).Turn("Body/Hips/ThighR/ShinR", 0, 0, 48, 56),
                ["Strike"] = new ClipMaker(0.45f, false).Move("Body", 1, 0.52f, 0.58f, 0.62f).Move("Body", 2, 0f, 0.22f, 0f).Turn("Body/Hips/Torso", 0, -12, 34, 6)
                    .Turn("Body/Hips/Torso/ArmL", 0, -150, -30, 0).Turn("Body/Hips/Torso/ArmR", 0, -150, -30, 0).Turn("Body/Hips/Torso/ArmL/ForearmL", 0, -50, -8, 0).Turn("Body/Hips/Torso/ArmR/ForearmR", 0, -50, -8, 0)
                    .Turn("Body/Hips/ThighL", 0, -30, -28, 0).Turn("Body/Hips/ThighR", 0, -30, 20, 0).Turn("Body/Hips/ThighL/ShinL", 0, 56, 26, 0).Turn("Body/Hips/ThighR/ShinR", 0, 56, 16, 0),
                ["Hit"] = new ClipMaker(0.28f, false).Move("Body", 2, 0f, -0.07f, 0f).Turn("Body/Hips/Torso", 0, 6, -20, 6).Turn("Body/Hips/Torso", 1, 0, 14, 0).Turn("Body/Hips/Torso/Head", 0, 0, -18, 0),
                ["Die"] = new ClipMaker(0.7f, false).Move("Body", 1, 0.62f, 0.32f, 0.11f).Turn("Body", 0, 0, -30, -80).Turn("Body/Hips/Torso", 1, 0, 20, 34)
                    .Turn("Body/Hips/ThighL", 0, 0, -50, -40).Turn("Body/Hips/ThighR", 0, 0, -20, -70).Turn("Body/Hips/ThighL/ShinL", 0, 0, 80, 60).Turn("Body/Hips/ThighR/ShinR", 0, 0, 70, 90)
                    .Turn("Body/Hips/Torso/ArmL", 2, -8, -60, -80).Turn("Body/Hips/Torso/ArmR", 2, 8, 50, 70),
                ["Appear"] = new ClipMaker(0.8f, false).Move("Body", 1, 0.3f, 0.5f, 0.62f).Turn("Body/Hips/Torso", 0, 60, 40, 6)
                    .Turn("Body/Hips/ThighL", 0, -70, -40, 0).Turn("Body/Hips/ThighR", 0, -70, -40, 0).Turn("Body/Hips/ThighL/ShinL", 0, 125, 75, 0).Turn("Body/Hips/ThighR/ShinR", 0, 125, 75, 0)
            };
            if (heavy)
            {
                clips["WindUpShot"] = new ClipMaker(1f, false).Move("Body", 1, 0.62f, 0.56f, 0.55f).Turn("Body/Hips/Torso", 0, 6, -4, 0)
                    .Turn("Body/Hips/ThighL", 0, 0, -20, -24).Turn("Body/Hips/ThighR", 0, 0, -20, -24).Turn("Body/Hips/ThighL/ShinL", 0, 0, 38, 44).Turn("Body/Hips/ThighR/ShinR", 0, 0, 38, 44)
                    .Turn("Body/Hips/Torso/ArmL", 2, -8, -50, -58).Turn("Body/Hips/Torso/ArmR", 2, 8, 50, 58)
                    .Move("Body/Hips/Torso/CannonL", 2, -0.02f, -0.06f, 0.02f).Move("Body/Hips/Torso/CannonR", 2, -0.02f, -0.06f, 0.02f);
                clips["StrikeShot"] = new ClipMaker(0.5f, false).Move("Body", 1, 0.55f, 0.54f, 0.62f).Move("Body", 2, 0f, -0.08f, 0f).Turn("Body/Hips/Torso", 0, 0, -16, 6)
                    .Turn("Body/Hips/Torso/ArmL", 2, -58, -64, -8).Turn("Body/Hips/Torso/ArmR", 2, 58, 64, 8)
                    .Move("Body/Hips/Torso/CannonL", 2, 0.02f, -0.12f, -0.02f).Move("Body/Hips/Torso/CannonR", 2, 0.02f, -0.12f, -0.02f);
            }
            Animate(root, name, clips);
            return root;
        }

        /// <inheritdoc cref="BuildChaser"/>
        public static GameObject BuildShooter()
        {
            var materials = Materials("Shooter", new Color(0.17f, 0.2f, 0.23f), new Color(0.26f, 0.75f, 0.76f));
            var root = new GameObject("Shooter");
            var body = Part("Body", root.transform, new Vector3(0, 0.95f, 0), materials, new MeshKit(3)
                .Lathe(Armour, Vector3.zero, Vector3.zero, 20, new Vector2(0, -0.15f), new Vector2(0.09f, -0.145f), new Vector2(0.19f, -0.07f),
                    new Vector2(0.215f, -0.02f), new Vector2(0.215f, 0.02f), new Vector2(0.18f, 0.08f), new Vector2(0.1f, 0.135f), new Vector2(0, 0.145f))
                .Lathe(Glow, Vector3.zero, Vector3.zero, 20, new Vector2(0.217f, -0.008f), new Vector2(0.221f, -0.006f), new Vector2(0.221f, 0.006f), new Vector2(0.217f, 0.008f))
                .Cylinder(Metal, new Vector3(0, 0, 0.17f), new Vector3(90, 0, 0), 0.095f, 0.09f, 20)
                .Box(Armour, new Vector3(0, 0.12f, -0.09f), new Vector3(0.05f, 0.12f, 0.2f), 0.015f, new Vector3(-20, 0, 0), 0.6f)
                .Cylinder(Metal, new Vector3(0, 0, -0.19f), new Vector3(90, 0, 0), 0.07f, 0.08f));
            Part("Eye", body, new Vector3(0, 0, 0.215f), materials, new MeshKit(3)
                .Sphere(Glow, Vector3.zero, 0.055f)
                .Lathe(Metal, Vector3.zero, new Vector3(90, 0, 0), 20, new Vector2(0.056f, -0.02f), new Vector2(0.076f, -0.02f), new Vector2(0.076f, 0.02f), new Vector2(0.056f, 0.02f)));
            Part("Thruster", body, new Vector3(0, -0.15f, 0), materials, new MeshKit(3)
                .Lathe(Metal, Vector3.zero, Vector3.zero, 16, new Vector2(0.1f, -0.07f), new Vector2(0.065f, 0f), new Vector2(0.065f, 0.02f), new Vector2(0, 0.02f))
                .Lathe(Glow, Vector3.zero, Vector3.zero, 16, new Vector2(0, -0.055f), new Vector2(0.08f, -0.05f)));
            foreach (float side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "L" : "R";
                var wing = Part("Wing" + s, body, new Vector3(0.2f * side, 0.01f, -0.02f), materials, new MeshKit(3)
                    .Cylinder(Metal, new Vector3(0.04f * side, 0, 0), new Vector3(0, 0, 90), 0.032f, 0.12f)
                    .Box(Armour, new Vector3(0.13f * side, 0.02f, 0), new Vector3(0.1f, 0.13f, 0.21f), 0.03f, new Vector3(0, 0, -10 * side), 0.8f)
                    .Box(Armour, new Vector3(0.15f * side, 0.12f, -0.06f), new Vector3(0.02f, 0.13f, 0.11f), 0.007f, new Vector3(-25, 0, -18 * side), 0.55f));
                Part("Cannon" + s, wing, new Vector3(0.13f * side, -0.06f, 0.06f), materials, new MeshKit(3)
                    .Box(Metal, new Vector3(0, 0, 0.02f), new Vector3(0.06f, 0.06f, 0.16f), 0.014f)
                    .Cylinder(Metal, new Vector3(0, 0, 0.17f), new Vector3(90, 0, 0), 0.022f, 0.18f)
                    .Cylinder(Glow, new Vector3(0, 0, 0.262f), new Vector3(90, 0, 0), 0.017f, 0.012f));
            }

            Animate(root, "Shooter", new Dictionary<string, ClipMaker>
            {
                ["Idle"] = new ClipMaker(2f, true).Move("Body", 1, 0.95f, 1.0f, 0.95f).Turn("Body/WingL", 2, -4, 5, -4).Turn("Body/WingR", 2, 4, -5, 4),
                ["Move"] = new ClipMaker(1f, true).Move("Body", 1, 0.95f, 0.98f, 0.95f).Turn("Body", 0, 12, 14, 12).Turn("Body/WingL", 0, -10, -14, -10).Turn("Body/WingR", 0, -10, -14, -10),
                ["WindUp"] = new ClipMaker(0.8f, false).Move("Body", 1, 0.95f, 1.02f, 1.04f).Turn("Body", 0, 0, -8, -4).Turn("Body/WingL", 2, 0, 24, 28).Turn("Body/WingR", 2, 0, -24, -28).Move("Body/Eye", 2, 0.215f, 0.19f, 0.235f),
                ["Strike"] = new ClipMaker(0.35f, false).Move("Body", 2, 0f, -0.1f, 0f).Turn("Body", 0, -4, -14, 0).Turn("Body/WingL", 2, 28, 20, 0).Turn("Body/WingR", 2, -28, -20, 0).Move("Body/WingL/CannonL", 2, 0.06f, -0.01f, 0.06f).Move("Body/WingR/CannonR", 2, 0.06f, -0.01f, 0.06f),
                ["Hit"] = new ClipMaker(0.3f, false).Move("Body", 2, 0f, -0.1f, 0f).Turn("Body", 2, 0, 18, 0).Turn("Body", 0, 0, -16, 0),
                ["Die"] = new ClipMaker(0.8f, false).Move("Body", 1, 0.95f, 0.75f, 0.16f).Turn("Body", 2, 0, 70, 160).Turn("Body", 0, 0, 30, 50).Turn("Body/WingL", 2, 0, 50, 70).Turn("Body/WingR", 2, 0, -30, -20),
                ["Appear"] = new ClipMaker(0.8f, false).Move("Body", 1, 1.5f, 1.05f, 0.95f).Turn("Body", 1, 220, 60, 0).Turn("Body/WingL", 2, 80, 50, 0).Turn("Body/WingR", 2, -80, -50, 0)
            });
            return root;

        }

        private static Transform Part(string name, Transform parent, Vector3 position, Material[] materials, MeshKit kit)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            if (kit == null) return go.transform;
            var mesh = kit.Build(go.transform.root.name + "_" + name);
            go.AddComponent<MeshFilter>().sharedMesh = SaveAsset(mesh, $"{ModelDir}/{mesh.name}.asset");
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return go.transform;
        }

        private static Material[] Materials(string robot, Color armour, Color glow)
        {
            Material Lit(string name, Color colour, float metallic, float smoothness, Color emission)
            {
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, enableInstancing = true };
                material.SetColor("_BaseColor", colour);
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Smoothness", smoothness);
                if (emission.maxColorComponent > 0f)
                {
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; // With None, URP switches the glow off again.
                    material.SetColor("_EmissionColor", emission);
                }
                return SaveAsset(material, $"{MaterialDir}/{name}.mat");
            }
            return new[]
            {
                Surfaces.Material(robot + "Armour", "Paint", armour * 1.5f, 0.85f, 2.4f, 0.8f),
                Surfaces.Material(robot + "Metal", "Steel", new Color(0.46f, 0.49f, 0.54f), 0.88f, 3f, 0.6f),
                Lit(robot + "Glow", glow * 0.4f, 0f, 0.6f, glow.linear * 1.3f)
            };
        }

        internal static void Animate(GameObject root, string robot, Dictionary<string, ClipMaker> clips)
        {
            Directory.CreateDirectory(AnimationDir);
            string path = $"{AnimationDir}/{robot}.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (string state in clips.Keys)
            {
                var clip = SaveAsset(clips[state].Build(root, $"{robot}_{state}"), $"{AnimationDir}/{robot}_{state}.anim");
                var added = controller.layers[0].stateMachine.AddState(state);
                added.motion = clip;
                // Parts a clip leaves alone go back to their rest pose instead of keeping the last one.
                added.writeDefaultValues = true;
            }
            root.AddComponent<Animator>().runtimeAnimatorController = controller;
        }

        /// <summary>Overwrites in place, so references from scenes and prefabs survive a rebuild.</summary>
        internal static T SaveAsset<T>(T asset, string path) where T : UnityEngine.Object
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); return asset; }
            // Copying a mesh byte for byte leaves the old shape on the graphics card until the next start.
            if (asset is Mesh from && existing is Mesh to) CopyMesh(from, to);
            else EditorUtility.CopySerialized(asset, existing);
            UnityEngine.Object.DestroyImmediate(asset);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void CopyMesh(Mesh from, Mesh to)
        {
            to.Clear();
            to.name = from.name;
            to.indexFormat = from.indexFormat;
            to.vertices = from.vertices;
            to.normals = from.normals;
            to.tangents = from.tangents;
            to.uv = from.uv;
            to.subMeshCount = from.subMeshCount;
            for (int i = 0; i < from.subMeshCount; i++) to.SetTriangles(from.GetTriangles(i), i);
            to.RecalculateBounds();
        }

        /// <summary>Evenly spaced keys on joint rotations (degrees) and positions (metres).</summary>
        internal sealed class ClipMaker
        {
            private readonly float length;
            private readonly bool loop;
            private readonly List<(string path, bool turn, int axis, float[] keys)> tracks = new List<(string, bool, int, float[])>();

            public ClipMaker(float length, bool loop) { this.length = length; this.loop = loop; }
            public ClipMaker Turn(string path, int axis, params float[] degrees) { tracks.Add((path, true, axis, degrees)); return this; }
            public ClipMaker Move(string path, int axis, params float[] metres) { tracks.Add((path, false, axis, metres)); return this; }

            public AnimationClip Build(GameObject root, string name)
            {
                var clip = new AnimationClip { name = name, frameRate = 30 };
                var joints = new HashSet<(string, bool)>();
                foreach (var track in tracks) joints.Add((track.path, track.turn));
                foreach (var (path, turn) in joints)
                {
                    var joint = root.transform.Find(path);
                    if (joint == null) throw new InvalidOperationException($"{name}: there is no joint at {path}");
                    // Unity animates all three axes together, so the untouched ones are held at rest.
                    for (int axis = 0; axis < 3; axis++)
                    {
                        float rest = turn ? 0f : joint.localPosition[axis];
                        float[] keys = { rest, rest };
                        foreach (var track in tracks)
                            if (track.path == path && track.turn == turn && track.axis == axis) keys = track.keys;
                        var curve = new AnimationCurve();
                        for (int i = 0; i < keys.Length; i++) curve.AddKey(length * i / (keys.Length - 1), keys[i]);
                        for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0f);
                        clip.SetCurve(path, typeof(Transform), (turn ? "localEulerAngles." : "localPosition.") + "xyz"[axis], curve);
                    }
                }
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                return clip;
            }
        }
    }
}
