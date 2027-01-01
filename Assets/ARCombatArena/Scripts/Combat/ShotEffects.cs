using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>The player's muzzle flash, tracer and the spark where a shot lands.</summary>
    public sealed class ShotEffects : MonoBehaviour
    {
        private const float TracerSeconds = 0.06f;

        [SerializeField] private LineRenderer tracer;
        [SerializeField] private ParticleSystem muzzle;
        [SerializeField] private ParticleSystem impact;
        [SerializeField] private LineRenderer arc;

        /// <summary>The end of a visible weapon. Without one, shots start at the lower right of the view.</summary>
        public Transform Barrel { get; set; }

        private float tracerLeft;

        public void Show(Transform viewer, Vector3 end, Vector3 normal, bool hitSurface)
        {
            // From the lower right, as if the phone were the weapon.
            Vector3 from = Barrel != null ? Barrel.position : viewer.TransformPoint(new Vector3(0.09f, -0.07f, 0.25f));
            muzzle.transform.SetPositionAndRotation(from, viewer.rotation);
            muzzle.Play();
            tracer.enabled = true;
            tracer.SetPosition(0, from);
            tracer.SetPosition(1, end);
            tracerLeft = TracerSeconds;
            if (!hitSurface) return;
            impact.transform.SetPositionAndRotation(end, Quaternion.LookRotation(normal));
            impact.Play();
        }

        /// <summary>A spark that jumps from one robot to another.</summary>
        public void Jump(Vector3 from, Vector3 to)
        {
            for (int i = 0; i < arc.positionCount; i++)
            {
                float t = i / (arc.positionCount - 1f);
                arc.SetPosition(i, Vector3.Lerp(from, to, t) + Random.insideUnitSphere * (0.12f * Mathf.Sin(t * Mathf.PI)));
            }
            arc.enabled = true;
            arcLeft = ArcSeconds;
        }

        private const float ArcSeconds = 0.09f;
        private float arcLeft;

        private void Update()
        {
            if (arcLeft > 0f && (arcLeft -= Time.deltaTime) <= 0f) arc.enabled = false;
            if (tracerLeft <= 0f) return;
            tracerLeft -= Time.deltaTime;
            if (tracerLeft <= 0f) tracer.enabled = false;
        }
    }
}
