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

        public static void Backdrop(Transform canvas)
        {
            Image(Rect("Void", canvas, 0, 0, 1, 1), null, UiPalette.Void);
            Color blue = UiPalette.Blue; blue.a = 0.30f;
            Image(Rect("GlowBlue", canvas, -0.35f, -0.5f, 0.6f, 1.2f), UiSprites.Glow, blue);
            Color cyan = UiPalette.Cyan; cyan.a = 0.13f;
            Image(Rect("GlowCyan", canvas, 0.45f, 0.1f, 1.3f, 1.6f), UiSprites.Glow, cyan);
            var grid = Rect("Grid", canvas, 0, 0, 1, 1).gameObject.AddComponent<RawImage>();
            grid.texture = UiSprites.Grid;
            Color line = UiPalette.Cyan; line.a = 0.10f;
            grid.color = line;
            grid.raycastTarget = false;
            grid.gameObject.AddComponent<BackdropDrift>();
        }

        public static Button Button(string name, Transform parent, float x0, float y0, float x1, float y1, string label, bool primary)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var fill = Image(rect, UiSprites.Panel, primary ? UiPalette.Cyan : UiPalette.Panel);
            fill.raycastTarget = true;
            if (!primary) Image(Rect("Outline", rect, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Cyan);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            Text("Label", rect, 0.06f, 0, 0.94f, 1, label, 30, primary ? UiPalette.Void : UiPalette.Cyan, TextAlignmentOptions.Center, true, 6);
            return button;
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

        public static SelectableCard Card(string name, Transform parent, float x0, float y0, float x1, float y1, float titleSize)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var fill = Image(rect, UiSprites.Panel, UiPalette.Panel);
            fill.raycastTarget = true;
            var outline = Image(Rect("Outline", rect, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            var accent = Image(Rect("Accent", rect, 0, 0, 0, 0), null, UiPalette.Orange);
            accent.rectTransform.sizeDelta = new Vector2(56, 5);
            accent.rectTransform.anchoredPosition = new Vector2(52, 24);
            var title = Text("Title", rect, 0, 0.42f, 1, 0.92f, name, titleSize, UiPalette.Text, TextAlignmentOptions.BottomLeft, true, 2);
            title.margin = new Vector4(24, 0, 16, 0);
            var caption = Text("Caption", rect, 0, 0.16f, 1, 0.40f, "", 20, UiPalette.Muted, TextAlignmentOptions.TopLeft);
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
