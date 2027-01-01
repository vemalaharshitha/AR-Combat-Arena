using ARCombatArena.Core;
using TMPro;
using UnityEngine;

namespace ARCombatArena.UI
{
    public sealed class ProfilePage : MenuPage
    {
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private TMP_Text rank;
        [SerializeField] private TMP_Text xp;
        [SerializeField] private RectTransform xpFill;
        [Tooltip("In the order in which Opened fills them.")]
        [SerializeField] private TMP_Text[] values;

        protected override void Prepare()
        {
            nameInput.characterLimit = PlayerProfile.MaxNameLength;
            nameInput.onEndEdit.AddListener(Rename);
        }

        public override void Opened()
        {
            var p = Profile;
            nameInput.SetTextWithoutNotify(p.displayName);
            rank.text = $"{Progression.Rank(p.Level)}   LEVEL {p.Level}";
            xp.text = $"{p.totalXp:N0} / {Progression.XpFor(p.Level + 1):N0} XP";
            xpFill.anchorMax = new Vector2(Progression.Share(p.totalXp), 1f);
            var shown = new[]
            {
                p.bestScore.ToString("N0"), p.credits.ToString("N0"), p.sessionsPlayed.ToString("N0"), ResultsController.FormatTime(p.secondsPlayed), p.wins.ToString("N0"),
                p.kills.ToString("N0"), p.shots > 0 ? $"{100f * p.hits / p.shots:0}%" : "-", p.bosses.ToString("N0"), p.missionWins.ToString("N0"), p.matchWins.ToString("N0")
            };
            for (int i = 0; i < values.Length; i++) values[i].text = shown[i];
        }

        public void Rename(string value)
        {
            Profile.Rename(value);
            nameInput.SetTextWithoutNotify(Profile.displayName);
            Keep();
        }
    }
}
