using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.ARCore;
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
        private const string ArCoreLoader = "UnityEngine.XR.ARCore.ARCoreLoader";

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
            // TestFlight refuses an app without the 1024-pixel store icon.
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ARCombatArena/Art/Icon/AppIcon.png");
            foreach (var kind in new[] { IconKind.Application, IconKind.Store })
                PlayerSettings.SetIcons(NamedBuildTarget.iOS, PlayerSettings.GetIconSizes(NamedBuildTarget.iOS, kind).Select(_ => icon).ToArray(), kind);
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.iOS.cameraUsageDescription = "The camera shows your surroundings so enemies can appear in the room around you.";
            // The first edge swipe reaches the game instead of closing it mid-fight.
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7; // Older and cheaper phones are 32-bit.
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)25; // The lowest this Unity version allows.
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36; // Matches the installed build tools.
            PlayerSettings.Android.bundleVersionCode = 2;
            // OpenGL ES 3 has the widest ARCore device support.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.renderOutsideSafeArea = true; // SafeAreaFitter keeps the controls clear of cutouts.

            // Windows build: a window with the iPhone 14 Pro Max aspect ratio.
            PlayerSettings.SplashScreen.show = false; // The game opens with its own logo.
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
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
            ArSceneBuilder.AddCameraBackground(renderer);
            pipeline.supportsHDR = true;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 12f; // Covers a room; a shorter distance gives sharper shadows.
            var soft = new SerializedObject(pipeline);
            soft.FindProperty("m_SoftShadowsSupported").boolValue = true;
            soft.FindProperty("m_SoftShadowQuality").intValue = (int)SoftShadowQuality.Low;
            soft.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            GraphicsSettings.defaultRenderPipeline = pipeline;
            ConfigureQuality(pipeline, pipelinePath);
        }

        /// <summary>Four quality levels, in the order of GraphicsOptions.Names. High is the pipeline every screen was designed with.</summary>
        private static void ConfigureQuality(UniversalRenderPipelineAsset high, string highPath)
        {
            var names = Core.GraphicsOptions.Names;
            var levels = new UniversalRenderPipelineAsset[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                if (i == 2) { levels[i] = high; continue; }
                string path = $"{SettingsDir}/Quality{i}.asset";
                if (AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path) == null) AssetDatabase.CopyAsset(highPath, path);
                var level = levels[i] = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                EditorUtility.CopySerialized(high, level); // Whatever changes in High reaches the others.
                level.name = "Quality" + i;
                level.renderScale = i == 0 ? 0.72f : i == 1 ? 0.88f : 1f;
                level.msaaSampleCount = i == 0 ? 1 : i == 1 ? 2 : 4;
                level.shadowDistance = i == 0 ? 8f : i == 1 ? 10f : 30f;
                level.shadowCascadeCount = i == 3 ? 3 : 1;
                var extra = new SerializedObject(level);
                extra.FindProperty("m_MainLightShadowmapResolution").intValue = i == 0 ? 512 : i == 1 ? 1024 : 4096;
                extra.FindProperty("m_SoftShadowsSupported").boolValue = i > 0;
                extra.FindProperty("m_SoftShadowQuality").intValue = (int)(i == 3 ? SoftShadowQuality.High : SoftShadowQuality.Low);
                extra.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(level);
            }

            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var list = quality.FindProperty("m_QualitySettings");
            list.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                var level = list.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = names[i];
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = levels[i];
                level.FindPropertyRelative("realtimeReflectionProbes").boolValue = true; // The menu scene captures its surroundings once, when it opens.
                level.FindPropertyRelative("vSyncCount").intValue = 1;
                level.FindPropertyRelative("globalTextureMipmapLimit").intValue = i == 0 ? 1 : 0;
                level.FindPropertyRelative("anisotropicTextures").intValue = i == 0 ? 0 : i == 3 ? 2 : 1;
                level.FindPropertyRelative("lodBias").floatValue = 2f;
                level.FindPropertyRelative("excludedTargetPlatforms").ClearArray();
            }
            quality.FindProperty("m_CurrentQuality").intValue = 2;
            var defaults = quality.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < defaults.arraySize; i++) defaults.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 2;
            quality.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.SetQualityLevel(2, false);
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
            EnableLoader(perTarget, BuildTargetGroup.iOS, NamedBuildTarget.iOS, ArKitLoader, ArKitDefine);
            EnableLoader(perTarget, BuildTargetGroup.Android, NamedBuildTarget.Android, ArCoreLoader, null); // ARCore needs no define.
            EditorUtility.SetDirty(perTarget);

            var arkit = ARKitSettings.GetOrCreateSettings();
            arkit.requirement = ARKitSettings.Requirement.Required;
            EditorUtility.SetDirty(arkit);
            ARKitSettings.currentSettings = arkit;

            // Optional: Foundry also has to run on Android phones without ARCore.
            var arcore = ARCoreSettings.GetOrCreateSettings();
            arcore.requirement = ARCoreSettings.Requirement.Optional;
            arcore.depth = ARCoreSettings.Requirement.Optional;
            EditorUtility.SetDirty(arcore);
            ARCoreSettings.currentSettings = arcore;
        }

        private static void EnableLoader(XRGeneralSettingsPerBuildTarget perTarget, BuildTargetGroup group, NamedBuildTarget named, string loader, string define)
        {
            if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
            if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
            var manager = perTarget.ManagerSettingsForBuildTarget(group);
            if (!XRPackageMetadataStore.IsLoaderAssigned(loader, group) && !XRPackageMetadataStore.AssignLoader(manager, loader, group))
                throw new BuildFailedException($"Could not enable {loader} for {group}.");
            manager.automaticLoading = true;
            manager.automaticRunning = true;
            EditorUtility.SetDirty(manager);

            if (define == null) return;
            var defines = PlayerSettings.GetScriptingDefineSymbols(named).Split(';').Where(d => d.Length > 0).ToList();
            if (!defines.Contains(define)) defines.Add(define);
            PlayerSettings.SetScriptingDefineSymbols(named, string.Join(";", defines));
        }
    }
}
