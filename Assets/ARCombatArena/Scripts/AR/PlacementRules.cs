using UnityEngine;

namespace ARCombatArena.AR
{
    public enum SpotProblem { None, NoSurface, NotLevel, TooClose, TooFar, TooSmall, NotFloor }

    /// <summary>Whether the arena may stand at a point on a detected surface.</summary>
    public static class PlacementRules
    {
        public const float MinDistance = 0.5f;
        public const float MaxDistance = 5f;
        public const float MaxTiltDegrees = 10f;
        public const float MinSide = 1f;

        public static SpotProblem Check(Vector3 viewer, Vector3 point, Vector3 surfaceUp, Vector2 surfaceSize, bool furniture = false)
        {
            // Compared as a dot product, so walls and ceilings fail as well as slopes.
            if (Vector3.Dot(surfaceUp.normalized, Vector3.up) < Mathf.Cos(MaxTiltDegrees * Mathf.Deg2Rad)) return SpotProblem.NotLevel;
            if (furniture) return SpotProblem.NotFloor;
            float distance = Vector3.Distance(viewer, point);
            if (distance < MinDistance) return SpotProblem.TooClose;
            if (distance > MaxDistance) return SpotProblem.TooFar;
            if (Mathf.Min(surfaceSize.x, surfaceSize.y) < MinSide) return SpotProblem.TooSmall;
            return SpotProblem.None;
        }
    }
}
