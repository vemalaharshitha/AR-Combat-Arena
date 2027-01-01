using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    public sealed class SelectableCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image fill;
        [SerializeField] private Image outline;
        [SerializeField] private Image accent;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text caption;

        public Button Button => button;

        public void Bind(string titleText, string captionText, bool available, Action onClick)
        {
            title.text = titleText;
            caption.text = captionText;
            button.interactable = available;
            title.color = available ? UiPalette.Text : UiPalette.Muted;
            caption.color = Color.Lerp(UiPalette.Muted, UiPalette.Text, 0.35f);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => onClick());
            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            fill.color = selected ? UiPalette.PanelActive : UiPalette.Panel;
            outline.color = selected ? UiPalette.Cyan : UiPalette.Line;
            accent.enabled = selected;
        }
    }
}
