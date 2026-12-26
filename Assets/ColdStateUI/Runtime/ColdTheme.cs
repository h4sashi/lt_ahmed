using TMPro;
using UnityEngine;

namespace SleepySailor.ColdStateUI
{
    /// <summary>One place for the colours, sizes and placement every Cold State screen shares.</summary>
    public static class ColdTheme
    {
        public static readonly Vector2 Reference = new Vector2(1688, 780);
        public static readonly Color Yellow = Hex("#FFD21A"), Text = Hex("#F5F0E4"), Muted = Hex("#B9B3A6"),
            Ink = Hex("#161512"), Alert = Hex("#FF5A3C"), Panel = new Color32(16, 15, 14, 204), PanelOn = new Color32(66, 60, 56, 240),
            Quiet = new Color32(22, 21, 18, 189);
        public const float Slant = 24, MinTouch = 88;

        public static Color Hex(string value) => ColorUtility.TryParseHtmlString(value, out var color) ? color : Color.magenta;

        /// <summary>A side tab: a quiet plate when open, plain muted text when not.</summary>
        public static void PaintTab(ColdShape plate, TMP_Text label, bool open)
        {
            if (plate != null) plate.color = open ? new Color(Text.r, Text.g, Text.b, .14f) : Color.clear;
            if (label != null) label.color = open ? Text : Muted;
        }

        /// <summary>One of a row of choices: yellow when chosen.</summary>
        public static void PaintChoice(ColdShape plate, TMP_Text label, bool chosen)
        {
            if (plate != null) plate.color = chosen ? Yellow : new Color(Text.r, Text.g, Text.b, .1f);
            if (label != null) label.color = chosen ? Ink : Text;
        }

        public static void PaintButton(ColdShape plate, TMP_Text label, bool main)
        {
            if (plate != null) plate.color = main ? Yellow : Quiet;
            if (label != null) label.color = main ? Ink : Text;
        }

        /// <summary>Places a rect from the spec's numbers: x and y from the top left of its parent.</summary>
        public static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static void Style(TMP_Text label, float size, Color color, bool italic, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            label.fontSize = size; label.enableAutoSizing = false; label.color = color; label.raycastTarget = false;
            // The real italic is drawn slanted already; only an upright font needs the slant added.
            label.fontStyle = italic && (label.font == null || !label.font.name.Contains("Italic")) ? FontStyles.Italic : FontStyles.Normal; label.alignment = align;
        }
    }
}
