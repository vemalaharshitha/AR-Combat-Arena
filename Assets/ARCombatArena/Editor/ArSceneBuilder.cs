using System.IO;
using ARCombatArena.AR;
using ARCombatArena.UI;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARCombatArena.EditorTools
{
    /// <summary>Builds the AR camera rig, surface visuals, placement reticle and guidance for the ARCombat scene.</summary>
    internal static class ArSceneBuilder
    {
        private const string MaterialDir = "Assets/ARCombatArena/Art/Materials/AR";
        private const string TextureDir = "Assets/ARCombatArena/Art/Textures/AR";
        private const string PrefabDir = "Assets/ARCombatArena/Prefabs/AR";

        public struct Rig
        {
            public Camera Camera;
            public ArSessionController Session;
            public ArSurfaces Surfaces;
            public ArenaPlacer Placer;
            public Transform Arena;
        }

        public static Rig BuildRig()
        {
            foreach (var dir in new[] { MaterialDir, TextureDir, PrefabDir }) Directory.CreateDirectory(dir);
            var rig = new Rig();

            var sessionObject = new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
            var arSession = sessionObject.GetComponent<ARSession>();
            arSession.enabled = false; // ArSessionController enables it once the camera may be used.
            rig.Session = sessionObject.AddComponent<ArSessionController>();
            UiFactory.Wire(rig.Session, ("session", arSession));

            var originObject = new GameObject("XR Origin", typeof(XROrigin), typeof(ARPlaneManager), typeof(ARRaycastManager), typeof(ARAnchorManager));
            var offset = new GameObject("Camera Offset").transform;
            offset.SetParent(originObject.transform, false);
            rig.Camera = BuildCamera(offset);
            var origin = originObject.GetComponent<XROrigin>();
            origin.CameraFloorOffsetObject = offset.gameObject;
            origin.Camera = rig.Camera;
            var planes = originObject.GetComponent<ARPlaneManager>();
            planes.planePrefab = BuildPlanePrefab();
            rig.Surfaces = originObject.AddComponent<ArSurfaces>();
            UiFactory.Wire(rig.Surfaces, ("planes", planes), ("raycasts", originObject.GetComponent<ARRaycastManager>()));

            rig.Arena = new GameObject("Arena").transform;
            Quad("FloorMark", rig.Arena, Unlit("ArenaMark", Ring("ArenaRing", 0.94f, 24), UiPalette.Teal), 3f);
            var reticle = new GameObject("PlacementReticle").transform;
            var ring = Quad("Ring", reticle, Unlit("Reticle", Ring("ReticleRing", 0.8f, 4), Color.white), 0.6f);

            rig.Placer = originObject.AddComponent<ArenaPlacer>();
            UiFactory.Wire(rig.Placer, ("session", rig.Session), ("surfaces", rig.Surfaces), ("anchors", originObject.GetComponent<ARAnchorManager>()),
                ("viewer", rig.Camera), ("reticle", reticle), ("arena", rig.Arena));
            UiFactory.WireArray(rig.Placer, "reticleParts", new Object[] { ring });

            var sun = new GameObject("Key Light", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55, -35, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.5f, 0.56f, 0.64f);
            RenderSettings.ambientEquatorColor = new Color(0.34f, 0.38f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.18f, 0.2f);
            return rig;
        }

        public static ArHud BuildHud(RectTransform safe, Rig rig)
        {
            var box = UiFactory.Rect("ArGuide", safe, 0.24f, 0, 0.76f, 0.34f);
            var group = box.gameObject.AddComponent<CanvasGroup>();
            var fill = UiPalette.Void; fill.a = 0.72f; // Readable over a bright room.
            UiFactory.Image(box, UiSprites.Panel, fill);
            UiFactory.Image(UiFactory.Rect("Outline", box, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            var title = UiFactory.Text("Title", box, 0.05f, 0.70f, 0.66f, 0.93f, "", 40, UiPalette.Text, TextAlignmentOptions.Left, true, 5);
            var count = UiFactory.Text("Surfaces", box, 0.66f, 0.70f, 0.95f, 0.93f, "", 22, UiPalette.Teal, TextAlignmentOptions.Right, true, 2);
            var body = UiFactory.Text("Body", box, 0.05f, 0.42f, 0.95f, 0.70f, "", 28, UiPalette.Muted, TextAlignmentOptions.Left);
            var action = UiFactory.Button("Action", box, 0.27f, 0.08f, 0.73f, 0.38f, "", true);
            var foundry = UiFactory.Button("PlayInFoundry", box, 0.52f, 0.08f, 0.96f, 0.38f, "PLAY IN FOUNDRY", true);
            foundry.gameObject.SetActive(false);
            var cameraView = UiFactory.Button("CameraView", box, 0.04f, 0.08f, 0.33f, 0.38f, "CAMERA VIEW", true);
            cameraView.gameObject.SetActive(false);
            var colours = action.colors;
            colours.disabledColor = new Color(0.45f, 0.55f, 0.62f, 0.45f);
            action.colors = colours;
            var move = UiFactory.Button("MoveArena", safe, 0.73f, 0.915f, 0.875f, 1, "MOVE ARENA", false, 21);

            var hud = new GameObject("ArHud").AddComponent<ArHud>();
            UiFactory.Wire(hud, ("session", rig.Session), ("surfaces", rig.Surfaces), ("placer", rig.Placer), ("panel", group), ("title", title), ("body", body),
                ("surfaceCount", count), ("action", action), ("actionLabel", action.GetComponentInChildren<TextMeshProUGUI>()), ("move", move), ("foundry", foundry),
                ("cameraView", cameraView), ("cameraViewLabel", cameraView.GetComponentInChildren<TextMeshProUGUI>()));
            return hud;
        }

        /// <summary>Without this feature URP draws black instead of the phone's camera picture.</summary>
        public static void AddCameraBackground(UniversalRendererData renderer)
        {
            foreach (var existing in renderer.rendererFeatures) if (existing is ARBackgroundRendererFeature) return;
            var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
            feature.name = "ARBackground";
            AssetDatabase.AddObjectToAsset(feature, renderer);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id);
            var serialized = new SerializedObject(renderer);
            var features = serialized.FindProperty("m_RendererFeatures");
            var map = serialized.FindProperty("m_RendererFeatureMap");
            int index = features.arraySize;
            features.arraySize = map.arraySize = index + 1;
            features.GetArrayElementAtIndex(index).objectReferenceValue = feature;
            map.GetArrayElementAtIndex(index).longValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
        }

        private static Camera BuildCamera(Transform parent)
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(ARCameraManager), typeof(ARCameraBackground), typeof(TrackedPoseDriver)) { tag = "MainCamera" };
            go.transform.SetParent(parent, false);
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 30f;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            // Phones with a depth sensor hide robots behind real furniture. Others ignore this.
            go.AddComponent<AROcclusionManager>().requestedEnvironmentDepthMode = EnvironmentDepthMode.Medium;

            var driver = go.GetComponent<TrackedPoseDriver>();
            var position = new InputAction("Position", binding: "<XRHMD>/centerEyePosition", expectedControlType: "Vector3");
            position.AddBinding("<HandheldARInputDevice>/devicePosition");
            var rotation = new InputAction("Rotation", binding: "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion");
            rotation.AddBinding("<HandheldARInputDevice>/deviceRotation");
            driver.positionInput = new InputActionProperty(position);
            driver.rotationInput = new InputActionProperty(rotation);
            return camera;
        }

        private static GameObject BuildPlanePrefab()
        {
            var go = new GameObject("DetectedSurface", typeof(ARPlane), typeof(ARPlaneMeshVisualizer), typeof(MeshFilter), typeof(MeshRenderer), typeof(LineRenderer), typeof(MeshCollider));
            var fill = UiPalette.Teal; fill.a = 0.55f;
            var surface = Unlit("SurfaceGrid", UiSprites.Grid, fill);
            surface.mainTextureScale = Vector2.one * 4f; // One grid cell is 25 cm.
            go.GetComponent<MeshRenderer>().sharedMaterial = surface;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            var line = go.GetComponent<LineRenderer>();
            line.sharedMaterial = Unlit("SurfaceEdge", null, UiPalette.Teal);
            line.useWorldSpace = false;
            line.loop = true;
            line.widthMultiplier = 0.012f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/DetectedSurface.prefab");
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static Renderer Quad(string name, Transform parent, Material material, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 0.005f; // Keeps it from flickering against the floor grid.
            go.transform.localRotation = Quaternion.Euler(90, 0, 0);
            go.transform.localScale = Vector3.one * size;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        /// <summary>A transparent unlit material that is visible from both sides.</summary>
        internal static Material Unlit(string name, Texture texture, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetFloat("_Surface", 1);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.mainTexture = texture;
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        // A soft ring broken by evenly spaced gaps.
        private static Texture2D Ring(string name, float inner, int gaps) => PaintBoth(name, 512, p =>
        {
            float r = p.magnitude;
            float ring = Mathf.Clamp01((r - inner) * 60f) * Mathf.Clamp01((0.985f - r) * 60f);
            float turn = Mathf.Repeat((Mathf.Atan2(p.y, p.x) / (2f * Mathf.PI) + 1f) * gaps, 1f);
            float dash = Mathf.Clamp01((0.43f - Mathf.Abs(turn - 0.5f)) * 60f);
            float centre = gaps <= 4 ? Mathf.Clamp01((0.06f - r) * 60f) : 0f;
            float haze = r < inner ? r / inner * 0.10f : 0f;
            return Mathf.Max(ring * dash, Mathf.Max(centre, haze));
        }, false).texture;

        /// <summary>Generates a white texture from an opacity function over -1 to 1.</summary>
        internal static (Texture2D texture, Sprite sprite) PaintBoth(string name, int size, System.Func<Vector2, float> alpha, bool sprite)
        {
            Directory.CreateDirectory(TextureDir);
            string path = $"{TextureDir}/{name}.png";
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(alpha(new Vector2((x + 0.5f) * 2f / size - 1f, (y + 0.5f) * 2f / size - 1f)))));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return (AssetDatabase.LoadAssetAtPath<Texture2D>(path), sprite ? AssetDatabase.LoadAssetAtPath<Sprite>(path) : null);
        }

        internal static Sprite Paint(string name, int size, System.Func<Vector2, float> alpha) => PaintBoth(name, size, alpha, true).sprite;
    }
}
