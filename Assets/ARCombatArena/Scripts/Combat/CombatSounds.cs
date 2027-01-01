using System;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>Every moment in combat that makes a sound.</summary>
    public enum CombatSound
    {
        PlayerShot, EmptyMagazine, Reload, RobotHit, RobotDestroyed, RobotAppears,
        RobotWarning, RobotShot, PlayerHurt, WaveStart, WaveClear, ArenaPlaced,
        SidearmShot, BreacherShot, LongshotShot, WeaponSwitch,
        ArcShot, TargetLock, CriticalHit, ComboUp, ScanPulse, ScanComplete, BossPhase
    }

    /// <summary>Maps each combat moment to its clip and playback settings.</summary>
    [CreateAssetMenu(menuName = "AR Combat Arena/Combat Sounds")]
    public sealed class CombatSounds : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public CombatSound sound;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
            [Tooltip("Random pitch change, so repeated sounds do not feel mechanical.")]
            [Range(0f, 0.3f)] public float pitchSpread;
            [Tooltip("Plays from the robot's place in the room instead of inside the player's head.")]
            public bool spatial;
        }

        public Entry[] entries = Array.Empty<Entry>();

        public bool TryGet(CombatSound sound, out Entry entry)
        {
            foreach (var candidate in entries)
                if (candidate.sound == sound && candidate.clip != null) { entry = candidate; return true; }
            entry = default;
            return false;
        }

        /// <summary>Clip file name and settings for each moment; the asset is generated from this.</summary>
        public static (string clip, float volume, float pitchSpread, bool spatial) Default(CombatSound sound)
        {
            switch (sound)
            {
                case CombatSound.PlayerShot: return ("Shot", 0.55f, 0.05f, false);
                case CombatSound.EmptyMagazine: return ("Empty", 0.6f, 0f, false);
                case CombatSound.Reload: return ("Reload", 0.7f, 0f, false);
                case CombatSound.RobotHit: return ("Impact", 0.7f, 0.12f, true);
                case CombatSound.RobotDestroyed: return ("Explosion", 1f, 0.08f, true);
                case CombatSound.RobotAppears: return ("Appear", 0.7f, 0.06f, true);
                case CombatSound.RobotWarning: return ("Warning", 0.8f, 0f, true);
                case CombatSound.RobotShot: return ("EnemyShot", 0.8f, 0.06f, true);
                case CombatSound.PlayerHurt: return ("Hurt", 0.9f, 0.04f, false);
                case CombatSound.WaveStart: return ("WaveStart", 0.8f, 0f, false);
                case CombatSound.WaveClear: return ("WaveClear", 0.8f, 0f, false);
                case CombatSound.ArenaPlaced: return ("Place", 0.8f, 0f, false);
                case CombatSound.SidearmShot: return ("ShotSidearm", 0.6f, 0.05f, false);
                case CombatSound.BreacherShot: return ("ShotBreacher", 0.75f, 0.04f, false);
                case CombatSound.LongshotShot: return ("ShotLongshot", 0.8f, 0.03f, false);
                case CombatSound.WeaponSwitch: return ("Switch", 0.6f, 0.04f, false);
                case CombatSound.ArcShot: return ("ShotArc", 0.5f, 0.06f, false);
                case CombatSound.TargetLock: return ("Lock", 0.35f, 0f, false);
                case CombatSound.CriticalHit: return ("Critical", 0.6f, 0.03f, false);
                case CombatSound.ComboUp: return ("Combo", 0.6f, 0f, false);
                case CombatSound.ScanPulse: return ("ScanPulse", 0.4f, 0.03f, false);
                case CombatSound.ScanComplete: return ("ScanComplete", 0.7f, 0f, false);
                case CombatSound.BossPhase: return ("BossPhase", 0.9f, 0f, false);
                default: throw new ArgumentOutOfRangeException(nameof(sound));
            }
        }
    }
}
