using System;
using System.Collections;
using ARCombatArena.AR;
using ARCombatArena.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Object = UnityEngine.Object;

namespace ARCombatArena.Tests
{
    public sealed class ArSceneTests
    {
        private static readonly Vector3 FloorSpot = new Vector3(0, FakeArDevice.FloorY, 2);

        private FakeArDevice phone;
        private ArSessionController session;
        private ArSurfaces surfaces;
        private ArenaPlacer placer;
        private ArHud hud;

        [UnityTearDown] public IEnumerator TearDown()
        {
            // The AR scene has to close before its device disappears.
            SceneManager.LoadScene(nameof(SceneId.Results));
            yield return null;
            yield return null;
            phone?.Dispose();
            phone = null;
        }

        private IEnumerator Open()
        {
            SceneManager.LoadScene(nameof(SceneId.ARCombat));
            yield return null;
            session = Object.FindFirstObjectByType<ArSessionController>();
            surfaces = Object.FindFirstObjectByType<ArSurfaces>();
            placer = Object.FindFirstObjectByType<ArenaPlacer>();
            hud = Object.FindFirstObjectByType<ArHud>();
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

        private IEnumerator OpenAndScan()
        {
            phone = new FakeArDevice();
            yield return Open();
            phone.Hold(FakeArDevice.Eye, FloorSpot);
            yield return WaitFor(() => session.Phase == ArPhase.Scanning, 5, "tracking");
            yield return null;
            Assert.AreEqual("SCAN THE FLOOR", hud.Title);
            Assert.IsFalse(hud.Action.interactable, "Nothing has been scanned yet");
            FakeArDevice.SurfacesVisible = true;
            yield return WaitFor(() => surfaces.Count == 3, 2, "surfaces");
            yield return null;
            yield return null;
        }

        private IEnumerator Place()
        {
            yield return WaitFor(() => placer.CanPlace, 2, "a valid spot");
            yield return null;
            Assert.AreEqual("READY TO PLACE", hud.Title);
            hud.Action.onClick.Invoke();
            yield return WaitFor(() => session.Phase == ArPhase.Active, 3, "anchor");
            yield return null;
        }

        [UnityTest] public IEnumerator WithoutArSupport_ThePlayerIsTold()
        {
            yield return Open();
            yield return WaitFor(() => session.Phase == ArPhase.Unsupported, 5, "unsupported");
            yield return null;
            Assert.AreEqual("AR IS NOT AVAILABLE", hud.Title);
            Assert.IsTrue(hud.Action.gameObject.activeInHierarchy && hud.Action.interactable);
        }

        [UnityTest] public IEnumerator Camera_FollowsThePhone_AndBothSurfaceKindsAreRequested()
        {
            yield return OpenAndScan();
            Assert.AreEqual(PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical, FakeArDevice.Requested);
            var there = new Vector3(0.4f, 0.1f, -0.3f);
            phone.Hold(there, there + Vector3.right);
            yield return null;
            yield return null;
            Assert.Less(Vector3.Distance(there, Camera.main.transform.position), 0.01f);
            Assert.Less(Vector3.Angle(Vector3.right, Camera.main.transform.forward), 0.5f);
        }

        [UnityTest] public IEnumerator Reticle_AcceptsTheFloor_RefusesTableAndWall()
        {
            yield return OpenAndScan();
            Assert.AreEqual(SpotProblem.None, placer.Problem);
            phone.Hold(FakeArDevice.Eye, FakeArDevice.TableCentre);
            yield return null;
            yield return null;
            Assert.AreEqual(SpotProblem.NotFloor, placer.Problem);
            Assert.IsFalse(hud.Action.interactable);
            phone.Hold(FakeArDevice.Eye, new Vector3(0, 0, FakeArDevice.WallZ));
            yield return null;
            yield return null;
            Assert.AreEqual(SpotProblem.NotLevel, placer.Problem);
            phone.Hold(FakeArDevice.Eye, Vector3.up);
            yield return null;
            yield return null;
            Assert.AreEqual(SpotProblem.NoSurface, placer.Problem);
        }

        [UnityTest] public IEnumerator Arena_IsAnchored_StaysPut_AndCanBeMoved()
        {
            yield return OpenAndScan();
            Assert.IsFalse(placer.Arena.gameObject.activeSelf);
            yield return Place();
            var anchors = Object.FindFirstObjectByType<ARAnchorManager>();
            Assert.IsTrue(placer.Arena.gameObject.activeSelf);
            Assert.AreEqual(1, anchors.trackables.count);
            Assert.Less(Vector3.Distance(FloorSpot, placer.Arena.position), 0.02f);
            foreach (var plane in Object.FindFirstObjectByType<ARPlaneManager>().trackables)
                Assert.IsTrue(plane.GetComponent<MeshRenderer>().forceRenderingOff, "Surface grids hide during play");

            phone.Hold(new Vector3(0.5f, 0, 0.5f), new Vector3(3, -1, 1));
            yield return new WaitForSeconds(0.3f);
            Assert.Less(Vector3.Distance(FloorSpot, placer.Arena.position), 0.02f, "Moving the phone must not drag the arena");

            hud.Move.onClick.Invoke();
            yield return null;
            Assert.AreEqual(ArPhase.Scanning, session.Phase);
            Assert.IsFalse(placer.Arena.gameObject.activeSelf);
            var second = new Vector3(-1, FakeArDevice.FloorY, 1.5f);
            phone.Hold(FakeArDevice.Eye, second);
            yield return null;
            yield return Place();
            yield return null;
            Assert.AreEqual(1, anchors.trackables.count, "The old anchor is removed");
            Assert.Less(Vector3.Distance(second, placer.Arena.position), 0.02f);
        }

        [UnityTest] public IEnumerator FailedAnchor_LetsThePlayerTryAgain()
        {
            yield return OpenAndScan();
            FakeArDevice.AnchorsFail = true;
            hud.Action.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(ArPhase.Scanning, session.Phase);
            Assert.IsFalse(placer.Arena.gameObject.activeSelf);
            FakeArDevice.AnchorsFail = false;
            yield return Place();
        }

        [UnityTest] public IEnumerator LostTracking_IsExplained_Recovers_AndOffersARescan()
        {
            yield return OpenAndScan();
            yield return Place();
            FakeArDevice.Tracking = TrackingState.Limited;
            FakeArDevice.Reason = NotTrackingReason.InsufficientLight;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(ArPhase.Active, session.Phase, "A short hiccup is ignored");
            yield return WaitFor(() => session.Phase == ArPhase.TrackingLost, 3, "tracking lost");
            yield return null;
            Assert.AreEqual("TRACKING LOST", hud.Title);
            Assert.AreEqual(NotTrackingReason.InsufficientLight, session.LostReason);
            Assert.IsFalse(hud.Action.gameObject.activeSelf);

            FakeArDevice.Tracking = TrackingState.Tracking;
            yield return WaitFor(() => session.Phase == ArPhase.Active, 3, "recovery");
            Assert.IsTrue(placer.Arena.gameObject.activeSelf);
            Assert.Less(Vector3.Distance(FloorSpot, placer.Arena.position), 0.02f);

            FakeArDevice.Tracking = TrackingState.None;
            yield return WaitFor(() => session.OfferRescan, 15, "rescan offer");
            yield return null;
            Assert.IsTrue(hud.Action.gameObject.activeSelf);
            hud.Action.onClick.Invoke();
            Assert.AreEqual(ArPhase.Scanning, session.Phase);
            Assert.AreEqual(1, FakeArDevice.Resets, "The old map is thrown away");
        }
    }
}
