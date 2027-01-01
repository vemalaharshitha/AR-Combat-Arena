using System;
using System.IO;
using System.Linq;
using ARCombatArena.Core;
using ARCombatArena.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ARCombatArena.Tests
{
    public sealed class ProjectSetupTests
    {
        [Test] public void Catalog_HasEveryModeOnce_AndAllArePlayable()
        {
            var modes = AssetDatabase.LoadAssetAtPath<GameObject>(FoundationBuilder.GameRootPath).GetComponent<GameRoot>().Modes.Modes;
            CollectionAssert.AreEquivalent(Enum.GetValues(typeof(GameModeId)), modes.Select(m => m.Id).ToArray());
            foreach (var mode in modes)
            {
                Assert.IsNotEmpty(mode.DisplayName);
                Assert.IsNotEmpty(mode.Description);
                Assert.IsTrue(mode.IsSelectable, mode.DisplayName);
            }
        }

        [Test] public void BuildSettings_ListEveryScene_StartingWithBoot()
        {
            var expected = Enum.GetValues(typeof(SceneId)).Cast<SceneId>().Select(FoundationBuilder.ScenePath).ToArray();
            CollectionAssert.AreEqual(expected, EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray());
            foreach (var path in expected) Assert.IsTrue(File.Exists(path), path);
        }

        // A normal of zero makes the lighting divide by zero: a stray bright dot, or a white glare once bloom spreads it.
        [Test] public void Models_HaveAProperNormalAndTangentEverywhere()
        {
            var meshes = AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/ARCombatArena" }).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Mesh>().ToArray();
            Assert.Greater(meshes.Length, 20);
            foreach (var mesh in meshes)
            {
                Assert.AreEqual(mesh.vertexCount, mesh.normals.Length, mesh.name);
                Assert.AreEqual(0, mesh.normals.Count(n => !(Mathf.Abs(n.magnitude - 1f) < 0.02f)), mesh.name + " has broken normals");
                Assert.AreEqual(0, mesh.tangents.Count(t => !(Mathf.Abs(((Vector3)t).magnitude - 1f) < 0.02f)), mesh.name + " has broken tangents");
            }
        }

        [Test] public void Scenes_HaveNoMissingScriptsOrReferences([Values] SceneId id)
        {
            var scene = EditorSceneManager.OpenScene(FoundationBuilder.ScenePath(id));
            var behaviours = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
            Assert.IsNotEmpty(behaviours);
            foreach (var behaviour in behaviours)
            {
                Assert.IsNotNull(behaviour, "Missing script in " + id);
                if (behaviour.GetType().Namespace?.StartsWith("ARCombatArena") != true) continue;
                var property = new SerializedObject(behaviour).GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference)
                        Assert.IsNotNull(property.objectReferenceValue, $"{id}: {behaviour.name}.{property.propertyPath}");
            }
        }

        [Test] public void Prefabs_HaveNoMissingScriptsOrReferences()
        {
            // Only the boss has a core to shoot at, and a data core is walked into, so it is not solid.
            var empty = new System.Collections.Generic.List<string> { "Chaser.Enemy.core", "Shooter.Enemy.core", "Rival.Enemy.core", "ObjectiveCore.Objective.solid" };
            // Robots that walk have no wings, eye or smoke. Drones have an eye in place of a core; the Overseer's eye is its core.
            foreach (var walks in new[] { "Chaser", "Shooter", "Boss", "Rival" }) empty.AddRange(new[] { walks + ".Enemy.flight", walks + ".Enemy.sensor", walks + ".RobotView.damageSmoke" });
            empty.AddRange(new[] { "Scout.Enemy.core", "Assault.Enemy.core", "Heavy.Enemy.core", "Stealth.Enemy.core", "Overseer.Enemy.sensor" });
            var found = new System.Collections.Generic.List<string>();
            int prefabs = 0;
            void Check(Object target, string name)
            {
                if (target.GetType().Namespace?.StartsWith("ARCombatArena") != true) return;
                var property = new SerializedObject(target).GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue == null)
                        found.Add($"{name}.{target.GetType().Name}.{property.propertyPath}");
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/ARCombatArena" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                prefabs++;
                foreach (var behaviour in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    Assert.IsTrue(behaviour != null, "Missing script in " + prefab.name);
                    Check(behaviour, prefab.name);
                }
            }
            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/ARCombatArena" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) Check(asset, asset.name);
            }
            Assert.Greater(prefabs, 5);
            CollectionAssert.AreEquivalent(empty, found);
        }

        [Test] public void Rendering_UsesUrpAtEveryQualityLevel()
        {
            Assert.IsInstanceOf<UniversalRenderPipelineAsset>(GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++)
                Assert.IsInstanceOf<UniversalRenderPipelineAsset>(QualitySettings.GetRenderPipelineAssetAt(i), QualitySettings.names[i]);
        }

        [Test] public void Android_IsConfiguredForLandscapeARCore()
        {
            Assert.IsTrue(XRPackageMetadataStore.IsLoaderAssigned("UnityEngine.XR.ARCore.ARCoreLoader", BuildTargetGroup.Android));
            var manager = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android).Manager;
            Assert.IsTrue(manager.automaticLoading && manager.automaticRunning, "XR must start with the app");
            Assert.AreEqual(ProjectConfigurator.BundleId, PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android));
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.AreEqual(AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7, PlayerSettings.Android.targetArchitectures);
            CollectionAssert.AreEqual(new[] { GraphicsDeviceType.OpenGLES3 }, PlayerSettings.GetGraphicsAPIs(BuildTarget.Android));
        }

        [Test] public void IOS_IsConfiguredForLandscapeARKit()
        {
            Assert.IsTrue(XRPackageMetadataStore.IsLoaderAssigned("UnityEngine.XR.ARKit.ARKitLoader", BuildTargetGroup.iOS));
            var manager = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.iOS).Manager;
            Assert.IsTrue(manager.automaticLoading && manager.automaticRunning, "XR must start with the app");
            CollectionAssert.Contains(PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.iOS).Split(';'), ProjectConfigurator.ArKitDefine);
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS));
            Assert.AreEqual(1, PlayerSettings.GetArchitecture(NamedBuildTarget.iOS));
            CollectionAssert.AreEqual(new[] { GraphicsDeviceType.Metal }, PlayerSettings.GetGraphicsAPIs(BuildTarget.iOS));
            Assert.IsNotEmpty(PlayerSettings.iOS.cameraUsageDescription);
            Assert.AreEqual(UIOrientation.AutoRotation, PlayerSettings.defaultInterfaceOrientation);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft && PlayerSettings.allowedAutorotateToLandscapeRight);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown);
        }

        [Test] public void IOS_HasEveryIcon_IncludingTheStoreIcon()
        {
            foreach (var kind in new[] { IconKind.Application, IconKind.Store })
            {
                var icons = PlayerSettings.GetIcons(NamedBuildTarget.iOS, kind);
                Assert.IsNotEmpty(icons, kind.ToString());
                CollectionAssert.AllItemsAreNotNull(icons, kind.ToString());
            }
        }
    }
}
