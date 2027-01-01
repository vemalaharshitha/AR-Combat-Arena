using System;
using UnityEngine;

namespace ARCombatArena.Combat
{
    public enum ObjectiveKind { Core, Reactor }

    /// <summary>
    /// Something a mission is about: a data core to walk to or scan, or a reactor to shoot.
    /// <see cref="CombatDirector"/> places and ticks it.
    /// </summary>
    public sealed class Objective : MonoBehaviour
    {
        public const float TouchDistance = 0.6f;
        public const float ScanSeconds = 3f;
        private const float ScanDegrees = 7f;

        [SerializeField] private ObjectiveKind kind;
        [SerializeField] private GameObject visual;
        [SerializeField] private Transform spinner;
        [SerializeField] private Collider solid;
        [SerializeField] private ParticleSystem burst;
        [SerializeField] private float centreHeight = 0.9f;
        [SerializeField, Min(1f)] private float health = 250f;

        public ObjectiveKind Kind => kind;
        public Vector3 Centre => transform.position + Vector3.up * centreHeight;
        public Vitals Vitals { get; private set; }
        /// <summary>From 0 to 1, for a core that is being scanned.</summary>
        public float Scanned { get; private set; }
        public bool Done { get; private set; }

        private void Awake() => Vitals = new Vitals(health);

        /// <returns>True on the tick in which a core is recovered.</returns>
        public bool Tick(float deltaTime, Transform eye)
        {
            spinner.Rotate(0, 90f * deltaTime, 0, Space.Self);
            if (Done || kind != ObjectiveKind.Core) return false;
            // Walking there is quicker; scanning lets someone with little space, or without AR, finish as well.
            bool touched = SafeSpawn.FlatDistance(transform.position, eye.position) <= TouchDistance;
            Scanned = touched ? 1f : Mathf.Clamp01(Scanned + deltaTime / ScanSeconds * (InSight(eye) ? 1f : -0.5f));
            if (Scanned < 1f) return false;
            Finish();
            return true;
        }

        /// <returns>True when this hit destroyed the reactor.</returns>
        public bool Hit(float damage, double now)
        {
            if (Done || kind != ObjectiveKind.Reactor || !Vitals.Damage(damage, now) || Vitals.Alive) return false;
            Finish();
            return true;
        }

        private bool InSight(Transform eye)
        {
            Vector3 way = Centre - eye.position;
            if (Vector3.Angle(eye.forward, way) > ScanDegrees) return false;
            return !Physics.Raycast(eye.position, way, out var hit, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || hit.collider.GetComponentInParent<Enemy>() != null;
        }

        private void Finish()
        {
            Done = true;
            visual.SetActive(false);
            if (solid != null) solid.enabled = false;
            burst.Play();
            Destroy(gameObject, 1.5f);
        }
    }
}
