using System.Collections.Generic;
using System.IO;
using ARCombatArena.Core;
using NUnit.Framework;
using UnityEngine;

namespace ARCombatArena.Tests
{
    /// <summary>The tests play with the real save location, so the developer's own progress is put back after all of them.</summary>
    [SetUpFixture]
    public sealed class SaveGuard
    {
        private const string Kept = ".before-tests";
        private readonly Dictionary<string, string> originals = new Dictionary<string, string>();

        private readonly List<string> copies = new List<string>();

        [OneTimeSetUp] public void KeepSave()
        {
            foreach (var name in new[] { "save.json", "save.json.bak" })
            {
                string path = Path.Combine(Application.persistentDataPath, name);
                // Also on disk, in case a run is cut off. A copy that is left over is never touched: a person decides which save is right.
                if (File.Exists(path + Kept)) Debug.LogWarning($"An earlier test run was cut off. The progress from before it is in {path + Kept}.");
                else if (File.Exists(path)) { File.Copy(path, path + Kept); copies.Add(path + Kept); }
                originals[path] = File.Exists(path) ? File.ReadAllText(path) : null;
            }
            if (GameRoot.Instance == null) return;
            // Whatever the player has equipped, the tests fight with the standard kit.
            var profile = GameRoot.Instance.Save.Data.profile;
            profile.primary = WeaponId.PulseRifle;
            profile.secondary = WeaponId.Sidearm;
        }

        [OneTimeTearDown] public void RestoreSave()
        {
            foreach (var pair in originals)
            {
                if (pair.Value != null) File.WriteAllText(pair.Key, pair.Value);
                else if (File.Exists(pair.Key)) File.Delete(pair.Key);
            }
            foreach (var copy in copies) File.Delete(copy);
// The game saves once more when it closes, which would write the restored file again in today's format.
            if (GameRoot.Instance != null) UnityEngine.Object.DestroyImmediate(GameRoot.Instance.gameObject);
        }
    }
}
