using UnityEngine.XR.ARSubsystems;

namespace ARCombatArena.AR
{
    /// <summary>What the player is told in each AR phase. One short instruction at a time.</summary>
    public static class ArMessages
    {
        public static (string title, string body) For(ArPhase phase, int surfaces, SpotProblem problem, NotTrackingReason reason)
        {
            switch (phase)
            {
                case ArPhase.Checking: return ("STARTING CAMERA", "Hold your phone up and look around the room.");
                case ArPhase.Unsupported: return ("AR IS NOT AVAILABLE", "Play the same fights in the Foundry, or in the virtual training room.");
                case ArPhase.PermissionDenied: return ("CAMERA ACCESS IS OFF", "Allow the camera in Settings, or play in the virtual Foundry.");
                case ArPhase.Scanning: return surfaces == 0
                    ? ("SCAN THE FLOOR", Hint(reason) ?? "Point at the floor and move your phone slowly from side to side.")
                    : problem == SpotProblem.None ? ("READY TO PLACE", "Make sure you have space to move, then place the arena.")
                    : ("CHOOSE A SPOT", Advice(problem));
                case ArPhase.Placing: return ("LOCKING ARENA", "Hold still for a moment.");
                case ArPhase.TrackingLost: return ("TRACKING LOST", Hint(reason) ?? "Point your phone back at the arena.");
                default: return ("", "");
            }
        }

        /// <summary>For phones without AR. It says what Camera View cannot do, so nobody takes it for AR.</summary>
        public static (string title, string body) ForCameraView(CameraViewState state)
        {
            switch (state)
            {
                case CameraViewState.Asking:
                case CameraViewState.Starting: return ("STARTING CAMERA", "Hold your phone up and look around the room.");
                case CameraViewState.Refused: return ("CAMERA ACCESS IS OFF", "Allow the camera in Settings, or play in the virtual Foundry.");
                case CameraViewState.Failed: return ("THE CAMERA DID NOT START", "Close other apps that use the camera and try again, or play in the Foundry.");
                default: return ("AR IS NOT AVAILABLE", "Camera View still shows robots in front of your camera, without floor tracking. Turn your phone or drag to aim.");
            }
        }

        private static string Advice(SpotProblem problem)
        {
            switch (problem)
            {
                case SpotProblem.NotLevel: return "That surface is not level. Aim at the floor.";
                case SpotProblem.NotFloor: return "That looks like furniture. Aim at the floor.";
                case SpotProblem.TooClose: return "Too close. Aim a little further away.";
                case SpotProblem.TooFar: return "Too far away. Aim closer to you.";
                case SpotProblem.TooSmall: return "Keep scanning to find more of the floor.";
                default: return "Aim the centre of the screen at the floor.";
            }
        }

        private static string Hint(NotTrackingReason reason)
        {
            switch (reason)
            {
                case NotTrackingReason.ExcessiveMotion: return "Move your phone more slowly.";
                case NotTrackingReason.InsufficientLight: return "It is too dark. Turn on a light.";
                case NotTrackingReason.InsufficientFeatures: return "Point at something with more detail than a blank surface.";
                case NotTrackingReason.CameraUnavailable: return "Another app is using the camera. Close it and come back.";
                default: return null;
            }
        }
    }
}
