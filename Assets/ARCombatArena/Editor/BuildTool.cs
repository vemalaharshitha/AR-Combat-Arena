using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ARCombatArena.EditorTools
{
    /// <summary>Command-line builds. On Windows the iOS target only produces an Xcode project.</summary>
    public static class BuildTool
    {
        [MenuItem("AR Combat Arena/Build Windows")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/ARCombatArena.exe");

        [MenuItem("AR Combat Arena/Export iOS Xcode Project")]
        public static void ExportIOS()
        {
            const string output = "Builds/iOS";
            Build(BuildTarget.iOS, output);
            // Unity reports success even when ARKit was left out, and AR would then fail only on the phone.
            if (!Directory.EnumerateFiles(output, "libUnityARKit.a", SearchOption.AllDirectories).Any())
                throw new BuildFailedException("The iOS export does not contain libUnityARKit.a.");
            Debug.Log("[Build] ARKit native library is included.");
        }

        [MenuItem("AR Combat Arena/Build Android APK")]
        public static void Android()
        {
            const string output = "Builds/Android/ARCombatArena.apk";
            EditorUserBuildSettings.buildAppBundle = false;
            // The ARCore package logs these for unusable images in its own test folder. They do not affect the APK.
            Build(BuildTarget.Android, output, message => message.StartsWith("Unable to score image: "));
            using (var apk = ZipFile.OpenRead(output))
                foreach (var chip in new[] { "arm64-v8a", "armeabi-v7a" })
                    foreach (var library in new[] { "libUnityARCore.so", "libil2cpp.so" })
                        if (!apk.Entries.Any(e => e.FullName == $"lib/{chip}/{library}"))
                            throw new BuildFailedException($"The APK does not contain {library} for {chip}.");
            Debug.Log("[Build] ARCore native library is included.");
        }

        private static void Build(BuildTarget target, string output, System.Func<string, bool> harmless = null)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target)
            });
            var summary = report.summary;
            Debug.Log($"[Build] {target}: {summary.result}, errors {summary.totalErrors}, warnings {summary.totalWarnings}, {summary.totalSize / 1048576} MB");
            // A failing post-process step still reports Succeeded, so errors are checked as well.
            int ignored = harmless == null ? 0 : report.steps.SelectMany(s => s.messages).Count(m => m.type == LogType.Error && harmless(m.content));
            if (ignored > 0) Debug.Log($"[Build] {ignored} of those errors are known and harmless.");
            if (summary.result != BuildResult.Succeeded || summary.totalErrors > ignored) throw new BuildFailedException($"{target} build failed.");
        }
    }
}
