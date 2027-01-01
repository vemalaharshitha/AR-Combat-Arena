using System;
using System.Collections;
using System.Linq;
using ARCombatArena.AR;
using ARCombatArena.Combat;
using ARCombatArena.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ARCombatArena.Tests
{
    /// <summary>Camera View on a device without AR. A test picture replaces the camera, which a build machine does not have.</summary>
    public sealed class CameraViewTests
    {
        private const float Tick = 1f / 30f;
        private static readonly Quaternion Upright = Quaternion.AngleAxis(90f, Vector3.right);

        private Texture2D photo;
        private AttitudeSensor sensor;
        private CombatDirector director;
        private CombatHud hud;
        private ArHud guide;
        private CombatSpace space;

        [SetUp] public void Prepare()
        {
            Repeatable.Start(7);
            Time.timeScale = 1f;
            CameraView.Pretend = photo = TestRoom();
        }

        [UnityTearDown] public IEnumerator TearDown()
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Time.timeScale = 1f;
            Repeatable.Stop();
            SceneManager.LoadScene(nameof(SceneId.Results));
            yield return null;
            yield return null;
            CameraView.Pretend = null;
            CameraPermission.Pretend = null;
            if (sensor != null) InputSystem.RemoveDevice(sensor);
            sensor = null;
            Object.Destroy(photo);
        }

        // A wall, a floor and square tiles, so a stretched or turned picture is easy to see.
        private static Texture2D TestRoom()
        {
            var picture = new Texture2D(1280, 720, TextureFormat.RGBA32, false);
            var pixels = new Color[1280 * 720];
            for (int y = 0; y < 720; y++)
                for (int x = 0; x < 1280; x++)
                {
                    var colour = y > 300 ? new Color(0.78f, 0.72f, 0.62f) : new Color(0.45f, 0.33f, 0.24f);
                    if (y > 300 && y < 316) colour = Color.white;
                    if (x % 80 < 2 || y % 80 < 2) colour *= 0.85f;
                    if (x > 160 && x < 400 && y > 420 && y < 660) colour = new Color(0.55f, 0.75f, 0.92f);
                    colour.a = 1f;
                    pixels[y * 1280 + x] = colour;
                }
            picture.SetPixels(pixels);
            picture.Apply();
            return picture;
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

        private IEnumerator Open(GameModeId mode = GameModeId.SoloSurvival)
        {
            while (GameRoot.Instance.Scenes.IsTransitioning) yield return null;
            Assert.IsTrue(GameRoot.Instance.Game.StartSession(mode, CombatExperience.RealWorldAR));
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.ARCombat) && !GameRoot.Instance.Scenes.IsTransitioning, 20, "ARCombat scene");
            director = Object.FindFirstObjectByType<CombatDirector>();
            hud = Object.FindFirstObjectByType<CombatHud>();
            guide = Object.FindFirstObjectByType<ArHud>();
            space = Object.FindFirstObjectByType<CombatSpace>();
            var session = Object.FindFirstObjectByType<ArSessionController>();
            yield return WaitFor(() => session.Phase == ArPhase.Unsupported, 5, "unsupported");
            yield return null;
            Repeatable.Seed(7);
        }

        private IEnumerator Enter()
        {
            guide.CameraViewButton.onClick.Invoke();
            yield return WaitFor(() => space.Simulated, 5, "Camera View");
            yield return null;
            yield return null;
            Assert.IsTrue(hud.BriefingVisible);
        }

        private void Aim()
        {
            var eye = director.Space.Viewer.transform;
            var target = director.Enemies.Where(e => e.Alive).OrderBy(e => Vector3.Distance(eye.position, e.Chest)).FirstOrDefault();
            director.Triggered = target != null;
            if (target != null) eye.rotation = Quaternion.LookRotation(target.Chest - eye.position);
        }

        [UnityTest] public IEnumerator WithoutAr_TheCameraIsOffered_WithItsLimits_BesideTheOtherRooms()
        {
            yield return Open();
            Assert.IsTrue(guide.CameraViewButton.gameObject.activeInHierarchy && guide.CameraViewButton.interactable);
            Assert.IsTrue(guide.Action.gameObject.activeInHierarchy && guide.Foundry.gameObject.activeInHierarchy, "Nothing that worked before disappears");
            StringAssert.Contains("without floor tracking", ArMessages.ForCameraView(CameraViewState.Off).body);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Snapshot.Take("CameraView_Offer");
            yield return Enter();
            Assert.AreEqual(CameraViewState.On, space.CameraView.State);
            Assert.AreSame(photo, space.CameraView.Picture.texture);
            var room = Object.FindFirstObjectByType<SimulatedRoom>();
            foreach (var name in new[] { "Shell", "CrateLeft", "BenchRight" })
            {
                var part = room.transform.Find(name);
                Assert.IsFalse(part.GetComponent<Renderer>().enabled, name + " would hide the camera picture");
                Assert.IsFalse(part.GetComponent<Collider>().enabled, name + " would stop shots without being seen");
            }
            Assert.IsTrue(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.EndsWith("CAMERA VIEW") && t.text.StartsWith("SOLO")), "The screen names the mode honestly");
        }

        [UnityTest] public IEnumerator ARefusedCamera_IsExplained_AndWorksOnceItIsAllowed()
        {
            CameraPermission.Pretend = CameraAccess.Allowed;
            yield return Open();
            CameraPermission.Pretend = CameraAccess.NotAsked;
            guide.CameraViewButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual("STARTING CAMERA", guide.Title);
            Assert.IsFalse(guide.CameraViewButton.interactable, "A second tap must not ask again");
            CameraPermission.Pretend = CameraAccess.Refused;
            yield return null;
            yield return null;
            Assert.AreEqual("CAMERA ACCESS IS OFF", guide.Title);
            Assert.AreEqual("OPEN SETTINGS", guide.CameraViewButton.GetComponentInChildren<TMP_Text>().text);
            Assert.IsFalse(space.Simulated);
            CameraPermission.Pretend = CameraAccess.Allowed; // The player allowed it in Settings and came back.
            yield return null;
            yield return null;
            Assert.AreEqual("CAMERA VIEW", guide.CameraViewButton.GetComponentInChildren<TMP_Text>().text);
            yield return Enter();
        }

        [UnityTest] public IEnumerator TurningThePhone_Aims_FromWhereverItPointedFirst()
        {
            sensor = InputSystem.AddDevice<AttitudeSensor>();
            yield return Open();
            var eye = space.Viewer.transform;
            IEnumerator Hold(float right, float up)
            {
                // An event, as a phone sends it.
                using (StateEvent.From(sensor, out var reading))
                {
                    sensor.attitude.WriteValueIntoEvent(Quaternion.AngleAxis(-right, Vector3.forward) * Upright * Quaternion.AngleAxis(up, Vector3.right), reading);
                    InputSystem.QueueEvent(reading);
                }
                yield return null;
                yield return null;
            }
            yield return Hold(140, 0); // Which way north is must not matter.
            yield return Enter();
            yield return Hold(140, 0);
            float ahead = eye.eulerAngles.y;
            Assert.Less(Vector3.Angle(space.Arena.position - eye.position - Vector3.up * (space.Arena.position.y - eye.position.y), eye.forward), 1f, "The fight starts straight ahead");
            yield return Hold(180, 0);
            Assert.AreEqual(40f, Mathf.DeltaAngle(ahead, eye.eulerAngles.y), 0.5f);
            yield return Hold(140, -30);
            Assert.AreEqual(30f, Mathf.DeltaAngle(0, eye.eulerAngles.x), 0.5f, "Tilting down looks at the floor");
            Assert.AreEqual(0f, Mathf.DeltaAngle(ahead, eye.eulerAngles.y), 0.5f);
        }

        [UnityTest] public IEnumerator RapidAssault_IsWonInCameraView_AndTheResultsSaySo()
        {
            yield return Open();
            yield return Enter();
            hud.VariantButtons[1].onClick.Invoke();
            bool taken = false;
            while (director.State == FightState.Fighting)
            {
                for (int i = 0; i < 8 && director.State == FightState.Fighting; i++) { Aim(); director.Step(Tick); }
                Assert.Less(director.Clock, 600);
                yield return null;
                if (taken || director.Enemies.Count(e => e.Alive && e.Brain.Act != EnemyAct.Appear) < 2) continue;
                taken = true;
                yield return Snapshot.Take("CameraView_Fight");
            }
            Assert.IsTrue(taken);
            Assert.AreEqual(FightState.Won, director.State);
            int score = director.Score;
            yield return WaitFor(() => SceneManager.GetActiveScene().name == nameof(SceneId.Results) && !GameRoot.Instance.Scenes.IsTransitioning, 20, "results");
            var session = GameRoot.Instance.Game.Session;
            Assert.AreEqual("Camera View", session.Place);
            Assert.AreEqual(score, session.Report.Score);
            Assert.IsTrue(Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None).Any(t => t.text.Contains("Camera View")));
            Debug.Log($"[Playtest] Camera View Rapid Assault {session.Outcome} in {session.Report.Seconds:F0}s, score {score}");
        }

        [UnityTest] public IEnumerator EveryMode_StartsInCameraView([Values] GameModeId mode)
        {
            yield return Open(mode);
            yield return Enter();
            hud.VariantButtons.First(b => b.gameObject.activeInHierarchy).onClick.Invoke();
            Assert.AreEqual(FightState.Fighting, director.State);
            for (int frame = 0; frame < 60 && director.State == FightState.Fighting; frame++)
            {
                for (int i = 0; i < 4; i++) { Aim(); director.Step(Tick); }
                yield return null;
            }
            if (mode != GameModeId.PracticeArena) Assert.Greater(director.Enemies.Count, 0, "Somebody to fight");
            Assert.Greater(director.Shots, 0);
        }
    }
}
