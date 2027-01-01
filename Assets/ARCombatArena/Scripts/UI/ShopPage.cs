using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Weapons and armour finishes for credits, which only fights and achievements give. Nothing here costs real money.</summary>
    public sealed class ShopPage : MenuPage
    {
        [SerializeField] private TMP_Text credits;
        [SerializeField] private SelectableCard[] weapons;
        [SerializeField] private SelectableCard[] finishes;
        [SerializeField] private Sprite[] pictures;
        [SerializeField] private Sprite swatch;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private Button buy;
        [SerializeField] private TMP_Text buyLabel;

        private int shown;
        private bool asking;

        public SelectableCard[] Weapons => weapons;
        public SelectableCard[] Finishes => finishes;
        public Button Buy => buy;
        public string BuyText => buyLabel.text;

        protected override void Prepare()
        {
            for (int i = 0; i < weapons.Length; i++)
            {
                int index = i;
                weapons[i].Bind(Arsenal.Weapons[i].Name, Arsenal.Weapons[i].Class, true, () => Show(index));
                weapons[i].SetIcon(pictures[i], Color.white);
            }
            for (int i = 0; i < finishes.Length; i++)
            {
                int index = i;
                finishes[i].Bind(Arsenal.Finishes[i].Name, "Armour finish", true, () => Show(weapons.Length + index));
                finishes[i].SetIcon(swatch, Arsenal.Finishes[i].Swatch);
            }
            buy.onClick.AddListener(Press);
        }

        public override void Opened() => Show(shown < weapons.Length ? Mathf.Max(shown, 2) : shown);

        public void Show(int item)
        {
            shown = item;
            asking = false;
            if (item < weapons.Length) Menu.Stage.ShowWeapon(item, Profile.finish);
            else Menu.Stage.ShowOperator(item - weapons.Length);
            Refresh();
        }

        private bool Weapon => shown < weapons.Length;
        private int Finish => shown - weapons.Length;
        private bool Owned => Weapon ? Profile.Owns(Arsenal.Weapons[shown].Id) : Profile.OwnsFinish(Finish);
        private int Price => Weapon ? Arsenal.Weapons[shown].Price : Arsenal.Finishes[Finish].Price;
        private int Level => Weapon ? Arsenal.Weapons[shown].Level : 0;

        private void Press()
        {
            if (Owned)
            {
                if (Weapon) { Menu.OpenLoadout(); return; }
                Profile.finish = Finish;
                SoundStage.Cue(UiCue.Equip);
                Keep();
            }
            else if (!asking) asking = true; // The second press pays.
            else if (Weapon ? Profile.Buy(Arsenal.Weapons[shown].Id) : Profile.BuyFinish(Finish))
            {
                asking = false;
                SoundStage.Cue(UiCue.Buy);
                Keep();
            }
            Refresh();
        }

        private void Refresh()
        {
            credits.text = Profile.credits.ToString("N0") + " CREDITS";
            for (int i = 0; i < weapons.Length; i++)
            {
                var weapon = Arsenal.Weapons[i];
                weapons[i].SetSelected(shown == i);
                Tag(weapons[i], Profile.Owns(weapon.Id), false, weapon.Price, weapon.Level);
            }
            for (int i = 0; i < finishes.Length; i++)
            {
                finishes[i].SetSelected(Finish == i);
                Tag(finishes[i], Profile.OwnsFinish(i), Profile.finish == i, Arsenal.Finishes[i].Price, 0);
            }
            title.text = Weapon ? Arsenal.Weapons[shown].Name : Arsenal.Finishes[Finish].Name;
            description.text = Weapon ? Arsenal.Weapons[shown].Description : "A new colour for your armour and all of your weapons.";
            bool worn = !Weapon && Profile.finish == Finish;
            bool locked = !Owned && Profile.Level < Level, poor = !Owned && Profile.credits < Price;
            buy.interactable = !worn && !locked && !poor;
            buyLabel.text = worn ? "IN USE" : Owned ? (Weapon ? "OPEN LOADOUT" : "USE THIS FINISH")
                : locked ? $"REACH LEVEL {Level}" : poor ? $"{Price - Profile.credits:N0} CREDITS SHORT"
                : asking ? $"CONFIRM: {Price:N0} CREDITS" : $"BUY FOR {Price:N0}";
        }

        private static void Tag(SelectableCard card, bool owned, bool used, int price, int level)
        {
            bool locked = !owned && Profile.Level < level;
            card.Detail(used ? "IN USE" : owned ? "OWNED" : locked ? "LEVEL " + level : price.ToString("N0"), used ? UiPalette.Teal : owned || locked ? UiPalette.Muted : UiPalette.Amber);
        }
    }
}
