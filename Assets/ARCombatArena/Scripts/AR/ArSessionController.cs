using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARCombatArena.AR
{
    /// <summary>Starts the AR session once the device and the camera are ready, and reports the current phase.</summary>
    public sealed class ArSessionController : MonoBehaviour
    {
        [Tooltip("Disabled in the scene, so the camera does not start before permission is settled.")]
        [SerializeField] private ARSession session;

        private readonly ArFlow flow = new ArFlow();
        private ArSupport support = ArSupport.Checking;

        public ArPhase Phase => flow.Phase;
        public bool OfferRescan => flow.OfferRescan;
        public NotTrackingReason LostReason => ARSession.notTrackingReason;

        public event Action<ArPhase, ArPhase> PhaseChanged;

        // Players hold the phone for minutes without touching it, so it must not dim or lock.
        private void OnEnable() => Screen.sleepTimeout = SleepTimeout.NeverSleep;
        private void OnDisable() => Screen.sleepTimeout = SleepTimeout.SystemSetting;

        private IEnumerator Start()
        {
            yield return ARSession.CheckAvailability();
            // Android phones may still have to download Google Play Services for AR.
            if (ARSession.state == ARSessionState.NeedsInstall) yield return ARSession.Install();
            if (ARSession.state == ARSessionState.Unsupported || ARSession.state == ARSessionState.NeedsInstall)
            {
                support = ArSupport.Unsupported;
                yield break;
            }

            if (CameraPermission.Current == CameraAccess.NotAsked) CameraPermission.Request();
            while (CameraPermission.Current != CameraAccess.Allowed) yield return null; // Settings can change this later.
            support = ArSupport.Supported;
            session.enabled = true;
        }

        private void Update() => Apply(() => flow.Tick(Time.unscaledTimeAsDouble, new ArReadings
        {
            Support = support,
            CameraDenied = CameraPermission.Current == CameraAccess.Refused,
            Tracking = session.enabled && ARSession.state == ARSessionState.SessionTracking
        }));

        public bool BeginPlacing() => Apply(flow.BeginPlacing);
        public bool FinishPlacing(bool anchored) => Apply(() => flow.FinishPlacing(anchored));

        /// <summary>Returns to scanning. After lost tracking the old map is useless, so the session starts over.</summary>
        public bool Rescan()
        {
            bool lost = flow.Phase == ArPhase.TrackingLost;
            if (!Apply(flow.Rescan)) return false;
            if (lost) session.Reset();
            return true;
        }

        private bool Apply(Func<bool> change)
        {
            var before = flow.Phase;
            bool result = change();
            if (flow.Phase != before) PhaseChanged?.Invoke(before, flow.Phase);
            return result;
        }

        private void Apply(Action change) => Apply(() => { change(); return true; });
    }
}
