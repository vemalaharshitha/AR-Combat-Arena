using ARCombatArena.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>The player's two weapons: look at each one in 3D, compare the real numbers, and equip it.</summary>
    public sealed class LoadoutPage : MenuPage
    {
        [SerializeField] private SelectableCard[] slots;
        [SerializeField] private SelectableCard[] weapons;
        [SerializeField] private Sprite[] pictures;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [Tooltip("Damage, rate of fire, magazine and reload.")]
        [SerializeField] private RectTransform[] bars;
        [SerializeField] private TMP_Text[] values;
        [SerializeField] private Button equip;
        [SerializeField] private TMP_Text equipLabel;

        private int slot, shown;

        public SelectableCard[] Slots => slots;
        public SelectableCard[] Weapons => weapons;
        public Button Equip => equip;

        protected override void Prepare()
        {
            for (int i = 0; i < slots.Length; i++) { int index = i; slots[i].Bind("", "", true, () => ChooseSlot(index)); }
            for (int i = 0; i < weapons.Length; i++)
            {
                int index = i;
                weapons[i].Bind(Arsenal.Weapons[i].Name, Arsenal.Weapons[i].Class, true, () => Show(index));
                weapons[i].SetIcon(pictures[i], Color.white);
            }
            equip.onClick.AddListener(Use);
        }

        public override void Opened() => ChooseSlot(0);

        private void ChooseSlot(int index)
        {
            slot = index;
            Show((int)(index == 0 ? Profile.primary : Profile.secondary));
        }

        private void Show(int weapon)
        {
            shown = weapon;
            Menu.Stage.ShowWeapon(weapon, Profile.finish);
            Refresh();
        }

        private void Use()
        {
            var id = Arsenal.Weapons[shown].Id;
            if (!Profile.Owns(id)) { Menu.OpenShop(shown); return; }
            if (!Profile.Equip(id, slot == 0)) return;
            SoundStage.Cue(UiCue.Equip);
            Keep();
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var held = Arsenal.Find(i == 0 ? Profile.primary : Profile.secondary);
                slots[i].Retitle(held.Name, i == 0 ? "PRIMARY" : "SECONDARY");
                slots[i].SetIcon(pictures[(int)held.Id], Color.white);
                slots[i].SetSelected(i == slot);
            }
            for (int i = 0; i < weapons.Length; i++)
            {
                var id = Arsenal.Weapons[i].Id;
                bool used = id == Profile.primary || id == Profile.secondary;
                weapons[i].SetSelected(i == shown);
                weapons[i].Detail(used ? "EQUIPPED" : Profile.Owns(id) ? "OWNED" : "IN SHOP", used ? UiPalette.Teal : UiPalette.Muted);
            }
            var weapon = Arsenal.Weapons[shown];
            var s = weapon.Settings;
            title.text = weapon.Name;
            description.text = weapon.Description;
            int pellets = Mathf.Max(1, s.pellets);
            Bar(0, s.damage * pellets / 110f, pellets > 1 ? $"{s.damage:0} x {pellets}" : s.damage.ToString("0"));
            Bar(1, 60f / s.fireInterval / 460f, (60f / s.fireInterval).ToString("0") + " / MIN");
            Bar(2, s.magazine / 30f, $"{s.magazine} + {s.reserve}");
            Bar(3, 0.9f / s.reloadSeconds, s.reloadSeconds.ToString("0.0") + " S");
            bool owned = Profile.Owns(weapon.Id), here = weapon.Id == (slot == 0 ? Profile.primary : Profile.secondary);
            equip.interactable = !here;
            equipLabel.text = !owned ? "VIEW IN SHOP" : here ? "EQUIPPED" : slot == 0 ? "EQUIP AS PRIMARY" : "EQUIP AS SECONDARY";
        }

        private void Bar(int index, float share, string value)
        {
            bars[index].anchorMax = new Vector2(Mathf.Clamp01(share), 1f);
            values[index].text = value;
        }
    }
}
