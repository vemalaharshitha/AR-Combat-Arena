using System;
using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>Basic training: one instruction at a time, and the next one only when the player has really done it.</summary>
    public sealed partial class CombatDirector
    {
        private const float WalkMetres = 1.5f;
        private float walked;
        private Vector3 lastStand;
        private int startShots, startHits, startKills;
        private bool reloaded, switched;

        public const int TrainingSteps = 5;

        /// <summary>What to do now, in the words of the device the player holds.</summary>
        public string Instruction
        {
            get
            {
                bool phone = Application.isMobilePlatform, real = !space.Virtual;
                switch (GoalsDone)
                {
                    case 0: return real ? "Take a few steps through your room." : phone ? "Drag the left stick to walk. Drag the right side to look." : "Walk with W A S D. Look with the mouse.";
                    case 1: return phone ? "Aim at a robot and hold FIRE. Hit it 5 times." : "Aim at a robot and hold the left mouse button. Hit it 5 times.";
                    case 2: return phone ? "Tap RELOAD." : "Press R to reload.";
                    case 3: return phone ? "Tap the weapon name to switch weapons." : "Press Q to switch weapons.";
                    default: return $"Destroy 2 robots. {Mathf.Clamp(Kills - startKills, 0, 2)} of 2";
                }
            }
        }

        private void BeginTraining()
        {
            walked = 0f;
            lastStand = space.Viewer.transform.position;
            reloaded = switched = false;
        }

        private void TickTraining()
        {
            Vector3 stand = space.Viewer.transform.position;
            walked += SafeSpawn.FlatDistance(stand, lastStand);
            lastStand = stand;
            bool done;
            switch (GoalsDone)
            {
                case 0: done = walked >= WalkMetres; break;
                case 1: done = Hits - startHits >= 5; break;
                case 2: done = reloaded; break;
                case 3: done = switched; break;
                default: done = Kills - startKills >= 2; break;
            }
            if (!done) return;
            GoalsDone++;
            startHits = Hits;
            startKills = Kills;
            reloaded = switched = false;
            sounds.Play(CombatSound.WaveClear);
            if (GoalsDone >= TrainingSteps) Win("TRAINING COMPLETE", "You are ready for the arena.");
            else Announced?.Invoke("WELL DONE", Instruction);
        }
    }
}
