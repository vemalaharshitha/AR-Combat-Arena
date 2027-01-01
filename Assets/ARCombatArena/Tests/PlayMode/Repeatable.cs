using System;
using UnityEngine;

namespace ARCombatArena.Tests
{
    /// <summary>
    /// Makes a played fight the same on every computer: fixed frame times and a fixed seed. Set the environment variable
    /// ARENA_TEST_SEED to another number to play different fights, which finds failures that one seed hides.
    /// </summary>
    internal static class Repeatable
    {
        private static readonly int Extra = int.TryParse(Environment.GetEnvironmentVariable("ARENA_TEST_SEED"), out int seed) ? seed * 1000 : 0;

        /// <summary>Call when a scene is ready, as loading takes a varying number of frames.</summary>
        public static void Seed(int seed) => UnityEngine.Random.InitState(seed + Extra);

        public static void Start(int seed)
        {
            // The fight also advances in Update. With real frame times, a slow computer would play a different fight.
            Time.captureDeltaTime = 1f / 30f;
            Seed(seed);
        }

        public static void Stop() => Time.captureDeltaTime = 0f;
    }
}
