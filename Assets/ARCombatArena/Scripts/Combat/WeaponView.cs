using ARCombatArena.Core;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>The weapons in the player's hands in a virtual arena: they sway, kick with each shot, and drop out of view to reload or to change.</summary>
    public sealed class WeaponView : MonoBehaviour
    {
        [SerializeField] private CombatDirector director;
        [SerializeField] private ShotEffects effects;
        [Tooltip("One for each WeaponId, in its order. Each has a child called Barrel.")]
        [SerializeField] private Transform[] models;

        private readonly Vector3[] homes = new Vector3[8];
        private readonly Quaternion[] turns = new Quaternion[8];
        private Transform[] barrels;
        private Vector3 lastPosition;
        private Quaternion lastTurn;
        private Vector2 sway;
        private float kick, lowered, walk, stride, change;
        private int shots, shown;

        public float Kick => kick;
        public WeaponId Shown => (WeaponId)shown;

        private void Awake()
        {
            barrels = new Transform[models.Length];
            for (int i = 0; i < models.Length; i++)
            {
                homes[i] = models[i].localPosition;
                turns[i] = models[i].localRotation;
                barrels[i] = models[i].Find("Barrel");
            }
            lastPosition = transform.position;
            lastTurn = transform.rotation;
            Show(0);
        }

        private void Start()
        {
            if (GameRoot.Instance == null) return;
            var profile = GameRoot.Instance.Save.Data.profile;
            Show((int)profile.primary);
            foreach (var model in models) UI.OperatorFinish.Apply(model, profile.finish);
        }

        private void Show(int weapon)
        {
            shown = weapon;
            for (int i = 0; i < models.Length; i++) models[i].gameObject.SetActive(i == weapon);
            effects.Barrel = barrels[weapon]; // Shots leave the weapon here.
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (director.Shots > shots) kick = 1f;
            shots = director.Shots;
            kick = Mathf.MoveTowards(kick, 0f, dt * 7f);

            // A change of weapon: the old one goes down, the new one comes up.
            bool changing = director.Weapon != null && (int)director.WeaponId != shown;
            change = Mathf.MoveTowards(change, changing ? 1f : 0f, dt * 7f);
            if (changing && change >= 1f) Show((int)director.WeaponId);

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

            float drop = Mathf.SmoothStep(0f, 1f, lowered), push = kick * kick, away = change * change;
            var bob = new Vector3(Mathf.Sin(stride) * 0.006f, -Mathf.Abs(Mathf.Cos(stride)) * 0.008f, 0) * (0.15f + walk);
            var model = models[shown];
            model.localPosition = homes[shown] + bob + new Vector3(-sway.x * 0.0025f, sway.y * 0.0025f - drop * 0.09f - away * 0.3f, -push * 0.035f);
            model.localRotation = Quaternion.Euler(-push * 3.5f + drop * 28f + away * 35f + sway.y * 0.5f, -sway.x * 0.7f, drop * 22f) * turns[shown];
        }
    }
}
