using ARCombatArena.Combat;
using UnityEngine;

namespace ARCombatArena.AR
{
    /// <summary>The Foundry: a fully virtual arena. It needs no camera or AR, and is larger than a real room.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class FoundrySpace : MonoBehaviour, ICombatSpace
    {
        [SerializeField] private SimulatedRoom room;
        [SerializeField] private Camera viewer;
        [SerializeField] private CombatDirector director;
        [Tooltip("Arena size compared with one in a real room.")]
        [SerializeField, Range(1f, 3f)] private float radiusScale = 2f;

        public Transform Arena => room.Arena;
        public Camera Viewer => viewer;
        public bool Ready => room.Entered;
        public float RadiusScale => radiusScale;
        public bool Virtual => true;
        public bool IsClearAir(Vector3 spot, float radius) => room.IsClearAir(spot, radius);
        public bool IsClear(Vector3 spot) => room.IsClear(spot, SurfaceRules.Clearance);

        private void Awake() => director.Attach(this);
        private void Start() => room.Enter(viewer);
    }
}
