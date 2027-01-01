#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ARCombatArena.AR
{
    public enum CameraAccess { NotAsked = 0, Allowed = 1, Refused = 2 }

    /// <summary>Asks the operating system about the camera. See ArenaCameraPermission.mm for why iOS needs its own code.</summary>
    public static class CameraPermission
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int ArenaCameraPermission();
        [DllImport("__Internal")] private static extern void ArenaRequestCamera();

        public static CameraAccess Current => (CameraAccess)ArenaCameraPermission();
        public static void Request() => ArenaRequestCamera();
        public static void OpenSettings() => UnityEngine.Application.OpenURL("app-settings:");
#elif UNITY_ANDROID && !UNITY_EDITOR
        private static bool answered;

        public static CameraAccess Current =>
            UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera) ? CameraAccess.Allowed
            : answered ? CameraAccess.Refused : CameraAccess.NotAsked;

        public static void Request()
        {
            var callbacks = new UnityEngine.Android.PermissionCallbacks();
            callbacks.PermissionGranted += _ => answered = true;
            callbacks.PermissionDenied += _ => answered = true;
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera, callbacks);
        }

        public static void OpenSettings()
        {
            using (var player = new UnityEngine.AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<UnityEngine.AndroidJavaObject>("currentActivity"))
            using (var uriClass = new UnityEngine.AndroidJavaClass("android.net.Uri"))
            using (var uri = uriClass.CallStatic<UnityEngine.AndroidJavaObject>("fromParts", "package", UnityEngine.Application.identifier, null))
            using (var intent = new UnityEngine.AndroidJavaObject("android.content.Intent", "android.settings.APPLICATION_DETAILS_SETTINGS", uri))
                activity.Call("startActivity", intent);
        }
#else
        // The Editor's simulated rooms and Windows builds use no camera.
        /// <summary>Lets a test refuse the camera. It does not exist on phones.</summary>
        public static CameraAccess? Pretend;
        public static CameraAccess Current => Pretend ?? CameraAccess.Allowed;
        public static void Request() { }
        public static void OpenSettings() { }
#endif
    }
}
