using System;
using System.Collections.Generic;
using ARCombatArena.Core;
using UnityEngine;

namespace ARCombatArena.Combat
{
    public enum FightState { Waiting, Fighting, OnHold, Won, Lost }

    /// <summary>
    /// Runs a survival fight from the first wave to victory or defeat. It keeps its own clock, so pausing the game
    /// or losing AR tracking stops every robot, bolt, reload and timer together.
    /// </summary>
    public sealed class CombatDirector : MonoBehaviour
    {
        private const float AimAssistRadius = 0.05f;
        private const float ShotRange = 12f;
        private const float EndDelay = 2.5f;
        private const float ResupplyAfter = 2f;

        [SerializeField] private SurvivalConfig[] variants;
        [SerializeField] private Enemy[] enemyPrefabs;
        [SerializeField] private Bolt boltPrefab;
        [SerializeField] private ShotEffects effects;
        [SerializeField] private CombatAudio sounds;

        private readonly List<Enemy> active = new List<Enemy>();
        private readonly List<Enemy> pool = new List<Enemy>();
        private readonly List<Bolt> bolts = new List<Bolt>();
        private readonly Stack<Bolt> spareBolts = new Stack<Bolt>();
        private readonly List<Vector3> occupied = new List<Vector3>();
        private readonly RaycastHit[] shotHits = new RaycastHit[16];
        private ICombatSpace space;
        private double emptySince = -1;
        private float endIn;
        private double lastEmptyClick;

        public IReadOnlyList<SurvivalConfig> Variants => variants;
        public SurvivalConfig Config { get; private set; }
        public FightState State { get; private set; } = FightState.Waiting;
        public double Clock { get; private set; }
        public WaveDirector Waves { get; private set; }
        public Vitals Player { get; private set; }
        public Magazine Weapon { get; private set; }
        public int Score { get; private set; }
        public int Kills { get; private set; }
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

        public void Attach(ICombatSpace combatSpace) => space = combatSpace;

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
            var weapon = config.weapon;
            Weapon = new Magazine(weapon.magazine, weapon.reserve, weapon.fireInterval, weapon.reloadSeconds);
            Waves = new WaveDirector(config, 0);
            Waves.Started += OnWaveStarted;
            Waves.Cleared += OnWaveCleared;
            State = FightState.Fighting;
            Announced?.Invoke("GET READY", "Robots are on their way.");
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
                Weapon.Tick(Clock);
                if (Triggered) Fire();
                Resupply();
                Waves.Tick(Clock);
                if (State == FightState.Fighting && Waves.WantsSpawn(Clock, out var kind)) TrySpawn(kind);
            }
            for (int i = active.Count - 1; i >= 0; i--) active[i].Tick(Clock, deltaTime, space, Config.arenaRadius, active);
            TickBolts(deltaTime);

            if (State == FightState.Fighting || endIn <= 0f) return;
            endIn -= deltaTime;
            if (endIn <= 0f) Finish();
        }

        public void Reload()
        {
            if (State == FightState.Fighting && Weapon.TryReload(Clock)) sounds.Play(CombatSound.Reload);
        }

        private void Fire()
        {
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
            sounds.Play(CombatSound.PlayerShot);
            Haptics.Play(Haptic.Light);

            var eye = space.Viewer.transform;
            Physics.SyncTransforms(); // Robots have moved since the last physics step.
            bool found = Trace(eye.position, eye.forward, out var hit);
            effects.Show(eye, found ? hit.point : eye.position + eye.forward * ShotRange, found ? hit.normal : -eye.forward, found);
            var enemy = found ? hit.collider.GetComponentInParent<Enemy>() : null;
            if (enemy == null || !enemy.Alive) return;
            bool destroyed = enemy.Hit(Config.weapon.damage, hit.point, hit.normal, Clock);
            HitRobot?.Invoke(destroyed);
            sounds.Play(CombatSound.RobotHit, hit.point);
            if (destroyed) OnDestroyed(enemy);
        }

        /// <summary>The nearest thing under the crosshair. A near miss counts as a hit, because a held phone is never still.</summary>
        private bool Trace(Vector3 from, Vector3 direction, out RaycastHit hit)
        {
            bool solid = Physics.Raycast(from, direction, out hit, ShotRange, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (solid && hit.collider.GetComponentInParent<Enemy>() != null) return true;
            float limit = solid ? hit.distance : ShotRange, best = limit;
            int count = Physics.SphereCastNonAlloc(from, AimAssistRadius, direction, shotHits, limit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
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
            occupied.Clear();
            foreach (var enemy in active) occupied.Add(enemy.transform.position);
            Vector3 player = space.Viewer.transform.position;
            // No free spot means the wave waits; a robot is never forced into furniture or onto the player.
            if (!SafeSpawn.TryPick(space.Arena.position, Config.arenaRadius, player, occupied, () => UnityEngine.Random.value, space.IsClear, out var spot)) return;
            var spawned = Take(kind);
            Vector3 facing = Vector3.ProjectOnPlane(player - spot, Vector3.up);
            spawned.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(facing));
            spawned.Begin(Config.StatsFor(kind, Waves.Number), Clock, UnityEngine.Random.value > 0.5f);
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
            if (!shot) { Hurt(enemy.Stats.damage, enemy.Chest); return; }
            sounds.Play(CombatSound.RobotShot, enemy.Chest);
            Vector3 target = space.Viewer.transform.position;
            foreach (var muzzle in enemy.Muzzles)
            {
                var bolt = spareBolts.Count > 0 ? spareBolts.Pop() : Instantiate(boltPrefab, transform);
                bolt.Launch(muzzle.position, target, enemy.Stats.damage / enemy.Muzzles.Count);
                bolts.Add(bolt);
            }
        }

        private void TickBolts(float deltaTime)
        {
            Vector3 player = space.Viewer.transform.position;
            for (int i = bolts.Count - 1; i >= 0; i--)
            {
                var bolt = bolts[i];
                var result = bolt.Tick(deltaTime, player);
                if (result == Bolt.Result.Flying) continue;
                bolts.RemoveAt(i);
                bolt.gameObject.SetActive(false);
                spareBolts.Push(bolt);
                if (result == Bolt.Result.HitPlayer) Hurt(bolt.Damage, bolt.Origin);
            }
        }

        private void Hurt(float damage, Vector3 from)
        {
            if (State != FightState.Fighting || !Player.Damage(damage, Clock)) return;
            sounds.Play(CombatSound.PlayerHurt);
            Haptics.Play(Player.Shield > 0f ? Haptic.Medium : Haptic.Heavy);
            PlayerHurt?.Invoke(from);
            if (Player.Alive) return;
            State = FightState.Lost;
            Triggered = false;
            endIn = EndDelay;
            Announced?.Invoke("ARENA LOST", $"You reached wave {Waves.Number} of {Config.waveCount}.");
        }

        private void OnDestroyed(Enemy enemy)
        {
            Kills++;
            Score += enemy.Stats.score;
            Weapon.AddReserve(Config.weapon.roundsPerKill);
            Haptics.Play(enemy.Kind == EnemyKind.Boss ? Haptic.Heavy : Haptic.Medium);
            Waves.Destroyed(Clock);
        }

        private void OnWaveStarted(int number)
        {
            sounds.Play(CombatSound.WaveStart);
            Announced?.Invoke(Waves.IsFinalWave ? "FINAL WAVE" : $"WAVE {number}", $"{Waves.Plan.Total} robots incoming.");
        }

        private void OnWaveCleared(int number)
        {
            Score += Config.waveClearScore * number;
            sounds.Play(CombatSound.WaveClear);
            if (Waves.Phase == WavePhase.Won)
            {
                State = FightState.Won;
                Triggered = false;
                endIn = EndDelay;
                Announced?.Invoke("ARENA SECURED", "Every robot is down.");
                return;
            }
            Player.Heal(Config.player.healPerWave);
            Weapon.AddReserve(Config.weapon.roundsPerWave);
            Announced?.Invoke($"WAVE {number} CLEARED", "Reload and get ready.");
        }

        private void SetHold(bool hold)
        {
            State = hold ? FightState.OnHold : FightState.Fighting;
            if (hold) Triggered = false;
            foreach (var enemy in active) enemy.View.Freeze(hold);
        }

        private void Finish()
        {
            var game = GameRoot.Instance != null ? GameRoot.Instance.Game : null;
            if (game == null || game.Session == null) return;
            game.Session.Report = new SessionReport { Variant = Config.displayName, Score = Score, Kills = Kills, Wave = Waves.Number, WaveCount = Config.waveCount, Seconds = Clock };
            game.EndSession(State == FightState.Won ? SessionOutcome.Completed : SessionOutcome.Defeated);
        }
    }
}
