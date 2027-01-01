using UnityEngine;

namespace ARCombatArena.Core
{
    [CreateAssetMenu(menuName = "AR Combat Arena/Game Mode")]
    public sealed class GameModeDefinition : ScriptableObject
    {
        [SerializeField] private GameModeId id;
        [SerializeField] private string displayName;
        [Tooltip("A few words for the list of modes.")]
        [SerializeField] private string tag;
        [SerializeField, TextArea] private string description;
        [SerializeField] private bool isMultiplayer;
        [Tooltip("Whether the mode can be selected in the menu.")]
        [SerializeField] private bool isSelectable = true;

        public GameModeId Id => id;
        public string DisplayName => displayName;
        public string Tag => tag;
        public string Description => description;
        public bool IsMultiplayer => isMultiplayer;
        public bool IsSelectable => isSelectable;

#if UNITY_EDITOR
        public void Configure(GameModeId modeId, string title, string shortText, string text, bool multiplayer, bool selectable)
        {
            id = modeId;
            displayName = title;
            tag = shortText;
            description = text;
            isMultiplayer = multiplayer;
            isSelectable = selectable;
        }
#endif
    }
}
