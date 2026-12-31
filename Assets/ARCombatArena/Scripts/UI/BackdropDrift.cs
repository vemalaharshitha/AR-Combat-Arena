using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Tiles the backdrop grid at a constant size and scrolls it slowly.</summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class BackdropDrift : MonoBehaviour
    {
        [SerializeField] private float tileSize = 120f;
        [SerializeField] private Vector2 tilesPerSecond = new Vector2(0.04f, 0.025f);

        private RawImage image;
        private void Awake() => image = GetComponent<RawImage>();

        private void Update()
        {
            Vector2 offset = tilesPerSecond * Time.unscaledTime;
            image.uvRect = new Rect(Mathf.Repeat(offset.x, 1f), Mathf.Repeat(offset.y, 1f),
                image.rectTransform.rect.width / tileSize, image.rectTransform.rect.height / tileSize);
        }
    }
}
