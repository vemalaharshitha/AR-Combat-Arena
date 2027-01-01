using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ARCombatArena.AR
{
    /// <summary>Shows where the arena would stand, anchors it there, and keeps it on its anchor.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class ArenaPlacer : MonoBehaviour
    {
        [SerializeField] private ArSessionController session;
        [SerializeField] private ArSurfaces surfaces;
        [SerializeField] private ARAnchorManager anchors;
        [SerializeField] private Camera viewer;
        [SerializeField] private Transform reticle;
        [SerializeField] private Renderer[] reticleParts;
        [SerializeField] private Transform arena;
        [SerializeField] private Color validColour = new Color(0.26f, 0.75f, 0.75f);
        [SerializeField] private Color invalidColour = new Color(0.85f, 0.6f, 0.33f);

        // Only some phones can tell furniture from floor; the others report nothing here.
        private const PlaneClassifications Furniture = PlaneClassifications.Table | PlaneClassifications.Couch | PlaneClassifications.SeatOfAnyType;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock block;
        private ARAnchor anchor;
        private Pose target;

        private const float SteadySeconds = 1.2f;
        private float steady;

        /// <summary>Places the arena by itself as soon as the player has held a good spot for a moment.</summary>
        public bool Automatic { get; set; }
        public SpotProblem Problem { get; private set; } = SpotProblem.NoSurface;
        public bool CanPlace => session.Phase == ArPhase.Scanning && Problem == SpotProblem.None;
        public Transform Arena => arena;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            reticle.gameObject.SetActive(false);
            arena.gameObject.SetActive(false);
        }

        private void OnEnable() => session.PhaseChanged += OnPhaseChanged;
        private void OnDisable() => session.PhaseChanged -= OnPhaseChanged;

        private void Update()
        {
            if (session.Phase != ArPhase.Scanning) { steady = 0f; return; }
            Aim();
            steady = Automatic && CanPlace ? steady + Time.deltaTime : 0f;
            if (steady < SteadySeconds) return;
            steady = 0f;
            Place();
        }

        private void LateUpdate()
        {
            // Followed rather than parented: ARKit may delete an anchor, which would delete the arena with it.
            if (anchor != null && anchor.trackingState != TrackingState.None)
                arena.SetPositionAndRotation(anchor.transform.position, anchor.transform.rotation);
        }

        /// <summary>Anchors the arena at the reticle. Ignored unless the spot is valid.</summary>
        public async void Place()
        {
            if (!CanPlace || !session.BeginPlacing()) return;
            var pose = target;
            var result = await anchors.TryAddAnchorAsync(pose);
            bool anchored = result.status.IsSuccess();
            // The scene may have closed, or permission been withdrawn, during the wait.
            if (this == null) return;
            if (anchored) anchor = result.value;
            if (session.FinishPlacing(anchored) && anchored)
            {
                arena.SetPositionAndRotation(pose.position, pose.rotation);
                arena.gameObject.SetActive(true);
            }
            else if (anchored) RemoveAnchor();
        }

        private void Aim()
        {
            Problem = SpotProblem.NoSurface;
            bool found = surfaces.TryHit(new Vector2(Screen.width, Screen.height) * 0.5f, out var pose, out var plane);
            reticle.gameObject.SetActive(found);
            if (!found) return;

            Vector3 eye = viewer.transform.position;
            Problem = PlacementRules.Check(eye, pose.position, plane.normal, plane.size, (plane.classifications & Furniture) != 0);
            // The arena faces the player.
            Vector3 toPlayer = Vector3.ProjectOnPlane(eye - pose.position, Vector3.up);
            var facing = toPlayer.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(toPlayer) : Quaternion.identity;
            target = new Pose(pose.position, facing);
            reticle.SetPositionAndRotation(pose.position, Problem == SpotProblem.NotLevel ? pose.rotation : facing);

            block.SetColor(BaseColor, Problem == SpotProblem.None ? validColour : invalidColour);
            foreach (var part in reticleParts) part.SetPropertyBlock(block);
        }

        private void OnPhaseChanged(ArPhase previous, ArPhase next)
        {
            if (next != ArPhase.Scanning) reticle.gameObject.SetActive(false);
            surfaces.Show(next == ArPhase.Scanning);
            if (next != ArPhase.Scanning && next != ArPhase.PermissionDenied && next != ArPhase.Unsupported) return;
            arena.gameObject.SetActive(false);
            RemoveAnchor();
        }

        private void RemoveAnchor()
        {
            if (anchor != null) anchors.TryRemoveAnchor(anchor);
            anchor = null;
        }
    }
}
