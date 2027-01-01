using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARCombatArena.AR;
using ARCombatArena.Combat;
using ARCombatArena.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ARCombatArena.Tests
{
    /// <summary>Where robots may appear, and where a player can walk, in the real scenes.</summary>
    public sealed class SpawnSafetyTests
    {
        private const float Tick = 1f / 30f;
        private CombatDirector director;
        private FakeArDevice phone;

        [SetUp] public void Reset() => Repeatable.Start(23);

        [UnityTearDown] public IEnumerator TearDown()
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Repeatable.Stop();
            SceneManager.LoadScene(nameof(SceneId.Results));
            yield return null;
            yield return null;
            phone?.Dispose();
            phone = null;
        }

        private static IEnumerator WaitFor(Func<bool> condition, float seconds, string what)
        {
            float limit = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, limit, "Timed out: " + what);
                yield return null;
            }
        }

        private IEnumerator Open(CombatExperience place)
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Assert.IsTrue(GameRoot.Instance.Game.StartSession(GameModeId.SoloSurvival, place));
            string scene = place == CombatExperience.Foundry ? nameof(SceneId.Foundry) : nameof(SceneId.ARCombat);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == scene && !GameRoot.Instance.Scenes.IsTransitioning, 20, scene);
            director = Object.FindFirstObjectByType<CombatDirector>();
            if (place == CombatExperience.RealWorldAR && phone == null)
            {
                var session = Object.FindFirstObjectByType<ArSessionController>();
                yield return WaitFor(() => session.Phase == ArPhase.Unsupported, 5, "unsupported");
                yield return null;
                Object.FindFirstObjectByType<ArHud>().Action.onClick.Invoke();
            }
            if (phone == null) yield return WaitFor(() => director.Space.Ready, 5, "the arena");
            Repeatable.Seed(23);
        }

        /// <summary>A place whose free floor the test decides; everything else is the real scene.</summary>
        private sealed class Limited : ICombatSpace
        {
            private readonly ICombatSpace real;
            public Func<Vector3, bool> Free = _ => false;
            public int Refused;
            public Limited(ICombatSpace real) => this.real = real;
            public Transform Arena => real.Arena;
            public Camera Viewer => real.Viewer;
            public bool Ready => real.Ready;
            public float RadiusScale => real.RadiusScale;
            public bool Virtual => true;
            public bool IsClear(Vector3 spot)
            {
                if (Free(spot) && real.IsClear(spot)) return true;
                Refused++;
                return false;
            }
        }

        [UnityTest] public IEnumerator InAr_NothingAppearsBehindAWall_InFurniture_OutsideTheArena_OrNearThePlayer()
        {
            phone = new FakeArDevice();
            FakeArDevice.SurfacesVisible = true;
            yield return Open(CombatExperience.RealWorldAR);
            var placer = Object.FindFirstObjectByType<ArenaPlacer>();
            var surfaces = Object.FindFirstObjectByType<ArSurfaces>();
            phone.Hold(FakeArDevice.Eye, new Vector3(0, FakeArDevice.FloorY, 2));
            yield return WaitFor(() => placer.CanPlace, 10, "a valid spot");
            Object.FindFirstObjectByType<ArHud>().Action.onClick.Invoke();
            yield return WaitFor(() => director.Space.Ready, 5, "the arena");

            // The mistake of the past: clear floor, but in the next room.
            var nextRoom = new Vector3(0, FakeArDevice.FloorY, FakeArDevice.WallZ + 0.45f);
            Assert.IsTrue(surfaces.IsClear(nextRoom), "The floor there touches nothing");
            Assert.IsFalse(director.Space.IsClear(nextRoom), "It is behind the wall all the same");

            Vector3 player = director.Space.Viewer.transform.position, centre = director.Space.Arena.position;
            float radius = director.Variants.Max(v => v.arenaRadius);
            Assert.Greater(centre.z + radius, FakeArDevice.WallZ + SurfaceRules.Clearance, "The arena must reach behind the wall for this test to mean anything");
            int refusedWalls = 0, found = 0;
            bool Clear(Vector3 spot)
            {
                bool clear = director.Space.IsClear(spot);
                if (!clear && spot.z > FakeArDevice.WallZ) refusedWalls++;
                return clear;
            }
            for (int round = 0; round < 4000; round++)
            {
                if (!SafeSpawn.TryPick(centre, radius, player, Array.Empty<Vector3>(), () => UnityEngine.Random.value, Clear, out var spot)) continue;
                found++;
                Assert.LessOrEqual(spot.z, FakeArDevice.WallZ - SurfaceRules.Clearance + 0.001f, "Behind or inside the wall");
                Vector3 table = spot - FakeArDevice.TableCentre;
                Assert.IsFalse(Mathf.Abs(table.x) < 0.6f && Mathf.Abs(table.z) < 0.6f, "Inside the table");
                Assert.LessOrEqual(SafeSpawn.FlatDistance(spot, centre), radius + 0.001f, "Outside the arena");
                Assert.GreaterOrEqual(SafeSpawn.FlatDistance(spot, player), SafeSpawn.MinFromPlayer, "Too close to the player");
            }
            Assert.Greater(found, 3900, "Another place is found whenever there is one");
            Assert.Greater(refusedWalls, 50, "Places behind the wall were tried and refused");
        }

        [UnityTest] public IEnumerator WithoutRoom_TheWaveWaits_AndUsesTheFirstFreePlace([Values] CombatExperience place)
        {
            yield return Open(place);
            var space = new Limited(director.Space);
            director.Attach(space);
            var config = Object.Instantiate(director.Variants[1]);
            config.player.health = 100000f;
            Assert.IsTrue(director.Begin(config));
            for (int i = 0; i < 30 * 20; i++) director.Step(Tick);
            Assert.AreEqual(0, director.Enemies.Count, "No robot is forced into a blocked place");
            Assert.Greater(space.Refused, 1000, "It kept looking");
            Assert.AreEqual(FightState.Fighting, director.State, "The fight waits; it is neither won nor lost");
            int waiting = director.Waves.Remaining;
            Assert.Greater(waiting, 0);

            // One small free place, away from the player.
            Vector3 centre = director.Space.Arena.position, player = director.Space.Viewer.transform.position;
            Vector3? patch = null;
            for (int i = 0; i < 400 && patch == null; i++)
                if (SafeSpawn.TryPick(centre, director.Radius - 0.6f, player, Array.Empty<Vector3>(), () => UnityEngine.Random.value, RealClear, out var spot) && SafeSpawn.FlatDistance(spot, player) > 2.2f) patch = spot;
            Assert.IsTrue(patch.HasValue);
            space.Free = spot => SafeSpawn.FlatDistance(spot, patch.Value) < 0.5f;
            for (int i = 0; i < 30 * 30 && director.Enemies.Count == 0; i++) director.Step(Tick);
            Assert.AreEqual(1, director.Enemies.Count, "The robot comes as soon as there is room");
            Assert.Less(SafeSpawn.FlatDistance(director.Enemies[0].transform.position, patch.Value), 0.5f);
            Assert.AreEqual(waiting, director.Waves.Remaining, "No robot was lost while waiting");

            bool RealClear(Vector3 spot) { space.Free = _ => true; bool clear = space.IsClear(spot); return clear; }
        }

        [UnityTest] public IEnumerator EveryPlaceForARobotOrObjective_CanBeReachedOnFoot([Values] CombatExperience place)
        {
            yield return Open(place);
            var walker = new Walker(director, Tick);
            var reachable = walker.Reachable();
            Assert.Greater(reachable.Count, 300);
            Vector3 centre = director.Space.Arena.position;
            float radius = director.Variants.Max(v => v.arenaRadius) * director.Space.RadiusScale;
            int places = 0;
            for (float x = -radius; x <= radius; x += 0.25f)
                for (float z = -radius; z <= radius; z += 0.25f)
                {
                    var spot = centre + new Vector3(x, 0, z);
                    if (SafeSpawn.FlatDistance(spot, centre) > radius || !director.Space.IsClear(spot)) continue;
                    places++;
                    Assert.IsTrue(reachable.Any(r => SafeSpawn.FlatDistance(r, spot) <= Objective.TouchDistance * 0.5f), "Nobody can walk to " + spot);
                }
            Assert.Greater(places, 50);
        }

        [UnityTest] public IEnumerator TheTestPlayer_WalksAroundObstacles_AndKnowsWhatItCannotReach()
        {
            yield return Open(CombatExperience.Foundry);
            var walker = new Walker(director, Tick);
            var eye = director.Space.Viewer.transform;
            var boxes = new List<GameObject>();
            GameObject Box(Vector3 at, Vector3 size)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.transform.position = at;
                box.transform.localScale = size;
                boxes.Add(box);
                return box;
            }
            // A screen right in front of the player; the target stands behind it.
            Vector3 start = walker.Floor, ahead = Vector3.ProjectOnPlane(director.Space.Arena.position - start, Vector3.up).normalized;
            Vector3 target = start + ahead * 2f;
            var screen = Box(start + ahead + Vector3.up, new Vector3(1.6f, 2f, 0.1f));
            screen.transform.rotation = Quaternion.LookRotation(ahead);
            Physics.SyncTransforms();
            Assert.IsTrue(walker.Plan(spot => SafeSpawn.FlatDistance(spot, target) < 0.3f), "There is a way around");
            int ticks = 0;
            float stride = Object.FindFirstObjectByType<SimulatedRoom>().WalkSpeed * Tick + 0.0002f;
            while (walker.Walking)
            {
                Vector3 before = eye.position;
                walker.Step();
                ticks++;
                Assert.Less(SafeSpawn.FlatDistance(before, eye.position), stride, "It walks; it does not jump");
                Assert.IsFalse(screen.GetComponent<Collider>().bounds.Contains(eye.position), "It does not walk through the screen");
            }
            Assert.Less(SafeSpawn.FlatDistance(walker.Floor, target), 0.3f);
            Assert.Greater(walker.Walked, 2.2f, "Around is longer than straight through");
            Debug.Log($"[Playtest] Walked {walker.Walked:F1} m around the screen in {ticks} ticks");

            // The same place, closed on all sides.
            Assert.IsTrue(walker.Plan(spot => SafeSpawn.FlatDistance(spot, start) < 0.2f));
            while (walker.Walking) walker.Step();
            foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
                Box(target + side * 0.5f + Vector3.up, side.x == 0 ? new Vector3(1.1f, 2f, 0.1f) : new Vector3(0.1f, 2f, 1.1f));
            Assert.IsFalse(walker.Plan(spot => SafeSpawn.FlatDistance(spot, target) < 0.3f), "A closed place is reported as unreachable");
            Assert.IsFalse(walker.Walking);
            foreach (var box in boxes) Object.DestroyImmediate(box);
        }

        [UnityTest] public IEnumerator TheRealControls_WalkTheSameWay_AndStopAtWalls()
        {
            yield return Open(CombatExperience.Foundry);
            var room = Object.FindFirstObjectByType<SimulatedRoom>();
            var eye = director.Space.Viewer.transform;
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Vector3 start = eye.position;
                foreach (var key in new[] { Key.W, Key.D, Key.S, Key.A })
                {
                    Vector3 last = eye.position;
                    float walked = 0f;
                    int still = 0;
                    for (int i = 0; i < 400 && still < 10; i++)
                    {
                        InputSystem.QueueStateEvent(keyboard, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
                        yield return null;
                        Physics.SyncTransforms();
                        Assert.IsTrue(room.IsClear(new Vector3(eye.position.x, room.transform.position.y, eye.position.z), SimulatedRoom.BodyRadius), "The player is inside something");
                        float moved = SafeSpawn.FlatDistance(last, eye.position);
                        Assert.Less(moved, room.WalkSpeed * Tick + 0.0002f, "Walking speed");
                        walked += moved;
                        still = moved < 0.001f ? still + 1 : 0;
                        last = eye.position;
                    }
                    Assert.GreaterOrEqual(still, 10, key + " never met a wall");
                    Assert.Greater(walked, 0.1f, key + " does not move the player");
                }
                Assert.Greater(SafeSpawn.FlatDistance(start, eye.position), 0.5f);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            }
        }
    }
}
