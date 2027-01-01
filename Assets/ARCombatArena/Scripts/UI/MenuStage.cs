using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>The 3D scene behind the menus: a slow camera, a breathing operator, traffic, and a stand on which weapons are shown.</summary>
    public sealed class MenuStage : MonoBehaviour
    {
        private enum View { Front, Operator, Weapon }

        [SerializeField] private Transform view;
        [SerializeField] private Transform focus;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform head;
        [SerializeField] private Transform[] ships;
        [Tooltip("The camera starts this far back and glides in.")]
        [SerializeField] private float glide = 1.4f;
        [SerializeField] private float glideSeconds = 3.2f;

        [Header("Close views")]
        [SerializeField] private Transform hero;
        [SerializeField] private Vector3 operatorView;
        [SerializeField] private Vector3 operatorFocus;
        [SerializeField] private Transform stand;
        [SerializeField] private Vector3 standView;
        [SerializeField] private Vector3 standFocus;
        [Tooltip("One for each WeaponId, in its order.")]
        [SerializeField] private Transform[] weapons;

        private View wanted;
        private float operatorShare, standShare, turn, turnTarget, age;
        private Quaternion heroTurn, standTurn;
        private Vector3 home, look, chestHome;
        private Quaternion chestTurn, headTurn;
        private Vector3[] shipHomes;

        /// <summary>True while the camera stands close to the operator or to a weapon.</summary>
        public bool Close => wanted != View.Front;
        /// <summary>How far the player has turned what is shown.</summary>
        public float Turned => turn;
        /// <summary>The weapon on the stand, or -1.</summary>
        public int Weapon { get; private set; } = -1;

        private void Awake()
        {
            home = view.position;
            look = focus.position;
            heroTurn = hero.localRotation;
            standTurn = stand.localRotation;
            chestHome = chest.localPosition;
            chestTurn = chest.localRotation;
            headTurn = head.localRotation;
            shipHomes = new Vector3[ships.Length];
            for (int i = 0; i < ships.Length; i++) shipHomes[i] = ships[i].position;
            foreach (var weapon in weapons) weapon.gameObject.SetActive(false);
            Pose(0f);
        }

        public void Front() => Look(View.Front);

        public void ShowOperator(int finish)
        {
            Dress(finish);
            Look(View.Operator);
        }

        public void ShowWeapon(int weapon, int finish)
        {
            for (int i = 0; i < weapons.Length; i++) weapons[i].gameObject.SetActive(i == weapon);
            OperatorFinish.Apply(weapons[weapon], finish);
            Weapon = weapon;
            Look(View.Weapon);
        }

        /// <summary>Paints the operator's armour.</summary>
        public void Dress(int finish) => OperatorFinish.Apply(hero, finish);

        private void Look(View next)
        {
            if (next != View.Weapon) Weapon = -1;
            if (next != wanted || next == View.Front) turnTarget = Mathf.Round(turnTarget / 360f) * 360f; // Faces the player again by the shortest way.
            wanted = next;
        }

        public void Turn(float degrees) { if (Close) turnTarget += degrees; }

        private void Update()
        {
            float ease = 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime);
            operatorShare = Mathf.Lerp(operatorShare, wanted == View.Operator ? 1f : 0f, ease);
            standShare = Mathf.Lerp(standShare, wanted == View.Weapon ? 1f : 0f, ease);
            turn = Mathf.Lerp(turn, turnTarget, ease * 1.6f);
            if (Weapon < 0 && standShare < 0.05f) foreach (var weapon in weapons) if (weapon.gameObject.activeSelf) weapon.gameObject.SetActive(false);
            Pose(age += Time.unscaledDeltaTime);
        }

        /// <summary>Places everything for one moment. It depends only on the time, so a picture of it can be repeated.</summary>
        public void Pose(float time)
        {
            float arrive = 1f - Mathf.Pow(1f - Mathf.Clamp01(time / glideSeconds), 3f), close = Mathf.Clamp01(operatorShare + standShare);
            Vector3 position = home + (operatorView - home) * operatorShare + (standView - home) * standShare;
            Vector3 target = look + (operatorFocus - look) * operatorShare + (standFocus - look) * standShare;
            hero.localRotation = heroTurn * Quaternion.Euler(0, turn * operatorShare, 0);
            stand.localRotation = standTurn * Quaternion.Euler(0, turn * standShare + Mathf.Sin(time * 0.4f) * 9f, 0);
            Vector3 back = (home - look).normalized * (glide * (1f - arrive));
            var drift = new Vector3(Mathf.Sin(time * 0.16f) * 0.2f, Mathf.Sin(time * 0.13f + 1f) * 0.06f, 0) * (1f - close * 0.85f);
            view.position = position + back + view.right * drift.x + Vector3.up * drift.y;
            view.rotation = Quaternion.LookRotation(target - view.position);

            float breath = Mathf.Sin(time * 1.5f);
            chest.localPosition = chestHome + Vector3.up * (breath * 0.004f);
            chest.localRotation = chestTurn * Quaternion.Euler(breath * 0.7f, Mathf.Sin(time * 0.37f) * 1.4f, 0);
            // Looks around now and then instead of swinging all the time.
            float glance = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(time * 0.33f) * 2.2f - 0.9f));
            head.localRotation = headTurn * Quaternion.Euler(-breath * 0.5f, Mathf.Lerp(0f, -24f, glance), 0);

            for (int i = 0; i < ships.Length; i++)
            {
                float travel = Mathf.Repeat(time * (4f + i * 1.7f) + 120f, 240f) - 120f;
                ships[i].position = shipHomes[i] + ships[i].forward * travel;
            }
        }
    }
}
