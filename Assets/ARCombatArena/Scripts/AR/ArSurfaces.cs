using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARCombatArena.AR
{
    /// <summary>Tracks detected floors, tables and walls: draws them while scanning and treats them as obstacles in combat.</summary>
    public sealed class ArSurfaces : MonoBehaviour
    {
        [SerializeField] private ARPlaneManager planes;
        [SerializeField] private ARRaycastManager raycasts;

        private static readonly List<ARRaycastHit> Hits = new List<ARRaycastHit>();
        private bool visible = true;

        public int Count => planes.trackables.count;

        private void OnEnable()
        {
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
            planes.trackablesChanged.AddListener(OnChanged);
        }

        private void OnDisable() => planes.trackablesChanged.RemoveListener(OnChanged);

        public void Show(bool show)
        {
            visible = show;
            foreach (var plane in planes.trackables) Apply(plane);
        }

        /// <summary>The nearest detected surface under a screen point.</summary>
        public bool TryHit(Vector2 screenPoint, out Pose pose, out ARPlane plane)
        {
            pose = default;
            plane = null;
            if (!raycasts.Raycast(screenPoint, Hits, TrackableType.PlaneWithinPolygon)) return false;
            pose = Hits[0].pose; // Sorted by distance.
            plane = planes.GetPlane(Hits[0].trackableId);
            return plane != null;
        }

        /// <summary>Whether a detected wall stands between two places on the floor.</summary>
        public bool WallBetween(Vector3 from, Vector3 to)
        {
            foreach (var plane in planes.trackables)
            {
                if (plane.subsumedBy != null || plane.trackingState == TrackingState.None || plane.alignment != PlaneAlignment.Vertical) continue;
                if (SurfaceRules.Separates(plane.center, plane.transform.rotation, plane.extents, from, to)) return true;
            }
            return false;
        }

        public bool IsClear(Vector3 spot)
        {
            foreach (var plane in planes.trackables)
            {
                if (plane.subsumedBy != null || plane.trackingState == TrackingState.None) continue;
                bool vertical = plane.alignment == PlaneAlignment.Vertical;
                if (SurfaceRules.Blocks(plane.center, plane.transform.rotation, plane.extents, vertical, spot)) return false;
            }
            return true;
        }

        private void OnChanged(ARTrackablesChangedEventArgs<ARPlane> changes)
        {
            foreach (var plane in changes.added) Apply(plane);
        }

        private void Apply(ARPlane plane)
        {
            // Only the drawing stops: the surface keeps updating, and its collider still blocks shots.
            foreach (var part in plane.GetComponents<Renderer>()) part.forceRenderingOff = !visible;
        }
    }
}
