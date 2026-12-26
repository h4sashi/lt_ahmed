using TMPro;
using UnityEngine;

namespace SleepySailor.ColdStateUI
{
    /// <summary>Keeps the coin just left of a right-aligned balance, however long the number is.</summary>
    public sealed class ColdBeside : MonoBehaviour
    {
        public TMP_Text label;
        public float gap = 12;
        string shown;
        void OnEnable() => shown = null;
        void LateUpdate() => Fit();
        public void Fit()
        {
            if (label == null || label.text == shown) return;
            shown = label.text; var rect = (RectTransform)transform; var beside = label.rectTransform;
            float right = beside.anchoredPosition.x + beside.sizeDelta.x * (1 - beside.pivot.x);
            rect.anchorMin = rect.anchorMax = new Vector2(beside.anchorMin.x, rect.anchorMin.y);
            rect.anchoredPosition = new Vector2(right - Mathf.Min(label.preferredWidth, beside.sizeDelta.x) - gap - rect.sizeDelta.x * (1 - rect.pivot.x), rect.anchoredPosition.y);
        }
    }
}
