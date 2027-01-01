namespace ARCombatArena.AR
{
    public enum ArSupport { Checking, Unsupported, Supported }

    public enum ArPhase { Checking, Unsupported, PermissionDenied, Scanning, Placing, Active, TrackingLost }

    /// <summary>What the device reported this frame.</summary>
    public struct ArReadings
    {
        public ArSupport Support;
        public bool CameraDenied;
        public bool Tracking;
    }

    /// <summary>
    /// Decides which step of the AR experience the player is in. It has no Unity dependency,
    /// so lost tracking and refused permission can be tested without a phone.
    /// </summary>
    public sealed class ArFlow
    {
        public const double LostAfterSeconds = 1.0;
        public const double RecoveredAfterSeconds = 0.5;
        public const double OfferRescanAfterSeconds = 10.0;

        public const double StartTakesTooLongAfter = 12.0;
        public const double NoFloorAfter = 30.0;

        /// <summary>Whether to offer the virtual Foundry, because AR cannot be used or is not getting anywhere.</summary>
        public static bool OfferFoundry(ArPhase phase, double secondsInPhase, int surfaces, bool offerRescan)
        {
            switch (phase)
            {
                case ArPhase.Unsupported:
                case ArPhase.PermissionDenied: return true;
                case ArPhase.Checking: return secondsInPhase >= StartTakesTooLongAfter;
                case ArPhase.Scanning: return surfaces == 0 && secondsInPhase >= NoFloorAfter;
                case ArPhase.TrackingLost: return offerRescan;
                default: return false;
            }
        }

        private ArPhase phaseBeforeLoss;
        private double unstableSince = -1;
        private double lostAt;

        public ArPhase Phase { get; private set; } = ArPhase.Checking;

        /// <summary>True when tracking has been gone so long that starting over is the better option.</summary>
        public bool OfferRescan { get; private set; }

        public void Tick(double now, ArReadings readings)
        {
            if (readings.Support == ArSupport.Unsupported) { Enter(ArPhase.Unsupported); return; }
            // Permission can be withdrawn, or granted in Settings, while the app is in the background.
            if (readings.CameraDenied) { Enter(ArPhase.PermissionDenied); return; }

            switch (Phase)
            {
                case ArPhase.Unsupported:
                case ArPhase.PermissionDenied:
                    Enter(ArPhase.Checking);
                    break;
                case ArPhase.Checking:
                    if (readings.Support == ArSupport.Supported && readings.Tracking) Enter(ArPhase.Scanning);
                    break;
                case ArPhase.Placing:
                case ArPhase.Active:
                    if (!HeldFor(!readings.Tracking, now, LostAfterSeconds)) break;
                    phaseBeforeLoss = Phase;
                    lostAt = now;
                    Enter(ArPhase.TrackingLost);
                    break;
                case ArPhase.TrackingLost:
                    if (HeldFor(readings.Tracking, now, RecoveredAfterSeconds)) Enter(phaseBeforeLoss);
                    else OfferRescan = now - lostAt >= OfferRescanAfterSeconds;
                    break;
            }
        }

        public bool BeginPlacing() => Move(ArPhase.Scanning, ArPhase.Placing);
        public bool FinishPlacing(bool anchored)
        {
            if (Phase == ArPhase.TrackingLost && phaseBeforeLoss == ArPhase.Placing)
            {
                // The anchor request ended while tracking was lost.
                phaseBeforeLoss = anchored ? ArPhase.Active : ArPhase.Scanning;
                return true;
            }
            return Move(ArPhase.Placing, anchored ? ArPhase.Active : ArPhase.Scanning);
        }

        /// <summary>Returns to surface scanning, to move the arena or to start over after tracking was lost.</summary>
        public bool Rescan()
        {
            if (Phase != ArPhase.Active && Phase != ArPhase.TrackingLost) return false;
            Enter(ArPhase.Scanning);
            return true;
        }

        private bool Move(ArPhase from, ArPhase to)
        {
            if (Phase != from) return false;
            Enter(to);
            return true;
        }

        private void Enter(ArPhase next)
        {
            if (Phase == next) return;
            Phase = next;
            unstableSince = -1;
            OfferRescan = false;
        }

        // A single bad frame must not interrupt a fight.
        private bool HeldFor(bool condition, double now, double seconds)
        {
            if (!condition) { unstableSince = -1; return false; }
            if (unstableSince < 0) unstableSince = now;
            return now - unstableSince >= seconds;
        }
    }
}
