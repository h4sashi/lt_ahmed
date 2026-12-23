using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The hold button shown while a failed takedown can still be saved. It only reports
// whether it is held; PlayerScript times it in real seconds.
public sealed class TakedownHoldPrompt : MonoBehaviour
{
    sealed class Pad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        int pointer = int.MinValue;
        public bool Pressed => pointer != int.MinValue;
        public void OnPointerDown(PointerEventData data) { if (!Pressed) pointer = data.pointerId; }
        public void OnPointerUp(PointerEventData data) { if (data.pointerId == pointer) pointer = int.MinValue; }
        void OnDisable() => pointer = int.MinValue;
        void OnApplicationFocus(bool focus) { if (!focus) pointer = int.MinValue; }
    }

    static readonly Color Gold = new Color(1f, 0.79f, 0.22f), Danger = new Color(1f, 0.32f, 0.22f);
    const float Size = 230f;
    Pad pad;
    Image ring, timer;
    RectTransform button;
    CanvasGroup group;

    // Space gives keyboard players the same hold.
    public bool Held => isActiveAndEnabled && (pad.Pressed || Input.GetKey(KeyCode.Space));
    public RectTransform Button => button;
    public float Progress => ring.fillAmount;

    public static TakedownHoldPrompt Create(SecondaryTakedowns settings)
    {
        var root = new GameObject("Takedown Hold Prompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f;
        var prompt = root.AddComponent<TakedownHoldPrompt>();
        prompt.Build(settings);
        return prompt;
    }

    void Build(SecondaryTakedowns settings)
    {
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        // Stay clear of notches: the button sits under the right thumb, inside the safe area.
        var safe = Rect("Safe Area", transform, Vector2.zero, Vector2.zero);
        Rect area = Screen.safeArea;
        safe.anchorMin = new Vector2(area.xMin / Mathf.Max(1, Screen.width), area.yMin / Mathf.Max(1, Screen.height));
        safe.anchorMax = new Vector2(area.xMax / Mathf.Max(1, Screen.width), area.yMax / Mathf.Max(1, Screen.height));
        safe.offsetMin = safe.offsetMax = Vector2.zero;

        button = Rect("Hold Button", safe, new Vector2(-300f, 300f), Vector2.one * Size);
        button.anchorMin = button.anchorMax = new Vector2(1f, 0f);
        Image plate = button.gameObject.AddComponent<Image>();
        plate.sprite = settings.buttonPlate;
        plate.preserveAspect = true;
        plate.color = settings.buttonPlate != null ? Color.white : new Color(0.05f, 0.05f, 0.06f, 0.85f);
        pad = button.gameObject.AddComponent<Pad>();
        timer = Ring("Time Left", settings.buttonRing, Size + 46f);
        timer.color = new Color(1f, 1f, 1f, 0.5f);
        ring = Ring("Hold Progress", settings.buttonRing, Size + 14f);
        ring.color = Gold;
        ring.fillAmount = 0f;
        Label("HOLD", button, settings.font, Vector2.zero, 54f, Color.white);
        Label("BREAK THROUGH", button, settings.font, new Vector2(0f, Size * 0.5f + 52f), 34f, Gold);
    }

    public void Show(float progress, float timeLeft)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        ring.fillAmount = Mathf.Clamp01(progress);
        timer.fillAmount = Mathf.Clamp01(timeLeft);
        timer.color = Color.Lerp(Danger, new Color(1f, 1f, 1f, 0.55f), Mathf.Clamp01(timeLeft * 2f));
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 8f);
        float pulse = Held ? 0.93f : 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 10f);
        button.localScale = Vector3.Lerp(button.localScale, Vector3.one * pulse, 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime));
    }

    public void Hide() { if (gameObject.activeSelf) gameObject.SetActive(false); }

    Image Ring(string name, Sprite sprite, float size)
    {
        var image = Rect(name, button, Vector2.zero, Vector2.one * size).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.enabled = sprite != null;
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Radial360;
        image.fillOrigin = (int)Image.Origin360.Top;
        return image;
    }

    static void Label(string text, Transform parent, TMP_FontAsset font, Vector2 position, float size, Color color)
    {
        var label = Rect(text, parent, position, new Vector2(420f, size * 1.5f)).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
}
