using ARCombatArena.Core;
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

        /// <summary>The game's own typeface, for headings, labels and numbers. Sentences use the plain one.</summary>
        public static TMP_FontAsset Display { get; private set; }

        private const string FontPath = "Assets/ARCombatArena/Art/Fonts/ArenaDisplay";

        /// <summary>Turns the typeface into a font atlas. The atlas is kept until the typeface is newer.</summary>
        public static void LoadFont()
        {
            Display = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath + " SDF.asset");
            if (Display != null && System.IO.File.GetLastWriteTime(FontPath + " SDF.asset") >= System.IO.File.GetLastWriteTime(FontPath + ".ttf")) return;
            AssetDatabase.DeleteAsset(FontPath + " SDF.asset");
            var source = AssetDatabase.LoadAssetAtPath<Font>(FontPath + ".ttf");
            Display = TMP_FontAsset.CreateFontAsset(source, 80, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false);
            string signs = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?-_+=/\\%()[]'\"#*&<>\u00b7\u2022\u2013\u2019\u00d7\u00a0";
            if (!Display.TryAddCharacters(signs, out string missing)) throw new System.InvalidOperationException("The typeface lacks: " + missing);
            Display.atlasPopulationMode = AtlasPopulationMode.Static;
            Display.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            AssetDatabase.CreateAsset(Display, FontPath + " SDF.asset");
            Display.material.name = "ArenaDisplay Material";
            Display.atlasTexture.name = "ArenaDisplay Atlas";
            AssetDatabase.AddObjectToAsset(Display.material, Display);
            AssetDatabase.AddObjectToAsset(Display.atlasTexture, Display);
            AssetDatabase.SaveAssets();
        }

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
            if (bold) text.font = Display;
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
            var shade = UiPalette.Void; shade.a = 0.84f;
            Image(Rect("Shade", canvas, 0, 0, 1, 1), null, shade);
        }

        /// <summary>The primary button is solid teal with dark words; there is at most one on a screen. All others are quiet.</summary>
        public static Button Button(string name, Transform parent, float x0, float y0, float x1, float y1, string label, bool primary, float size = 26, UiCue cue = UiCue.Click)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var fill = Image(rect, UiSprites.Panel, primary ? UiPalette.Teal : UiPalette.Fade(UiPalette.Line, 0.82f));
            fill.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.colors = Tints();
            Accent(rect, primary ? UiPalette.Text : UiPalette.Teal);
            rect.gameObject.AddComponent<UiPress>().Configure(cue);
            Text("Label", rect, 0.06f, 0, 0.94f, 1, label, size, primary ? UiPalette.Void : UiPalette.Text, TextAlignmentOptions.Center, true, 3);
            return button;
        }

        private static ColorBlock Tints()
        {
            var colours = ColorBlock.defaultColorBlock;
            colours.normalColor = colours.selectedColor = new Color(0.94f, 0.94f, 0.94f);
            colours.highlightedColor = Color.white;
            colours.pressedColor = new Color(0.78f, 0.78f, 0.78f);
            colours.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.45f);
            colours.fadeDuration = 0.12f;
            return colours;
        }

        // UiPress lets it grow along the left edge while the pointer is over the button.
        private static void Accent(RectTransform rect, Color colour)
        {
            var bar = Rect("Accent", rect, 0, 0.5f, 0, 0.5f);
            bar.pivot = new Vector2(0, 0.5f);
            bar.sizeDelta = new Vector2(6, 0);
            bar.anchoredPosition = Vector2.zero;
            Image(bar, null, colour);
        }

        public static Button IconButton(string name, Transform parent, float x0, float y0, float x1, float y1, Sprite icon, UiCue cue = UiCue.Click)
        {
            var button = Button(name, parent, x0, y0, x1, y1, "", false, 26, cue);
            var art = Image(Rect("Icon", button.transform, 0.5f, 0.5f, 0.5f, 0.5f), icon, UiPalette.Text);
            art.rectTransform.sizeDelta = new Vector2(34, 34);
            return button;
        }

        /// <summary>An icon with a name, for the bar at the bottom of the main menu. All of them have the same width and alignment.</summary>
        public static Button NavItem(string name, Transform parent, float x0, float x1, Sprite icon, string label)
        {
            var rect = Rect(name, parent, x0, 0, x1, 1);
            var fill = Image(rect, null, UiPalette.PanelActive);
            fill.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            var colours = Tints();
            colours.normalColor = colours.selectedColor = new Color(1, 1, 1, 0);
            colours.highlightedColor = new Color(1, 1, 1, 0.75f);
            colours.pressedColor = Color.white;
            button.colors = colours;
            Accent(rect, UiPalette.Teal);
            rect.gameObject.AddComponent<UiPress>();
            var art = Image(Rect("Icon", rect, 0.5f, 0.66f, 0.5f, 0.66f), icon, UiPalette.Text);
            art.rectTransform.sizeDelta = new Vector2(40, 40);
            Text("Label", rect, 0.02f, 0.08f, 0.98f, 0.4f, label, 20, UiPalette.Muted, TextAlignmentOptions.Center, true, 2);
            return button;
        }

        /// <summary>A surface for other controls: midnight, with a thin gunmetal edge.</summary>
        public static RectTransform Surface(string name, Transform parent, float x0, float y0, float x1, float y1, float alpha = 0.94f)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            Image(rect, UiSprites.Panel, UiPalette.Fade(UiPalette.Panel, alpha));
            Image(Rect("Outline", rect, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            return rect;
        }

        public static Image Rule(Transform parent, float x0, float x1, float y, Color colour, float thick = 2)
        {
            var line = Rect("Rule", parent, x0, y, x1, y);
            line.sizeDelta = new Vector2(0, thick);
            return Image(line, null, colour);
        }

        /// <returns>The moving part; its right anchor is the value.</returns>
        public static RectTransform Meter(string name, Transform parent, float x0, float y, float x1, float thick, Color colour)
        {
            var track = Rect(name, parent, x0, y, x1, y);
            track.sizeDelta = new Vector2(0, thick);
            Image(track, null, UiPalette.Line);
            var fill = Rect("Fill", track, 0, 0, 0.5f, 1);
            Image(fill, null, colour);
            return fill;
        }

        public static Slider Slider(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            Image(rect, null, Color.clear).raycastTarget = true; // Easy to hit with a thumb.
            var track = Rect("Track", rect, 0, 0.5f, 1, 0.5f);
            track.sizeDelta = new Vector2(0, 6);
            Image(track, null, UiPalette.Line);
            var area = Rect("FillArea", rect, 0, 0.5f, 1, 0.5f);
            area.sizeDelta = new Vector2(0, 6);
            var fill = Rect("Fill", area, 0, 0, 1, 1);
            Image(fill, null, UiPalette.Teal);
            var handles = Rect("Handles", rect, 0, 0.5f, 1, 0.5f);
            var handle = Rect("Handle", handles, 0, 0.5f, 0, 0.5f);
            handle.sizeDelta = new Vector2(18, 34);
            var knob = Image(handle, null, UiPalette.Text);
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
            var box = Image(rect, null, UiPalette.Line);
            box.raycastTarget = true;
            var on = Image(Rect("On", rect, 0.5f, 0.12f, 0.96f, 0.88f), null, UiPalette.Teal);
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
            Image(Rect("Outline", rect, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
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
            input.caretColor = UiPalette.Teal;
            input.customCaretColor = true;
            return input;
        }

        public static UiStepper Stepper(string name, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var back = Button("Previous", rect, 0, 0, 0.16f, 1, "<", false, 24);
            var next = Button("Next", rect, 0.84f, 0, 1, 1, ">", false, 24);
            var label = Text("Value", rect, 0.17f, 0, 0.83f, 1, "", 22, UiPalette.Text, TextAlignmentOptions.Center, true, 1);
            var stepper = rect.gameObject.AddComponent<UiStepper>();
            Wire(stepper, ("previous", back), ("next", next), ("label", label));
            return stepper;
        }

        public enum CardStyle { Picture, Tile, Line }

        /// <summary>Picture: a large card with a view of the place. Tile: a drawing above its name. Line: a row in a list.</summary>
        public static SelectableCard Card(string name, Transform parent, float x0, float y0, float x1, float y1, float titleSize, CardStyle style, Sprite icon, Sprite art = null)
        {
            var rect = Rect(name, parent, x0, y0, x1, y1);
            var fill = Image(rect, UiSprites.Panel, UiPalette.Panel);
            fill.raycastTarget = true;
            if (art != null)
            {
                var window = Image(Rect("Picture", rect, 0, 0, 1, 1, 2), UiSprites.Panel, Color.white);
                window.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                Art(window.transform, art);
                Image(Rect("Shade", window.transform, 0, 0, 1, 0.62f), MenuArt.Rise, UiPalette.Fade(UiPalette.Void, 0.96f)); // Behind the words.
            }
            bool line = style == CardStyle.Line;
            var sign = Image(style == CardStyle.Tile ? Rect("Icon", rect, 0.08f, 0.46f, 0.92f, 0.92f) : Rect("Icon", rect, 0, 0.5f, 0, 0.5f), icon, icon != null ? UiPalette.Text : Color.clear);
            sign.preserveAspect = true;
            if (line) { sign.rectTransform.sizeDelta = new Vector2(38, 38); sign.rectTransform.anchoredPosition = new Vector2(46, 0); }
            else if (style == CardStyle.Picture) sign.enabled = false;
            var outline = Image(Rect("Outline", rect, 0, 0, 1, 1), UiSprites.Outline, UiPalette.Line);
            var mark = Rect("Mark", rect, 0, 0.5f, 0, 0.5f);
            mark.pivot = new Vector2(0, 0.5f);
            mark.sizeDelta = new Vector2(6, 0);
            mark.anchoredPosition = Vector2.zero;
            Image(mark, null, UiPalette.Teal);

            float left = line ? 84 : 22;
            var title = Text("Title", rect, 0, line ? 0.46f : style == CardStyle.Tile ? 0.24f : 0.2f, line ? 0.72f : 1, line ? 0.9f : style == CardStyle.Tile ? 0.44f : 0.42f, name, titleSize, UiPalette.Text, TextAlignmentOptions.BottomLeft, true, 2);
            title.margin = new Vector4(left, 0, 8, 0);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            var caption = Text("Caption", rect, 0, line ? 0.12f : 0.06f, line ? 0.78f : style == CardStyle.Tile ? 0.6f : 1, line ? 0.44f : style == CardStyle.Tile ? 0.24f : 0.2f, "", line || style == CardStyle.Picture ? 19 : 17, UiPalette.Muted, TextAlignmentOptions.Left);
            caption.margin = new Vector4(left, 0, 8, 0);
            var state = style == CardStyle.Picture ? Text("State", rect, 0.5f, 0.84f, 1, 0.96f, "", 18, UiPalette.Teal, TextAlignmentOptions.Right, true, 2)
                : line ? Text("State", rect, 0.6f, 0.1f, 1, 0.9f, "", 17, UiPalette.Muted, TextAlignmentOptions.Right, true, 1)
                : Text("State", rect, 0.5f, 0.06f, 1, 0.24f, "", 17, UiPalette.Muted, TextAlignmentOptions.Right, true, 1);
            state.margin = new Vector4(0, 0, 18, 0);
            var progress = Meter("Progress", rect, 0, 0, 1, 4, UiPalette.Teal);
            progress.parent.gameObject.SetActive(false);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.colors = Tints();
            rect.gameObject.AddComponent<UiPress>();
            var card = rect.gameObject.AddComponent<SelectableCard>();
            Wire(card, ("button", button), ("fill", fill), ("outline", outline), ("mark", mark), ("icon", sign), ("title", title), ("caption", caption), ("state", state), ("progress", progress));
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
