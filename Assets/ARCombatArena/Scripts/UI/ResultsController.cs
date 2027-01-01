using System;
using System.Linq;
using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>How the fight went, and what it earned.</summary>
    public sealed class ResultsController : MonoBehaviour
    {
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text subheading;
        [SerializeField] private Image headingMark;
        [SerializeField] private TMP_Text scoreValue;
        [SerializeField] private TMP_Text bestNote;
        [Tooltip("Progress, kills, accuracy, time.")]
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private TMP_Text[] values;
        [SerializeField] private TMP_Text rewardHeading;
        [SerializeField] private TMP_Text xpEarned;
        [SerializeField] private TMP_Text creditsEarned;
        [SerializeField] private TMP_Text level;
        [SerializeField] private RectTransform levelFill;
        [SerializeField] private TMP_Text details;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button missionsButton;
        [SerializeField] private Button menuButton;

        public Button ReplayButton => replayButton;
        public Button MissionsButton => missionsButton;
        public Button MenuButton => menuButton;
        public string Heading => heading.text;
        public string Details => details.text;

        private void Start()
        {
            var root = GameRoot.Instance;
            if (root == null) return;
            var session = root.Game.Session;
            menuButton.onClick.AddListener(() => root.Game.OpenMainMenu());
            missionsButton.onClick.AddListener(() => root.Game.OpenModeSelect());
            replayButton.interactable = session != null;
            var profile = root.Save.Data.profile;
            level.text = $"{Progression.Rank(profile.Level)}   LEVEL {profile.Level}";
            StartCoroutine(Fill(Progression.Share(profile.totalXp)));
            if (session == null) return;

            bool practice = session.Mode.Id == GameModeId.PracticeArena;
            bool won = session.Outcome == SessionOutcome.Completed;
            heading.text = practice ? "PRACTICE COMPLETE" : won ? "VICTORY" : session.Outcome == SessionOutcome.Defeated ? "DEFEAT" : "MISSION ENDED";
            headingMark.color = won ? UiPalette.Teal : session.Outcome == SessionOutcome.Defeated ? UiPalette.Danger : UiPalette.Muted;
            var report = session.Report;
            subheading.text = $"{session.Mode.DisplayName}{(report != null ? ": " + report.Variant : "")}   /   {session.Place}   /   {session.Difficulty}";
            replayButton.onClick.AddListener(() => root.Game.StartSession(session.Mode.Id, session.Experience, session.Difficulty));
            values[3].text = FormatTime(report?.Seconds ?? session.DurationSeconds);
            if (report == null) { details.text = "The fight had not begun, so nothing was recorded."; return; }

            scoreValue.text = report.Score.ToString("N0");
            bestNote.text = report.IsBest ? "NEW PERSONAL BEST" : "";
            labels[0].text = report.ProgressLabel;
            values[0].text = report.Progress;
            values[1].text = report.Kills.ToString();
            // In practice the accuracy is the first line already.
            bool known = report.ProgressLabel == labels[2].text;
            if (known) labels[2].text = "Shots fired";
            values[2].text = known ? report.Shots.ToString() : report.Shots > 0 ? $"{100f * report.Hits / report.Shots:0}%" : "-";
            xpEarned.text = "+" + report.XpEarned.ToString("N0");
            creditsEarned.text = "+" + report.CreditsEarned.ToString("N0");
            var lines = new System.Collections.Generic.List<string>();
            if (report.LevelReached > 0) lines.Add($"<color=#D99A55>LEVEL {report.LevelReached} REACHED</color>");
            lines.AddRange(report.Unlocked.Select(a => $"<color=#D99A55>{a.Title}</color>  +{a.Reward} credits"));
            if (report.MissionReward > 0) lines.Insert(0, $"<color=#D99A55>FIRST COMPLETION</color>  +{report.MissionReward} credits");
            if (report.MissionId != null)
            {
                lines.Insert(0, $"Best combo {report.BestCombo}   /   {report.PreciseHits} precision hits, {report.CriticalHits} critical");
                lines.Insert(1, $"{report.Hits} of {report.Shots} shots hit   /   {report.WavesCleared} {(report.WavesCleared == 1 ? "wave" : "waves")} cleared{(report.MissionBest ? "   /   <color=#D99A55>MISSION RECORD</color>" : "")}");
            }
            if (!string.IsNullOrEmpty(report.Standings)) lines.AddRange(report.Standings.Split('\n'));
            if (!report.Ranked) lines.Add("Practice earns no XP and sets no record.");
            else if (session.Outcome == SessionOutcome.Abandoned) lines.Add("You ended this mission early, so it earns no XP or credits.");
            if (lines.Count == 0) lines.Add(won ? "Every win counts towards your achievements." : "Your XP and credits are kept. Try again, or choose another difficulty.");
            details.text = string.Join("\n", lines);
        }

        private System.Collections.IEnumerator Fill(float share)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.9f)
            {
                levelFill.anchorMax = new Vector2(share * (1f - Mathf.Pow(1f - t, 3f)), 1f);
                yield return null;
            }
            levelFill.anchorMax = new Vector2(share, 1f);
        }

        public static string FormatTime(double seconds)
        {
            var time = TimeSpan.FromSeconds(Math.Max(0, seconds));
            return $"{(int)time.TotalMinutes:00}:{time.Seconds:00}";
        }
    }
}
