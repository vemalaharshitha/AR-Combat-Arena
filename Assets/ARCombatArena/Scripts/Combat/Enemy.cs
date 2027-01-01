using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>One robot in the arena: it moves, attacks and takes damage. <see cref="CombatDirector"/> ticks it.</summary>
    [RequireComponent(typeof(RobotView))]
    public sealed class Enemy : MonoBehaviour
    {
        private const float TurnDegreesPerSecond = 260f;
        private const float MinPlayerDistance = 0.7f;
        private const float ArmourShare = 0.5f;
        private const float CoreShare = 3f;

        [SerializeField] private EnemyKind kind;
        [SerializeField] private EnemyTuning tuning;
        [SerializeField] private RobotView view;
        [SerializeField] private Collider[] hitboxes;
        [SerializeField] private Transform[] muzzles;
        [Tooltip("Only the boss has one. It opens after an attack when the fight has phases.")]
        [SerializeField] private Collider core;
        [Tooltip("Where bolts aim from and where indicators point, in metres above the floor.")]
        [SerializeField] private float chestHeight = 0.9f;

        [Header("Flying robots only")]
        [SerializeField] private DroneFlight flight;
        [Tooltip("The eye: a small target that takes more damage.")]
        [SerializeField] private Collider sensor;
        [Tooltip("Hides between its attacks, until it is hit.")]
        [SerializeField] private bool cloaks;
        private const float EyeShare = 1.5f, ChargingEyeShare = 2.5f, SeenSeconds = 1.5f;
        private double seenUntil;

        private EnemyRole role;
        private float speed;
        private int strafeSide = 1;
        private int detour; // Which way round an obstacle: -1 left, 1 right, 0 none.
        private float clearFor;

        public EnemyKind Kind => kind;
        public RobotView View => view;
        public Vitals Vitals { get; private set; }
        public EnemyBrain Brain { get; private set; }
        public EnemyStats Stats { get; private set; }
        public IReadOnlyList<Transform> Muzzles => muzzles;
        public Vector3 Chest => transform.position + Vector3.up * chestHeight;
        /// <summary>Whether the weak point is exposed.</summary>
        public bool CoreOpen => Alive && role == EnemyRole.PhasedBoss && core != null && Brain.Act == EnemyAct.Recover;
        public Vector3 Core => core != null ? core.transform.position : Chest;
        /// <summary>0 fights with the player. Everyone else is an opponent of the other sides.</summary>
        public int Side { get; set; } = 1;
        public string Name { get; set; }
        /// <summary>Another fighter it goes for, or null for the player.</summary>
        public Enemy Foe { get; set; }
        /// <summary>Nobody is left to fight at the moment.</summary>
        public bool Aimless { get; set; }
        /// <summary>A place it must hold, and how far from it is close enough.</summary>
        public Vector3? Rally { get; set; }
        public float RallyRadius { get; set; }
        public DroneFlight Flight => flight;
        public bool IsBoss => kind == EnemyKind.Boss || kind == EnemyKind.Overseer;
        public Collider Sensor => sensor;
        /// <summary>Nearly invisible. It can still be hit.</summary>
        public bool Cloaked { get; private set; }
        public double ArrivedAt { get; private set; }
        /// <summary>The kind of robot, as the player reads it.</summary>
        public string Title
        {
            get
            {
                switch (kind)
                {
                    case EnemyKind.Scout: return "SCOUT DRONE";
                    case EnemyKind.Assault: return "ASSAULT DRONE";
                    case EnemyKind.Heavy: return "HEAVY DRONE";
                    case EnemyKind.Stealth: return "STEALTH DRONE";
                    case EnemyKind.Overseer: return "OVERSEER";
                    case EnemyKind.Boss: return "THE WARDEN";
                    default: return "ROBOT";
                }
            }
        }
        /// <summary>Share of damage that reaches it anywhere but at a weak point.</summary>
        public float ArmourOnly => role == EnemyRole.PhasedBoss ? ArmourShare : 1f;
        public bool Alive => Vitals != null && Vitals.Alive;

        /// <summary>Raised when an attack is carried out; the argument tells whether it is a shot.</summary>
        public event Action<Enemy, bool> Attacked;
        public event Action<Enemy> WarningStarted;

        public void Begin(EnemyStats stats, double now, bool strafeRight, EnemyRole enemyRole = EnemyRole.Normal)
        {
            role = enemyRole;
            Side = 1;
            Name = null;
            Foe = null;
            Aimless = false;
            Rally = null;
            view.Team = null;
            Stats = stats;
            speed = stats.speed;
            strafeSide = strafeRight ? 1 : -1;
            detour = 0;
            clearFor = 0f;
            Vitals = new Vitals(stats.health);
            Brain = new EnemyBrain(tuning.As(role), now);
            Brain.ActChanged += act => { if (act == EnemyAct.WindUp) WarningStarted?.Invoke(this); };
            gameObject.SetActive(true);
            foreach (var box in hitboxes) box.enabled = true;
            if (core != null) core.gameObject.SetActive(false);
            ArrivedAt = now;
            Cloaked = false;
            seenUntil = now + tuning.appearSeconds + SeenSeconds;
            view.Begin(Brain);
        }

        /// <summary>Starts the flight around the player, once the robot is in its place.</summary>
        public void TakeOff(Vector3 eye, double now) => flight.Begin(eye, now, strafeSide > 0);

        public void Tick(double now, float deltaTime, ICombatSpace space, float arenaRadius, IReadOnlyList<Enemy> others)
        {
            if (flight != null) { Fly(now, deltaTime, space, others); return; }
            Vector3 player = space.Viewer.transform.position;
            Vector3 target = Foe != null ? Foe.Chest : Aimless ? space.Arena.position : player;
            Vector3 toPlayer = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            float distance = toPlayer.magnitude;
            bool moved = false;
            if (Alive)
            {
                if (Brain.Tick(now, distance, !Aimless && Sees(target), Vitals.Health / Vitals.MaxHealth)) Attacked?.Invoke(this, Brain.Shooting);
                if (distance > 0.05f && Brain.Act != EnemyAct.Strike)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toPlayer), TurnDegreesPerSecond * deltaTime);
                moved = Walk(distance > 0.05f ? toPlayer / distance : transform.forward, distance, deltaTime, player, space, arenaRadius, others);
            }
            if (core != null && core.gameObject.activeSelf != CoreOpen) core.gameObject.SetActive(CoreOpen);
            view.Tick(deltaTime, moved);
        }

        private void Fly(double now, float deltaTime, ICombatSpace space, IReadOnlyList<Enemy> others)
        {
            bool moved = false;
            if (Alive)
            {
                Vector3 player = space.Viewer.transform.position;
                if (Brain.Act == EnemyAct.WindUp || Brain.Act == EnemyAct.Strike) seenUntil = now + SeenSeconds;
                if (Brain.Tick(now, Vector3.Distance(player, Chest), Sees(player), Vitals.Health / Vitals.MaxHealth)) Attacked?.Invoke(this, true);
                moved = flight.Tick(now, deltaTime, Brain, speed, space, others, this);
                view.Condition = Vitals.Health / Vitals.MaxHealth;
            }
            Cloaked = cloaks && Alive && now > seenUntil && (Brain.Act == EnemyAct.Approach || Brain.Act == EnemyAct.Recover);
            view.Cloaked = Cloaked;
            if (core != null && core.gameObject.activeSelf != CoreOpen) core.gameObject.SetActive(CoreOpen);
            view.Tick(deltaTime, moved);
        }

        /// <summary>How well a shot at this spot was placed. An eye that is charging is the best moment.</summary>
        public HitQuality Judge(Collider spot)
        {
            if (role == EnemyRole.PhasedBoss) return CoreOpen && spot == core ? HitQuality.Critical : HitQuality.Body;
            if (sensor == null || spot != sensor) return HitQuality.Body;
            return Brain.Act == EnemyAct.WindUp ? HitQuality.Critical : HitQuality.Precise;
        }

        /// <summary>How much of a shot's damage counts at this spot. Armour halves it; the open core triples it.</summary>
        public float DamageShare(Collider spot)
        {
            if (role == EnemyRole.PhasedBoss) return CoreOpen && spot == core ? CoreShare : ArmourShare;
            var quality = Judge(spot);
            return quality == HitQuality.Critical ? ChargingEyeShare : quality == HitQuality.Precise ? EyeShare : 1f;
        }

        /// <returns>True when this hit destroyed the robot.</returns>
        public bool Hit(float damage, Vector3 point, Vector3 normal, double now)
        {
            if (!Alive || !Vitals.Damage(damage, now)) return false;
            seenUntil = now + SeenSeconds;
            view.Hit(point, normal);
            if (Vitals.Alive) return false;
            foreach (var box in hitboxes) box.enabled = false;
            Brain.Die(now);
            if (core != null) core.gameObject.SetActive(false);
            return true;
        }

        public bool Sees(Vector3 player)
        {
            // Furniture and walls hide the player; other robots do not.
            Vector3 from = Chest, way = player - from;
            foreach (var hit in Physics.RaycastAll(from, way.normalized, Mathf.Max(0f, way.magnitude - 0.15f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Enemy>() == null) return false;
            return true;
        }

        private bool Walk(Vector3 toPlayer, float distance, float deltaTime, Vector3 player, ICombatSpace space, float arenaRadius, IReadOnlyList<Enemy> others)
        {
            Vector3 right = Vector3.Cross(Vector3.up, toPlayer);
            Vector3 wish = toPlayer * Brain.Advance(distance) + right * (Brain.Strafe * strafeSide);
            if (Rally.HasValue && Brain.Act != EnemyAct.Strike && SafeSpawn.FlatDistance(transform.position, Rally.Value) > RallyRadius)
                wish = Vector3.ProjectOnPlane(Rally.Value - transform.position, Vector3.up).normalized + wish * 0.3f;
            bool intends = wish.sqrMagnitude > 0.01f;
            foreach (var other in others)
            {
                if (other == this || !other.Alive) continue;
                Vector3 away = Vector3.ProjectOnPlane(transform.position - other.transform.position, Vector3.up);
                float gap = away.magnitude;
                if (gap < SafeSpawn.MinBetweenEnemies) wish += (gap > 0.01f ? away / gap : right) * (1.2f * (1f - gap / SafeSpawn.MinBetweenEnemies));
            }
            if (Brain.Act == EnemyAct.Appear || wish.sqrMagnitude < 0.01f) return false;
            Vector3 step = Vector3.ClampMagnitude(wish, 1f) * (speed * deltaTime);
            if (TryStep(step, player, space, arenaRadius))
            {
                clearFor += deltaTime;
                if (clearFor > 0.3f) detour = 0; // Past the obstacle.
                return true;
            }
            if (!intends) return false;
            // Blocked: go round by the shorter way and keep to it. Changing sides each time would hold the robot in one place.
            clearFor = 0f;
            if (Brain.Strafe != 0f) strafeSide = -strafeSide;
            if (detour == 0) detour = ShorterWay(right, toPlayer, space, arenaRadius);
            for (int i = 0; i < 2; i++, detour = -detour)
            {
                Vector3 side = right * (detour * speed * deltaTime);
                // The player is ahead, so straight sideways is a circle that leads into a flat wall; then a little backwards helps.
                foreach (float lean in new[] { 0.3f, 0f, -0.3f, -0.7f })
                    if (TryStep(side + step * lean, player, space, arenaRadius)) return true;
            }
            return false;
        }

        // Feels along both sides of the obstacle for the first place where the way ahead is open.
        private int ShorterWay(Vector3 right, Vector3 ahead, ICombatSpace space, float arenaRadius)
        {
            bool leftOpen = true, rightOpen = true;
            for (float reach = 0.25f; reach <= 5f && (leftOpen || rightOpen); reach += 0.25f)
                foreach (int side in new[] { strafeSide, -strafeSide })
                {
                    if (!(side > 0 ? rightOpen : leftOpen)) continue;
                    Vector3 spot = transform.position + right * (side * reach) - ahead * (reach * 0.3f);
                    if (!space.IsClear(spot) || SafeSpawn.FlatDistance(spot, space.Arena.position) > arenaRadius)
                    {
                        if (side > 0) rightOpen = false; else leftOpen = false;
                        continue;
                    }
                    if (space.IsClear(spot + ahead * (reach * 0.3f + 0.4f))) return side;
                }
            return strafeSide;
        }

        private bool TryStep(Vector3 step, Vector3 player, ICombatSpace space, float arenaRadius)
        {
            Vector3 here = transform.position, next = here + step;
            Vector3 centre = space.Arena.position;
            // Leaving the arena or crowding the player is refused, but moving back out of trouble is always allowed.
            float reach = SafeSpawn.FlatDistance(next, centre);
            if (reach > arenaRadius && reach > SafeSpawn.FlatDistance(here, centre)) return false;
            float gap = SafeSpawn.FlatDistance(next, player);
            if (gap < MinPlayerDistance && gap < SafeSpawn.FlatDistance(here, player)) return false;
            next.y = centre.y;
            if (!space.IsClear(next) && space.IsClear(here)) return false;
            transform.position = next;
            return true;
        }
    }
}
