using UnityEngine;

namespace ARCombatArena.AR
{
    /// <summary>Whether a detected surface stands in the way of a robot on the arena floor.</summary>
    public static class SurfaceRules
    {
        public const float Clearance = 0.4f;
        private const float FloorTolerance = 0.12f; // Two scans of one floor can differ by a few centimetres.
        private const float RobotHeight = 1.9f;

        /// <param name="centre">Centre of the surface; its local Y axis is the surface normal.</param>
        /// <param name="halfSize">Half the surface's size along its local X and Z axes.</param>
        public static bool Blocks(Vector3 centre, Quaternion rotation, Vector2 halfSize, bool vertical, Vector3 spot)
        {
            if (!vertical)
            {
                float height = centre.y - spot.y;
                if (height < FloorTolerance || height > RobotHeight) return false; // The floor itself, or a ceiling.
            }
            else
            {
                // Judge a wall at the height where it was seen, so a wall scanned only at eye level still counts.
                spot.y = centre.y;
            }
            Vector3 local = Quaternion.Inverse(rotation) * (spot - centre);
            if (vertical && Mathf.Abs(local.y) > Clearance) return false;
            return Mathf.Abs(local.x) <= halfSize.x + Clearance && Mathf.Abs(local.z) <= halfSize.y + Clearance;
        }

        /// <summary>Whether a wall stands between two places on the floor, so that one of them is in another room.</summary>
        public static bool Separates(Vector3 centre, Quaternion rotation, Vector2 halfSize, Vector3 from, Vector3 to)
        {
            from.y = to.y = centre.y; // As above: the wall counts at every height.
            Vector3 a = Quaternion.Inverse(rotation) * (from - centre), b = Quaternion.Inverse(rotation) * (to - centre);
            if (a.y * b.y >= 0f) return false; // Both on the same side.
            Vector3 crossing = Vector3.Lerp(a, b, a.y / (a.y - b.y));
            return Mathf.Abs(crossing.x) <= halfSize.x + Clearance && Mathf.Abs(crossing.z) <= halfSize.y + Clearance;
        }
    }
}
