using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Session name, pause and exit in both gameplay scenes.</summary>
    public sealed class GameplayShellController : MonoBehaviour
    {
        [SerializeField] private TMP_Text modeLabel;
        [SerializeField] private Button pauseButton;
        [SerializeField] private CanvasGroup pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button endButton;

        private GameManager game;

        public Button PauseButton => pauseButton;
        public Button ResumeButton => resumeButton;
        public Button RestartButton => restartButton;
        public Button EndButton => endButton;
        public bool PausePanelVisible => pausePanel.alpha > 0f;

        private void Start()
        {
            ShowPause(false);
            if (GameRoot.Instance == null) return;
            game = GameRoot.Instance.Game;
            modeLabel.text = game.Session != null ? game.Session.Mode.DisplayName.ToUpperInvariant() : "";
            pauseButton.onClick.AddListener(() => game.Pause());
            resumeButton.onClick.AddListener(() => game.Resume());
            restartButton.onClick.AddListener(() => game.StartSession(game.Session.Mode.Id, game.Session.Experience, game.Session.Difficulty));
            endButton.onClick.AddListener(() => game.EndSession(SessionOutcome.Abandoned));
            game.StateChanged += OnStateChanged;
        }

        // Escape on a computer, where the mouse is locked during a fight. Android reports its back button as the same key.
        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (game == null || keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (!game.Resume()) game.Pause();
        }

        private void OnDestroy() { if (game != null) game.StateChanged -= OnStateChanged; }

        private void OnStateChanged(GameState previous, GameState next)
        {
            // The panel stays up while the results screen loads behind the fade.
            if (next != GameState.Loading) ShowPause(next == GameState.Paused);
        }

        /// <summary>Adds where the fight takes place, when that is not what the player selected.</summary>
        public void ShowPlace(string place) => modeLabel.text += "   /   " + place;

        private void ShowPause(bool visible)
        {
            pausePanel.alpha = visible ? 1f : 0f;
            pausePanel.interactable = pausePanel.blocksRaycasts = visible;
        }
    }
}
