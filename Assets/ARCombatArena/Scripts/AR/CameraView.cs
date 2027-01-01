using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.AR
{
    public enum CameraViewState { Off, Asking, Refused, Starting, Failed, On }

    /// <summary>
    /// The live camera picture behind the robots, for phones that cannot run AR. Nothing here measures the room:
    /// the robots do not know the real floor or furniture, and the game tells the player so.
    /// </summary>
    public sealed class CameraView : MonoBehaviour
    {
        private const float StartTimeout = 8f;

#if UNITY_EDITOR || !(UNITY_ANDROID || UNITY_IOS)
        /// <summary>Lets a test stand in for the camera picture. It does not exist on phones.</summary>
        public static Texture Pretend;
#else
        private const Texture Pretend = null;
#endif

        private WebCamTexture feed;
        private RawImage picture;

        /// <summary>Computers keep the training room, where the mouse aims.</summary>
        public static bool Possible => Application.isMobilePlatform || Pretend != null;
        public CameraViewState State { get; private set; }
        public RawImage Picture => picture;

        private void Update()
        {
            if (State == CameraViewState.Refused && CameraPermission.Current == CameraAccess.Allowed) State = CameraViewState.Off;
            if (State == CameraViewState.On) Fit();
        }

        /// <summary>Settles the permission, starts the camera on the back and shows its picture.</summary>
        public IEnumerator Open(Camera viewer)
        {
            if (State == CameraViewState.Asking || State == CameraViewState.Starting || State == CameraViewState.On) yield break;
            State = CameraViewState.Asking;
            if (CameraPermission.Current == CameraAccess.NotAsked) CameraPermission.Request();
            while (CameraPermission.Current == CameraAccess.NotAsked) yield return null;
            if (CameraPermission.Current != CameraAccess.Allowed) { State = CameraViewState.Refused; yield break; }

            State = CameraViewState.Starting;
            Texture source = Pretend;
            if (source == null)
            {
                if (!Choose(WebCamTexture.devices, out string device)) { State = CameraViewState.Failed; yield break; }
                feed = new WebCamTexture(device, 1280, 720, 30);
                feed.Play();
                // The size stays at a 16-pixel stand-in until the first real picture.
                for (float waited = 0f; feed.width <= 16; waited += Time.unscaledDeltaTime)
                {
                    if (waited > StartTimeout) { Close(); State = CameraViewState.Failed; yield break; }
                    yield return null;
                }
                source = feed;
            }
            Show(viewer, source);
            State = CameraViewState.On;
        }

        private static bool Choose(WebCamDevice[] devices, out string name)
        {
            name = null;
            foreach (var device in devices)
                if (!device.isFrontFacing) { name = device.name; break; } // Phones list their main camera first.
            if (name == null && devices.Length > 0) name = devices[0].name;
            return name != null;
        }

        private void Show(Camera viewer, Texture source)
        {
            var canvas = new GameObject("CameraPicture", typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = viewer;
            canvas.planeDistance = viewer.farClipPlane * 0.95f; // Behind everything else.
            canvas.sortingOrder = -1000;
            picture = new GameObject("Picture", typeof(RawImage)).GetComponent<RawImage>();
            picture.transform.SetParent(canvas.transform, false);
            picture.texture = source;
            picture.raycastTarget = false;
            Fit();
        }

        private void Fit()
        {
            int angle = feed != null ? feed.videoRotationAngle : 0;
            var screen = ((RectTransform)picture.transform.parent).rect.size;
            picture.rectTransform.sizeDelta = Cover(screen, new Vector2(picture.texture.width, picture.texture.height), angle);
            picture.rectTransform.localEulerAngles = new Vector3(0, 0, -angle);
            picture.uvRect = feed != null && feed.videoVerticallyMirrored ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
        }

        /// <summary>Size of the picture, before it is turned, that fills the whole screen without stretching.</summary>
        public static Vector2 Cover(Vector2 screen, Vector2 picture, int angle)
        {
            bool sideways = Mathf.Abs(angle) % 180 == 90;
            float width = sideways ? picture.y : picture.x, height = sideways ? picture.x : picture.y;
            return picture * Mathf.Max(screen.x / width, screen.y / height);
        }

        // Another app may have taken the camera in the meantime.
        private void OnApplicationPause(bool paused) { if (!paused && feed != null && !feed.isPlaying) feed.Play(); }

        private void OnDestroy() { Close(); State = CameraViewState.Off; }

        private void Close()
        {
            if (feed == null) return;
            feed.Stop();
            Destroy(feed);
            feed = null;
        }
    }
}
