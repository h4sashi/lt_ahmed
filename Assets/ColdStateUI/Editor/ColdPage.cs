using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Item = SleepySailor.ColdStateUI.EditorTools.ColdScreenBuilder.Item;

namespace SleepySailor.ColdStateUI.EditorTools
{
    /// <summary>Builds part of a measured screen from layout.json so a real view can be wired to it.</summary>
    internal sealed class ColdPage
    {
        internal enum Side { Auto, Left, Centre }
        readonly List<(Item item, RectTransform rect)> made = new List<(Item, RectTransform)>();
        static ColdScreenBuilder.File_ layout;

        internal static void Prepare()
        {
            layout = JsonUtility.FromJson<ColdScreenBuilder.File_>(File.ReadAllText(ColdScreenBuilder.Root + "/layout.json"));
            ColdScreenBuilder.ImportSprites();
        }

        /// <summary>Adds elements first to last (as numbered in layout.json). The parent must be a frame or fill one.</summary>
        internal static ColdPage Add(string screen, Transform parent, Side side = Side.Auto, int first = 0, int last = int.MaxValue)
        {
            if (layout == null) Prepare();
            var source = layout.screens.FirstOrDefault(entry => entry.id == screen) ?? throw new InvalidOperationException("layout.json has no screen " + screen);
            var page = new ColdPage(); var rects = new RectTransform[source.items.Length];
            for (int i = first; i < source.items.Length && i <= last; i++)
            {
                Item item = source.items[i];
                bool nested = item.parent >= first && item.parent < i;
                var rect = ColdScreenBuilder.Make(item, nested ? rects[item.parent] : parent, nested ? source.items[item.parent] : null);
                rects[i] = rect; page.made.Add((item, rect));
                if (!nested) Anchor(rect, item, side);
                if (item.kind == "slider") DressSlider(rect);
                // The measured heights are rounded; a hair more keeps TextMeshPro from reporting an overflow.
                if (item.kind == "text") { rect.sizeDelta += new Vector2(0, 6); rect.anchoredPosition += new Vector2(0, 3); }
            }
            foreach (var (item, rect) in page.made)
            {
                if (item.kind != "button") continue;
                var label = rect.GetComponentInChildren<TMP_Text>(true); if (label != null) label.name = "Label";
                var button = rect.GetComponent<Button>();
                // A button with no plate has nothing to dim, so its text or icon dims instead.
                if (item.fillAlpha <= 0) button.targetGraphic = rect.GetComponentsInChildren<Graphic>(true).FirstOrDefault(g => g.transform != rect) ?? button.targetGraphic;
                Dim(button);
            }
            return page;
        }

        static void Anchor(RectTransform rect, Item item, Side side)
        {
            float middle = (item.x + item.w * .5f) / ColdTheme.Reference.x;
            float edge = side == Side.Left ? 0 : side == Side.Centre ? .5f : middle < .42f ? 0 : middle > .58f ? 1 : .5f;
            rect.anchorMin = rect.anchorMax = new Vector2(edge, 1);
            rect.anchoredPosition = new Vector2(item.x - edge * ColdTheme.Reference.x, -item.y);
        }

        internal static void Dim(Selectable control)
        {
            var colors = control.colors;
            colors.normalColor = colors.highlightedColor = Color.white; colors.selectedColor = new Color(.93f, .93f, .93f, 1);
            colors.pressedColor = new Color(.78f, .78f, .78f, 1); colors.disabledColor = new Color(1, 1, 1, .4f); colors.fadeDuration = .08f;
            control.colors = colors;
        }

        internal RectTransform Rect(string name, string kind) =>
            made.Where(entry => entry.item.name == name && entry.item.kind == kind).Select(entry => entry.rect).FirstOrDefault()
            ?? throw new InvalidOperationException("layout.json has no " + kind + " named " + name);
        internal TMP_Text Text(string name) => Rect(name, "text").GetComponent<TMP_Text>();
        internal ColdShape Shape(string name) => Rect(name, "shape").GetComponent<ColdShape>();
        internal Slider Slider(string name) => Rect(name, "slider").GetComponent<Slider>();
        internal Button Button(string name, UnityAction action = null)
        {
            var button = Rect(name, "button").GetComponent<Button>();
            if (action != null) UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }
        internal static TMP_Text Label(Button button) => button.transform.Find("Label").GetComponent<TMP_Text>();
        internal static ColdShape Plate(Button button) => button.GetComponent<ColdShape>();

        /// <summary>Lets live text be longer than the sample: it grows to this width, then shrinks to fit.</summary>
        internal static TMP_Text Room(TMP_Text label, float width, float height = 0, float smallest = 26)
        {
            var rect = label.rectTransform;
            float right = label.alignment == TextAlignmentOptions.MidlineRight ? rect.sizeDelta.x - width : 0;
            rect.anchoredPosition += new Vector2(right, 0);
            rect.sizeDelta = new Vector2(width, height > 0 ? height : rect.sizeDelta.y);
            label.enableAutoSizing = true; label.fontSizeMax = label.fontSize; label.fontSizeMin = Mathf.Min(smallest, label.fontSize);
            label.textWrappingMode = height > 0 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        internal static RectTransform Fill(Transform parent, string name)
        {
            var rect = ColdScreenBuilder.Child(parent, name);
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static RectTransform Frame(Transform parent, float minWidth = 1360, bool screenSafeArea = true)
        {
            var frame = ColdScreenBuilder.Child(parent, "Frame"); frame.sizeDelta = ColdTheme.Reference;
            var fit = frame.gameObject.AddComponent<ColdFrame>(); fit.minWidth = minWidth; fit.useScreenSafeArea = screenSafeArea; fit.Fit();
            return frame;
        }

        internal static ColdShape Shade(Transform parent, string name, Color color, bool blocksInput)
        {
            var shape = Fill(parent, name).gameObject.AddComponent<ColdShape>();
            shape.Set(ColdShape.Kind.Box, 0); shape.color = color; shape.raycastTarget = blocksInput; return shape;
        }

        internal static RawImage Still(Transform parent, string file)
        {
            var image = Fill(parent, "Still").gameObject.AddComponent<RawImage>(); image.raycastTarget = false;
            image.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(ColdScreenBuilder.Root + "/Stills/" + file)
                ?? throw new InvalidOperationException("Missing still " + file);
            image.gameObject.AddComponent<ColdCover>(); return image;
        }

        internal static TMP_Text NewText(Transform parent, string name, string text, float x, float y, float w, float h, float size, int weight, Color color)
        {
            var rect = ColdScreenBuilder.Child(parent, name); ColdTheme.Place(rect, x, y, w, h);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font = ColdScreenBuilder.FontFor(weight);
            label.text = text; ColdTheme.Style(label, size, color, false); return label;
        }

        static void DressSlider(RectTransform rect)
        {
            var hit = rect.gameObject.AddComponent<ColdShape>(); hit.Set(ColdShape.Kind.Box, 0); hit.color = Color.clear;
            Bar(Fill(rect, "Track"), new Color(ColdTheme.Text.r, ColdTheme.Text.g, ColdTheme.Text.b, .24f));
            // Slider stretches its fill to the parent's full height, so the parent is the thin part.
            var fillArea = Fill(rect, "Fill Area"); fillArea.anchorMin = new Vector2(0, .5f); fillArea.anchorMax = new Vector2(1, .5f); fillArea.sizeDelta = new Vector2(0, 8);
            var fill = Fill(fillArea, "Fill"); var paint = fill.gameObject.AddComponent<ColdShape>(); paint.Set(ColdShape.Kind.Box, 0); paint.color = ColdTheme.Yellow; paint.raycastTarget = false;
            var handleArea = Fill(rect, "Handle Area"); var handle = Fill(handleArea, "Handle");
            var shape = handle.gameObject.AddComponent<ColdShape>(); shape.Set(ColdShape.Kind.Slant, 8); shape.color = ColdTheme.Text; shape.raycastTarget = false;
            handle.sizeDelta = new Vector2(26, -48);
            var slider = rect.GetComponent<Slider>(); slider.fillRect = fill; slider.handleRect = handle; slider.targetGraphic = shape; Dim(slider);
        }

        static void Bar(RectTransform rect, Color color)
        {
            rect.anchorMin = new Vector2(0, .5f); rect.anchorMax = new Vector2(1, .5f); rect.sizeDelta = new Vector2(0, 8);
            var shape = rect.gameObject.AddComponent<ColdShape>(); shape.Set(ColdShape.Kind.Box, 0); shape.color = color; shape.raycastTarget = false;
        }

        internal static void Link(Selectable item, Selectable up, Selectable down, Selectable left = null, Selectable right = null) =>
            item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down, selectOnLeft = left, selectOnRight = right };
    }
}
