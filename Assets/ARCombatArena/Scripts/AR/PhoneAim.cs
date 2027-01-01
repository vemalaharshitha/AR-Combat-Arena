using UnityEngine;
using UnityEngine.InputSystem;

namespace ARCombatArena.AR
{
    /// <summary>
    /// Aims by turning the phone, using only its motion sensor. It knows which way the phone points but not where it is,
    /// so it is no replacement for AR tracking. Phones without the sensor aim by dragging.
    /// </summary>
    public sealed class PhoneAim
    {
        private AttitudeSensor sensor;
        private Quaternion grip;
        private float turn;
        private bool aligned;

        public bool Found => sensor != null && sensor.added;

        public void Begin()
        {
            sensor = null;
            aligned = false;
            foreach (var device in InputSystem.devices)
                if (device is AttitudeSensor found && (sensor == null || Steady(found))) sensor = found;
            if (sensor != null) InputSystem.EnableDevice(sensor);
        }

        public void End()
        {
            if (sensor != null && sensor.added) InputSystem.DisableDevice(sensor);
            sensor = null;
        }

        /// <summary>Where the phone points. The first reading becomes "straight ahead". False until the sensor answers.</summary>
        public bool TryRead(float straightAhead, float drag, out Quaternion rotation)
        {
            rotation = Quaternion.identity;
            if (sensor == null || !sensor.added) return false;
            var reading = sensor.attitude.ReadValue();
            float length = reading.x * reading.x + reading.y * reading.y + reading.z * reading.z + reading.w * reading.w;
            if (float.IsNaN(length) || length < 0.5f || sensor.lastUpdateTime <= 0) return false;
            if (!aligned)
            {
                aligned = true;
                grip = Grip(reading);
                turn = straightAhead - ToUnity(reading * grip).eulerAngles.y;
            }
            turn += drag;
            rotation = Quaternion.Euler(0, turn, 0) * ToUnity(reading * grip);
            return true;
        }

        /// <summary>
        /// Sensors report in a right-handed world with X east, Y north and Z up, and a screen with X right, Y up and Z
        /// towards the player. Unity's camera looks the other way, along the back of the phone.
        /// </summary>
        public static Quaternion ToUnity(Quaternion attitude)
        {
            Vector3 ahead = attitude * Vector3.back, up = attitude * Vector3.up;
            return Quaternion.LookRotation(new Vector3(ahead.x, ahead.z, ahead.y), new Vector3(up.x, up.z, up.y));
        }

        /// <summary>
        /// Some tablets count their turns from landscape instead of portrait, so the picture would lie on its side.
        /// The player holds the screen upright, which shows the quarter turn that is missing.
        /// </summary>
        public static Quaternion Grip(Quaternion attitude)
        {
            int best = 0;
            float highest = (attitude * Vector3.up).z + 0.35f; // Only a clear difference counts; a phone lying flat shows none.
            for (int quarter = 1; quarter < 4; quarter++)
            {
                float height = (attitude * Quaternion.AngleAxis(quarter * 90f, Vector3.forward) * Vector3.up).z;
                if (height > highest) { highest = height; best = quarter; }
            }
            return Quaternion.AngleAxis(best * 90f, Vector3.forward);
        }

        // This one ignores the compass, which metal and magnets indoors would pull aside.
        private static bool Steady(AttitudeSensor found)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return found is UnityEngine.InputSystem.Android.AndroidGameRotationVector;
#else
            return false;
#endif
        }
    }
}
