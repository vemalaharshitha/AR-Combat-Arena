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
        private const float WalkSpeed = 1.8f;
        private const float BodyRadius = 0.3f;
        private const float DegreesPerPixel = 0.1f;

        [SerializeField] private Transform arena;
        [SerializeField] private Transform start;
        [SerializeField] private Vector2 halfSize = new Vector2(3.6f, 3.6f);
        [SerializeField] private CombatDirector director;

        private Camera viewer;
        private float yaw, pitch;

        public Transform Arena => arena;
        public bool Entered { get; private set; }

        public void Enter(Camera arCamera)
        {
            if (Entered) return;
            Entered = true;
            viewer = arCamera;
            gameObject.SetActive(true);
            // The AR parts would keep fighting over the camera.
            viewer.GetComponent<TrackedPoseDriver>().enabled = false;
            viewer.GetComponent<ARCameraBackground>().enabled = false;
            viewer.fieldOfView = 60f;
            yaw = start.eulerAngles.y;
            pitch = 8f;
            viewer.transform.SetPositionAndRotation(start.position + Vector3.up * EyeHeight, Quaternion.Euler(pitch, yaw, 0));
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

        private void OnDisable() => LockCursor(false);

        private void Look()
        {
            Vector2 drag = Vector2.zero;
            if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null) drag = Mouse.current.delta.ReadValue();
            else if (Touchscreen.current != null)
                foreach (var touch in Touchscreen.current.touches)
                    if (touch.press.isPressed && touch.startPosition.ReadValue().x < Screen.width * 0.6f) drag = touch.delta.ReadValue();
            yaw += drag.x * DegreesPerPixel;
            pitch = Mathf.Clamp(pitch - drag.y * DegreesPerPixel, -70f, 70f);
            viewer.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        }

        private void Walk()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            var input = new Vector3((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0), 0, (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
            if (input == Vector3.zero) return;
            Vector3 step = Quaternion.Euler(0, yaw, 0) * input.normalized * (WalkSpeed * Time.deltaTime);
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
