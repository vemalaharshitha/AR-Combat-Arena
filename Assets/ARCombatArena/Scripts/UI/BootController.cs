using System.Collections;
using ARCombatArena.Core;
using UnityEngine;

namespace ARCombatArena.UI
{
    public sealed class BootController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float holdSeconds = 1.4f;

        private IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(holdSeconds);
            if (GameRoot.Instance != null) GameRoot.Instance.Scenes.TryGo(SceneId.MainMenu);
        }
    }
}
