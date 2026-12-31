using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.ARKit;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.Management;

namespace ARCombatArena.EditorTools
{
    /// <summary>Applies player, rendering and XR settings. Safe to run repeatedly.</summary>
    public static class ProjectConfigurator
    {
        public const string BundleId = "com.arcombatarena.game";
        private const string SettingsDir = "Assets/ARCombatArena/Settings";
        // Batch-mode builds silently omit ARKit's native library unless this define is already saved in the project.
        public const string ArKitDefine = "UNITY_XR_ARKIT_LOADER_ENABLED";
        private const string ArKitLoader = "UnityEngine.XR.ARKit.ARKitLoader";

        public static void Apply()
        {
            ConfigurePlayer();
            ConfigureRendering();
            ConfigureXr();
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "AR Combat Arena";
            PlayerSettings.productName = "AR Combat Arena";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.statusBarHidden = true;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetArchitecture(NamedBuildTarget.iOS, 1); // ARM64
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.iOS, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
            PlayerSettings.iOS.targetOSVersionString = "16.0"; // iPhone 14 Pro Max shipped with iOS 16
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneOnly;
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK;
            PlayerSettings.iOS.buildNumber = "1";
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.cameraUsageDescription = "The camera shows your surroundings so enemies can appear in the room around you.";
            // The first edge swipe reaches the game instead of closing it mid-fight.
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All;

            // Windows build: a window with the iPhone 14 Pro Max aspect ratio.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1398;
            PlayerSettings.defaultScreenHeight = 645;
            PlayerSettings.resizableWindow = true;

            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue = 1; // Input System only
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureRendering()
        {
            Directory.CreateDirectory(SettingsDir);
            string rendererPath = SettingsDir + "/MobileRenderer.asset";
            string pipelinePath = SettingsDir + "/MobileURP.asset";

            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(renderer, rendererPath);
            }

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 25f;
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(current, false);
        }

        private static void ConfigureXr()
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget))
            {
                Directory.CreateDirectory("Assets/XR");
                perTarget = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(perTarget, "Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, perTarget, true);
            }
            if (!perTarget.HasSettingsForBuildTarget(BuildTargetGroup.iOS)) perTarget.CreateDefaultSettingsForBuildTarget(BuildTargetGroup.iOS);
            if (!perTarget.HasManagerSettingsForBuildTarget(BuildTargetGroup.iOS)) perTarget.CreateDefaultManagerSettingsForBuildTarget(BuildTargetGroup.iOS);

            if (!XRPackageMetadataStore.IsLoaderAssigned(ArKitLoader, BuildTargetGroup.iOS)
                && !XRPackageMetadataStore.AssignLoader(perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.iOS), ArKitLoader, BuildTargetGroup.iOS))
                throw new BuildFailedException("Could not enable the ARKit loader for iOS.");
            var manager = perTarget.ManagerSettingsForBuildTarget(BuildTargetGroup.iOS);
            manager.automaticLoading = true;
            manager.automaticRunning = true;
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(perTarget);

            var defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.iOS).Split(';').Where(d => d.Length > 0).ToList();
            if (!defines.Contains(ArKitDefine)) defines.Add(ArKitDefine);
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.iOS, string.Join(";", defines));

            var arkit = ARKitSettings.GetOrCreateSettings();
            arkit.requirement = ARKitSettings.Requirement.Required;
            EditorUtility.SetDirty(arkit);
            ARKitSettings.currentSettings = arkit;
        }
    }
}
