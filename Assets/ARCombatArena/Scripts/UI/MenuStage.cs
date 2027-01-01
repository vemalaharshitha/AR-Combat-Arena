using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>Gives the 3D scene behind the menus life: a drifting camera, a breathing hero and distant traffic.</summary>
    public sealed class MenuStage : MonoBehaviour
    {
        [SerializeField] private Transform view;
        [SerializeField] private Transform focus;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform head;
        [SerializeField] private Transform ring;
        [SerializeField] private Transform[] ships;
        [SerializeField] private Light[] flickering;
        [Tooltip("The camera starts this far back and glides in.")]
        [SerializeField] private float glide = 0.9f;
        [SerializeField] private float glideSeconds = 2.6f;

        [Header("Loadout view")]
        [SerializeField] private Transform hero;
        [SerializeField] private Vector3 closeView = new Vector3(-0.42f, 1.3f, -2.05f);
        [SerializeField] private Vector3 closeFocus = new Vector3(0.24f, 1.2f, 0f);

        private float closeness, turn, turnTarget;
        private Quaternion heroTurn;
        private Vector3 home, look, chestHome;
        private Quaternion chestTurn, headTurn;
        private Vector3[] shipHomes;
        private float[] brightness;
        private float age;

        private void Awake()
        {
            home = view.position;
            look = focus.position;
            heroTurn = hero.localRotation;
            chestHome = chest.localPosition;
            chestTurn = chest.localRotation;
            headTurn = head.localRotation;
            shipHomes = new Vector3[ships.Length];
            for (int i = 0; i < ships.Length; i++) shipHomes[i] = ships[i].position;
            brightness = new float[flickering.Length];
            for (int i = 0; i < flickering.Length; i++) brightness[i] = flickering[i].intensity;
            Pose(0f);
        }

        /// <summary>True while the camera stands close to the hero, for the loadout.</summary>
        public bool Close { get; private set; }
        public float HeroTurn => turn;

        public void Showcase(bool close)
        {
            Close = close;
            if (!close) turnTarget = Mathf.Round(turnTarget / 360f) * 360f; // Faces the player again by the shortest way.
        }

        public void Turn(float degrees) { if (Close) turnTarget += degrees; }

        private void Update()
        {
            float ease = 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime);
            closeness = Mathf.Lerp(closeness, Close ? 1f : 0f, ease);
            turn = Mathf.Lerp(turn, turnTarget, ease * 1.6f);
            Pose(age += Time.unscaledDeltaTime);
        }

        /// <summary>Places everything for one moment. It depends only on the time, so a picture of it can be repeated.</summary>
        public void Pose(float time)
        {
            float arrive = 1f - Mathf.Pow(1f - Mathf.Clamp01(time / glideSeconds), 3f);
            Vector3 stand = Vector3.Lerp(home, closeView, closeness), target = Vector3.Lerp(look, closeFocus, closeness);
            hero.localRotation = heroTurn * Quaternion.Euler(0, turn, 0);
            Vector3 back = (home - look).normalized * (glide * (1f - arrive));
            var drift = new Vector3(Mathf.Sin(time * 0.21f) * 0.16f, Mathf.Sin(time * 0.17f + 1f) * 0.05f, 0);
            drift *= 1f - closeness * 0.7f;
            view.position = stand + back + view.right * drift.x + Vector3.up * drift.y;
            view.rotation = Quaternion.LookRotation(target - view.position);

            float breath = Mathf.Sin(time * 1.5f);
            chest.localPosition = chestHome + Vector3.up * (breath * 0.004f);
            chest.localRotation = chestTurn * Quaternion.Euler(breath * 0.7f, Mathf.Sin(time * 0.37f) * 1.4f, 0);
            // Looks around now and then instead of swinging all the time.
            float glance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(time * 0.33f) * 2.2f - 0.9f));
            head.localRotation = headTurn * Quaternion.Euler(-breath * 0.5f, Mathf.Lerp(0f, -24f, glance), 0);

            if (ring != null) ring.localRotation = Quaternion.Euler(0, 0, time * 1.5f);
            for (int i = 0; i < ships.Length; i++)
            {
                float travel = Mathf.Repeat(time * (4f + i * 1.7f) + 120f, 240f) - 120f;
                ships[i].position = shipHomes[i] + ships[i].forward * travel;
            }
            for (int i = 0; i < flickering.Length; i++)
                flickering[i].intensity = brightness[i] * (Mathf.PerlinNoise(time * 5f, i * 7.3f) < 0.22f ? 0.35f : 1f);
        }
    }
}
