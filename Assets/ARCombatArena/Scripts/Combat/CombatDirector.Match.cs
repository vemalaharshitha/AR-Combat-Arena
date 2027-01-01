using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>Matches against computer-controlled operators: a duel, two squads, or everyone alone.</summary>
    public sealed partial class CombatDirector
    {
        private const float ProtectedSeconds = 1.5f;
        private const float ThinkSeconds = 0.5f;
        private static readonly string[] RivalNames = { "KESTREL", "HALDEN", "MIREA", "CORVIN" };
        private static readonly string[] AllyNames = { "BASTION", "SABLE" };
        private static readonly Color AllyGlow = new Color(0.05f, 1.1f, 1.15f), RivalGlow = new Color(1.9f, 0.75f, 0.12f);

        [Tooltip("The ring on the floor that squads fight over.")]
        [SerializeField] private GameObject zoneMark;

        private sealed class Fighter { public string Name; public int Side; public Enemy Body; public double BackAt; public double ThinkAt; }
        private readonly List<Fighter> fighters = new List<Fighter>();
        private double playerBackAt = -1, safeUntil = -1;
        private int shownHolder = -9;
        private MaterialPropertyBlock zoneTint;

        /// <summary>Null outside matches.</summary>
        public MatchScore Match { get; private set; }
        public bool PlayerDown => playerBackAt >= 0;
        public double PlayerBackIn => PlayerDown ? System.Math.Max(0, playerBackAt - Clock) : 0;
        public bool HoldingZone => Match != null && Config.holdZone;
        public float ZoneRadius => Radius * 0.34f;
        /// <summary>The side that holds the zone now, -1 when it is empty and -2 when both are in it.</summary>
        public int ZoneHolder { get; private set; } = -1;

        private void BeginMatch()
        {
            fighters.Clear();
            playerBackAt = safeUntil = -1;
            ZoneHolder = -1;
            Match = null;
            zoneMark.SetActive(false);
            if (Config.goal != FightGoal.Match) return;
            var names = new List<string> { Config.everyoneAlone || Config.allies == 0 ? "YOU" : "YOUR SQUAD" };
            for (int i = 0; i < Config.allies; i++) fighters.Add(new Fighter { Name = AllyNames[i % AllyNames.Length], Side = 0 });
            for (int i = 0; i < Config.rivals; i++)
            {
                fighters.Add(new Fighter { Name = RivalNames[i % RivalNames.Length], Side = Config.everyoneAlone ? i + 1 : 1 });
                if (Config.everyoneAlone || Config.rivals == 1) names.Add(RivalNames[i % RivalNames.Length]);
            }
            if (names.Count == 1) names.Add("RIVALS");
            Match = new MatchScore(Config.targetScore, names.ToArray());
            if (!Config.holdZone) return;
            zoneMark.SetActive(true);
            zoneMark.transform.SetParent(space.Arena, false);
            zoneMark.transform.localPosition = Vector3.zero;
            zoneMark.transform.localScale = new Vector3(ZoneRadius, 1f, ZoneRadius);
        }

        private void TickMatch(float deltaTime)
        {
            if (PlayerDown && Clock >= playerBackAt) PlayerReturns();
            foreach (var fighter in fighters)
            {
                if (fighter.Body == null) { if (Clock >= fighter.BackAt) TrySpawn(fighter); }
                else if (Clock >= fighter.ThinkAt) Think(fighter);
            }
            if (Config.holdZone) TickZone(deltaTime);
            if (Config.goalSeconds > 0f && GoalSeconds >= Config.goalSeconds && !Match.SuddenDeath)
            {
                Match.TimeUp();
                if (Match.SuddenDeath) Announced?.Invoke("SUDDEN DEATH", "The next point wins.");
            }
            if (Match.Winner < 0) return;
            if (Match.Winner == 0) Win("VICTORY", Progress());
            else Lose($"{Match.Name(Match.Winner)} {(Match.Name(Match.Winner) == "RIVALS" ? "WIN" : "WINS")}", Progress());
        }

        private void PlayerReturns()
        {
            playerBackAt = -1;
            var player = Config.player;
            Player = new Vitals(player.health, player.shield, player.shieldPerSecond, player.shieldDelay);
            safeUntil = Clock + ProtectedSeconds;
            Announced?.Invoke("BACK IN THE FIGHT", "You are protected for a moment.");
        }

        private void TrySpawn(Fighter fighter)
        {
            Occupied();
            Vector3 player = space.Viewer.transform.position;
            if (!SafeSpawn.TryPick(space.Arena.position, Radius, player, occupied, () => Random.value, fightSpace.IsClear, out var spot)) return;
            var body = Take(EnemyKind.Rival);
            Vector3 facing = Vector3.ProjectOnPlane(space.Arena.position - spot, Vector3.up);
            body.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(facing.sqrMagnitude > 0.01f ? facing : Vector3.forward));
            var stats = Config.rival;
            if (fighter.Side != 0) stats = stats.At(Difficulty); // Allies fight the same at every level.
            stats.speed *= Mathf.Sqrt(space.RadiusScale);
            body.Begin(stats, Clock, Random.value > 0.5f);
            body.Side = fighter.Side;
            body.Name = fighter.Name;
            body.View.Team = fighter.Side == 0 ? AllyGlow : RivalGlow;
            active.Add(body);
            fighter.Body = body;
            sounds.Play(CombatSound.RobotAppears, body.Chest);
            Think(fighter);
        }

        /// <summary>Goes for the nearest opponent it can see, or else the nearest one.</summary>
        private void Think(Fighter fighter)
        {
            fighter.ThinkAt = Clock + ThinkSeconds;
            var body = fighter.Body;
            Enemy best = null;
            bool atPlayer = false;
            float nearest = float.MaxValue;
            void Consider(Enemy foe, Vector3 at)
            {
                float cost = Vector3.Distance(body.Chest, at) + (body.Sees(at) ? 0f : 6f);
                if (foe != null && foe == body.Foe) cost -= 0.8f; // Does not change its mind all the time.
                if (cost >= nearest) return;
                nearest = cost;
                best = foe;
                atPlayer = foe == null;
            }
            foreach (var other in active) if (other.Alive && other.Side != fighter.Side) Consider(other, other.Chest);
            if (fighter.Side != 0 && !PlayerDown) Consider(null, space.Viewer.transform.position);
            body.Foe = best;
            body.Aimless = best == null && !atPlayer;
            body.Rally = Config.holdZone ? space.Arena.position : (Vector3?)null;
            body.RallyRadius = ZoneRadius * 0.7f;
        }

        private void TickZone(float deltaTime)
        {
            Vector3 centre = space.Arena.position;
            int ours = !PlayerDown && SafeSpawn.FlatDistance(space.Viewer.transform.position, centre) <= ZoneRadius ? 1 : 0, theirs = 0;
            foreach (var body in active)
            {
                if (!body.Alive || SafeSpawn.FlatDistance(body.transform.position, centre) > ZoneRadius) continue;
                if (body.Side == 0) ours++; else theirs++;
            }
            ZoneHolder = ours == theirs ? (ours == 0 ? -1 : -2) : ours > theirs ? 0 : 1;
            if (ZoneHolder >= 0) Match.Add(ZoneHolder, deltaTime);
            if (ZoneHolder == shownHolder) return;
            shownHolder = ZoneHolder;
            zoneTint ??= new MaterialPropertyBlock();
            zoneTint.SetColor("_BaseColor", ZoneHolder == 0 ? new Color(0.2f, 0.95f, 0.95f, 0.8f) : ZoneHolder == 1 ? new Color(1f, 0.55f, 0.15f, 0.8f) : new Color(0.75f, 0.8f, 0.85f, 0.45f));
            zoneMark.GetComponentInChildren<Renderer>().SetPropertyBlock(zoneTint);
        }

        /// <summary>A robot or bolt hurt a fighter. Fighters hurt by the player go through the same scoring.</summary>
        private void HurtFighter(Enemy victim, float damage, int bySide)
        {
            Vector3 chest = victim.Chest;
            if (!victim.Hit(damage, chest, Vector3.up, Clock)) { sounds.Play(CombatSound.RobotHit, chest); return; }
            FighterDown(victim, bySide);
        }

        private void FighterDown(Enemy victim, int bySide)
        {
            foreach (var fighter in fighters)
            {
                if (fighter.Body != victim) continue;
                fighter.Body = null;
                fighter.BackAt = Clock + Config.respawnSeconds;
            }
            Point(bySide);
        }

        private void PlayerIsDown(int bySide)
        {
            playerBackAt = Clock + Config.respawnSeconds;
            Triggered = false;
            Point(bySide);
            if (Match.Winner < 0) Announced?.Invoke("YOU ARE DOWN", $"Back in {Config.respawnSeconds:0} seconds.");
            if (Config.allies > 0 || Config.rivals > 1 || Match.Winner >= 0) return;
            // A duel starts every round fresh for both.
            foreach (var fighter in fighters)
                if (fighter.Body != null) fighter.Body.Vitals.Heal(float.MaxValue);
        }

        private void Point(int side) { if (!Config.holdZone) Match.Add(side, 1f); }

        private static string Ordinal(int place) => place == 1 ? "1st" : place == 2 ? "2nd" : place == 3 ? "3rd" : place + "th";
    }
}
