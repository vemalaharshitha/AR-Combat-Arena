using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>The rifle in the player's hands in a virtual arena: it sways, kicks with each shot and drops out of view to reload.</summary>
    public sealed class WeaponView : MonoBehaviour
    {
        [SerializeField] private CombatDirector director;
        [SerializeField] private ShotEffects effects;
        [SerializeField] private Transform model;
        [SerializeField] private Transform barrel;

        private Vector3 home, lastPosition;
        private Quaternion homeTurn, lastTurn;
        private Vector2 sway;
        private float kick, lowered, walk, stride;
        private int shots;

        public float Kick => kick;

        private void Awake()
        {
            effects.Barrel = barrel; // Shots leave the weapon here.
            home = model.localPosition;
            homeTurn = model.localRotation;
            lastPosition = transform.position;
            lastTurn = transform.rotation;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (director.Shots > shots) kick = 1f;
            shots = director.Shots;
            kick = Mathf.MoveTowards(kick, 0f, dt * 7f);

            bool reloading = director.Weapon != null && director.Weapon.Reloading;
            lowered = Mathf.MoveTowards(lowered, reloading ? 1f : 0f, dt * 4f);

            // The weapon follows a turn of the head a moment late.
            var turned = (Quaternion.Inverse(lastTurn) * transform.rotation).eulerAngles;
            var wanted = new Vector2(Mathf.DeltaAngle(0, turned.y), Mathf.DeltaAngle(0, turned.x)) / dt * 0.02f;
            sway = Vector2.Lerp(sway, Vector2.ClampMagnitude(wanted, 4f), 1f - Mathf.Exp(-9f * dt));
            lastTurn = transform.rotation;

            float speed = (transform.position - lastPosition).magnitude / dt;
            lastPosition = transform.position;
            walk = Mathf.Lerp(walk, Mathf.Clamp01(speed / 3f), 1f - Mathf.Exp(-8f * dt));
            stride += dt * Mathf.Lerp(1.4f, 9f, walk);

            float drop = Mathf.SmoothStep(0f, 1f, lowered), push = kick * kick;
            var bob = new Vector3(Mathf.Sin(stride) * 0.006f, -Mathf.Abs(Mathf.Cos(stride)) * 0.008f, 0) * (0.15f + walk);
            model.localPosition = home + bob + new Vector3(-sway.x * 0.0025f, sway.y * 0.0025f - drop * 0.09f, -push * 0.035f);
            model.localRotation = Quaternion.Euler(-push * 3.5f + drop * 28f + sway.y * 0.5f, -sway.x * 0.7f, drop * 22f) * homeTurn;
        }
    }
}
