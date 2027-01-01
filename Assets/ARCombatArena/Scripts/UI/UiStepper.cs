using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ARCombatArena.UI
{
    /// <summary>Chooses one of several named values with a button on each side.</summary>
    public sealed class UiStepper : MonoBehaviour
    {
        [SerializeField] private Button previous;
        [SerializeField] private Button next;
        [SerializeField] private TMP_Text label;

        private string[] options = Array.Empty<string>();
        private Action<int> changed;

        public int Index { get; private set; }
        public Button Next => next;
        public Button Previous => previous;
        public string Value => label.text;

        private void Awake()
        {
            previous.onClick.AddListener(() => Step(-1));
            next.onClick.AddListener(() => Step(1));
        }

        public void Bind(string[] names, int index, Action<int> onChanged)
        {
            options = names;
            changed = onChanged;
            Show(index);
        }

        private void Step(int by)
        {
            int index = Mathf.Clamp(Index + by, 0, options.Length - 1);
            if (index == Index) return;
            Show(index);
            changed(index);
        }

        private void Show(int index)
        {
            Index = Mathf.Clamp(index, 0, options.Length - 1);
            label.text = options[Index];
            previous.interactable = Index > 0;
            next.interactable = Index < options.Length - 1;
        }
    }
}
