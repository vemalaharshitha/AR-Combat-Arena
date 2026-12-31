using System;

namespace ARCombatArena.Core
{
    public enum GameState { Booting, Loading, MainMenu, ModeSelect, Playing, Paused, Results }

    /// <summary>Holds the current game state and rejects changes that make no sense, such as pausing a menu.</summary>
    public sealed class GameStateMachine
    {
        public GameState Current { get; private set; } = GameState.Booting;

        /// <summary>Raised after a change, with the previous and the new state.</summary>
        public event Action<GameState, GameState> Changed;

        public static bool CanChange(GameState from, GameState to)
        {
            switch (to)
            {
                case GameState.Booting: return false;
                case GameState.Loading: return from != GameState.Loading;
                case GameState.Paused: return from == GameState.Playing;
                case GameState.Playing: return from == GameState.Loading || from == GameState.Paused || from == GameState.Booting;
                default: return from == GameState.Loading || from == GameState.Booting;
            }
        }

        public bool TryChange(GameState next)
        {
            if (!CanChange(Current, next)) return false;
            var previous = Current;
            Current = next;
            Changed?.Invoke(previous, next);
            return true;
        }
    }
}
