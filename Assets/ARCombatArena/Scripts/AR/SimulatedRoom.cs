using ARCombatArena.Combat;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.ARFoundation;

namespace ARCombatArena.AR
{
    /// <summary>
    /// A virtual room for computers and phones without AR. Mouse and WASD, or a dragged finger, replace moving the phone.
    /// </summary>
    public sealed class SimulatedRoom : MonoBehaviour
    {
        private const float EyeHeight = 1.5f;
        public const float BodyRadius = 0.3f;
        private const float DegreesPerPixel = 0.1f;
        private const float CameraFieldOfView = 45f; // Close to that of an ordinary phone camera held sideways.

        [SerializeField] private Transform arena;
        [SerializeField] private Transform start;
        [SerializeField] private Vector2 halfSize = new Vector2(3.6f, 3.6f);
        [SerializeField, Min(0.1f)] private float walkSpeed = 1.8f;
        [SerializeField] private CombatDirector director;
        [SerializeField] private TouchStick stick;

        private Camera viewer;
        private float yaw, pitch;
        private PhoneAim aim;

        public Transform Arena => arena;
        public float WalkSpeed => walkSpeed;
        public bool Entered { get; private set; }
        /// <summary>Without walls, in front of the camera picture.</summary>
        public bool Open { get; private set; }
        public bool TurnsWithPhone => aim != null && aim.Found;

        /// <param name="open">Leaves the walls and furniture away, so the camera picture shows around the robots.</param>
        public void Enter(Camera arCamera, bool open = false)
        {
            if (Entered) return;
            Entered = true;
            viewer = arCamera;
            gameObject.SetActive(true);
            // The AR parts would keep fighting over the camera.
            if (viewer.TryGetComponent<TrackedPoseDriver>(out var driver)) driver.enabled = false;
            if (viewer.TryGetComponent<ARCameraBackground>(out var background)) background.enabled = false;
            stick.gameObject.SetActive(Application.isMobilePlatform);
            viewer.fieldOfView = open ? CameraFieldOfView : 60f;
            Open = open;
            if (open)
            {
                foreach (var part in GetComponentsInChildren<Renderer>()) part.enabled = false;
                foreach (var part in GetComponentsInChildren<Collider>()) part.enabled = false;
                aim = new PhoneAim();
                aim.Begin();
            }
            yaw = start.eulerAngles.y;
            pitch = 8f;
            var session = Core.GameRoot.Instance != null ? Core.GameRoot.Instance.Game.Session : null;
            bool middle = session != null && session.Surrounded; // Robots need room on every side of the player.
            viewer.transform.SetPositionAndRotation((middle ? arena.position : start.position) + Vector3.up * EyeHeight, Quaternion.Euler(pitch, yaw, 0));
        }

        public bool IsClearAir(Vector3 spot, float radius)
        {
            if (Open) return true;
            Vector3 local = spot - transform.position;
            if (Mathf.Abs(local.x) > halfSize.x - radius || Mathf.Abs(local.z) > halfSize.y - radius) return false;
            foreach (var other in Physics.OverlapSphere(spot, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (other.GetComponentInParent<Enemy>() == null) return false;
            return true;
        }

        public bool IsClear(Vector3 spot, float radius)
        {
            Vector3 local = spot - transform.position;
            if (Mathf.Abs(local.x) > halfSize.x - radius || Mathf.Abs(local.z) > halfSize.y - radius) return false;
            foreach (var other in Physics.OverlapSphere(spot + Vector3.up * (radius + 0.1f), radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (other.GetComponentInParent<Enemy>() == null) return false;
            return true;
        }

        private void Update()
        {
            if (!Entered) return;
            bool playing = director.State == FightState.Fighting && Time.timeScale > 0f;
            LockCursor(playing && Mouse.current != null && Application.isFocused && !Application.isMobilePlatform);
            if (Time.timeScale <= 0f) return;
            Look();
            Walk();
        }

        private void OnDisable()
        {
            LockCursor(false);
            aim?.End();
        }

        private void Look()
        {
            Vector2 drag = Vector2.zero;
            var settings = Core.GameRoot.Instance != null ? Core.GameRoot.Instance.Save.Data.settings : null;
            float mouse = settings != null ? settings.mouseSensitivity : 1f, touchSpeed = settings != null ? settings.touchSensitivity : 1f;
            if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null) drag = Mouse.current.delta.ReadValue() * mouse;
            else if (Touchscreen.current != null)
                foreach (var touch in Touchscreen.current.touches)
                    // The left side belongs to the stick. Dragging from the FIRE button aims while shooting.
                    if (touch.press.isPressed && touch.startPosition.ReadValue().x > Screen.width * 0.35f) drag = touch.delta.ReadValue() * touchSpeed;
            if (settings != null && settings.invertLook) drag.y = -drag.y;
            if (aim != null && aim.TryRead(yaw, drag.x * DegreesPerPixel, out var held))
            {
                viewer.transform.rotation = held;
                yaw = held.eulerAngles.y;
                return;
            }
            yaw += drag.x * DegreesPerPixel;
            pitch = Mathf.Clamp(pitch - drag.y * DegreesPerPixel, -70f, 70f);
            viewer.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        }

        private void Walk()
        {
            var keys = Keyboard.current;
            var input = new Vector3(stick.Value.x, 0, stick.Value.y);
            if (keys != null) input += new Vector3((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0), 0, (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
            if (input == Vector3.zero) return;
            Vector3 step = Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(input, 1f) * (walkSpeed * Time.deltaTime);
            // Each axis on its own, so the player slides along walls instead of sticking.
            Step(new Vector3(step.x, 0, 0));
            Step(new Vector3(0, 0, step.z));
        }

        private void Step(Vector3 step)
        {
            Vector3 floor = viewer.transform.position + step;
            floor.y = transform.position.y;
            if (IsClear(floor, BodyRadius)) viewer.transform.position += step;
        }

        private static void LockCursor(bool locked)
        {
            var wanted = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState == wanted) return;
            Cursor.lockState = wanted;
            Cursor.visible = !locked;
        }
    }
}
