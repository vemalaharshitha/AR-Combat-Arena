using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using ARCombatArena.AR;
using ARCombatArena.Combat;
using ARCombatArena.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.ARSubsystems;
using Object = UnityEngine.Object;

namespace ARCombatArena.Tests
{
    /// <summary>
    /// Plays Reality Combat 360 with a bot that turns no faster than a person. AR runs against a stand-in phone: these tests
    /// check our code, and say nothing about how a physical phone tracks.
    /// </summary>
    public sealed class RealityCombatTests
    {
        private const float Tick = 1f / 30f;
        private const float TurnSpeed = 170f;

        private CombatDirector director;
        private CombatHud hud;
        private DroneHud marks;
        private FakeArDevice phone;
        private Quaternion look; // Where the bot looks.
        private Texture2D photo;

        [SetUp] public void Prepare() => Repeatable.Start(21);

        [UnityTearDown] public IEnumerator TearDown()
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Time.timeScale = 1f;
            Repeatable.Stop();
            SceneManager.LoadScene(nameof(SceneId.Results));
            yield return null;
            yield return null;
            phone?.Dispose();
            phone = null;
            CameraView.Pretend = null;
            if (photo != null) Object.Destroy(photo);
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

        private IEnumerator Load(CombatExperience place, Difficulty difficulty = Difficulty.Veteran)
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Assert.IsTrue(GameRoot.Instance.Game.StartSession(GameModeId.RealityCombat, place, difficulty));
            string scene = place == CombatExperience.Foundry ? nameof(SceneId.Foundry) : nameof(SceneId.ARCombat);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == scene && !GameRoot.Instance.Scenes.IsTransitioning, 20, scene);
            director = Object.FindFirstObjectByType<CombatDirector>();
            hud = Object.FindFirstObjectByType<CombatHud>();
            marks = Object.FindFirstObjectByType<DroneHud>();
        }

        private IEnumerator Open(CombatExperience place, Difficulty difficulty = Difficulty.Veteran)
        {
            yield return Load(place, difficulty);
            if (place == CombatExperience.RealWorldAR)
            {
                var session = Object.FindFirstObjectByType<ArSessionController>();
                yield return WaitFor(() => session.Phase == ArPhase.Unsupported, 5, "unsupported");
                yield return null;
                Object.FindFirstObjectByType<ArHud>().Action.onClick.Invoke();
            }
            yield return WaitFor(() => hud.BriefingVisible, 5, "briefing");
            Repeatable.Seed(21);
        }

        private void Choose(int mission)
        {
            hud.VariantButtons[mission].onClick.Invoke();
            Assert.AreEqual(FightState.Fighting, director.State);
            Assert.IsTrue(director.Drones);
            look = Eye.rotation;
            // The virtual rooms turn the view to the mouse every frame. Without that the view stays where the bot points it, as with a phone.
            var room = Object.FindFirstObjectByType<SimulatedRoom>();
            if (room != null) room.enabled = false;
        }

        private Transform Eye => director.Space.Viewer.transform;
        private List<Enemy> Flying => director.Enemies.Where(e => e.Alive).ToList();

        private static bool InSight(Camera camera, Vector3 point)
        {
            var at = camera.WorldToViewportPoint(point);
            return at.z > 0 && at.x > 0.1f && at.x < 0.9f && at.y > 0.1f && at.y < 0.9f;
        }

        // It turns to the nearest drone in degrees, like a player who follows the radar.
        private void Turn(float deltaTime, bool shoot = true)
        {
            var target = Flying.Where(e => !e.Cloaked && e.Brain.Act != EnemyAct.Appear).OrderBy(e => Vector3.Angle(Eye.forward, e.Chest - Eye.position) - (e.CoreOpen ? 60 : 0)).FirstOrDefault();
            director.Triggered = false;
            if (target == null) { Eye.rotation = look; return; }
            var wanted = Quaternion.LookRotation(target.Chest - Eye.position);
            Eye.rotation = look = Quaternion.RotateTowards(look, wanted, TurnSpeed * deltaTime);
            director.Triggered = shoot && Quaternion.Angle(Eye.rotation, wanted) < 3f;
        }

        /// <summary>For the message of a failed test.</summary>
        private string Situation()
        {
            Physics.SyncTransforms();
            return $"{director.State} at {director.Clock:F1}s, wave {director.Waves.Number}, health {director.Player.Health:F0}, shots {director.Shots}, hits {director.Hits}, loaded {director.Weapon.Loaded}/{director.Weapon.Reserve}, aims {Eye.forward}, drones: "
                + string.Join("; ", Flying.Select(e => $"{e.Kind} {e.Brain.Act} hull {e.GetComponentInChildren<BoxCollider>().bounds.size} cloaked {e.Cloaked} at {e.Chest - Eye.position} seen {e.Sees(Eye.position)}"))
                + "; in the line of fire: " + string.Join(", ", Physics.RaycastAll(Eye.position, Eye.forward, 20f).OrderBy(h => h.distance).Select(h => $"{h.collider.transform.root.name}/{h.collider.name} alive {h.collider.GetComponentInParent<Enemy>()?.Alive} at {h.distance:F2}"));
        }

        private void CheckFlight()
        {
            foreach (var drone in Flying)
            {
                Vector3 at = drone.transform.position;
                Assert.GreaterOrEqual(SafeSpawn.FlatDistance(Eye.position, at), DroneFlight.SafeDistance - 0.05f, drone.Title + " came too close");
                Assert.IsTrue(director.Space.IsClearAir(at, drone.Flight.Radius * 0.9f), $"{drone.Title} is inside something at {at - director.Space.Arena.position}");
                Assert.Greater(at.y, director.Space.Arena.position.y + 0.2f, drone.Title + " touched the floor");
                Assert.Less(Mathf.Abs(Vector3.SignedAngle(Vector3.ProjectOnPlane(drone.transform.forward, Vector3.up), Vector3.ProjectOnPlane(Eye.position - at, Vector3.up), Vector3.up)), 5f, "It looks at the player");
            }
        }

        private IEnumerator Results(SessionOutcome outcome)
        {
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results) && !GameRoot.Instance.Scenes.IsTransitioning, 20, "results");
            Assert.AreEqual(outcome, GameRoot.Instance.Game.Session.Outcome);
        }

        // ---- Missions ----

        [UnityTest] public IEnumerator EveryMission_CanBeWon_ByAPlayerWhoStandsStill([Values(0, 1, 2, 3, 4, 5)] int mission, [Values] CombatExperience place)
        {
            var profile = GameRoot.Instance.Save.Data.profile;
            profile.missions.Clear();
            yield return Open(place);
            if (mission == 0) { yield return new WaitForSecondsRealtime(1f); yield return Snapshot.Take("Reality_Missions_" + place); }
            Choose(mission);
            Vector3 stood = Eye.position;
            var kinds = new HashSet<EnemyKind>();
            var quarters = new HashSet<int>();
            var scored = 0;
            var seen = new HashSet<Enemy>();
            int phases = 1, credits = profile.credits;
            bool cloaked = false, combo = false, frame = false, pictured = false;
            director.Scored += (points, _) => scored += points;
            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 6 && director.State == FightState.Fighting; i++)
                {
                    Turn(Tick);
                    director.Step(Tick);
                    foreach (var drone in Flying)
                    {
                        kinds.Add(drone.Kind);
                        quarters.Add(Mathf.FloorToInt(Mathf.Repeat(DroneSpawn.Bearing(Eye.position, drone.Chest) + 45, 360) / 90) % 4);
                        cloaked |= drone.Cloaked;
                    }
                    phases = Mathf.Max(phases, director.BossPhase);
                    Assert.LessOrEqual(Flying.Count, 5);
                }
                if (director.State == FightState.Fighting) CheckFlight();
                Assert.Less(director.Clock, 600, "The mission never ended");
                yield return null;
                combo |= marks.ComboVisible;
                frame |= marks.FrameVisible;
                bool good = mission == 5 ? Flying.Any(e => e.CoreOpen && InSight(director.Space.Viewer, e.Chest)) : Flying.Count(e => InSight(director.Space.Viewer, e.Chest) && !e.Cloaked && e.Brain.Act != EnemyAct.Appear) >= 1 && marks.ComboVisible;
                if (pictured || !good) continue;
                pictured = true;
                yield return Snapshot.Take($"Reality_{director.Config.missionId}_{place}");
            }
            Debug.Log($"[Playtest] Reality {director.Config.displayName} {place}: {director.State} in {director.Clock:F0}s, score {director.Score}, health {director.Player.Health:F0}, kills {director.Kills}, best combo {director.Combo.Best}, precise {director.PreciseHits}, critical {director.CriticalHits}, accuracy {director.Accuracy:P0}, quarters {quarters.Count}");
            Assert.AreEqual(FightState.Won, director.State);
            Assert.AreEqual(stood, Eye.position, "Nobody had to walk");
            Assert.AreEqual(director.Score, scored, "Every point was shown to the player");
            Assert.IsTrue(frame && combo, "The display followed the fight");
            var promised = director.Config.squads.SelectMany(s => s.Order()).Distinct();
            CollectionAssert.IsSubsetOf(promised, kinds);
            if (mission == 1 || mission == 4) Assert.AreEqual(4, quarters.Count, "They came from every side");
            if (mission == 4) Assert.IsTrue(cloaked, "Stealth drones hide");
            if (mission == 5) Assert.AreEqual(3, phases);
            int score = director.Score, kills = director.Kills, best = director.Combo.Best;
            yield return Results(SessionOutcome.Completed);
            var report = GameRoot.Instance.Game.Session.Report;
            Assert.AreEqual((score, kills, best), (report.Score, report.Kills, report.BestCombo));
            Assert.AreEqual(PlayerProfile.MissionReward, report.MissionReward, "The first completion pays");
            Assert.AreEqual(score / 10 + report.MissionReward + report.Unlocked.Sum(a => a.Reward), report.CreditsEarned, "Nothing is paid twice");
            Assert.AreEqual(credits + report.CreditsEarned, profile.credits);
            yield return null;
            Assert.IsTrue(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.Contains("Best combo " + best)));
            if (mission == 0) { yield return new WaitForSecondsRealtime(1f); yield return Snapshot.Take("Reality_Results_" + place); }
        }

        /// <summary>Slow to turn, slow to react and never quite on target: the missions must not need the perfect aim of the other bot.</summary>
        [UnityTest] public IEnumerator AClumsyPlayer_CanWinToo([Values(0, 1, 2, 3, 4, 5)] int mission)
        {
            yield return Open(CombatExperience.RealWorldAR, mission < 3 ? Difficulty.Veteran : Difficulty.Recruit);
            Choose(mission);
            Enemy target = null;
            float noticed = 0f;
            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 8 && director.State == FightState.Fighting; i++)
                {
                    if (target == null || !target.Alive || target.Cloaked)
                    {
                        target = Flying.Where(e => !e.Cloaked && e.Brain.Act != EnemyAct.Appear).OrderBy(e => Vector3.Angle(look * Vector3.forward, e.Chest - Eye.position)).FirstOrDefault();
                        noticed = 0f;
                    }
                    director.Triggered = false;
                    if (target != null && (noticed += Tick) > 0.4f)
                    {
                        float t = (float)director.Clock;
                        var shake = Quaternion.Euler(4.5f * (Mathf.PerlinNoise(t * 0.9f, 3) * 2 - 1), 4.5f * (Mathf.PerlinNoise(7, t * 0.9f) * 2 - 1), 0);
                        look = Quaternion.RotateTowards(look, Quaternion.LookRotation(target.Chest - Eye.position) * shake, 110f * Tick);
                        director.Triggered = Vector3.Angle(look * Vector3.forward, target.Chest - Eye.position) < 6f;
                    }
                    Eye.rotation = look;
                    director.Step(Tick);
                }
                Assert.Less(director.Clock, 900, "The mission never ended");
                yield return null;
            }
            Debug.Log($"[Playtest] Reality clumsy {director.Config.displayName} {director.Difficulty}: {director.State} in {director.Clock:F0}s, score {director.Score}, health {director.Player.Health:F0}, kills {director.Kills}, best combo {director.Combo.Best}, precise {director.PreciseHits}, critical {director.CriticalHits}, accuracy {director.Accuracy:P0}, waves {director.WavesCleared}");
            Assert.AreEqual(FightState.Won, director.State);
        }

        [UnityTest] public IEnumerator APlayerWhoDoesNothing_Loses_AndIsPaidNoReward()
        {
            yield return Open(CombatExperience.Foundry);
            Choose(1);
            GameRoot.Instance.Save.Data.profile.missions.Clear();
            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 8; i++) director.Step(Tick);
                Assert.Less(director.Clock, 400);
                yield return null;
            }
            Assert.AreEqual(FightState.Lost, director.State);
            yield return Results(SessionOutcome.Defeated);
            Assert.AreEqual(0, GameRoot.Instance.Game.Session.Report.MissionReward);
            Assert.IsEmpty(GameRoot.Instance.Save.Data.profile.missions);
        }

        /// <summary>The shield recharges. Even so, no mission may be safe for a player who only waits.</summary>
        [UnityTest] public IEnumerator WaitingIsNeverSafe([Values(0, 2, 5)] int mission, [Values] Difficulty difficulty)
        {
            yield return Open(CombatExperience.Foundry, difficulty);
            Choose(mission);
            if (mission == 0)
                while (director.Kills < 2) // The weakest case: two scouts are left.
                {
                    for (int i = 0; i < 5 && director.Kills < 2; i++) { Turn(Tick); director.Step(Tick); }
                    Assert.Less(director.Clock, 60);
                    yield return null;
                }
            director.Triggered = false;
            double from = director.Clock;
            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 8; i++) director.Step(Tick);
                Assert.Less(director.Clock - from, 300, $"Nothing threatens the player. {Situation()}");
                yield return null;
            }
            Debug.Log($"[Playtest] Reality waiting {director.Config.displayName} {difficulty}: {director.State} after {director.Clock - from:F0}s, health {director.Player.Health:F0}");
            Assert.AreEqual(FightState.Lost, director.State);
        }

        // ---- Aim and targets ----

        private IEnumerator UntilOneFlies(int mission)
        {
            Choose(mission);
            while (!Flying.Any(e => e.Brain.Act != EnemyAct.Appear)) { director.Step(Tick); Assert.Less(director.Clock, 30); }
            yield return null;
        }

        [UnityTest] public IEnumerator TurningThePhone_NeverMovesADrone_AndTheDisplayShowsWhereItIs()
        {
            yield return Open(CombatExperience.RealWorldAR);
            yield return UntilOneFlies(0);
            director.enabled = false; // The fight stands still while the player looks around.
            var drone = Flying[0];
            Vector3 place = drone.transform.position;
            Assert.IsFalse(drone.transform.IsChildOf(Eye), "A drone that hangs on the camera would be an overlay");
            Eye.rotation = Quaternion.LookRotation(drone.Chest - Eye.position);
            director.Step(1e-4f);
            yield return null;
            Assert.AreSame(drone, director.Target);
            Assert.IsTrue(marks.FrameVisible);
            Assert.Less(marks.FramePosition.magnitude, 15f, "The frame is on the drone, in the middle");
            Assert.AreEqual(Flying.Count, marks.BlipsShown);
            for (int turn = 45; turn < 360; turn += 45)
            {
                Eye.rotation = Quaternion.LookRotation(drone.Chest - Eye.position) * Quaternion.Euler(0, turn, 0);
                yield return null;
                Assert.Less(Vector3.Distance(place, drone.transform.position), 0.01f, "Turning dragged the drone along");
            }
            Eye.rotation = Quaternion.LookRotation(Eye.position - drone.Chest);
            director.Step(1e-4f);
            yield return null;
            Assert.AreNotSame(drone, director.Target);
            Assert.IsTrue(GameObject.Find("EnemyArrow0").activeInHierarchy, "An arrow points to a drone behind the player");
        }

        [UnityTest] public IEnumerator ALock_TakesAMoment_AndTheChargingEyeIsCritical()
        {
            yield return Open(CombatExperience.RealWorldAR);
            yield return UntilOneFlies(0);
            var drone = Flying[0];
            Eye.rotation = Quaternion.LookRotation(Eye.position - drone.Chest);
            director.Step(Tick);
            Assert.IsNull(director.Target);
            Eye.rotation = Quaternion.LookRotation(drone.Chest - Eye.position);
            director.Step(Tick);
            Assert.AreSame(drone, director.Target);
            Assert.IsFalse(director.Locked);
            for (int i = 0; i < 15; i++) { Eye.rotation = Quaternion.LookRotation(drone.Chest - Eye.position); director.Step(Tick); }
            Assert.IsTrue(director.Locked);

            Assert.AreEqual(HitQuality.Body, drone.Judge(drone.GetComponentInChildren<BoxCollider>()));
            int guard = 0;
            while (drone.Brain.Act != EnemyAct.WindUp) { Eye.rotation = Quaternion.LookRotation(drone.Chest - Eye.position); director.Step(Tick); Assert.Less(guard++, 600); }
            Assert.AreEqual(HitQuality.Critical, drone.Judge(drone.Sensor));
            float health = director.Player.Health, shield = director.Player.Shield;
            int score = director.Score;
            Physics.SyncTransforms(); // Before its place is read.
            Eye.rotation = Quaternion.LookRotation(drone.Sensor.bounds.center - Eye.position);
            director.Triggered = true;
            director.Step(Tick);
            director.Triggered = false;
            Assert.AreEqual(1, director.CriticalHits, $"shots {director.Shots}, hits {director.Hits}, precise {director.PreciseHits}");
            Assert.GreaterOrEqual(director.Score - score, DroneScore.Critical);
            Assert.AreNotEqual(EnemyAct.WindUp, drone.Brain.Act, "The attack is broken off");
            for (int i = 0; i < 20; i++) director.Step(Tick);
            if (Flying.Count <= 1) Assert.AreEqual((health, shield), (director.Player.Health, director.Player.Shield), "No shot came");
        }

        [UnityTest] public IEnumerator AllFourWeapons_AreAtHand_AndEachOneHits()
        {
            yield return Open(CombatExperience.RealWorldAR);
            yield return UntilOneFlies(3);
            var used = new HashSet<WeaponId>();
            for (int slot = 0; slot < 4; slot++)
            {
                marks.Weapons[slot].onClick.Invoke();
                Assert.AreEqual(slot, director.Slot);
                used.Add(director.WeaponId);
                int hits = director.Hits, guard = 0;
                while (director.Hits == hits) 
                {
                    Turn(Tick);
                    director.Step(Tick);
                    if (++guard > 900) Assert.Fail($"{director.WeaponId} never hit. {Situation()}");
                    if (guard % 5 == 0) yield return null; // Animations need frames: a drone that has not unfolded yet has no body to hit.
                }
                yield return null;
            }
            Assert.AreEqual(4, used.Count);
            CollectionAssert.Contains(used, WeaponId.ArcCaster);
            director.SwitchWeapon();
            Assert.AreEqual(0, director.Slot, "The ammunition plate goes round all weapons");
        }

        [UnityTest] public IEnumerator ADamagedDroneSmokes_AndADestroyedOneIsGone()
        {
            yield return Open(CombatExperience.RealWorldAR);
            yield return UntilOneFlies(3);
            while (!Flying.Any(e => e.Kind == EnemyKind.Heavy && e.Brain.Act != EnemyAct.Appear))
            {
                Turn(Tick);
                director.Step(Tick);
                Assert.Less(director.Clock, 120);
            }
            director.Triggered = false;
            var heavy = Flying.First(e => e.Kind == EnemyKind.Heavy);
            var view = heavy.GetComponent<RobotView>();
            heavy.Hit(heavy.Vitals.Health - heavy.Vitals.MaxHealth * 0.4f, heavy.Chest, Vector3.up, director.Clock);
            director.Step(Tick);
            yield return null;
            Assert.IsTrue(view.Smoking);
            Eye.rotation = Quaternion.LookRotation(heavy.Chest - Eye.position);
            yield return Snapshot.Take("Reality_Damage");
            heavy.Hit(1000, heavy.Chest, Vector3.up, director.Clock);
            Assert.IsFalse(heavy.Alive);
            Assert.IsTrue(heavy.GetComponentsInChildren<Collider>().All(c => !c.enabled), "A wreck stops no shots");
        }

        [UnityTest] public IEnumerator Pause_StopsTheFight_AndTheComboClock()
        {
            yield return Open(CombatExperience.RealWorldAR);
            yield return UntilOneFlies(0);
            int guard = 0;
            while (director.Kills == 0) { Turn(Tick); director.Step(Tick); Assert.Less(guard++, 2000); }
            yield return null;
            Assert.IsTrue(GameRoot.Instance.Game.Pause());
            yield return null;
            int combo = director.Combo.Count;
            double clock = director.Clock;
            var places = Flying.Select(e => e.transform.position).ToArray();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(clock, director.Clock, 1e-6);
            Assert.AreEqual(combo, director.Combo.Count);
            CollectionAssert.AreEqual(places, Flying.Select(e => e.transform.position).ToArray());
            Assert.IsTrue(GameRoot.Instance.Game.Resume());
        }

        // ---- In the player's room ----

        [UnityTest] public IEnumerator InAr_TheScanClaimsOnlyWhatWasFound_AndTheFightStaysClearOfWallAndTable()
        {
            phone = new FakeArDevice();
            var floor = new Vector3(0, FakeArDevice.FloorY, 1.9f);
            yield return Load(CombatExperience.RealWorldAR);
            var scan = Object.FindFirstObjectByType<ScanDisplay>();
            var session = Object.FindFirstObjectByType<ArSessionController>();
            var surfaces = Object.FindFirstObjectByType<ArSurfaces>();
            phone.Hold(FakeArDevice.Eye, floor);
            yield return WaitFor(() => session.Phase == ArPhase.Scanning, 5, "tracking");
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsTrue(scan.Scanning);
            Assert.AreEqual("SURFACES   SEARCHING", scan.Found);
            Assert.AreEqual("", scan.Banner, "Nothing is found yet, so nothing is complete");
            yield return Snapshot.Take("Reality_Scan_Searching");

            FakeArDevice.SurfacesVisible = true;
            yield return WaitFor(() => surfaces.Count == 3, 2, "surfaces");
            yield return null;
            Assert.AreEqual("LEVEL 2   WALLS 1", scan.Found);
            yield return Snapshot.Take("Reality_Scan_Found");
            yield return WaitFor(() => session.Phase == ArPhase.Active, 10, "the zone is set up without a tap");
            yield return null;
            Assert.AreEqual("SCANNING COMPLETE", scan.Banner);
            StringAssert.Contains("1 wall", scan.BannerBody);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Snapshot.Take("Reality_Scan_Complete");
            yield return WaitFor(() => hud.BriefingVisible, 5, "briefing");

            Repeatable.Seed(21);
            Choose(1);
            director.enabled = false;
            int arrived = 0;
            var seen = new HashSet<Enemy>();
            while (director.State == FightState.Fighting && director.Clock < 60)
            {
                for (int i = 0; i < 5; i++) director.Step(Tick);
                foreach (var drone in Flying)
                {
                    if (seen.Add(drone)) arrived++;
                    Vector3 at = drone.transform.position;
                    Assert.Less(at.z, FakeArDevice.WallZ, "Behind the wall");
                    Assert.IsTrue(surfaces.IsClearAir(at, drone.Flight.Radius * 0.9f, FakeArDevice.FloorY), $"Inside a surface at {at}");
                }
                CheckFlight();
                yield return null;
            }
            Assert.Greater(arrived, 2);
        }

        [UnityTest] public IEnumerator InAr_LostTracking_HoldsTheFight_AndItGoesOn()
        {
            phone = new FakeArDevice();
            yield return Load(CombatExperience.RealWorldAR);
            var session = Object.FindFirstObjectByType<ArSessionController>();
            phone.Hold(FakeArDevice.Eye, new Vector3(0, FakeArDevice.FloorY, 1.9f));
            FakeArDevice.SurfacesVisible = true;
            yield return WaitFor(() => session.Phase == ArPhase.Active, 15, "zone");
            yield return WaitFor(() => hud.BriefingVisible, 5, "briefing");
            Choose(0);
            yield return new WaitForSecondsRealtime(0.3f);
            FakeArDevice.Tracking = TrackingState.None;
            FakeArDevice.Reason = NotTrackingReason.InsufficientLight;
            yield return WaitFor(() => director.State == FightState.OnHold, 5, "hold");
            double clock = director.Clock;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(clock, director.Clock, 1e-6);
            FakeArDevice.Tracking = TrackingState.Tracking;
            FakeArDevice.Reason = NotTrackingReason.None;
            yield return WaitFor(() => director.State == FightState.Fighting, 5, "back");
        }

        [UnityTest] public IEnumerator InCameraView_NothingIsSaidAboutSurfacesOrDistances_AndTheCameraCloses()
        {
            CameraView.Pretend = photo = new Texture2D(64, 36);
            yield return Load(CombatExperience.RealWorldAR);
            var session = Object.FindFirstObjectByType<ArSessionController>();
            yield return WaitFor(() => session.Phase == ArPhase.Unsupported, 5, "unsupported");
            yield return null;
            var space = Object.FindFirstObjectByType<CombatSpace>();
            Object.FindFirstObjectByType<ArHud>().CameraViewButton.onClick.Invoke();
            yield return WaitFor(() => hud.BriefingVisible, 5, "Camera View");
            yield return null;
            var scan = Object.FindFirstObjectByType<ScanDisplay>();
            Assert.IsFalse(scan.Scanning);
            Assert.AreEqual("CAMERA READY", scan.Banner);
            StringAssert.DoesNotContain("surface", scan.BannerBody.ToLowerInvariant());
            Assert.IsFalse(space.Measured);
            yield return UntilOneFlies(1);
            Eye.rotation = Quaternion.LookRotation(Flying[0].Chest - Eye.position);
            director.Step(Tick);
            yield return null;
            Assert.IsTrue(marks.FrameVisible);
            foreach (var text in Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Where(t => t.name == "TargetNote")) StringAssert.DoesNotContain(" m", text.text);
            var camera = space.CameraView;
            Assert.AreEqual(CameraViewState.On, camera.State);
            GameRoot.Instance.Game.EndSession(SessionOutcome.Abandoned);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results), 20, "results");
            Assert.IsTrue(camera == null, "The camera object is gone with the fight");
            Assert.AreEqual(CameraViewState.Off, camera.State, "And the camera is closed");
        }
    }
}
