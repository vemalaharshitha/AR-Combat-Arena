using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ARCombatArena.Combat
{
    /// <summary>
    /// Flies a robot around the player: it circles at its range, changes height, slips out of the player's aim and keeps
    /// a safe distance. Its places are real positions in the room, so turning the phone never moves it.
    /// </summary>
    public sealed class DroneFlight : MonoBehaviour
    {
        public const float SafeDistance = 1.4f;
        private const float AimedAtDegrees = 7f;

        [Tooltip("Distance it keeps from the player, in metres.")]
        [SerializeField] private float range = 2.4f;
        [Tooltip("Lowest and highest flight, in metres above the player's eyes.")]
        [SerializeField] private float lowest = -0.5f, highest = 0.7f;
        [Tooltip("How fast it circles, in degrees per second.")]
        [SerializeField] private float circling = 18f;
        [Tooltip("Seconds of being aimed at before it dodges. 0 means it never does.")]
        [SerializeField] private float dodgeAfter;
        [SerializeField] private float radius = 0.25f;
        [SerializeField] private Transform[] rotors;
        [SerializeField] private float rotorSpeed = 1100f;

        private Vector3 velocity;
        private float bearing, reach, height, turn, aimedFor, dodgeLeft, lean;
        private double changeAt;

        public float Range => range;
        public float Lowest => lowest;
        public float Highest => highest;
        public float Radius => radius;
        public Vector3 Velocity => velocity;
        public bool Dodging => dodgeLeft > 0f;

        public void Begin(Vector3 eye, double now, bool clockwise)
        {
            velocity = Vector3.zero;
            bearing = DroneSpawn.Bearing(eye, transform.position);
            reach = Mathf.Clamp(SafeSpawn.FlatDistance(eye, transform.position), SafeDistance + 0.1f, range);
            height = transform.position.y - eye.y;
            turn = clockwise ? 1f : -1f;
            aimedFor = dodgeLeft = lean = 0f;
            changeAt = now + Random.Range(1.5f, 3.5f);
        }

        /// <returns>True while it is moving.</returns>
        public bool Tick(double now, float deltaTime, EnemyBrain brain, float speed, ICombatSpace space, IReadOnlyList<Enemy> others, Enemy self)
        {
            foreach (var rotor in rotors) rotor.Rotate(0, rotorSpeed * deltaTime, 0, Space.Self);
            Vector3 eye = space.Viewer.transform.position, here = transform.position;
            bool free = brain.Act == EnemyAct.Approach || brain.Act == EnemyAct.Recover;
            if (free && now >= changeAt)
            {
                changeAt = now + Random.Range(1.5f, 3.5f);
                height = Random.Range(lowest, highest);
                if (Random.value < 0.35f) turn = -turn;
            }
            Evade(eye, here, space.Viewer.transform.forward, free, deltaTime);

            // Holding still while it charges is the player's chance.
            float pace = free ? dodgeLeft > 0f ? 2.6f : 1f : 0.15f;
            bearing += turn * circling * pace * deltaTime;
            Vector3 wish = eye + Quaternion.Euler(0, bearing, 0) * Vector3.forward * reach;
            wish.y = Mathf.Max(space.Arena.position.y + radius + 0.35f, eye.y + height);
            Vector3 way = wish - here;
            foreach (var other in others)
            {
                if (other == self || !other.Alive) continue;
                Vector3 apart = here - other.transform.position;
                float gap = apart.magnitude, room = radius + 0.55f;
                if (gap > 0.01f && gap < room) way += apart / gap * (1.5f * (room - gap) / room);
            }
            float limit = speed * (dodgeLeft > 0f ? 2.2f : 1f) * (free ? 1f : 0.3f);
            velocity = Vector3.Lerp(velocity, Vector3.ClampMagnitude(way * 2f, limit), 1f - Mathf.Exp(-5f * deltaTime));

            Vector3 next = here + velocity * deltaTime;
            float before = SafeSpawn.FlatDistance(here, eye), after = SafeSpawn.FlatDistance(next, eye);
            if (after < SafeDistance && after < before)
            {
                // The player came closer: back off, straight away from them.
                Vector3 back = Vector3.ProjectOnPlane(here - eye, Vector3.up);
                back = back.sqrMagnitude > 1e-4f ? back.normalized : Quaternion.Euler(0, bearing, 0) * Vector3.forward;
                next = here + back * Mathf.Min(SafeDistance - before + 0.02f, limit * 1.5f * deltaTime);
                next.y = here.y;
            }
            if (!space.IsClearAir(next, radius) && space.IsClearAir(here, radius))
            {
                // Something solid is ahead: turn round and stay on this side of it.
                turn = -turn;
                bearing = DroneSpawn.Bearing(eye, here);
                height = here.y - eye.y;
                velocity *= -0.25f;
                next = here;
            }
            transform.position = next;
            Face(eye, deltaTime);
            return velocity.sqrMagnitude > 0.02f;
        }

        private void Evade(Vector3 eye, Vector3 here, Vector3 aim, bool free, float deltaTime)
        {
            dodgeLeft -= deltaTime;
            if (dodgeAfter <= 0f || !free) { aimedFor = 0f; return; }
            aimedFor = Vector3.Angle(aim, here - eye) < AimedAtDegrees ? aimedFor + deltaTime : 0f;
            if (aimedFor < dodgeAfter || dodgeLeft > -1.2f) return; // It needs a rest between two dodges.
            aimedFor = 0f;
            dodgeLeft = 0.45f;
            turn = Random.value < 0.5f ? -1f : 1f;
            bearing += turn * 14f;
            height = Mathf.Clamp(height + Random.Range(-0.35f, 0.35f), lowest, highest);
        }

        private void Face(Vector3 eye, float deltaTime)
        {
            Vector3 look = eye - transform.position;
            if (look.sqrMagnitude < 1e-4f) return;
            var facing = Quaternion.LookRotation(look);
            float sideways = Vector3.Dot(velocity, facing * Vector3.right);
            lean = Mathf.Lerp(lean, Mathf.Clamp(-sideways * 16f, -32f, 32f), 1f - Mathf.Exp(-6f * deltaTime));
            transform.rotation = facing * Quaternion.Euler(0, 0, lean);
        }
    }
}
