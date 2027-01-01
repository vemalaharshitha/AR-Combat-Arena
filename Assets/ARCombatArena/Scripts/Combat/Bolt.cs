using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>A visible, slow robot shot. The player can step out of its way, and furniture stops it.</summary>
    public sealed class Bolt : MonoBehaviour
    {
        public const float Speed = 4.5f;
        public const float HitRadius = 0.28f;
        private const float Lifetime = 3f;

        [SerializeField] private TrailRenderer trail;

        private Vector3 direction;
        private float age, speed = Speed;

        public float Damage { get; private set; }
        public Vector3 Origin { get; private set; }

        /// <summary>The side that fired it.</summary>
        public int Side { get; private set; }

        public enum Result { Flying, HitPlayer, Ended }

        public void Launch(Vector3 from, Vector3 target, float damage, int side = 1, float metresPerSecond = Speed)
        {
            speed = metresPerSecond;
            Origin = from;
            Damage = damage;
            Side = side;
            direction = (target - from).normalized;
            age = 0f;
            transform.SetPositionAndRotation(from, Quaternion.LookRotation(direction));
            gameObject.SetActive(true);
            trail.Clear();
        }

        /// <summary>Whether the coming step passes this close to a place.</summary>
        public bool WillTouch(float deltaTime, Vector3 place, float radius)
        {
            float along = Mathf.Clamp(Vector3.Dot(place - transform.position, direction), 0f, speed * deltaTime);
            return Vector3.Distance(transform.position + direction * along, place) <= radius;
        }

        public Result Tick(float deltaTime, Vector3 player, bool hitsPlayer = true)
        {
            age += deltaTime;
            Vector3 from = transform.position;
            float length = speed * deltaTime;
            // Checked along the whole step, so a slow frame cannot carry a bolt through the player.
            float along = Mathf.Clamp(Vector3.Dot(player - from, direction), 0f, length);
            bool touches = hitsPlayer && Vector3.Distance(from + direction * along, player) <= HitRadius;
            if (Physics.Raycast(from, direction, out var wall, touches ? along : length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && wall.collider.GetComponentInParent<Enemy>() == null) return Result.Ended;
            if (touches) return Result.HitPlayer;
            transform.position = from + direction * length;
            return age >= Lifetime ? Result.Ended : Result.Flying;
        }
    }
}
