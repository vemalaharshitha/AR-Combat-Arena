using System;
using System.IO;
using System.Linq;
using ARCombatArena.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ARCombatArena.EditorTools
{
    /// <summary>Renders the real robot prefabs and samples of every animation to TestResults/Shots.</summary>
    public static class RobotShowcase
    {
        private const string Output = "TestResults/Shots";
        private const int Frames = 6;

        /// <summary>Batch entry point: -executeMethod ARCombatArena.EditorTools.RobotShowcase.Run</summary>
        public static void Run()
        {
            Directory.CreateDirectory(Output);
            ShaderUtil.allowAsyncCompilation = false; // Otherwise the first picture shows placeholder colours.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.12f, 0.16f);
            camera.fieldOfView = 24f;
            camera.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.46f, 0.52f);
            Light(new Vector3(40, -150, 0), 1.6f, Color.white);
            Light(new Vector3(15, 60, 0), 0.7f, new Color(0.4f, 0.7f, 1f));
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 3;
            var floorMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            floorMaterial.SetColor("_BaseColor", new Color(0.16f, 0.18f, 0.22f));
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;

            var robots = ((EnemyKind[])Enum.GetValues(typeof(EnemyKind))).Select(kind =>
            {
                var robot = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/ARCombatArena/Prefabs/Combat/{kind}.prefab"));
                robot.name = kind.ToString();
                return robot;
            }).ToArray();

            // Line-up, seen from the player's side: those that walk in front of the ones that fly.
            float[] places = { 1.5f, 0f, -1.7f, 2.9f, 1.9f, 1.05f, 0f, -1.05f, -2.4f };
            for (int i = 0; i < robots.Length; i++)
            {
                bool flies = robots[i].GetComponent<Enemy>().Flight != null;
                robots[i].transform.SetPositionAndRotation(new Vector3(places[i], flies ? 2.5f : 0, 0), Quaternion.Euler(0, 18, 0));
                Pose(robots[i], "Idle", 0);
            }
            Object.DestroyImmediate(Shoot(camera, 64, 64));
            Look(camera, new Vector3(0, 1.5f, 6.6f), new Vector3(0, 0.95f, 0));
            Save(Shoot(camera, 1920, 1000), "Robots_Lineup");
            foreach (var robot in robots) robot.SetActive(robot.GetComponent<Enemy>().Flight != null);
            Look(camera, new Vector3(-0.1f, 2.7f, 6.6f), new Vector3(-0.1f, 2.5f, 0));
            Save(Shoot(camera, 1920, 800), "Drones_Lineup");

            foreach (var robot in robots) robot.SetActive(false);
            foreach (var robot in robots)
            {
                robot.SetActive(true);
                robot.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, 32, 0));
                var clips = robot.GetComponent<Animator>().runtimeAnimatorController.animationClips;
                float height = robot.name == "Boss" ? 2.1f : 1.45f;
                Look(camera, new Vector3(0, height * 0.62f, height * 3.1f), new Vector3(0, height * 0.46f, 0));
                const int cell = 300;
                var sheet = new Texture2D(cell * Frames, cell * clips.Length, TextureFormat.RGB24, false);
                for (int row = 0; row < clips.Length; row++)
                    for (int frame = 0; frame < Frames; frame++)
                    {
                        Pose(robot, clips[row].name.Substring(clips[row].name.IndexOf('_') + 1), frame / (Frames - 1f) * 0.999f);
                        var picture = Shoot(camera, cell, cell);
                        sheet.SetPixels(cell * frame, cell * (clips.Length - 1 - row), cell, cell, picture.GetPixels());
                        Object.DestroyImmediate(picture);
                    }
                sheet.Apply();
                Save(sheet, robot.name + "_Animations");
                Debug.Log($"[Showcase] {robot.name} rows: " + string.Join(", ", clips.Select(c => $"{c.name} {c.length:0.00}s")));
                robot.SetActive(false);
            }
        }

        // Goes through the Animator, exactly as in the game, so parts a clip leaves alone must return to rest.
        private static void Pose(GameObject robot, string state, float time)
        {
            var animator = robot.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Play(state, 0, time);
            animator.Update(0f);
        }

        private static void Light(Vector3 euler, float intensity, Color colour)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = colour;
            light.shadows = intensity > 1 ? LightShadows.Soft : LightShadows.None;
            light.transform.rotation = Quaternion.Euler(euler);
        }

        private static void Look(Camera camera, Vector3 from, Vector3 at) => camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));

        private static Texture2D Shoot(Camera camera, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            camera.targetTexture = target;
            camera.aspect = (float)width / height;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            picture.Apply();
            RenderTexture.active = null;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            return picture;
        }

        private static void Save(Texture2D picture, string name)
        {
            File.WriteAllBytes($"{Output}/{name}.png", picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
        }
    }
}
