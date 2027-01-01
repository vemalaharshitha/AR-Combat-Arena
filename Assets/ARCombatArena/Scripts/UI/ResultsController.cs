using System;
using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    public sealed class ResultsController : MonoBehaviour
    {
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text modeValue;
        [SerializeField] private TMP_Text experienceValue;
        [SerializeField] private TMP_Text scoreValue;
        [SerializeField] private TMP_Text waveLabel;
        [SerializeField] private TMP_Text waveValue;
        [SerializeField] private TMP_Text killsValue;
        [SerializeField] private TMP_Text timeValue;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button menuButton;

        public Button ReplayButton => replayButton;
        public Button MenuButton => menuButton;

        private void Start()
        {
            var root = GameRoot.Instance;
            if (root == null) return;
            var session = root.Game.Session;
            menuButton.onClick.AddListener(() => root.Game.OpenMainMenu());
            replayButton.interactable = session != null;
            if (session == null) return;

            heading.text = session.Mode.Id == GameModeId.PracticeArena ? "PRACTICE OVER" : Heading(session.Outcome);
            modeValue.text = session.Mode.DisplayName;
            experienceValue.text = session.Experience == CombatExperience.RealWorldAR ? "Real-World AR" : "Foundry";
            var report = session.Report;
            if (report != null)
            {
                modeValue.text += ": " + report.Variant;
                scoreValue.text = report.Score.ToString("N0") + (report.IsBest ? "  NEW BEST" : "");
                waveLabel.text = report.ProgressLabel;
                waveValue.text = report.Progress;
                killsValue.text = report.Kills.ToString();
            }
            timeValue.text = FormatTime(report?.Seconds ?? session.DurationSeconds);
            replayButton.onClick.AddListener(() => root.Game.StartSession(session.Mode.Id, session.Experience, session.Difficulty));
        }

        public static string FormatTime(double seconds)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return $"{(int)time.TotalMinutes:00}:{time.Seconds:00}";
        }

        private static string Heading(SessionOutcome outcome) => outcome switch
        {
            SessionOutcome.Completed => "VICTORY",
            SessionOutcome.Defeated => "GAME OVER",
            _ => "SESSION ENDED"
        };
    }
}
