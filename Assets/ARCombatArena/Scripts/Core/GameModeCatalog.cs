using System.Collections.Generic;
using UnityEngine;

namespace ARCombatArena.Core
{
    [CreateAssetMenu(menuName = "AR Combat Arena/Game Mode Catalog")]
    public sealed class GameModeCatalog : ScriptableObject
    {
        [SerializeField] private List<GameModeDefinition> modes = new List<GameModeDefinition>();

        public IReadOnlyList<GameModeDefinition> Modes => modes;

        public GameModeDefinition Find(GameModeId id)
        {
            foreach (var mode in modes)
                if (mode != null && mode.Id == id) return mode;
            return null;
        }

#if UNITY_EDITOR
        public void SetModes(IEnumerable<GameModeDefinition> definitions) => modes = new List<GameModeDefinition>(definitions);
#endif
    }
}
