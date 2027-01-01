using ARCombatArena.Core;
using TMPro;
using UnityEngine;

namespace ARCombatArena.UI
{
    public sealed class AchievementsPage : MenuPage
    {
        [SerializeField] private TMP_Text count;
        [SerializeField] private SelectableCard[] rows;
        [SerializeField] private Sprite trophy;

        public SelectableCard[] Rows => rows;

        protected override void Prepare() { }

        public override void Opened()
        {
            int done = 0;
            for (int i = 0; i < rows.Length; i++)
            {
                var achievement = Achievements.All[i];
                bool earned = Profile.achievements.Contains(achievement.Id);
                if (earned) done++;
                rows[i].Bind(achievement.Title, achievement.Text, true, null);
                rows[i].SetIcon(trophy, earned ? UiPalette.Amber : UiPalette.Line);
                int now = achievement.Progress(Profile);
                rows[i].Detail(earned ? "EARNED" : $"{now} / {achievement.Target}   +{achievement.Reward}", earned ? UiPalette.Amber : UiPalette.Muted,
                    earned ? -1f : now / (float)achievement.Target);
            }
            count.text = $"{done} / {rows.Length} EARNED";
        }
    }
}
