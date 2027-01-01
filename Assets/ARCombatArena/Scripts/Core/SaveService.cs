using System;
using System.IO;
using UnityEngine;

namespace ARCombatArena.Core
{
    /// <summary>
    /// Offline storage. Writes go to a temporary file first and the previous save is kept as a backup,
    /// so an interrupted write cannot destroy the player's progress.
    /// </summary>
    public sealed class SaveService
    {
        private readonly string path;
        private string BackupPath => path + ".bak";
        private string TempPath => path + ".tmp";

        public SaveData Data { get; private set; } = new SaveData();

        public SaveService(string directory)
        {
            Directory.CreateDirectory(directory);
            path = Path.Combine(directory, "save.json");
        }

        public void Load()
        {
            if (TryRead(path, out var data)) { Data = data; Data.profile.Repair(); return; }
            if (TryRead(BackupPath, out data))
            {
                Debug.LogWarning("[Save] Main save was missing or unreadable; restored the backup.");
                Data = data;
                Data.profile.Repair();
                return;
            }
            Data = new SaveData();
            Data.profile.Repair();
        }

        public bool Save()
        {
            try
            {
                File.WriteAllText(TempPath, JsonUtility.ToJson(Data, true));
                // An unreadable main file must not replace a good backup.
                if (TryRead(path, out _)) File.Copy(path, BackupPath, true);
                if (File.Exists(path)) File.Delete(path);
                File.Move(TempPath, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[Save] Could not write save file: {e.Message}");
                return false;
            }
        }

        private static bool TryRead(string file, out SaveData data)
        {
            data = null;
            if (!File.Exists(file)) return false;
            try { data = JsonUtility.FromJson<SaveData>(File.ReadAllText(file)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException) { return false; }
            // Saves from a newer build are not understood by this one.
            return data != null && data.version >= 1 && data.version <= SaveData.CurrentVersion
                && data.profile != null && data.settings != null;
        }
    }
}
