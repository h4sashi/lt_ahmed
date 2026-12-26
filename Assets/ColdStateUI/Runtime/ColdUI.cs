using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>Makes the shared controls from the spec's numbers. Works in the Editor builders and at runtime.</summary>
    public static class ColdUI
    {
        public static ColdKit Kit => ColdKit.Get;

        public static RectTransform Fill(Transform parent, string name)
        {
            var rect = Bare(parent, name); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }
        /// <summary>The page the controls sit on. See <see cref="ColdFrame"/>.</summary>
        public static RectTransform Frame(Transform parent, bool screenSafeArea)
        {
            var rect = Bare(parent, "Frame"); rect.sizeDelta = ColdTheme.Reference;
            var fit = rect.gameObject.AddComponent<ColdFrame>(); fit.useScreenSafeArea = screenSafeArea; fit.Fit(); return rect;
        }
        static RectTransform Bare(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false); return rect;
        }
        /// <summary>x and y from the top left of the parent. Directly on a page, left and right items hold on to their own edge.</summary>
        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = Bare(parent, name); ColdTheme.Place(rect, x, y, w, h);
            if (parent.GetComponent<ColdFrame>() == null) return rect;
            float middle = (x + w * .5f) / ColdTheme.Reference.x, edge = middle < .42f ? 0 : middle > .58f ? 1 : .5f;
            rect.anchorMin = rect.anchorMax = new Vector2(edge, 1); rect.anchoredPosition = new Vector2(x - edge * ColdTheme.Reference.x, -y);
            return rect;
        }
        public static ColdShape Shape(RectTransform rect, ColdShape.Kind kind, float inset, Color color)
        {
            var shape = rect.gameObject.AddComponent<ColdShape>(); shape.Set(kind, inset); shape.color = color; shape.raycastTarget = false; return shape;
        }
        public static ColdShape Plate(Transform parent, string name, float x, float y, float w, float h, Color color) =>
            Shape(Rect(parent, name, x, y, w, h), ColdShape.Kind.CutCorner, 24, color);
        public static ColdShape Bar(Transform parent, float x, float y, float w, Color color) =>
            Shape(Rect(parent, "Bar", x, y, w, 8), ColdShape.Kind.Slant, 5, color);
        public static ColdArt Art(Transform parent, string name, Texture texture, float x, float y, float w, float h, bool whole = false)
        {
            var art = Rect(parent, name, x, y, w, h).gameObject.AddComponent<ColdArt>(); art.raycastTarget = false;
            art.Shape(ColdShape.Kind.Box, 0, whole); art.Set(texture); return art;
        }
        /// <summary>Text in the space it may use. Longer live text shrinks, never below the smallest readable size.</summary>
        public static TMP_Text Text(Transform parent, string name, string value, float x, float y, float w, float h, float size, int weight, Color color,
            bool italic = false, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, bool wrap = false)
        {
            var label = Rect(parent, name, x, y - 3, w, h + 6).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Kit != null ? Kit.Font(weight, italic) : TMP_Settings.defaultFontAsset; label.text = value;
            ColdTheme.Style(label, size, color, italic, align);
            label.enableAutoSizing = true; label.fontSizeMax = size; label.fontSizeMin = Mathf.Min(size, Mathf.Max(24, size * .6f));
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Ellipsis; return label;
        }
        public static Button Control(Graphic target, Action click)
        {
            target.raycastTarget = true;
            var button = target.gameObject.AddComponent<Button>(); button.targetGraphic = target; Dim(button);
            if (click != null) button.onClick.AddListener(() => click()); return button;
        }
        public static void Dim(Selectable control)
        {
            var colors = control.colors; colors.normalColor = colors.highlightedColor = Color.white; colors.selectedColor = new Color(.93f, .93f, .93f, 1);
            colors.pressedColor = new Color(.78f, .78f, .78f, 1); colors.disabledColor = new Color(1, 1, 1, .5f); colors.fadeDuration = .08f; control.colors = colors;
        }
        /// <summary>A slanted button: yellow for the screen's one main action, quiet for the rest.</summary>
        public static Button Button(Transform parent, string label, float x, float y, float w, float h, float size, bool main, Action click = null, bool centred = false)
        {
            var plate = Shape(Rect(parent, label, x, y, w, h), ColdShape.Kind.Slant, 24, main ? ColdTheme.Yellow : ColdTheme.Quiet);
            Text(plate.transform, "Label", label, 44, 0, w - 88, h, size, main ? 800 : 700, main ? ColdTheme.Ink : ColdTheme.Text, true,
                centred ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineLeft);
            return Control(plate, click);
        }
        /// <summary>An icon with a full-size touch area and no plate.</summary>
        public static Button Icon(Transform parent, string name, Texture icon, float x, float y, Action click = null, float size = 88, float iconSize = 42)
        {
            var hit = Shape(Rect(parent, name, x, y, size, size), ColdShape.Kind.Box, 0, Color.clear);
            var art = Art(hit.transform, "Icon", icon, (size - iconSize) * .5f, (size - iconSize) * .5f, iconSize, iconSize, true);
            var button = Control(hit, click); button.targetGraphic = art; return button;
        }
        /// <summary>A plain text link with an arrow at its end.</summary>
        public static Button Link(Transform parent, string label, float x, float y, float w, Action click = null)
        {
            var hit = Shape(Rect(parent, label, x, y, w, 88), ColdShape.Kind.Box, 0, Color.clear);
            var text = Text(hit.transform, "Label", label, 12, 0, w - 60, 88, 30, 600, ColdTheme.Text);
            Art(hit.transform, "Arrow", Kit?.right, w - 40, 30, 28, 28, true);
            var button = Control(hit, click); button.targetGraphic = text; return button;
        }
        /// <summary>A thin track with a slanted handle, in a full-height touch area.</summary>
        public static Slider Slider(Transform parent, string name, float x, float y, float w, float h, Color filled)
        {
            var root = Rect(parent, name, x, y, w, h); Shape(root, ColdShape.Kind.Box, 0, Color.clear).raycastTarget = true;
            var track = Fill(root, "Track"); Thin(track); Shape(track, ColdShape.Kind.Box, 0, new Color(ColdTheme.Text.r, ColdTheme.Text.g, ColdTheme.Text.b, .24f));
            var area = Fill(root, "Fill Area"); Thin(area); var fill = Fill(area, "Fill"); Shape(fill, ColdShape.Kind.Box, 0, filled);
            var handle = Fill(Fill(root, "Handle Area"), "Handle"); handle.sizeDelta = new Vector2(22, -48);
            var slider = root.gameObject.AddComponent<Slider>(); slider.fillRect = fill; slider.handleRect = handle;
            slider.targetGraphic = Shape(handle, ColdShape.Kind.Slant, 8, ColdTheme.Text); Dim(slider); return slider;
        }
        static void Thin(RectTransform rect) { rect.anchorMin = new Vector2(0, .5f); rect.anchorMax = new Vector2(1, .5f); rect.sizeDelta = new Vector2(0, 6); }
        /// <summary>Repaints the screen's main button. It is yellow only while it can be pressed.</summary>
        public static void Main(Button button, string label, bool ready)
        {
            var text = button.transform.Find("Label").GetComponent<TMP_Text>(); if (text.text != label) text.text = label;
            button.interactable = ready; ColdTheme.PaintButton((ColdShape)button.targetGraphic, text, ready);
            var colors = button.colors; colors.disabledColor = Color.white; button.colors = colors; // A quiet plate already reads as "nothing to do".
        }
        public sealed class Row { public Button button; public ColdShape plate; public ColdArt art, tick; public TMP_Text title, detail; }
        /// <summary>A card with a picture, a name and one line under it.</summary>
        public static Row Card(Transform parent, string title, string detail, Texture picture, float x, float y, float w, float h, bool chosen, Action click = null, bool whole = false)
        {
            var plate = Plate(parent, title, x, y, w, h, chosen ? ColdTheme.PanelOn : ColdTheme.Panel);
            var row = new Row { plate = plate };
            row.art = Art(plate.transform, "Picture", picture, 8, 0, 104, h, whole);
            row.title = Text(plate.transform, "Name", title, 124, h * .5f - 36, w - 180, 38, 32, 700, ColdTheme.Text);
            row.detail = Text(plate.transform, "Detail", detail, 124, h * .5f + 2, w - 180, 34, 28, 500, ColdTheme.Muted);
            row.tick = Art(plate.transform, "Tick", Kit?.tick, w - 42, h * .5f - 14, 28, 28, true); row.tick.enabled = chosen;
            row.button = Control(plate, click); return row;
        }
        /// <summary>A small tile along the bottom left: a picture beside a name, with a yellow line when chosen.</summary>
        public static Row Tile(Transform parent, string title, Texture picture, float x, float y, bool chosen, Action click = null, bool whole = false)
        {
            var plate = Plate(parent, title, x, y, 206, 104, Color.white); var row = new Row { plate = plate };
            row.art = Art(plate.transform, "Picture", picture, 4, 6, 76, 92, whole);
            row.title = Text(plate.transform, "Name", title, 86, 12, 112, 80, 28, 700, ColdTheme.Text, true, TextAlignmentOptions.MidlineLeft, true);
            row.detail = null; row.tick = null;
            Shape(Rect(plate.transform, "Line", 0, 98, 80, 6), ColdShape.Kind.Box, 0, ColdTheme.Yellow);
            row.button = Control(plate, click); Paint(row, chosen); return row;
        }
        public static void Paint(Row row, bool chosen)
        {
            row.plate.color = chosen ? ColdTheme.PanelOn : ColdTheme.Panel;
            if (row.tick != null) row.tick.enabled = chosen;
            var line = row.plate.transform.Find("Line"); if (line == null) return;
            line.gameObject.SetActive(chosen); row.title.color = chosen ? ColdTheme.Text : ColdTheme.Muted;
        }
        public static string Sentence(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "";
            value = value.Trim().ToLowerInvariant(); return char.ToUpperInvariant(value[0]) + value.Substring(1);
        }
        public static string Title(string value) => string.IsNullOrWhiteSpace(value) ? "" :
            System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.Trim().ToLowerInvariant()).Replace(" Ddt", " DDT").Replace(" Ko", " KO").Replace("'S", "'s");
    }
}
