using System.Collections;
using ARCombatArena.Combat;
using ARCombatArena.Core;
using ARCombatArena.UI;
using UnityEngine;

namespace ARCombatArena.AR
{
    /// <summary>Tells the fight where it takes place: around the placed AR arena, or in the simulated room.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class CombatSpace : MonoBehaviour, ICombatSpace
    {
        [SerializeField] private ArSessionController session;
        [SerializeField] private ArenaPlacer placer;
        [SerializeField] private ArSurfaces surfaces;
        [SerializeField] private SimulatedRoom room;
        [SerializeField] private Camera viewer;
        [SerializeField] private CombatDirector director;
        [SerializeField] private CameraView cameraView;

        public CameraView CameraView => cameraView;
        public bool Simulated => room.Entered;
        public Transform Arena => Simulated ? room.Arena : placer.Arena;
        public Camera Viewer => viewer;
        public bool Virtual => Simulated;
        public bool Ready => Simulated || (session.Phase == ArPhase.Active && placer.Arena.gameObject.activeInHierarchy);
        public float RadiusScale => 1f;
        public bool Measured => !room.Open;
        /// <summary>Whether the phone's motion sensor aims in Camera View.</summary>
        public bool TurnsWithPhone => room.TurnsWithPhone;
        public bool IsClearAir(Vector3 spot, float radius) => Simulated ? room.IsClearAir(spot, radius)
            : surfaces.IsClearAir(spot, radius, placer.Arena.position.y) && !surfaces.WallBetween(viewer.transform.position, spot);
        public bool IsClear(Vector3 spot) => Simulated ? room.IsClear(spot, SurfaceRules.Clearance) : surfaces.IsClear(spot) && !surfaces.WallBetween(placer.Arena.position, spot);

        private void Awake()
        {
            director.Attach(this);
            session.PhaseChanged += OnPhaseChanged;
        }

        private void Start()
        {
            var current = GameRoot.Instance != null ? GameRoot.Instance.Game.Session : null;
            placer.Automatic = current != null && current.Surrounded;
        }

        private void OnDestroy() => session.PhaseChanged -= OnPhaseChanged;

        private void OnPhaseChanged(ArPhase previous, ArPhase next)
        {
            if (previous == ArPhase.Placing && next == ArPhase.Active) ConfirmArena();
        }

        private void ConfirmArena()
        {
            director.Audio.Play(CombatSound.ArenaPlaced);
            Haptics.Play(Haptic.Medium);
        }

        public void EnterSimulatedRoom()
        {
            if (session.Phase != ArPhase.Unsupported || room.Entered) return;
            room.Enter(viewer);
            ConfirmArena();
        }

        /// <summary>The same fights in front of the live camera picture, for phones without AR.</summary>
        public void EnterCameraView()
        {
            if (session.Phase != ArPhase.Unsupported || room.Entered) return;
            StartCoroutine(OpenCameraView());
        }

        private IEnumerator OpenCameraView()
        {
            yield return cameraView.Open(viewer);
            if (cameraView.State != CameraViewState.On || room.Entered) yield break;
            room.Enter(viewer, true);
            // The same ring as in AR shows where the fight takes place.
            Instantiate(placer.Arena.GetChild(0), room.Arena, false);
            var game = GameRoot.Instance != null ? GameRoot.Instance.Game : null;
            if (game?.Session != null) game.Session.Place = "Camera View";
            FindFirstObjectByType<GameplayShellController>()?.ShowPlace("CAMERA VIEW");
            ConfirmArena();
        }
    }
}
