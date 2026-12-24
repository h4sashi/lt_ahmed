using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// The hold button shown while a failed takedown can still be saved. It only reports
// whether it is held and which move was chosen; PlayerScript times it in real seconds.
public sealed class TakedownHoldPrompt : MonoBehaviour
{
    sealed class Pad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        int pointer = int.MinValue;
        public bool Pressed => pointer != int.MinValue;
        // How far the thumb has pushed, in button units. Pressing an icon counts as pushing to it.
        public Vector2 Push { get; private set; }
        Vector2 origin;
        public void OnPointerDown(PointerEventData data)
        {
            if (Pressed) return;
            pointer = data.pointerId;
            Vector2 at = Local(data);
            origin = at.magnitude > Size * 0.6f ? Vector2.zero : at;
            Push = at - origin;
        }
        public void OnDrag(PointerEventData data) { if (data.pointerId == pointer) Push = Local(data) - origin; }
        Vector2 Local(PointerEventData data) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out Vector2 at) ? at : Vector2.zero;
        public void OnPointerUp(PointerEventData data) { if (data.pointerId == pointer) pointer = int.MinValue; }
        void OnDisable() => pointer = int.MinValue;
        void OnApplicationFocus(bool focus) { if (!focus) pointer = int.MinValue; }
    }

    static readonly Color Gold = new Color(1f, 0.79f, 0.22f), Danger = new Color(1f, 0.32f, 0.22f);
    const float Size = 230f, OptionSize = 132f, OptionDistance = 212f, PushDistance = 45f;

    sealed class Option { public SecondaryTakedowns.Move move; public Vector2 way; public RectTransform rect; public Image plate, icon; public TMP_Text name; }
    readonly List<Option> options = new List<Option>();
    // The move the player is pushing toward, kept until they push elsewhere or let go. Null leaves it to chance.
    public SecondaryTakedowns.Move Choice { get; private set; }
    public int OptionCount => options.Count;
    public RectTransform OptionRect(int index) => options[index].rect;
    public SecondaryTakedowns.Move OptionMove(int index) => options[index].move;
    Pad pad;
    Image ring, timer;
    RectTransform button;
    CanvasGroup group;
    float pulseTime;

    // Space gives keyboard players the same hold.
    public bool Held => isActiveAndEnabled && (pad.Pressed || Input.GetKey(KeyCode.Space));
    public RectTransform Button => button;
    public float Progress => ring.fillAmount;

    public static TakedownHoldPrompt Create(SecondaryTakedowns settings, IReadOnlyList<SecondaryTakedowns.Move> moves)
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
        prompt.Build(settings, moves);
        return prompt;
    }

    void Build(SecondaryTakedowns settings, IReadOnlyList<SecondaryTakedowns.Move> moves)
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
        bool above = false;
        foreach (var move in moves)
        {
            if (move.choose == Vector2.zero || options.Exists(o => o.way == move.choose.normalized)) continue;
            Vector2 way = move.choose.normalized;
            above |= way.y > 0.5f;
            var rect = Rect(move.pair.displayName, button, way * OptionDistance, Vector2.one * OptionSize);
            var option = new Option { move = move, way = way, rect = rect, plate = rect.gameObject.AddComponent<Image>() };
            option.plate.sprite = settings.buttonPlate;
            option.plate.preserveAspect = true;
            option.icon = Rect("Icon", rect, Vector2.zero, Vector2.one * OptionSize * 0.78f).gameObject.AddComponent<Image>();
            option.icon.sprite = move.icon;
            option.icon.enabled = move.icon != null;
            option.icon.preserveAspect = true;
            option.icon.raycastTarget = false;
            // Names go where no thumb or other button is: beside an upper or lower icon, above the rest.
            bool top = Mathf.Abs(way.y) > 0.5f;
            option.name = Label(move.pair.displayName.ToUpperInvariant(), rect, settings.font,
                top ? new Vector2(-OptionSize * 0.5f - 114f, 0f) : new Vector2(0f, OptionSize * 0.5f + 24f), 30f, Color.white);
            option.name.rectTransform.sizeDelta = new Vector2(200f, 45f);
            if (top) option.name.alignment = TextAlignmentOptions.Right;
            // The right icon is close to the screen edge: one word per line, resting on the icon.
            if (way.x > 0.5f)
            {
                option.name.text = option.name.text.Replace(' ', '\n');
                option.name.lineSpacing = -20f;
                option.name.alignment = TextAlignmentOptions.Bottom;
                option.name.rectTransform.sizeDelta = new Vector2(150f, 80f);
                option.name.rectTransform.anchoredPosition = new Vector2(0f, OptionSize * 0.5f + 46f);
            }
            Shade(option.name);
            options.Add(option);
        }
        Shade(Label("BREAK THROUGH", button, settings.font, new Vector2(0f, above ? OptionDistance + OptionSize * 0.5f + 34f : Size * 0.5f + 52f), 34f, Gold));
        PaintOptions(1f);
    }

    void Update()
    {
        if (!Held) { Choice = null; return; }
        Vector2 push = pad.Pressed ? pad.Push : KeyPush() * Size;
        if (push.magnitude < PushDistance) return;
        float nearest = 0.6f;
        foreach (var option in options)
        {
            float match = Vector2.Dot(option.way, push.normalized);
            if (match <= nearest) continue;
            nearest = match;
            Choice = option.move;
        }
    }

    static Vector2 KeyPush() => new Vector2(
        (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f),
        (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f));

    void PaintOptions(float ease)
    {
        foreach (var option in options)
        {
            // With one move on offer, that is the move the hold will play.
            bool chosen = option.move == Choice || options.Count == 1;
            bool passed = Choice != null && !chosen;
            option.plate.color = passed ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            option.icon.color = chosen ? Gold : passed ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            option.name.color = option.icon.color;
            option.rect.localScale = Vector3.Lerp(option.rect.localScale, Vector3.one * (option.move == Choice ? 1.18f : 1f), ease);
        }
    }

    public void Show(float progress, float timeLeft)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        ring.fillAmount = Mathf.Clamp01(progress);
        timer.fillAmount = Mathf.Clamp01(timeLeft);
        timer.color = Color.Lerp(Danger, new Color(1f, 1f, 1f, 0.55f), Mathf.Clamp01(timeLeft * 2f));
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, TakedownClock.DeltaTime * 8f);
        float pulse = Held ? 0.93f : 1f + 0.04f * Mathf.Sin((pulseTime += TakedownClock.DeltaTime) * 10f);
        PaintOptions(1f - Mathf.Exp(-20f * TakedownClock.DeltaTime));
        button.localScale = Vector3.Lerp(button.localScale, Vector3.one * pulse, 1f - Mathf.Exp(-20f * TakedownClock.DeltaTime));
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

    // Dark copies behind the letters keep them readable over a pale floor.
    static void Shade(TMP_Text label)
    {
        foreach (float side in new[] { 1f, -1f })
        {
            TMP_Text copy = Instantiate(label, label.transform.parent);
            copy.name = label.name + " Shade";
            copy.color = new Color(0f, 0f, 0f, 0.85f);
            copy.rectTransform.anchoredPosition += new Vector2(2.5f, -2.5f) * side;
            copy.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
        }
    }

    static TMP_Text Label(string text, Transform parent, TMP_FontAsset font, Vector2 position, float size, Color color)
    {
        var label = Rect(text, parent, position, new Vector2(420f, size * 1.5f)).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        return label;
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
