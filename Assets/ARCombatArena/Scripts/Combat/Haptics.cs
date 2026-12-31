#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ARCombatArena.Combat
{
    public enum Haptic { Light = 0, Medium = 1, Heavy = 2 }

    /// <summary>Short vibrations. Does nothing on devices without them.</summary>
    public static class Haptics
    {
        public static bool Enabled = true;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void ArenaHaptic(int strength);
        private static void Fire(Haptic strength) => ArenaHaptic((int)strength);
#elif UNITY_ANDROID && !UNITY_EDITOR
        private static UnityEngine.AndroidJavaObject vibrator;

        private static void Fire(Haptic strength)
        {
            if (vibrator == null)
                using (var player = new UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<UnityEngine.AndroidJavaObject>("currentActivity"))
                    vibrator = activity.Call<UnityEngine.AndroidJavaObject>("getSystemService", "vibrator");
            if (vibrator == null) return;
            long[] milliseconds = { 12, 28, 60 };
            int[] amplitude = { 60, 140, 255 };
            using (var effects = new UnityEngine.AndroidJavaClass("android.os.VibrationEffect"))
            using (var effect = effects.CallStatic<UnityEngine.AndroidJavaObject>("createOneShot", milliseconds[(int)strength], amplitude[(int)strength]))
                vibrator.Call("vibrate", effect);
        }

        // Unity adds the VIBRATE permission only when this call exists in the code.
        private static void KeepPermission() => UnityEngine.Handheld.Vibrate();
#else
        private static void Fire(Haptic strength) { }
#endif

        public static void Play(Haptic strength) { if (Enabled) Fire(strength); }
    }
}
