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
        private float age;

        public float Damage { get; private set; }
        public Vector3 Origin { get; private set; }

        public enum Result { Flying, HitPlayer, Ended }

        public void Launch(Vector3 from, Vector3 target, float damage)
        {
            Origin = from;
            Damage = damage;
            direction = (target - from).normalized;
            age = 0f;
            transform.SetPositionAndRotation(from, Quaternion.LookRotation(direction));
            gameObject.SetActive(true);
            trail.Clear();
        }

        public Result Tick(float deltaTime, Vector3 player)
        {
            age += deltaTime;
            Vector3 from = transform.position;
            float length = Speed * deltaTime;
            // Checked along the whole step, so a slow frame cannot carry a bolt through the player.
            float along = Mathf.Clamp(Vector3.Dot(player - from, direction), 0f, length);
            bool touches = Vector3.Distance(from + direction * along, player) <= HitRadius;
            if (Physics.Raycast(from, direction, out var wall, touches ? along : length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && wall.collider.GetComponentInParent<Enemy>() == null) return Result.Ended;
            if (touches) return Result.HitPlayer;
            transform.position = from + direction * length;
            return age >= Lifetime ? Result.Ended : Result.Flying;
        }
    }
}
