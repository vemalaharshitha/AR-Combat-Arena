using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;

namespace ARCombatArena.Tests
{
    /// <summary>
    /// A stand-in phone for AR Foundation, in a room with a floor, a table and a wall. The game talks to it through the same
    /// AR Foundation components as to ARKit or ARCore. It checks our code only: it has no camera picture, and it says
    /// nothing about how a physical phone detects surfaces or tracks.
    /// </summary>
    internal sealed class FakeArDevice : IDisposable
    {
        public static readonly Vector3 Eye = new Vector3(0, 0, 0); // AR puts its origin where the phone started.
        public const float FloorY = -1.4f;
        public static readonly Vector3 TableCentre = new Vector3(1.6f, FloorY + 0.75f, 2.2f);
        public const float WallZ = 4f;

        private readonly XRGeneralSettings previous;
        private readonly XRGeneralSettings settings;
        private readonly HandheldARInputDevice phone;
        private readonly InputSettings.BackgroundBehavior background;
        private readonly InputSettings.EditorInputBehaviorInPlayMode editorInput;

        public static TrackingState Tracking;
        public static NotTrackingReason Reason;
        public static bool SurfacesVisible;
        public static bool AnchorsFail;
        public static PlaneDetectionMode Requested;
        public static int Resets;

        public FakeArDevice()
        {
            Tracking = TrackingState.Tracking;
            Reason = NotTrackingReason.None;
            SurfacesVisible = AnchorsFail = false;
            Resets = 0;
            ForgetSupport();
            XRSessionSubsystemDescriptor.Register(new XRSessionSubsystemDescriptor.Cinfo
                { id = "Fake-Session", providerType = typeof(SessionProvider), subsystemTypeOverride = typeof(FakeSession) });
            XRPlaneSubsystemDescriptor.Register(new XRPlaneSubsystemDescriptor.Cinfo
            {
                id = "Fake-Plane", providerType = typeof(PlaneProvider), subsystemTypeOverride = typeof(FakePlanes),
                supportsHorizontalPlaneDetection = true, supportsVerticalPlaneDetection = true, supportsBoundaryVertices = true, supportsClassification = true
            });
            XRAnchorSubsystemDescriptor.Register(new XRAnchorSubsystemDescriptor.Cinfo
                { id = "Fake-Anchor", providerType = typeof(AnchorProvider), subsystemTypeOverride = typeof(FakeAnchors), supportsSynchronousAdd = true });
            InputSystem.RegisterLayout<HandheldARInputDevice>(matches: new InputDeviceMatcher().WithInterface("FakePhone"));
            phone = InputSystem.AddDevice<HandheldARInputDevice>();
            // Batch-mode tests have no focused window, and input is dropped without one.
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

            previous = XRGeneralSettings.Instance;
            var manager = ScriptableObject.CreateInstance<XRManagerSettings>();
#pragma warning disable 618 // The supported call refuses loaders that were not saved in the project.
            manager.loaders.Add(ScriptableObject.CreateInstance<FakeLoader>());
#pragma warning restore 618
            settings = ScriptableObject.CreateInstance<XRGeneralSettings>();
            settings.Manager = manager;
            XRGeneralSettings.Instance = settings;
            manager.InitializeLoaderSync();
            Assert.IsNotNull(manager.activeLoader, "The stand-in AR device did not start");
        }

        /// <summary>Moves the phone. The camera follows through the same input binding as on a real device.</summary>
        public void Hold(Vector3 position, Vector3 lookAt)
        {
            InputSystem.QueueDeltaStateEvent(phone.devicePosition, position);
            InputSystem.QueueDeltaStateEvent(phone.deviceRotation, Quaternion.LookRotation(lookAt - position));
        }

        // AR Foundation remembers for the whole run whether AR is supported. A real phone never changes its answer.
        private static void ForgetSupport() =>
            typeof(UnityEngine.XR.ARFoundation.ARSession).GetProperty("state").SetValue(null, UnityEngine.XR.ARFoundation.ARSessionState.None);

        public void Dispose()
        {
            InputSystem.RemoveDevice(phone);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            ForgetSupport();
            settings.Manager.DeinitializeLoader();
            XRGeneralSettings.Instance = previous;
        }

        private sealed class FakeLoader : XRLoaderHelper
        {
            public override bool Initialize()
            {
                CreateSubsystem<XRSessionSubsystemDescriptor, XRSessionSubsystem>(new List<XRSessionSubsystemDescriptor>(), "Fake-Session");
                CreateSubsystem<XRPlaneSubsystemDescriptor, XRPlaneSubsystem>(new List<XRPlaneSubsystemDescriptor>(), "Fake-Plane");
                CreateSubsystem<XRAnchorSubsystemDescriptor, XRAnchorSubsystem>(new List<XRAnchorSubsystemDescriptor>(), "Fake-Anchor");
                return GetLoadedSubsystem<XRSessionSubsystem>() != null;
            }

            public override bool Deinitialize()
            {
                DestroySubsystem<XRAnchorSubsystem>();
                DestroySubsystem<XRPlaneSubsystem>();
                DestroySubsystem<XRSessionSubsystem>();
                return true;
            }
        }

        private sealed class FakeSession : XRSessionSubsystem { }
        private sealed class FakePlanes : XRPlaneSubsystem { }
        private sealed class FakeAnchors : XRAnchorSubsystem { }

        private sealed class SessionProvider : XRSessionSubsystem.Provider
        {
            public override Promise<SessionAvailability> GetAvailabilityAsync() =>
                Promise<SessionAvailability>.CreateResolvedPromise(SessionAvailability.Supported | SessionAvailability.Installed);
            public override TrackingState trackingState => Tracking;
            public override NotTrackingReason notTrackingReason => Reason;
            public override void Reset() => Resets++;
        }

        private sealed class PlaneProvider : XRPlaneSubsystem.Provider
        {
            private static readonly TrackableId Floor = new TrackableId(1, 1), Table = new TrackableId(1, 2), Wall = new TrackableId(1, 3);
            private readonly Dictionary<TrackableId, Vector2> sizes = new Dictionary<TrackableId, Vector2>
                { [Floor] = new Vector2(8, 8), [Table] = new Vector2(1.2f, 1.2f), [Wall] = new Vector2(6, 2) };
            private bool sent;

            public override PlaneDetectionMode requestedPlaneDetectionMode { get => Requested; set => Requested = value; }
            public override PlaneDetectionMode currentPlaneDetectionMode => Requested;

            public override void Start() { }
            public override void Stop() { }
            public override void Destroy() { }

            public override TrackableChanges<BoundedPlane> GetChanges(BoundedPlane defaultPlane, Allocator allocator)
            {
                if (sent || !SurfacesVisible) return new TrackableChanges<BoundedPlane>(0, 0, 0, allocator, defaultPlane);
                sent = true;
                var found = new[]
                {
                    Plane(Floor, new Vector3(0, FloorY, 2), Quaternion.identity, PlaneAlignment.HorizontalUp, PlaneClassifications.Floor),
                    Plane(Table, TableCentre, Quaternion.identity, PlaneAlignment.HorizontalUp, PlaneClassifications.Table),
                    Plane(Wall, new Vector3(0, FloorY + 1.4f, WallZ), Quaternion.FromToRotation(Vector3.up, Vector3.back), PlaneAlignment.Vertical, PlaneClassifications.WallFace)
                };
                var changes = new TrackableChanges<BoundedPlane>(found.Length, 0, 0, allocator, defaultPlane);
                var added = changes.added;
                for (int i = 0; i < found.Length; i++) added[i] = found[i];
                return changes;
            }

            private BoundedPlane Plane(TrackableId id, Vector3 position, Quaternion rotation, PlaneAlignment alignment, PlaneClassifications kind) =>
                new BoundedPlane(id, TrackableId.invalidId, new Pose(position, rotation), Vector2.zero, sizes[id], alignment, TrackingState.Tracking, IntPtr.Zero, kind);

            public override void GetBoundary(TrackableId id, Allocator allocator, ref NativeArray<Vector2> boundary)
            {
                CreateOrResizeNativeArrayIfNecessary(4, allocator, ref boundary);
                Vector2 h = sizes[id] * 0.5f;
                boundary[0] = new Vector2(-h.x, -h.y);
                boundary[1] = new Vector2(-h.x, h.y);
                boundary[2] = new Vector2(h.x, h.y);
                boundary[3] = new Vector2(h.x, -h.y);
            }
        }

        private sealed class AnchorProvider : XRAnchorSubsystem.Provider
        {
            private readonly List<XRAnchor> added = new List<XRAnchor>();
            private readonly List<TrackableId> removed = new List<TrackableId>();
            private readonly HashSet<TrackableId> reported = new HashSet<TrackableId>();
            private ulong next = 1;

            public override void Start() { }
            public override void Stop() { }
            public override void Destroy() { }

            public override bool TryAddAnchor(Pose pose, out XRAnchor anchor)
            {
                anchor = new XRAnchor(new TrackableId(2, next++), pose, TrackingState.Tracking, IntPtr.Zero);
                if (AnchorsFail) return false;
                added.Add(anchor);
                return true;
            }

            public override bool TryRemoveAnchor(TrackableId id)
            {
                if (added.RemoveAll(a => a.trackableId == id) > 0) return true; // Never reported, so no removal to report.
                if (!reported.Remove(id)) return false;
                removed.Add(id);
                return true;
            }

            public override TrackableChanges<XRAnchor> GetChanges(XRAnchor defaultAnchor, Allocator allocator)
            {
                var changes = new TrackableChanges<XRAnchor>(added.Count, 0, removed.Count, allocator, defaultAnchor);
                var a = changes.added;
                var r = changes.removed;
                for (int i = 0; i < added.Count; i++)
                {
                    a[i] = added[i];
                    reported.Add(added[i].trackableId);
                }
                for (int i = 0; i < removed.Count; i++) r[i] = removed[i];
                added.Clear();
                removed.Clear();
                return changes;
            }
        }
    }
}
