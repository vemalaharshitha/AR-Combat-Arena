using System;
using System.Collections.Generic;
using ARCombatArena.AR;
using NUnit.Framework;
using UnityEngine;

namespace ARCombatArena.Tests
{
    public sealed class ArRuleTests
    {
        private static void Is(bool ok, string what) => Assert.IsTrue(ok, what);

        private static ArReadings R(bool tracking, ArSupport support = ArSupport.Supported, bool d = false) =>
            new ArReadings { Support = support, CameraDenied = d, Tracking = tracking };

        [Test] public void Flow_ScanPlaceLoseRecoverAndRefusePermission()
        {
            var f=new ArFlow();
            f.Tick(0,R(false,ArSupport.Checking));
            Is(f.Phase==ArPhase.Checking,"checking");
            f.Tick(1,R(false));
            Is(f.Phase==ArPhase.Checking,"waits tracking");
            f.Tick(2,R(true));
            Is(f.Phase==ArPhase.Scanning,"scan");
            Is(!f.FinishPlacing(true),"finish w/o begin");
            Is(!f.Rescan(),"rescan while scanning");
            Is(f.BeginPlacing(),"begin");
            Is(!f.BeginPlacing(),"double tap");
            Is(f.FinishPlacing(true)&&f.Phase==ArPhase.Active,"active");
            f.Tick(3,R(false));
            f.Tick(3.9,R(false));
            Is(f.Phase==ArPhase.Active,"brief loss ignored");
            f.Tick(3.95,R(true));
            f.Tick(4,R(false));
            f.Tick(4.9,R(false));
            Is(f.Phase==ArPhase.Active,"timer resets");
            f.Tick(5,R(false));
            Is(f.Phase==ArPhase.TrackingLost,"lost");
            f.Tick(14,R(false));
            Is(!f.OfferRescan,"no offer yet");
            f.Tick(15,R(false));
            Is(f.OfferRescan,"offer");
            f.Tick(16,R(true));
            Is(f.Phase==ArPhase.TrackingLost,"needs stable");
            f.Tick(16.5,R(true));
            Is(f.Phase==ArPhase.Active&&!f.OfferRescan,"recovered");
            Is(f.Rescan()&&f.Phase==ArPhase.Scanning,"move arena");
            f.Tick(17,R(true,d:true));
            Is(f.Phase==ArPhase.PermissionDenied,"denied");
            f.Tick(18,R(true));
            f.Tick(18.1,R(true));
            Is(f.Phase==ArPhase.Scanning,"permission returns");
        }

        [Test] public void Flow_AnchorFinishesWhileTrackingIsLost()
        {
            var f=new ArFlow();
            f.Tick(0,R(true));
            f.BeginPlacing();
            f.Tick(1,R(false));
            f.Tick(2,R(false));
            Is(f.Phase==ArPhase.TrackingLost,"lost while placing");
            Is(f.FinishPlacing(true),"late anchor");
            f.Tick(3,R(true));
            f.Tick(3.5,R(true));
            Is(f.Phase==ArPhase.Active,"late anchor active");
        }

        [Test] public void Flow_FailedAnchorAndUnsupportedDevice()
        {
            var f=new ArFlow();
            f.Tick(0,R(true));
            f.BeginPlacing();
            Is(f.FinishPlacing(false)&&f.Phase==ArPhase.Scanning,"anchor failed");
            f.Tick(1,R(true,ArSupport.Unsupported));
            Is(f.Phase==ArPhase.Unsupported,"unsupported");
        }

        [Test] public void Placement_RejectsUnsuitableSpots()
        {
            var v=new Vector3(0,1.5f,0);
            var s=new Vector2(2,2);
            SpotProblem C(Vector3 p,Vector3 u,Vector2 z)=>PlacementRules.Check(v,p,u,z);
            Is(C(new(0,0,2),Vector3.up,s)==SpotProblem.None,"ok");
            Is(C(new(0,1.4f,.1f),Vector3.up,s)==SpotProblem.TooClose,"close");
            Is(C(new(0,0,9),Vector3.up,s)==SpotProblem.TooFar,"far");
            Is(C(new(0,0,2),Vector3.forward,s)==SpotProblem.NotLevel,"wall");
            Is(C(new(0,0,2),Vector3.down,s)==SpotProblem.NotLevel,"ceiling");
            Is(C(new(0,0,2),Vector3.up,new(3,.5f))==SpotProblem.TooSmall,"small");
        }

        [Test] public void Surfaces_BlockTablesAndWalls_ButNotTheFloorOrCeiling()
        {
            var flat = Quaternion.identity;
            var wall = Quaternion.FromToRotation(Vector3.up, Vector3.forward);
            var half = new Vector2(0.5f, 0.5f);
            Assert.IsFalse(SurfaceRules.Blocks(Vector3.zero, flat, half, false, Vector3.zero), "Floor");
            Assert.IsFalse(SurfaceRules.Blocks(new Vector3(0, 0.05f, 0), flat, half, false, Vector3.zero), "Second scan of the floor");
            Assert.IsTrue(SurfaceRules.Blocks(new Vector3(0, 0.7f, 0), flat, half, false, new Vector3(0.8f, 0, 0)), "Table edge");
            Assert.IsFalse(SurfaceRules.Blocks(new Vector3(0, 0.7f, 0), flat, half, false, new Vector3(1.5f, 0, 0)), "Beside the table");
            Assert.IsFalse(SurfaceRules.Blocks(new Vector3(0, 2.5f, 0), flat, half, false, Vector3.zero), "Ceiling");
            var seen = new Vector3(0, 1.6f, 2);
            Assert.IsTrue(SurfaceRules.Blocks(seen, wall, half, true, new Vector3(0, 0, 1.7f)), "In front of the wall");
            Assert.IsTrue(SurfaceRules.Blocks(seen, wall, half, true, new Vector3(0, 0, 2.2f)), "Inside the wall");
            Assert.IsFalse(SurfaceRules.Blocks(seen, wall, half, true, new Vector3(0, 0, 1f)), "Clear of the wall");
            Assert.IsTrue(SurfaceRules.Separates(seen, wall, half, Vector3.zero, new Vector3(0, 0, 2.5f)), "Behind the wall is another room");
            Assert.IsFalse(SurfaceRules.Separates(seen, wall, half, Vector3.zero, new Vector3(0, 0, 1.5f)), "Same side of the wall");
            Assert.IsFalse(SurfaceRules.Separates(seen, wall, half, new Vector3(3, 0, 0), new Vector3(3, 0, 2.5f)), "Past the end of the wall");
        }

        [Test] public void EveryPhase_TellsThePlayerWhatToDo()
        {
            foreach (ArPhase phase in System.Enum.GetValues(typeof(ArPhase)))
            {
                if (phase == ArPhase.Active) continue;
                var (title, body) = ArMessages.For(phase, 1, SpotProblem.None, UnityEngine.XR.ARSubsystems.NotTrackingReason.None);
                Assert.IsNotEmpty(title, phase.ToString());
                Assert.IsNotEmpty(body, phase.ToString());
            }
            var advice = new HashSet<string>();
            foreach (SpotProblem problem in System.Enum.GetValues(typeof(SpotProblem)))
                Assert.IsTrue(advice.Add(ArMessages.For(ArPhase.Scanning, 1, problem, 0).body), problem + " needs its own advice");
            Assert.AreEqual(SpotProblem.NotFloor, PlacementRules.Check(Vector3.up, new Vector3(0, 0, 2), Vector3.up, Vector2.one * 2, true));
        }

        [Test] public void TheFoundry_IsOffered_WheneverArIsNotGettingAnywhere()
        {
            Assert.IsTrue(ArFlow.OfferFoundry(ArPhase.Unsupported, 0, 0, false));
            Assert.IsTrue(ArFlow.OfferFoundry(ArPhase.PermissionDenied, 0, 0, false));
            Assert.IsFalse(ArFlow.OfferFoundry(ArPhase.Checking, 1, 0, false));
            Assert.IsTrue(ArFlow.OfferFoundry(ArPhase.Checking, ArFlow.StartTakesTooLongAfter, 0, false), "The camera never started");
            Assert.IsFalse(ArFlow.OfferFoundry(ArPhase.Scanning, 60, 2, false), "Surfaces were found");
            Assert.IsTrue(ArFlow.OfferFoundry(ArPhase.Scanning, ArFlow.NoFloorAfter, 0, false));
            Assert.IsFalse(ArFlow.OfferFoundry(ArPhase.TrackingLost, 5, 0, false));
            Assert.IsTrue(ArFlow.OfferFoundry(ArPhase.TrackingLost, 12, 0, true));
            Assert.IsFalse(ArFlow.OfferFoundry(ArPhase.Active, 999, 0, false));
        }
    }
}
