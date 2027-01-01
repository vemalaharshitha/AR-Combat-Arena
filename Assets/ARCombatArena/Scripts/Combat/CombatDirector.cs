using System;
using System.Collections.Generic;
using ARCombatArena.Core;
using UnityEngine;

namespace ARCombatArena.Combat
{
    public enum FightState { Waiting, Fighting, OnHold, Won, Lost }

    /// <summary>
    /// Runs a fight of any solo mode from the first robot to victory or defeat. It keeps its own clock, so pausing the game
    /// or losing AR tracking stops every robot, bolt, reload and timer together.
    /// </summary>
    public sealed partial class CombatDirector : MonoBehaviour
    {
        private const float AimAssistRadius = 0.05f;
        private const float ShotRange = 25f;
        private const float EndDelay = 2.5f;
        private const float ResupplyAfter = 2f;
        private const int CoreScore = 500, ReactorScore = 750, SurviveScore = 2000;

        [SerializeField] private SurvivalConfig[] variants;
        [SerializeField] private Enemy[] enemyPrefabs;
        [SerializeField] private Objective[] objectivePrefabs;
        [SerializeField] private Bolt boltPrefab;
        [SerializeField] private ShotEffects effects;
        [SerializeField] private CombatAudio sounds;

        private readonly List<Enemy> active = new List<Enemy>();
        private readonly List<Enemy> pool = new List<Enemy>();
        private readonly List<Bolt> bolts = new List<Bolt>();
        private readonly Stack<Bolt> spareBolts = new Stack<Bolt>();
        private readonly List<Objective> objectives = new List<Objective>();
        private readonly List<Vector3> occupied = new List<Vector3>();
        private readonly RaycastHit[] shotHits = new RaycastHit[16];
        private ICombatSpace space;
        private FightSpace fightSpace;
        private double goalStartedAt = -1;
        private double emptySince = -1;
        private float endIn;
        private double lastEmptyClick, readyAt;
        private const float SwitchSeconds = 0.4f;
        private Magazine[] slots;
        private WeaponSettings[] slotStats;
        private WeaponId[] loadout = { WeaponId.PulseRifle, WeaponId.Sidearm };
        private bool hurt;
        private int bosses;

        public IReadOnlyList<SurvivalConfig> Variants => variants;
        public SurvivalConfig Config { get; private set; }
        public FightState State { get; private set; } = FightState.Waiting;
        public double Clock { get; private set; }
        public WaveDirector Waves { get; private set; }
        public Vitals Player { get; private set; }
        /// <summary>The weapon in hand.</summary>
        public Magazine Weapon => slots == null ? null : slots[Slot];
        public WeaponId WeaponId => loadout[Slot];
        public WeaponSettings WeaponStats => slotStats[Slot];
        public int Slot { get; private set; }
        public Difficulty Difficulty { get; private set; } = Difficulty.Veteran;
        public int Score { get; private set; }
        public int Kills { get; private set; }
        /// <summary>Cores recovered or reactors destroyed.</summary>
        public int GoalsDone { get; private set; }
        public int BossPhase { get; private set; }
        public int Shots { get; private set; }
        public int Hits { get; private set; }
        public float Accuracy => Shots == 0 ? 0f : (float)Hits / Shots;
        /// <summary>Seconds since the first robots were sent.</summary>
        public double GoalSeconds => goalStartedAt < 0 ? 0 : Clock - goalStartedAt;
        public double GoalSecondsLeft => Math.Max(0, Config.goalSeconds - GoalSeconds);
        /// <summary>Objectives that are still to be dealt with.</summary>
        public IReadOnlyList<Objective> Objectives => objectives;
        public float Radius => Config.arenaRadius * space.RadiusScale;
        public IReadOnlyList<Enemy> Enemies => active;
        public IReadOnlyList<Bolt> Bolts => bolts;
        public CombatAudio Audio => sounds;
        public ICombatSpace Space => space;
        public bool Triggered { get; set; }

        public event Action<string, string> Announced;
        /// <summary>Raised when a shot hits a robot; the argument is true when it was destroyed.</summary>
        public event Action<bool> HitRobot;
        /// <summary>Raised when the player is hurt, with the direction the attack came from.</summary>
        public event Action<Vector3> PlayerHurt;

        public void Attach(ICombatSpace combatSpace)
        {
            space = combatSpace;
            fightSpace = new FightSpace(this);
        }

        /// <summary>The arena as robots see it: they also walk around mission objectives.</summary>
        private sealed class FightSpace : ICombatSpace
        {
            private const float Gap = 0.55f;
            private readonly CombatDirector owner;
            public FightSpace(CombatDirector owner) => this.owner = owner;
            public Transform Arena => owner.space.Arena;
            public Camera Viewer => owner.space.Viewer;
            public bool Ready => owner.space.Ready;
            public float RadiusScale => owner.space.RadiusScale;
            public bool Virtual => owner.space.Virtual;
            public bool Measured => owner.space.Measured;
            public bool IsClearAir(Vector3 spot, float radius) => owner.space.IsClearAir(spot, radius);
            public bool IsClear(Vector3 spot)
            {
                foreach (var objective in owner.objectives)
                    if (objective.Kind == ObjectiveKind.Reactor && SafeSpawn.FlatDistance(spot, objective.transform.position) < Gap) return false;
                return owner.space.IsClear(spot);
            }
        }

        private void Start()
        {
            if (GameRoot.Instance == null) return;
            var settings = GameRoot.Instance.Save.Data.settings;
            sounds.Volume = settings.masterVolume * settings.sfxVolume;
            Haptics.Enabled = settings.haptics;
        }

        public bool Begin(SurvivalConfig config)
        {
            if (State != FightState.Waiting || space == null || !space.Ready || config == null) return false;
            Config = config;
            Clock = 0;
            Score = Kills = 0;
            var player = config.player;
            Player = new Vitals(player.health, player.shield, player.shieldPerSecond, player.shieldDelay);
            TakeWeapons();
            Waves = new WaveDirector(config, 0);
            Waves.Started += OnWaveStarted;
            Waves.Cleared += OnWaveCleared;
            BeginDrones();
            BeginMatch();
            if (config.goal == FightGoal.Training) BeginTraining();
            State = FightState.Fighting;
            BossPhase = config.bossPhases > 1 ? 1 : 0;
            Announced?.Invoke("GET READY", Briefing(config));
            // A fight can also end from the pause menu, so the session asks for the numbers when it ends.
            if (GameRoot.Instance != null && GameRoot.Instance.Game.Session != null) GameRoot.Instance.Game.Session.Reporting = Report;
            return true;
        }

        private void Update() => Step(Time.deltaTime);

        /// <summary>Advances the fight. Tests call it directly to run a whole match quickly.</summary>
        public void Step(float deltaTime)
        {
            if (State == FightState.Waiting || deltaTime <= 0f) return;
            bool hold = !space.Ready;
            if (State == FightState.Fighting && hold) SetHold(true);
            else if (State == FightState.OnHold && !hold) SetHold(false);
            if (State == FightState.OnHold) return;

            Clock += deltaTime;
            if (State == FightState.Fighting)
            {
                Player.Tick(Clock, deltaTime);
                foreach (var magazine in slots) magazine.Tick(Clock);
                TickDrones(deltaTime);
                if (Triggered && !PlayerDown) Fire();
                Resupply();
                Waves.Tick(Clock);
                TickGoal(deltaTime);
                if (State == FightState.Fighting && Match == null && Waves.WantsSpawn(Clock, out var kind)) TrySpawn(kind);
            }
            for (int i = active.Count - 1; i >= 0; i--) active[i].Tick(Clock, deltaTime, fightSpace, Radius, active);
            TickBolts(deltaTime);

            if (State == FightState.Fighting || endIn <= 0f) return;
            endIn -= deltaTime;
            if (endIn <= 0f) Finish();
        }

        public void Reload()
        {
            if (State != FightState.Fighting || !Weapon.TryReload(Clock)) return;
            reloaded = true;
            sounds.Play(CombatSound.Reload);
        }

        private static CombatSound ShotSound(WeaponId weapon)
        {
            switch (weapon)
            {
                case WeaponId.Sidearm: return CombatSound.SidearmShot;
                case WeaponId.Breacher: return CombatSound.BreacherShot;
                case WeaponId.Longshot: return CombatSound.LongshotShot;
                case WeaponId.ArcCaster: return CombatSound.ArcShot;
                default: return CombatSound.PlayerShot;
            }
        }

        /// <summary>Changes to the next weapon. A reload that has started goes on in the background.</summary>
        public void SwitchWeapon() => SwitchWeapon(slots == null ? 0 : (Slot + 1) % slots.Length);

        public void SwitchWeapon(int slot)
        {
            if (State != FightState.Fighting || PlayerDown || slot == Slot || slot < 0 || slot >= slots.Length) return;
            Slot = slot;
            readyAt = Clock + SwitchSeconds;
            sounds.Play(CombatSound.WeaponSwitch);
            switched = true;
        }

        private void TakeWeapons()
        {
            if (GameRoot.Instance != null)
            {
                var profile = GameRoot.Instance.Save.Data.profile;
                loadout = new[] { profile.primary, profile.secondary };
                if (GameRoot.Instance.Game.Session != null) Difficulty = GameRoot.Instance.Game.Session.Difficulty;
            }
            if (Drones) loadout = FieldKit; // Every style of weapon is at hand, as no walk to the armoury is possible.
            slotStats = new WeaponSettings[loadout.Length];
            slots = new Magazine[loadout.Length];
            for (int i = 0; i < loadout.Length; i++)
            {
                // Each fight has its own numbers for the standard rifle.
                var stats = slotStats[i] = loadout[i] == WeaponId.PulseRifle ? Config.weapon : Arsenal.Find(loadout[i]).Settings;
                slots[i] = new Magazine(stats.magazine, stats.reserve, stats.fireInterval, stats.reloadSeconds);
            }
            Slot = 0;
            readyAt = 0;
        }

        private bool Unranked => Config.goal == FightGoal.Practice || Config.goal == FightGoal.Training;

        private void AddScore(int points) => Score += Mathf.RoundToInt(points * DifficultyRules.Score(Difficulty));

        private void Fire()
        {
            if (Clock < readyAt) return;
            if (!Weapon.TryFire(Clock))
            {
                if (Weapon.Loaded > 0 || Weapon.Reloading) return;
                if (Weapon.Reserve > 0) Reload();
                else if (Clock - lastEmptyClick > 0.4)
                {
                    lastEmptyClick = Clock;
                    sounds.Play(CombatSound.EmptyMagazine);
                }
                return;
            }
            sounds.Play(ShotSound(WeaponId));
            Shots++;
            Haptics.Play(Haptic.Light);

            var eye = space.Viewer.transform;
            Physics.SyncTransforms(); // Robots have moved since the last physics step.
            int pellets = Mathf.Max(1, WeaponStats.pellets);
            bool anyHit = false, anyDown = false;
            var best = HitQuality.Body;
            for (int i = 0; i < pellets && State == FightState.Fighting; i++)
            {
                Vector3 aim = eye.forward;
                if (WeaponStats.spread > 0f)
                {
                    Vector2 stray = UnityEngine.Random.insideUnitCircle * WeaponStats.spread;
                    aim = eye.rotation * (Quaternion.Euler(stray.x, stray.y, 0) * Vector3.forward);
                }
                if (!Shoot(eye, aim, out bool destroyed, out var quality)) continue;
                if (quality > best) best = quality;
                anyHit = true;
                anyDown |= destroyed;
            }
            if (!anyHit) return;
            Hits++;
            HitRobot?.Invoke(anyDown);
            if (Drones) Reward(best);
        }

        /// <returns>True when it hit something that can be destroyed.</returns>
        private bool Shoot(Transform eye, Vector3 aim, out bool destroyed, out HitQuality quality)
        {
            destroyed = false;
            quality = HitQuality.Body;
            bool found = Trace(eye.position, aim, out var hit);
            effects.Show(eye, found ? hit.point : eye.position + aim * ShotRange, found ? hit.normal : -aim, found);
            var objective = found ? hit.collider.GetComponentInParent<Objective>() : null;
            if (objective != null && objective.Kind == ObjectiveKind.Reactor && !objective.Done) { destroyed = HitReactor(objective, hit.point); return true; }
            var enemy = found ? hit.collider.GetComponentInParent<Enemy>() : null;
            if (enemy == null || !enemy.Alive || enemy.Side == 0) return false; // Allies cannot be hurt.
            quality = enemy.Judge(hit.collider);
            float damage = WeaponStats.damage * enemy.DamageShare(hit.collider);
            if (quality == HitQuality.Critical) enemy.Brain.Interrupt(Clock); // A hit in the charging eye also breaks off the attack.
            destroyed = enemy.Hit(damage, hit.point, hit.normal, Clock);
            sounds.Play(CombatSound.RobotHit, hit.point);
            if (enemy.IsBoss && !destroyed) CheckBossPhase(enemy);
            if (destroyed) OnDestroyed(enemy);
            if (State == FightState.Fighting) Chain(enemy);
            return true;
        }

        private bool HitReactor(Objective reactor, Vector3 point)
        {
            bool destroyed = reactor.Hit(WeaponStats.damage, Clock);
            sounds.Play(CombatSound.RobotHit, point);
            if (destroyed) OnGoalDone(reactor, ReactorScore, "REACTOR DOWN");
            return destroyed;
        }

        private void CheckBossPhase(Enemy boss)
        {
            if (Config.bossPhases <= 1) return;
            float share = boss.Vitals.Health / boss.Vitals.MaxHealth;
            int phase = Mathf.Clamp(1 + Mathf.FloorToInt((1f - share) * Config.bossPhases), 1, Config.bossPhases);
            if (phase <= BossPhase) return;
            BossPhase = phase;
            int shooters = Config.robotsPerBossPhase / 2;
            Waves.Reinforce(Config.robotsPerBossPhase - shooters, shooters);
            sounds.Play(Drones ? CombatSound.BossPhase : CombatSound.WaveStart);
            Announced?.Invoke($"PHASE {phase}", phase == Config.bossPhases ? "It is furious. Attacks come faster now." : "It is calling for help.");
        }

        // ---- Goals other than clearing waves ----

        private static string Briefing(SurvivalConfig config)
        {
            switch (config.goal)
            {
                case FightGoal.Survive: return $"Hold out for {config.goalSeconds:0} seconds.";
                case FightGoal.RecoverCores: return "Walk to each core, or keep it in your sights to scan it.";
                case FightGoal.DestroyReactors: return $"Shoot down all {config.goalCount} reactors.";
                case FightGoal.Match: return config.holdZone ? "Stand in the ring, and keep the rivals out." : config.allies > 0 ? "Teal lights are your squad. Amber lights are rivals." : config.everyoneAlone ? "Everyone is against everyone." : "Only one of you can win.";
                case FightGoal.Training: return "Follow the instructions at the top.";
                case FightGoal.Practice: return "These robots never attack.";
                case FightGoal.Precision: return $"Hit {config.goalCount} eyes. They count most while they charge.";
                default: return config.Drones && config.bossPhases <= 1 ? "Stand still and turn. Drones will surround you." : config.bossPhases > 1 ? "Its armour is strong. Hit the green core when it opens." : "Robots are on their way.";
            }
        }

        private void TickGoal(float deltaTime)
        {
            var goal = Config.goal;
            if (goal == FightGoal.ClearWaves || Waves.Number == 0) return;
            if (goalStartedAt < 0) goalStartedAt = Clock;
            if (Match != null) { TickMatch(deltaTime); return; }
            if (Unranked)
                foreach (var magazine in slots) if (magazine.Reserve < magazine.Capacity) magazine.AddReserve(magazine.Capacity - magazine.Reserve);
            if (goal == FightGoal.Training) { TickTraining(); return; }

            if (goal == FightGoal.RecoverCores || goal == FightGoal.DestroyReactors)
            {
                // Cores appear one after the other, so the player keeps moving. Reactors all stand from the start.
                int atOnce = goal == FightGoal.RecoverCores ? 1 : Config.goalCount;
                if (objectives.Count < atOnce && GoalsDone + objectives.Count < Config.goalCount) TryPlaceObjective();
                for (int i = objectives.Count - 1; i >= 0; i--)
                    if (objectives[i].Tick(deltaTime, space.Viewer.transform)) OnGoalDone(objectives[i], CoreScore, "CORE RECOVERED");
                if (State != FightState.Fighting) return;
            }
            if (Config.goalSeconds <= 0f || GoalSeconds < Config.goalSeconds) return;
            if (goal == FightGoal.Survive) { AddScore(SurviveScore); Win("LINE HELD", "You made it."); }
            else if (goal == FightGoal.Practice) Win("TIME IS UP", $"{Kills} robots, {Accuracy:P0} accuracy.");
            else Lose("OUT OF TIME", Progress());
        }

        private void TryPlaceObjective()
        {
            Occupied();
            if (!SafeSpawn.TryPick(space.Arena.position, Radius, space.Viewer.transform.position, occupied, () => UnityEngine.Random.value, fightSpace.IsClear, out var spot)) return;
            var kind = Config.goal == FightGoal.RecoverCores ? ObjectiveKind.Core : ObjectiveKind.Reactor;
            objectives.Add(Instantiate(Array.Find(objectivePrefabs, p => p.Kind == kind), spot, Quaternion.identity, space.Arena));
        }

        private void OnGoalDone(Objective objective, int score, string title)
        {
            objectives.Remove(objective);
            GoalsDone++;
            AddScore(score);
            sounds.Play(CombatSound.WaveClear);
            Haptics.Play(Haptic.Medium);
            if (GoalsDone >= Config.goalCount) Win("MISSION COMPLETE", Progress() + ".");
            else Announced?.Invoke(title, $"{Config.goalCount - GoalsDone} to go.");
        }

        /// <summary>Ends the fight early, with every robot shutting down.</summary>
        private void Win(string title, string body)
        {
            foreach (var enemy in active)
                if (enemy.Alive && enemy.Side != 0) enemy.Hit(float.MaxValue, enemy.Chest, Vector3.up, Clock);
            End(FightState.Won, title, body);
        }

        private void Lose(string title, string body) => End(FightState.Lost, title, body);

        private void End(FightState state, string title, string body)
        {
            State = state;
            Triggered = false;
            endIn = EndDelay;
            Announced?.Invoke(title, body);
        }

        private void Occupied()
        {
            occupied.Clear();
            foreach (var enemy in active) occupied.Add(enemy.transform.position);
            foreach (var objective in objectives) occupied.Add(objective.transform.position);
        }

        /// <summary>How far the player got, in the words of this kind of fight.</summary>
        public string Progress()
        {
            switch (Config.goal)
            {
                case FightGoal.Survive: return $"{ARCombatArena.UI.ResultsController.FormatTime(Math.Min(GoalSeconds, Config.goalSeconds))} of {ARCombatArena.UI.ResultsController.FormatTime(Config.goalSeconds)}";
                case FightGoal.RecoverCores:
                case FightGoal.DestroyReactors: return $"{GoalsDone} of {Config.goalCount}";
                case FightGoal.Match: return Config.everyoneAlone ? $"{Ordinal(Match.Winner == 0 ? 1 : Match.Winner > 0 ? Math.Max(2, Match.Place(0)) : Match.Place(0))} of {Match.Sides}" : $"{Match.Points(0)} : {Match.Points(1)}";
                case FightGoal.Training: return $"{GoalsDone} of {TrainingSteps}";
                case FightGoal.Practice: return $"{Accuracy:P0} ({Hits} of {Shots})";
                case FightGoal.Precision: return $"{GoalsDone} of {Config.goalCount}";
                default: if (Drones && Config.bossPhases <= 1) return $"{WavesCleared} of {Config.waveCount}"; return Config.bossPhases > 1 ? $"{BossPhase} of {Config.bossPhases}" : $"{Waves.Number} of {Config.waveCount}";
            }
        }

        private string ProgressLabel()
        {
            switch (Config.goal)
            {
                case FightGoal.Survive: return "Time held";
                case FightGoal.RecoverCores: return "Cores recovered";
                case FightGoal.DestroyReactors: return "Reactors destroyed";
                case FightGoal.Match: return Config.everyoneAlone ? "Final place" : "Final score";
                case FightGoal.Training: return "Steps completed";
                case FightGoal.Practice: return "Accuracy";
                case FightGoal.Precision: return "Precision hits";
                default: return Config.bossPhases > 1 ? "Boss phase" : Drones ? "Waves completed" : "Wave reached";
            }
        }

        /// <summary>The nearest thing under the crosshair. A near miss counts as a hit, because a held phone is never still.</summary>
        private bool Trace(Vector3 from, Vector3 direction, out RaycastHit hit)
        {
            bool solid = Physics.Raycast(from, direction, out hit, ShotRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (solid && hit.collider.GetComponentInParent<Enemy>() != null) return true;
            float limit = solid ? hit.distance : ShotRange, best = limit, assist = Drones && Locked ? LockedAssist : AimAssistRadius;
            int count = Physics.SphereCastNonAlloc(from, assist, direction, shotHits, limit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var candidate = shotHits[i];
                if (candidate.distance <= 0f || candidate.distance >= best || candidate.collider.GetComponentInParent<Enemy>() == null) continue;
                best = candidate.distance;
                hit = candidate;
                solid = true;
            }
            return solid;
        }

        private void Resupply()
        {
            // Running dry must not end the game: after a short wait one magazine arrives.
            if (Weapon.Loaded > 0 || Weapon.Reserve > 0 || Weapon.Reloading) { emptySince = -1; return; }
            if (emptySince < 0) { emptySince = Clock; return; }
            if (Clock - emptySince < ResupplyAfter) return;
            Weapon.AddReserve(Weapon.Capacity);
            Announced?.Invoke("RESUPPLIED", "One magazine delivered.");
            Reload();
        }

        private void TrySpawn(EnemyKind kind)
        {
            if (Drones) { TrySpawnDrone(kind); return; }
            Occupied();
            Vector3 player = space.Viewer.transform.position;
            // No free spot means the wave waits; a robot is never forced into furniture or onto the player.
            if (!SafeSpawn.TryPick(space.Arena.position, Radius, player, occupied, () => UnityEngine.Random.value, fightSpace.IsClear, out var spot)) return;
            var spawned = Take(kind);
            Vector3 facing = Vector3.ProjectOnPlane(player - spot, Vector3.up);
            spawned.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(facing));
            var stats = Config.StatsFor(kind, Waves.Number);
            stats = stats.At(Difficulty);
            stats.speed *= Mathf.Sqrt(space.RadiusScale); // A larger arena should not mean waiting for robots.
            var role = Unranked ? EnemyRole.Passive : kind == EnemyKind.Boss && Config.bossPhases > 1 ? EnemyRole.PhasedBoss : EnemyRole.Normal;
            spawned.Begin(stats, Clock, UnityEngine.Random.value > 0.5f, role);
            active.Add(spawned);
            Waves.Spawned(kind, Clock);
            sounds.Play(CombatSound.RobotAppears, spawned.Chest);
            if (kind == EnemyKind.Boss) Announced?.Invoke("WARDEN INBOUND", "Keep moving. Watch for the red glow.");
        }

        private Enemy Take(EnemyKind kind)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i].Kind != kind) continue;
                var reused = pool[i];
                pool.RemoveAt(i);
                return reused;
            }
            foreach (var prefab in enemyPrefabs)
            {
                if (prefab.Kind != kind) continue;
                // A child of the arena, so robots follow when AR corrects the arena's position.
                var made = Instantiate(prefab, space.Arena);
                made.Attacked += OnEnemyAttacked;
                made.WarningStarted += enemy => sounds.Play(CombatSound.RobotWarning, enemy.Chest);
                made.View.Bursting += view => sounds.Play(CombatSound.RobotDestroyed, view.transform.position + Vector3.up * 0.4f);
                made.View.Gone += _ => Retire(made);
                return made;
            }
            throw new InvalidOperationException($"There is no {kind} prefab.");
        }

        private void Retire(Enemy enemy)
        {
            if (!active.Remove(enemy)) return;
            enemy.gameObject.SetActive(false);
            pool.Add(enemy);
        }

        private void OnEnemyAttacked(Enemy enemy, bool shot)
        {
            if (State != FightState.Fighting) return;
            if (enemy.Flight != null) { DroneAttack(enemy); return; }
            if (!shot)
            {
                if (enemy.Foe != null) HurtFighter(enemy.Foe, enemy.Stats.damage, enemy.Side);
                else Hurt(enemy.Stats.damage, enemy.Chest, enemy.Side);
                return;
            }
            sounds.Play(CombatSound.RobotShot, enemy.Chest);
            Vector3 target = enemy.Foe != null ? enemy.Foe.Chest : space.Viewer.transform.position;
            if (enemy.Kind == EnemyKind.Rival) target += UnityEngine.Random.insideUnitSphere * 0.3f; // Operators miss now and then, like people.
            foreach (var muzzle in enemy.Muzzles)
            {
                var bolt = spareBolts.Count > 0 ? spareBolts.Pop() : Instantiate(boltPrefab, transform);
                bolt.Launch(muzzle.position, target, enemy.Stats.damage / enemy.Muzzles.Count, enemy.Side);
                bolts.Add(bolt);
            }
        }

        private void TickBolts(float deltaTime)
        {
            Vector3 player = space.Viewer.transform.position;
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var bolt = bolts[i];
                Enemy struck = null;
                foreach (var body in active)
                    if (body.Alive && body.Side != bolt.Side && bolt.WillTouch(deltaTime, body.Chest, Bolt.HitRadius)) { struck = body; break; }
                var result = struck != null ? Bolt.Result.Ended : bolt.Tick(deltaTime, player, bolt.Side != 0 && !PlayerDown);
                if (result == Bolt.Result.Flying) continue;
                bolts.RemoveAt(i);
                bolt.gameObject.SetActive(false);
                spareBolts.Push(bolt);
                if (result == Bolt.Result.HitPlayer) Hurt(bolt.Damage, bolt.Origin, bolt.Side);
                else if (struck != null && State == FightState.Fighting) HurtFighter(struck, bolt.Damage, bolt.Side);
            }
        }

        private void Hurt(float damage, Vector3 from, int bySide)
        {
            if (PlayerDown || Clock < safeUntil) return;
            float healthBefore = Player.Health;
            if (State != FightState.Fighting || !Player.Damage(damage, Clock)) return;
            if (Player.Health < healthBefore) hurt = waveHurt = true;
            sounds.Play(CombatSound.PlayerHurt);
            Haptics.Play(Player.Shield > 0f ? Haptic.Medium : Haptic.Heavy);
            PlayerHurt?.Invoke(from);
            if (Player.Alive) return;
            if (Match != null) { PlayerIsDown(bySide); return; }
            Lose("ARENA LOST", $"{ProgressLabel()}: {Progress()}");
        }

        private void OnDestroyed(Enemy enemy)
        {
            Kills++;
            if (enemy.IsBoss) bosses++;
            if (Drones) OnDroneDestroyed(enemy); else AddScore(enemy.Stats.score);
            Weapon.AddReserve(WeaponStats.roundsPerKill);
            Haptics.Play(enemy.IsBoss ? Haptic.Heavy : Haptic.Medium);
            if (Match != null) FighterDown(enemy, 0);
            else Waves.Destroyed(Clock);
        }

        private void OnWaveStarted(int number)
        {
            sounds.Play(CombatSound.WaveStart);
            // Bosses and missions have their own announcements.
            if (Config.goal != FightGoal.ClearWaves || Config.bossPhases > 1) return;
            Announced?.Invoke(Waves.IsFinalWave ? "FINAL WAVE" : $"WAVE {number}", $"{Waves.Plan.Total} {(Drones ? "drones" : "robots")} incoming.");
        }

        private void OnWaveCleared(int number)
        {
            if (Drones) { OnDroneWaveCleared(); Earn(Config.waveClearScore * number, "WAVE CLEARED"); }
            else AddScore(Config.waveClearScore * number);
            sounds.Play(CombatSound.WaveClear);
            if (Waves.Phase == WavePhase.Won)
            {
                End(FightState.Won, Drones ? "MISSION COMPLETE" : "ARENA SECURED", Drones ? "The sky is clear." : "Every robot is down.");
                return;
            }
            Player.Heal(Config.player.healPerWave);
            for (int i = 0; i < slots.Length; i++) slots[i].AddReserve(slotStats[i].roundsPerWave);
            Announced?.Invoke($"WAVE {number} CLEARED", "Reload and get ready.");
        }

        private void SetHold(bool hold)
        {
            State = hold ? FightState.OnHold : FightState.Fighting;
            if (hold) Triggered = false;
            foreach (var enemy in active) enemy.View.Freeze(hold);
        }

        private void Report()
        {
            var session = GameRoot.Instance != null ? GameRoot.Instance.Game.Session : null;
            if (session == null) return;
            session.Report = new SessionReport
            {
                Variant = Config.displayName, Score = Score, Kills = Kills, Wave = Waves.Number, WaveCount = Config.waveCount, Seconds = Clock,
                ProgressLabel = ProgressLabel(), Progress = Progress(), Ranked = !Unranked, Standings = Match?.Standings(),
                Shots = Shots, Hits = Hits, Bosses = bosses, Untouched = !hurt, Match = Match != null,
                MissionId = Drones ? Config.missionId : null, BestCombo = Combo.Best, PreciseHits = PreciseHits, CriticalHits = CriticalHits, WavesCleared = WavesCleared
            };
        }

        private void Finish()
        {
            var game = GameRoot.Instance != null ? GameRoot.Instance.Game : null;
            if (game == null || game.Session == null) return;
            game.EndSession(State == FightState.Won ? SessionOutcome.Completed : SessionOutcome.Defeated);
        }
    }
}
