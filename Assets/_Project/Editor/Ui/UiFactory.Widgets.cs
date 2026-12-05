using ProjectNexus.Audio;
using ProjectNexus.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.EditorTools
{
    /// <summary>The widget library: every interface element of the generated scenes comes from here.</summary>
    public static partial class UiFactory
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/UI";
        private const float GlowSpread = 16f;

        private static UiTheme _theme;

        public static UiTheme Theme
        {
            get
            {
                if (_theme == null)
                    _theme = UiThemeBuilder.Build();
                return _theme;
            }
        }

        /// <summary>The audio service of the scene being built: widgets play the shared click through it.</summary>
        public static AudioService Audio { get; set; }

        private static UiSprites S => Theme.sprites;
        private static UiColors C => Theme.colors;

        /// <summary>A stretched child with its own canvas, so frequent changes do not rebuild the rest.</summary>
        public static RectTransform Layer(Transform parent, string name)
        {
            var rect = Stretch(parent, name);
            rect.gameObject.AddComponent<Canvas>();
            return rect;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var image = Rect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            Paint(image, sprite, color);
            return image;
        }

        /// <summary>An image covering its parent; a positive <paramref name="expand"/> bleeds outside it.</summary>
        public static Image Fill(Transform parent, string name, Sprite sprite, Color color, float expand = 0f)
        {
            var rect = Stretch(parent, name);
            rect.offsetMin = Vector2.one * -expand;
            rect.offsetMax = Vector2.one * expand;
            var image = rect.gameObject.AddComponent<Image>();
            Paint(image, sprite, color);
            return image;
        }

        private static void Paint(Image image, Sprite sprite, Color color)
        {
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero)
                image.type = UnityEngine.UI.Image.Type.Sliced;
        }

        /// <summary>The holographic panel: glow, translucent body and thin outline with cut corners.</summary>
        public static RectTransform HoloPanel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color? accent = null)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var line = accent ?? Theme.Line;
            Fill(rect, "Glow", S.panelGlow, UiTheme.WithAlpha(line, Theme.glowAlpha), GlowSpread);
            Fill(rect, "Fill", S.panelFill, Theme.PanelFill);
            Fill(rect, "Line", S.panelLine, line);
            return rect;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string content, UiTextStyle style, Vector2 anchor,
            Vector2 position, Vector2 size, TextAlignmentOptions alignment = TextAlignmentOptions.Center, Color? color = null)
        {
            var text = Rect(parent, name, anchor, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Theme.Font(style);
            text.fontSize = Theme.Size(style);
            text.text = content;
            text.alignment = alignment;
            text.color = color ?? C.text;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            if (style == UiTextStyle.Hero || style == UiTextStyle.Title || style == UiTextStyle.Caption)
                text.characterSpacing = 6f;
            return text;
        }

        public static Image Separator(Transform parent, Vector2 anchor, Vector2 position, float width, Color? color = null) =>
            Image(parent, "Separator", S.white, color ?? Theme.Line, anchor, position, new Vector2(width, 1.5f));

        public static Image Icon(Transform parent, string name, Sprite sprite, Color color, Vector2 anchor, Vector2 position, float size)
        {
            var image = Image(parent, name, sprite, color, anchor, position, new Vector2(size, size));
            image.preserveAspect = true;
            return image;
        }

        /// <summary>A screen heading in the special display face with a rule underneath.</summary>
        public static TextMeshProUGUI Header(Transform parent, string title, Vector2 anchor, Vector2 position, float width,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, UiTextStyle style = UiTextStyle.Title)
        {
            var height = Theme.Size(style) * 1.4f;
            var text = Label(parent, "Title", title, style, anchor, position, new Vector2(width, height), alignment, C.cyan);
            Separator(parent, anchor, position + new Vector2(0f, anchor.y >= 1f ? -height : -height * 0.55f), width);
            return text;
        }

        public static Button Button(Transform parent, string name, string label, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var button = rect.gameObject.AddComponent<Button>();
            var fx = Surface(button, rect, true);
            var text = Label(rect, "Label", label, UiTextStyle.Button, Center, Vector2.zero, size);
            text.characterSpacing = 4f;
            AssetUtil.Set(fx, "_label", text);
            return button;
        }

        /// <summary>A large selectable surface for rich content such as an upgrade choice.</summary>
        public static Button Card(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var button = rect.gameObject.AddComponent<Button>();
            // Taking an upgrade has its own sound.
            Surface(button, rect, false);
            return button;
        }

        /// <summary>Adds the shared glow, body, outline, focus marker and state machine to a selectable.</summary>
        private static UiSelectableFx Surface(Selectable selectable, RectTransform rect, bool clickSound)
        {
            var glow = Fill(rect, "Glow", S.panelGlow, Color.clear, GlowSpread);
            var fill = Fill(rect, "Fill", S.chipFill, Theme.PanelFill);
            fill.raycastTarget = true;
            var line = Fill(rect, "Line", S.chipLine, Theme.Line);
            var marker = Image(rect, "Marker", S.diamond, C.cyan, new Vector2(0f, 0.5f), new Vector2(-Theme.spacing.l, 0f), new Vector2(14f, 14f));
            marker.enabled = false;
            selectable.targetGraphic = fill;
            selectable.transition = Selectable.Transition.None;
            var fx = rect.gameObject.AddComponent<UiSelectableFx>();
            AssetUtil.Set(fx, "_theme", Theme);
            AssetUtil.Set(fx, "_glow", glow);
            AssetUtil.Set(fx, "_fill", fill);
            AssetUtil.Set(fx, "_line", line);
            AssetUtil.Set(fx, "_marker", marker);
            AssetUtil.Set(fx, "_audio", Audio);
            AssetUtil.Set(fx, "_clickSound", clickSound);
            return fx;
        }

        public static Slider Slider(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var slider = rect.gameObject.AddComponent<Slider>();
            Surface(slider, rect, false);
            var inset = Theme.spacing.m;
            var area = Stretch(rect, "FillArea");
            area.offsetMin = new Vector2(inset, size.y * 0.5f - 4f);
            area.offsetMax = new Vector2(-inset, -size.y * 0.5f + 4f);
            Fill(area, "Track", S.white, Theme.Track);
            var fill = Stretch(area, "Fill").gameObject.AddComponent<Image>();
            Paint(fill, S.white, C.cyan);
            var handleArea = Stretch(rect, "HandleArea");
            handleArea.offsetMin = new Vector2(inset, 8f);
            handleArea.offsetMax = new Vector2(-inset, -8f);
            var handle = Stretch(handleArea, "Handle").gameObject.AddComponent<Image>();
            Paint(handle, S.white, C.text);
            handle.rectTransform.sizeDelta = new Vector2(8f, 0f);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            return slider;
        }

        public static Toggle Toggle(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var toggle = rect.gameObject.AddComponent<Toggle>();
            Surface(toggle, rect, true);
            var box = Image(rect, "Box", S.chipLine, Theme.Line, Center, new Vector2(-size.x * 0.22f, 0f), new Vector2(26f, 26f));
            toggle.graphic = Image(box.transform, "Mark", S.diamond, C.cyan, Center, Vector2.zero, new Vector2(18f, 18f));
            var state = Label(rect, "State", "OFF", UiTextStyle.Data, Center, new Vector2(size.x * 0.14f, 0f), new Vector2(size.x * 0.4f, size.y));
            var words = rect.gameObject.AddComponent<UiToggleLabel>();
            AssetUtil.Set(words, "_label", state);
            return toggle;
        }

        public static UiSelector Selector(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = Rect(parent, name, anchor, position, size);
            var selector = rect.gameObject.AddComponent<UiSelector>();
            Surface(selector, rect, true);
            var value = Label(rect, "Value", "", UiTextStyle.Data, Center, Vector2.zero, new Vector2(size.x - size.y * 2f, size.y));
            AssetUtil.Set(selector, "_value", value);
            AssetUtil.Set(selector, "_previous", Arrow(rect, "Previous", "<", new Vector2(0f, 0.5f), size.y));
            AssetUtil.Set(selector, "_next", Arrow(rect, "Next", ">", new Vector2(1f, 0.5f), size.y));
            return selector;
        }

        private static Button Arrow(Transform parent, string name, string glyph, Vector2 anchor, float size)
        {
            var rect = Rect(parent, name, anchor, Vector2.zero, new Vector2(size, size));
            var hit = rect.gameObject.AddComponent<Image>();
            Paint(hit, S.white, Color.clear);
            hit.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Label(rect, "Glyph", glyph, UiTextStyle.Button, Center, Vector2.zero, new Vector2(size, size), color: C.cyan);
            return button;
        }

        public static UiSegmentedBar SegmentedBar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size,
            int segments, Color color, float slant = 7f)
        {
            var bar = Rect(parent, name, anchor, position, size).gameObject.AddComponent<UiSegmentedBar>();
            bar.color = color;
            bar.raycastTarget = false;
            AssetUtil.Set(bar, "_segments", segments);
            AssetUtil.Set(bar, "_slant", slant);
            AssetUtil.Set(bar, "_empty", Theme.Track);
            AssetUtil.Set(bar, "_trail", UiTheme.WithAlpha(C.text, 0.75f));
            return bar;
        }

        /// <summary>A continuous bar. Returns the fill image, driven through <c>fillAmount</c>.</summary>
        public static Image ProgressBar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var track = Image(parent, name, S.white, Theme.Track, anchor, position, size);
            var fill = Fill(track.transform, "Fill", S.white, color, -1f);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            return fill;
        }

        /// <summary>A label on the left and its value on the right, closed by a faint rule. Returns the value.</summary>
        public static TextMeshProUGUI DataRow(Transform parent, string name, string label, Vector2 anchor, Vector2 position, float width)
        {
            var row = Rect(parent, name, anchor, position, new Vector2(width, 40f));
            Label(row, "Label", label, UiTextStyle.Data, Center, Vector2.zero, new Vector2(width, 40f), TextAlignmentOptions.MidlineLeft, C.textDim);
            var value = Label(row, "Value", "", UiTextStyle.Heading, Center, Vector2.zero, new Vector2(width, 40f), TextAlignmentOptions.MidlineRight);
            Separator(row, new Vector2(0.5f, 0f), Vector2.zero, width, UiTheme.WithAlpha(C.cyan, 0.18f));
            return value;
        }

        /// <summary>The visor frame: four corner brackets and the rails between them, identical on every screen.</summary>
        public static void Visor(Transform parent)
        {
            var frame = Stretch(parent, "Visor");
            var inset = Theme.spacing.frameInset;
            for (var i = 0; i < 4; i++)
            {
                var corner = new Vector2(i % 2, i / 2);
                var bracket = Image(frame, $"Corner_{i}", S.corner, Theme.Line, corner, Vector2.zero, new Vector2(130f, 130f));
                var rect = bracket.rectTransform;
                rect.pivot = Center;
                rect.anchoredPosition = new Vector2(corner.x < 0.5f ? 1f : -1f, corner.y < 0.5f ? 1f : -1f) * (65f + inset);
                rect.localScale = new Vector3(corner.x < 0.5f ? 1f : -1f, corner.y > 0.5f ? 1f : -1f, 1f);
            }

            var faint = UiTheme.WithAlpha(C.cyan, 0.22f);
            Rail(frame, "Rail_Top", new Vector2(0.17f, 1f), new Vector2(0.31f, 1f), -inset - 4f, faint);
            Rail(frame, "Rail_TopRight", new Vector2(0.69f, 1f), new Vector2(0.83f, 1f), -inset - 4f, faint);
            Rail(frame, "Rail_Bottom", new Vector2(0.22f, 0f), new Vector2(0.78f, 0f), inset + 4f, faint);
        }

        private static void Rail(Transform parent, string name, Vector2 from, Vector2 to, float offset, Color color)
        {
            var image = Image(parent, name, S.white, color, from, Vector2.zero, Vector2.zero);
            var rect = image.rectTransform;
            rect.anchorMin = from;
            rect.anchorMax = to;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, offset);
            rect.sizeDelta = new Vector2(0f, 1.5f);
        }

        /// <summary>The shared background of menus and modal screens: shade, drifting grid, glows and scan line.</summary>
        public static RectTransform Backdrop(Transform parent, bool opaque)
        {
            var root = Stretch(parent, "Backdrop");
            var shade = Fill(root, "Shade", S.white, opaque ? C.background : Theme.Shade);
            // A modal screen swallows clicks aimed at what lies behind it.
            shade.raycastTarget = true;
            var strength = opaque ? 1f : 0.5f;
            Image(root, "GlowLeft", S.softGlow, UiTheme.WithAlpha(C.electric, 0.2f * strength), new Vector2(0f, 0f), new Vector2(-400f, -400f), new Vector2(1500f, 1100f));
            Image(root, "GlowRight", S.softGlow, UiTheme.WithAlpha(C.magenta, 0.15f * strength), new Vector2(1f, 1f), new Vector2(400f, 400f), new Vector2(1400f, 1100f));
            var grid = Stretch(root, "Grid").gameObject.AddComponent<RawImage>();
            grid.texture = S.grid.texture;
            grid.color = UiTheme.WithAlpha(C.cyan, 0.05f * strength);
            grid.raycastTarget = false;
            var scan = Image(root, "Scan", S.white, UiTheme.WithAlpha(C.cyan, 0.1f * strength), Center, Vector2.zero, new Vector2(4000f, 2f));
            var ambient = root.gameObject.AddComponent<UiAmbient>();
            AssetUtil.Set(ambient, "_grid", grid);
            AssetUtil.Set(ambient, "_scan", scan.rectTransform);
            return root;
        }

        /// <summary>Makes a panel fade and slide in whenever it is shown.</summary>
        public static void Intro(RectTransform panel, Vector2 direction)
        {
            var intro = panel.gameObject.AddComponent<UiPanelIntro>();
            AssetUtil.Set(intro, "_theme", Theme);
            AssetUtil.Set(intro, "_direction", direction);
        }

        public static UiGlitch Glitch(GameObject host, Graphic target)
        {
            var glitch = host.AddComponent<UiGlitch>();
            AssetUtil.Set(glitch, "_theme", Theme);
            AssetUtil.Set(glitch, "_target", target);
            return glitch;
        }

        public static void FocusKeeper(GameObject screen, Selectable fallback)
        {
            var keeper = screen.AddComponent<UiFocusKeeper>();
            AssetUtil.Set(keeper, "_fallback", fallback);
        }

        /// <summary>Saves a built hierarchy as a prefab and keeps the scene object connected to it.</summary>
        public static void SavePrefab(GameObject root, string name)
        {
            AssetUtil.EnsureFolder(PrefabFolder);
            PrefabUtility.SaveAsPrefabAssetAndConnect(root, $"{PrefabFolder}/{name}.prefab", InteractionMode.AutomatedAction);
        }
    }
}
