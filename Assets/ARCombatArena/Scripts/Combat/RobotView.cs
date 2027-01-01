using System;
using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>Which animation a robot shows for each act, and how fast it plays.</summary>
    public static class RobotAnimation
    {
        public static readonly string[] Required = { "Idle", "Move", "WindUp", "Strike", "Hit", "Die", "Appear" };

        public static string StateFor(EnemyAct act, bool moving, bool shooting, bool hasShotStates)
        {
            switch (act)
            {
                case EnemyAct.Appear: return "Appear";
                case EnemyAct.WindUp: return shooting && hasShotStates ? "WindUpShot" : "WindUp";
                case EnemyAct.Strike: return shooting && hasShotStates ? "StrikeShot" : "Strike";
                case EnemyAct.Dead: return "Die";
                default: return moving ? "Move" : "Idle";
            }
        }

        /// <summary>A flinch must not hide an attack warning, or the player could not read it.</summary>
        public static bool CanFlinch(EnemyAct act) => act == EnemyAct.Approach || act == EnemyAct.Recover;

        /// <summary>Attacks snap in; walking and idling blend softly.</summary>
        public static float BlendSeconds(string state)
        {
            switch (state)
            {
                case "Appear": return 0f;
                case "Strike": case "StrikeShot": case "Hit": return 0.04f;
                case "Die": return 0.06f;
                case "WindUp": case "WindUpShot": return 0.1f;
                default: return 0.18f;
            }
        }

        /// <summary>Stretches a clip to the length of its act, so a claw lands when the damage does.</summary>
        public static float Speed(float clipSeconds, float actSeconds) =>
            clipSeconds > 0f && actSeconds > 0f ? clipSeconds / actSeconds : 1f;
    }

    /// <summary>Shows a robot's state: animation, hit flash, attack warning glow and destruction.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class RobotView : MonoBehaviour
    {
        private const float FlashSeconds = 0.12f;
        private const float CollapseSeconds = 0.7f;
        private const float BurstSeconds = 1.2f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color AlarmRed = new Color(2f, 0.02f, 0.01f);
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private ParticleSystem hitSparks;
        [SerializeField] private ParticleSystem destructionBurst;
        [Tooltip("Smoke from a badly damaged machine. Flying robots only.")]
        [SerializeField] private ParticleSystem damageSmoke;
        [Tooltip("What stays visible while the robot hides.")]
        [SerializeField] private Renderer[] seenWhenCloaked = new Renderer[0];
        private const float SmokeBelow = 0.5f;
        private float cloak;
        private bool concealed;

        /// <summary>Hidden except for its faint lights.</summary>
        public bool Cloaked { get; set; }
        /// <summary>Health from 0 to 1. Below half, smoke shows the damage.</summary>
        public float Condition { get; set; } = 1f;
        public bool Smoking => damageSmoke != null && damageSmoke.isEmitting;

        private readonly Dictionary<string, float> clipSeconds = new Dictionary<string, float>();
        private readonly List<Slot> slots = new List<Slot>();
        private MaterialPropertyBlock block;
        private Animator animator;
        private EnemyBrain brain;
        private Renderer[] renderers;
        private string playing;
        private float flinchLeft, flashLeft, warning, collapseLeft, burstLeft;
        private bool hasShotStates, dirty;

        /// <summary>Raised when the collapse starts to burst.</summary>
        public event Action<RobotView> Bursting;

        /// <summary>Raised when the burst has faded, so its owner can return it to the pool.</summary>
        public event Action<RobotView> Gone;

        public string Playing => playing;
        /// <summary>The colour of its lights in a match, so friend and opponent are easy to tell apart.</summary>
        public Color? Team { get => team; set { team = value; dirty = true; } }
        private Color? team;

        private struct Slot { public Renderer Renderer; public int Index; public Color Base; public Color Emission; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            animator.keepAnimatorStateOnDisable = true; // The arena is hidden while it is being moved.
            block = new MaterialPropertyBlock();
            renderers = GetComponentsInChildren<MeshRenderer>(true);
            foreach (var part in renderers)
            {
                var materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i].HasProperty(EmissionColor)) // The ground shadow has none.
                    slots.Add(new Slot { Renderer = part, Index = i, Base = materials[i].GetColor(BaseColor), Emission = materials[i].GetColor(EmissionColor) });
            }
            // Clips are named Robot_State.
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                clipSeconds[clip.name.Substring(clip.name.IndexOf('_') + 1)] = clip.length;
            hasShotStates = clipSeconds.ContainsKey("StrikeShot");
        }

        /// <summary>Prepares a new or pooled robot.</summary>
        public void Begin(EnemyBrain owner)
        {
            if (brain != null) brain.ActChanged -= OnActChanged;
            brain = owner;
            brain.ActChanged += OnActChanged;
            flinchLeft = flashLeft = warning = collapseLeft = burstLeft = 0f;
            dirty = true;
            animator.enabled = true;
            Cloaked = concealed = false;
            cloak = 0f;
            Condition = 1f;
            if (damageSmoke != null) damageSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetVisible(true);
            playing = null;
            Play(RobotAnimation.StateFor(brain.Act, false, false, hasShotStates), brain.ActSeconds);
        }

        private void OnDestroy() { if (brain != null) brain.ActChanged -= OnActChanged; }

        /// <summary>Stops the current animation while the fight is on hold, for example when tracking is lost.</summary>
        public void Freeze(bool frozen) => animator.enabled = !frozen;

        /// <summary>Called by the owner every frame of the fight.</summary>
        public void Tick(float deltaTime, bool moving)
        {
            if (brain == null) return;
            if (seenWhenCloaked.Length > 0) Conceal(deltaTime);
            if (damageSmoke != null && Condition <= SmokeBelow && !damageSmoke.isEmitting && burstLeft <= 0f) damageSmoke.Play();
            if (collapseLeft > 0f)
            {
                collapseLeft -= deltaTime;
                if (collapseLeft <= 0f) Burst();
            }
            else if (burstLeft > 0f)
            {
                burstLeft -= deltaTime;
                if (burstLeft <= 0f) Gone?.Invoke(this);
                return;
            }
            else if (flinchLeft > 0f) flinchLeft -= deltaTime;
            else if (RobotAnimation.CanFlinch(brain.Act)) Play(RobotAnimation.StateFor(brain.Act, moving, false, hasShotStates), 0f);

            flashLeft = Mathf.Max(0f, flashLeft - deltaTime);
            warning = brain.Act == EnemyAct.WindUp ? Mathf.Min(1f, warning + deltaTime / Mathf.Max(0.01f, brain.ActSeconds)) : 0f;
            Tint();
        }

        public void Hit(Vector3 point, Vector3 normal)
        {
            if (brain == null) return;
            flashLeft = FlashSeconds;
            if (hitSparks != null)
            {
                hitSparks.transform.SetPositionAndRotation(point, Quaternion.LookRotation(normal));
                hitSparks.Play();
            }
            if (!RobotAnimation.CanFlinch(brain.Act)) return;
            flinchLeft = Length("Hit");
            playing = null; // A second hit restarts the flinch.
            Play("Hit", 0f);
        }

        private void OnActChanged(EnemyAct act)
        {
            if (act == EnemyAct.Dead) collapseLeft = CollapseSeconds;
            else if (RobotAnimation.CanFlinch(act)) return; // Tick chooses between walking and idling.
            flinchLeft = 0f;
            Play(RobotAnimation.StateFor(act, false, brain.Shooting, hasShotStates), act == EnemyAct.Dead ? CollapseSeconds : brain.ActSeconds);
        }

        private void Play(string state, float seconds)
        {
            if (playing == state) return;
            playing = state;
            animator.speed = RobotAnimation.Speed(Length(state), seconds);
            // The blend is given in real seconds, so it is scaled with the playback speed.
            animator.CrossFadeInFixedTime(state, RobotAnimation.BlendSeconds(state) * animator.speed, 0, 0f);
        }

        private float Length(string state) => clipSeconds.TryGetValue(state, out float seconds) ? seconds : 0f;

        private void Burst()
        {
            SetVisible(false);
            if (damageSmoke != null) damageSmoke.Stop();
            Condition = 1f;
            if (destructionBurst != null) destructionBurst.Play();
            burstLeft = BurstSeconds;
            Bursting?.Invoke(this);
        }

        // It flickers while it fades, like a picture that loses its signal.
        private void Conceal(float deltaTime)
        {
            if (burstLeft > 0f) return;
            cloak = Mathf.MoveTowards(cloak, Cloaked ? 1f : 0f, deltaTime * 2.5f);
            bool hide = cloak >= 1f || (cloak > 0f && Mathf.Repeat(cloak * 7f, 1f) < cloak);
            if (hide == concealed) return;
            concealed = hide;
            foreach (var part in renderers) part.enabled = !hide || Array.IndexOf(seenWhenCloaked, part) >= 0;
        }

        private void SetVisible(bool visible) { foreach (var part in renderers) part.enabled = visible; }

        private void Tint()
        {
            bool active = flashLeft > 0f || warning > 0f;
            if (!active && !dirty) return;
            dirty = active;
            float flash = flashLeft / FlashSeconds;
            // Every robot warns in the same red, whatever its own colour. It pulses faster as the attack comes closer.
            var alarm = AlarmRed * (0.55f + 0.45f * Mathf.Cos(warning * warning * 40f));
            float alert = Mathf.Clamp01(warning * 6f);
            foreach (var slot in slots)
            {
                bool lit = slot.Emission.maxColorComponent > 0f;
                var glow = lit && team.HasValue ? team.Value : slot.Emission;
                if (!active && !(lit && team.HasValue)) { slot.Renderer.SetPropertyBlock(null, slot.Index); continue; }
                block.SetColor(BaseColor, Color.Lerp(slot.Base, Color.white, flash));
                block.SetColor(EmissionColor, lit ? Color.Lerp(glow, alarm, alert) : glow);
                slot.Renderer.SetPropertyBlock(block, slot.Index);
            }
        }
    }
}
