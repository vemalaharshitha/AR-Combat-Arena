using System;
using UnityEngine;

namespace ARCombatArena.Combat
{
    public enum EnemyAct { Appear, Approach, WindUp, Strike, Recover, Dead }

    /// <summary>Normal, a practice robot that never attacks, or a boss fought in phases.</summary>
    public enum EnemyRole { Normal, Passive, PhasedBoss }

    /// <summary>How a robot fights. Times are in seconds, distances in metres.</summary>
    [Serializable]
    public struct EnemyTuning
    {
        public float preferredRange;
        public float meleeRange;
        [Tooltip("0 for robots without cannons.")]
        public float shotRange;
        public float appearSeconds;
        public float windUpSeconds;
        public float strikeSeconds;
        public float recoverSeconds;
        [Tooltip("Sideways movement while recovering, as a share of normal speed.")]
        public float strafe;
        [Tooltip("Below this share of health the robot attacks faster. 0 turns it off.")]
        public float enrageBelow;

        [Tooltip("Sideways movement while approaching; used by practice robots.")]
        public float patrol;

        public EnemyTuning As(EnemyRole role)
        {
            var tuning = this;
            if (role == EnemyRole.PhasedBoss) tuning.enrageBelow = 1f / 3f; // Its last phase.
            if (role != EnemyRole.Passive) return tuning;
            tuning.meleeRange = tuning.shotRange = 0f;
            tuning.preferredRange = 2.2f;
            tuning.patrol = 0.7f;
            return tuning;
        }

        public static EnemyTuning For(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Shooter:
                    return new EnemyTuning { preferredRange = 2f, shotRange = 4.5f, appearSeconds = 0.8f, windUpSeconds = 0.8f, strikeSeconds = 0.35f, recoverSeconds = 1.6f, strafe = 1f };
                case EnemyKind.Boss:
                    return new EnemyTuning { preferredRange = 1.4f, meleeRange = 1.6f, shotRange = 5f, appearSeconds = 1.6f, windUpSeconds = 1f, strikeSeconds = 0.5f, recoverSeconds = 1.4f, enrageBelow = 0.5f };
                case EnemyKind.Scout:
                    return new EnemyTuning { shotRange = 6f, appearSeconds = 0.8f, windUpSeconds = 1.1f, strikeSeconds = 0.3f, recoverSeconds = 3.4f };
                case EnemyKind.Assault:
                    return new EnemyTuning { shotRange = 6f, appearSeconds = 0.8f, windUpSeconds = 1.2f, strikeSeconds = 0.5f, recoverSeconds = 3.2f };
                case EnemyKind.Heavy:
                    return new EnemyTuning { shotRange = 6f, appearSeconds = 1f, windUpSeconds = 1.7f, strikeSeconds = 0.5f, recoverSeconds = 3.6f };
                case EnemyKind.Stealth:
                    return new EnemyTuning { shotRange = 6f, appearSeconds = 0.8f, windUpSeconds = 1.4f, strikeSeconds = 0.3f, recoverSeconds = 3.6f };
                case EnemyKind.Overseer:
                    return new EnemyTuning { shotRange = 7f, appearSeconds = 1.6f, windUpSeconds = 1.5f, strikeSeconds = 0.7f, recoverSeconds = 2.8f, enrageBelow = 0.33f };
                case EnemyKind.Rival:
                    return new EnemyTuning { preferredRange = 2.4f, shotRange = 6f, appearSeconds = 0.8f, windUpSeconds = 0.5f, strikeSeconds = 0.25f, recoverSeconds = 0.8f, strafe = 1f, patrol = 0.35f };
                default:
                    return new EnemyTuning { preferredRange = 0.9f, meleeRange = 1.1f, appearSeconds = 0.8f, windUpSeconds = 0.6f, strikeSeconds = 0.45f, recoverSeconds = 0.9f };
            }
        }
    }

    /// <summary>Decides what a robot does. Its owner moves it, animates it and deals the damage.</summary>
    public sealed class EnemyBrain
    {
        private const float EnragedPace = 0.6f;

        private readonly EnemyTuning tuning;
        private double actStartedAt;

        public EnemyAct Act { get; private set; } = EnemyAct.Appear;

        /// <summary>Whether the current or last attack is a cannon shot rather than a claw.</summary>
        public bool Shooting { get; private set; }
        public bool Enraged { get; private set; }

        /// <summary>How long the current act lasts, so its animation can match. 0 when it has no fixed length.</summary>
        public float ActSeconds
        {
            get
            {
                switch (Act)
                {
                    case EnemyAct.Appear: return tuning.appearSeconds;
                    case EnemyAct.WindUp: return tuning.windUpSeconds * (Enraged ? EnragedPace : 1f);
                    case EnemyAct.Strike: return tuning.strikeSeconds;
                    default: return 0f;
                }
            }
        }

        public event Action<EnemyAct> ActChanged;

        public EnemyBrain(EnemyTuning tuning, double now)
        {
            this.tuning = tuning;
            actStartedAt = now;
        }

        /// <returns>True on the single tick in which an attack is carried out.</returns>
        public bool Tick(double now, float distance, bool canSeePlayer, float healthShare)
        {
            if (Act == EnemyAct.Dead) return false;
            Enraged = tuning.enrageBelow > 0f && healthShare <= tuning.enrageBelow;
            float pace = Enraged ? EnragedPace : 1f;
            double elapsed = now - actStartedAt;
            switch (Act)
            {
                case EnemyAct.Appear:
                    if (elapsed >= tuning.appearSeconds) Enter(EnemyAct.Approach, now);
                    break;
                case EnemyAct.Approach:
                    if (!canSeePlayer) break;
                    bool melee = tuning.meleeRange > 0f && distance <= tuning.meleeRange;
                    if (!melee && distance > tuning.shotRange) break;
                    Shooting = !melee;
                    Enter(EnemyAct.WindUp, now);
                    break;
                case EnemyAct.WindUp:
                    // The warning gives the player time to step away or take cover.
                    if (elapsed < tuning.windUpSeconds * pace) break;
                    Enter(EnemyAct.Strike, now);
                    // A shot always leaves the cannon and can miss; a claw only lands in reach.
                    return Shooting || (distance <= tuning.meleeRange && canSeePlayer);
                case EnemyAct.Strike:
                    if (elapsed >= tuning.strikeSeconds) Enter(EnemyAct.Recover, now);
                    break;
                case EnemyAct.Recover:
                    if (elapsed >= tuning.recoverSeconds * pace) Enter(EnemyAct.Approach, now);
                    break;
            }
            return false;
        }

        // A robot with claws and cannons shoots on sight. It walks while it recovers, or it would never come close enough to claw.
        private bool ClosesIn => tuning.meleeRange > 0f && tuning.shotRange > 0f;

        /// <summary>Forward speed from -1 to 1. Robots back away when the player walks into them.</summary>
        public float Advance(float distance)
        {
            if (Act != EnemyAct.Approach && Act != EnemyAct.Recover) return 0f;
            float gap = distance - tuning.preferredRange;
            if (gap < -0.1f) return -1f;
            return gap > 0.1f && (Act == EnemyAct.Approach || ClosesIn) ? 1f : 0f;
        }

        /// <summary>Sideways speed, as a share of normal speed.</summary>
        public float Strafe => Act == EnemyAct.Recover ? tuning.strafe : Act == EnemyAct.Approach ? tuning.patrol : 0f;

        /// <summary>Breaks off an attack that is still being prepared.</summary>
        /// <returns>False when there was none.</returns>
        public bool Interrupt(double now)
        {
            if (Act != EnemyAct.WindUp) return false;
            Enter(EnemyAct.Recover, now);
            return true;
        }

        public void Die(double now) => Enter(EnemyAct.Dead, now);

        private void Enter(EnemyAct next, double now)
        {
            if (Act == EnemyAct.Dead) return;
            Act = next;
            actStartedAt = now;
            ActChanged?.Invoke(next);
        }
    }
}
