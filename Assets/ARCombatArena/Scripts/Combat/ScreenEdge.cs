using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>Where on the screen an arrow should point the player towards something they cannot see.</summary>
    public static class ScreenEdge
    {
        private const float Margin = 0.06f;

        /// <param name="viewport">Camera.WorldToViewportPoint of the target; z is negative behind the camera.</param>
        /// <returns>False when the target is on screen and needs no arrow.</returns>
        public static bool TryPlace(Vector3 viewport, float aspect, out Vector2 position, out float degrees)
        {
            position = default;
            degrees = 0f;
            bool behind = viewport.z <= 0f;
            if (!behind && viewport.x > Margin && viewport.x < 1f - Margin && viewport.y > Margin && viewport.y < 1f - Margin) return false;
            var way = new Vector2((viewport.x - 0.5f) * aspect, viewport.y - 0.5f);
            if (behind) way = -way; // The projection is mirrored behind the camera.
            if (behind && Mathf.Abs(way.x) < 0.01f) way.x = way.x < 0f ? -0.01f : 0.01f;
            // Something behind the player is reached by turning, so its arrow sits at the side.
            if (behind) way.y = Mathf.Clamp(way.y, -Mathf.Abs(way.x) * 0.5f, Mathf.Abs(way.x) * 0.5f);
            way.Normalize();
            degrees = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            position = new Vector2(0.5f + way.x * 0.28f, 0.5f + way.y * 0.34f);
            return true;
        }
    }
}
