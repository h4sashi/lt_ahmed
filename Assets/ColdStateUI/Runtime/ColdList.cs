using UnityEngine;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>A plain scrolling column for cards. It only scrolls when the cards do not fit.</summary>
    public static class ColdList
    {
        public static RectTransform Build(Transform parent, string name, float x, float y, float w, float h, out ScrollRect scroll)
        {
            var area = ColdUI.Rect(parent, name, x, y, w, h); ColdUI.Shape(area, ColdShape.Kind.Box, 0, Color.clear).raycastTarget = true;
            area.gameObject.AddComponent<RectMask2D>();
            scroll = area.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 45; scroll.viewport = area;
            var content = ColdUI.Rect(area, "Cards", 0, 0, w, h); scroll.content = content; return content;
        }
        /// <summary>Sets how tall the cards are together, and keeps the current place where it still exists.</summary>
        public static void Fit(ScrollRect scroll, float height)
        {
            float shown = scroll.viewport.rect.height, room = Mathf.Max(0, height - shown); var content = scroll.content;
            content.sizeDelta = new Vector2(content.sizeDelta.x, Mathf.Max(shown, height));
            content.anchoredPosition = new Vector2(0, Mathf.Clamp(content.anchoredPosition.y, 0, room)); scroll.vertical = room > .5f;
        }
        /// <summary>Scrolls just far enough to show a card.</summary>
        public static void Reveal(ScrollRect scroll, float top, float height)
        {
            float shown = scroll.viewport.rect.height, at = scroll.content.anchoredPosition.y, room = Mathf.Max(0, scroll.content.rect.height - shown);
            if (top < at) at = top; else if (top + height > at + shown) at = top + height - shown;
            scroll.StopMovement(); scroll.content.anchoredPosition = new Vector2(0, Mathf.Clamp(at, 0, room));
        }
        public static void Clear(Transform content)
        {
            for (int i = content.childCount - 1; i >= 0; i--) { var item = content.GetChild(i).gameObject; item.SetActive(false); item.transform.SetParent(null, false); Object.Destroy(item); }
        }
    }
}
