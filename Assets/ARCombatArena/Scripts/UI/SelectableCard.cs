using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>One choice in a list or a grid: a battlefield, a mode, a weapon, an achievement.</summary>
    public sealed class SelectableCard : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image fill;
        [SerializeField] private Image outline;
        [SerializeField] private RectTransform mark;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text caption;
        [SerializeField] private TMP_Text state;
        [SerializeField] private RectTransform progress;

        private float chosen;
        private bool selected;

        public Button Button => button;
        public bool Selected => selected;
        public string Title => title.text;
        public string State => state.text;

        public void Bind(string titleText, string captionText, bool available, Action onClick)
        {
            title.text = titleText;
            caption.text = captionText;
            button.interactable = available;
            title.color = available ? UiPalette.Text : UiPalette.Muted;
            button.onClick.RemoveListener(Click);
            clicked = onClick;
            button.onClick.AddListener(Click);
        }

        public void Retitle(string titleText, string captionText) { title.text = titleText; caption.text = captionText; }

        private Action clicked;
        private void Click() => clicked?.Invoke();

        /// <param name="share">Progress from 0 to 1; below zero hides the bar.</param>
        public void Detail(string text, Color colour, float share = -1f)
        {
            state.text = text;
            state.color = colour;
            progress.parent.gameObject.SetActive(share >= 0f);
            progress.anchorMax = new Vector2(Mathf.Clamp01(share), 1f);
            progress.GetComponent<Image>().color = colour;
        }

        public void SetIcon(Sprite sprite, Color colour) { icon.sprite = sprite; icon.color = colour; }

        public void SetSelected(bool value)
        {
            selected = value;
            if (!isActiveAndEnabled) { chosen = value ? 1f : 0f; Apply(); }
        }

        private void OnEnable() { chosen = selected ? 1f : 0f; Apply(); }

        private void Update()
        {
            float target = selected ? 1f : 0f;
            if (Mathf.Approximately(chosen, target)) return;
            chosen = Mathf.MoveTowards(chosen, target, Time.unscaledDeltaTime * 6f);
            Apply();
        }

        private void Apply()
        {
            float eased = chosen * chosen * (3f - 2f * chosen);
            fill.color = Color.Lerp(UiPalette.Panel, UiPalette.PanelActive, eased);
            outline.color = Color.Lerp(UiPalette.Line, UiPalette.Teal, eased);
            mark.anchorMin = new Vector2(0f, 0.5f - eased * 0.5f);
            mark.anchorMax = new Vector2(0f, 0.5f + eased * 0.5f);
        }
    }
}
