using ARCombatArena.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ARCombatArena.EditorTools
{
    /// <summary>Building blocks shared by every generated screen.</summary>
    internal static class UiFactory
    {
        // iPhone 14 Pro Max landscape (2796 x 1290) at two-thirds scale.
        public static readonly Vector2 Reference = new Vector2(1864, 860);

        public static RectTransform Canvas(string name, int order, Transform parent = null)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return (RectTransform)go.transform;
        }

        public static void EventSystem()
        {
            var module = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        public static RectTransform Rect(string name, Transform parent, float x0, float y0, float x1, float y1, float inset = 0)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = Vector2.one * inset;
            rect.offsetMax = Vector2.one * -inset;
            return rect;
        }

        public static RectTransform Safe(Transform canvas)
        {
            var area = Rect("SafeArea", canvas, 0, 0, 1, 1);
            area.gameObject.AddComponent<SafeAreaFitter>();
            return Rect("Content", area, 0, 0, 1, 1, 32);
        }

        public static Image Image(RectTransform rect, Sprite sprite, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, float x0, float y0, float x1, float y1,
            string value, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left, bool bold = false, float spacing = 0)
        {
            var text = Rect(name, parent, x0, y0, x1, y1).gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * 0.7f;
            text.fontSizeMax = size;
            text.color = color;
            text.alignment = align;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.characterSpacing = spacing;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>A picture that always fills the screen without being stretched.</summary>
        public static Image Art(Transform parent, Sprite sprite)
        {
            var image = Image(Rect("Art", parent, 0, 0, 1, 1), sprite, Color.white);
            var fit = image.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;
            return image;
        }

        public static void Backdrop(Transform canvas)
        {
            Art(canvas, MenuArt.Import("Backdrop", Vector4.zero, false, true));
            var shade = UiPalette.Void; shade.a = 0.8f;
            Image(Rect("Shade", canvas, 0, 0, 1, 1), null, shade);
        }

        public static Button Button(string name, Transform parent, float x0, float y0, float x1, float y1, string label, bool primary, float size = 30)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var glass = UiPalette.Panel; glass.a = 0.78f;
            var fill = Image(rect, MenuArt.Slant, primary ? UiPalette.Blue : glass);
            fill.raycastTarget = true;
            if (primary)
            {
                // Cyan runs into electric blue, and a highlight passes over it.
                var window = Image(Rect("Shine", rect, 0, 0, 1, 1), MenuArt.Slant, Color.white);
                window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                Image(Rect("Gradient", window.transform, 0, 0, 1, 1), MenuArt.Fade, UiPalette.Cyan);
                var sheen = Rect("Sheen", window.transform, -0.4f, 0, -0.1f, 1);
                Image(sheen, MenuArt.Sheen, new Color(1, 1, 1, 0.55f));
                sheen.gameObject.AddComponent<UiSheen>();
            }
            var line = primary ? new Color(0.75f, 0.97f, 1f, 0.9f) : new Color(UiPalette.Cyan.r, UiPalette.Cyan.g, UiPalette.Cyan.b, 0.5f);
            Image(Rect("Outline", rect, 0, 0, 1, 1), MenuArt.SlantLine, line);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            rect.gameObject.AddComponent<UiPress>();
            Text("Label", rect, 0.1f, 0, 0.9f, 1, label, size, UiPalette.Text, TextAlignmentOptions.Center, true, 6);
            return button;
        }

        /// <summary>An icon with a name, for the bar at the bottom of the main menu.</summary>
        public static Button NavItem(string name, Transform parent, float x0, float x1, Sprite icon, string label, bool available)
        {
            var rect = Rect(name, parent, x0, 0, x1, 1);
            var fill = Image(rect, null, new Color(0.18f, 0.9f, 1f, 1f));
            fill.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            var colours = button.colors;
            colours.normalColor = colours.selectedColor = colours.disabledColor = new Color(1, 1, 1, 0);
            colours.highlightedColor = new Color(1, 1, 1, 0.1f);
            colours.pressedColor = new Color(1, 1, 1, 0.25f);
            button.colors = colours;
            button.interactable = available;
            rect.gameObject.AddComponent<UiPress>();
            var strength = available ? 1f : 0.5f;
            var art = Image(Rect("Icon", rect, 0, 0.5f, 0, 0.5f), icon, new Color(UiPalette.Cyan.r, UiPalette.Cyan.g, UiPalette.Cyan.b, strength));
            art.rectTransform.sizeDelta = new Vector2(46, 46);
            art.rectTransform.anchoredPosition = new Vector2(46, 0);
            var title = Text("Label", rect, 0, available ? 0.2f : 0.42f, 1, available ? 0.8f : 0.8f, label, 23, new Color(1, 1, 1, available ? 1f : 0.62f), TextAlignmentOptions.Left, true, 3);
            title.margin = new Vector4(82, 0, 4, 0);
            if (!available)
            {
                var later = Text("Later", rect, 0, 0.16f, 1, 0.42f, "COMING LATER", 15, UiPalette.Muted, TextAlignmentOptions.Left, false, 3);
                later.margin = new Vector4(82, 0, 4, 0);
            }
            return button;
        }

        public static Slider Slider(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            Image(rect, null, Color.clear).raycastTarget = true; // Easy to hit with a thumb.
            var track = Rect("Track", rect, 0, 0.5f, 1, 0.5f);
            track.sizeDelta = new Vector2(0, 8);
            Image(track, null, UiPalette.Line);
            var area = Rect("FillArea", rect, 0, 0.5f, 1, 0.5f);
            area.sizeDelta = new Vector2(0, 8);
            var fill = Rect("Fill", area, 0, 0, 1, 1);
            Image(fill, null, UiPalette.Cyan);
            var handles = Rect("Handles", rect, 0, 0.5f, 1, 0.5f);
            var handle = Rect("Handle", handles, 0, 0.5f, 0, 0.5f);
            handle.sizeDelta = new Vector2(54, 44);
            var knob = Image(handle, MenuArt.Slant, UiPalette.Text);
            knob.raycastTarget = true;
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            return slider;
        }

        public static Toggle Toggle(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var box = Image(rect, MenuArt.Slant, UiPalette.Line);
            box.raycastTarget = true;
            var on = Image(Rect("On", rect, 0.44f, 0.1f, 0.98f, 0.9f), MenuArt.Slant, UiPalette.Cyan);
            var toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = on;
            return toggle;
        }

        public static TMP_InputField Input(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var fill = Image(rect, UiSprites.Panel, UiPalette.Void);
            fill.raycastTarget = true;
            Image(Rect("Outline", rect, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Cyan);
            var area = Rect("TextArea", rect, 0.05f, 0.1f, 0.95f, 0.9f);
            area.gameObject.AddComponent<RectMask2D>();
            var text = Text("Text", area, 0, 0, 1, 1, "", 32, UiPalette.Text, TextAlignmentOptions.Left, true, 2);
            text.enableAutoSizing = false; // The caret needs a fixed size.
            text.richText = false;
            var input = rect.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = fill;
            input.textViewport = area;
            input.textComponent = text;
            input.richText = false;
            input.caretColor = UiPalette.Cyan;
            input.customCaretColor = true;
            return input;
        }

        public static SelectableCard Card(string name, Transform parent, float x0, float y0, float x1, float y1, float titleSize, Sprite art = null, Sprite icon = null)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var fill = Image(rect, UiSprites.Panel, UiPalette.Panel);
            fill.raycastTarget = true;
            if (art != null)
            {
                var window = Image(Rect("Picture", rect, 0, 0, 1, 1), UiSprites.Panel, Color.white);
                window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                Art(window.transform, art);
                // Dark at the bottom, behind the words.
                var dark = UiPalette.Void; dark.a = 0.95f;
                Image(Rect("Shade", window.transform, 0, 0, 1, 0.72f), MenuArt.Rise, dark);
            }
            if (icon != null)
            {
                var sign = Image(Rect("Icon", rect, 0, 1, 0, 1), icon, UiPalette.Cyan);
                sign.name = "Icon";
                sign.rectTransform.sizeDelta = new Vector2(50, 50);
                sign.rectTransform.anchoredPosition = new Vector2(58, -52);
            }
            var outline = Image(Rect("Outline", rect, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            var accent = Image(Rect("Accent", rect, 0, 0, 0, 0), null, UiPalette.Orange);
            accent.rectTransform.sizeDelta = new Vector2(56, 5);
            accent.rectTransform.anchoredPosition = new Vector2(52, 24);
            var title = Text("Title", rect, 0, art != null ? 0.34f : 0.36f, 1, 0.92f, name, titleSize, UiPalette.Text, TextAlignmentOptions.BottomLeft, true, 2);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = titleSize * 0.7f;
            title.fontSizeMax = titleSize;
            title.margin = new Vector4(24, 0, 16, 0);
            var caption = Text("Caption", rect, 0, 0.12f, 1, art != null ? 0.32f : 0.34f, "", 20, UiPalette.Muted, TextAlignmentOptions.TopLeft);
            caption.margin = new Vector4(24, 0, 16, 0);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            var card = rect.gameObject.AddComponent<SelectableCard>();
            Wire(card, ("button", button), ("fill", fill), ("outline", outline), ("accent", accent), ("title", title), ("caption", caption));
            return card;
        }

        public static void Entrance(RectTransform rect, Vector2 from, float delay)
        {
            rect.gameObject.AddComponent<CanvasGroup>();
            rect.gameObject.AddComponent<UiEntrance>().Configure(from, delay);
        }

        /// <summary>Assigns private serialized references and fails loudly on a wrong field name.</summary>
        public static void Wire(Object target, params (string field, Object value)[] references)
        {
            var serialized = new SerializedObject(target);
            foreach (var (field, value) in references)
            {
                var property = serialized.FindProperty(field) ?? throw new System.InvalidOperationException($"{target.GetType().Name}.{field} does not exist");
                property.objectReferenceValue = value;
                if (property.objectReferenceValue == null) throw new System.InvalidOperationException($"{target.GetType().Name}.{field} could not be assigned");
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void WireArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field) ?? throw new System.InvalidOperationException($"{target.GetType().Name}.{field} does not exist");
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
