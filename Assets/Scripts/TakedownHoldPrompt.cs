using System.Collections.Generic;
using SleepySailor.ColdStateUI;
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

    const float Size = 184f, OptionSize = 124f, OptionDistance = 210f, PushDistance = 40f;

    sealed class Option { public SecondaryTakedowns.Move move; public Vector2 way; public RectTransform rect; public ColdShape plate; public ColdArt icon; public TMP_Text name; }
    readonly List<Option> options = new List<Option>();
    // The move the player is pushing toward, kept until they push elsewhere or let go. Null leaves it to chance.
    public SecondaryTakedowns.Move Choice { get; private set; }
    public int OptionCount => options.Count;
    public RectTransform OptionRect(int index) => options[index].rect;
    public SecondaryTakedowns.Move OptionMove(int index) => options[index].move;
    Pad pad;
    ColdShape ring, timer;
    RectTransform button;
    CanvasGroup group;

    // Space gives keyboard players the same hold.
    public bool Held => isActiveAndEnabled && (pad.Pressed || Input.GetKey(KeyCode.Space));
    public RectTransform Button => button;
    public float Progress => ring.Amount;

    public static TakedownHoldPrompt Create(SecondaryTakedowns settings, IReadOnlyList<SecondaryTakedowns.Move> moves)
    {
        var root = new GameObject("Takedown Hold Prompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ColdTheme.Reference;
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

        // The right side darkens so the names read over any floor.
        var shade = Rect("Dark Edge", transform, Vector2.zero, Vector2.zero); shade.SetAsFirstSibling(); shade.anchorMin = new Vector2(.4f, 0); shade.anchorMax = Vector2.one; shade.offsetMin = shade.offsetMax = Vector2.zero;
        var edge = shade.gameObject.AddComponent<ColdFade>(); edge.Set(ColdFade.From.Right); edge.color = new Color(.04f, .04f, .05f, .8f); edge.raycastTarget = false;

        button = Rect("Hold Button", safe, new Vector2(-358f, 296f), Vector2.one * Size);
        button.anchorMin = button.anchorMax = new Vector2(1f, 0f);
        ColdUI.Shape(button, ColdShape.Kind.Circle, 0, Dark(.94f)).raycastTarget = true;
        pad = button.gameObject.AddComponent<Pad>();
        // Outside: the time left. Inside: how long the button has been held.
        timer = Ring("Time Left", 246f, 5f, ColdTheme.Text);
        var track = ColdTheme.Text; track.a = .16f; Ring("Hold Track", 222f, 14f, track);
        ring = Ring("Hold Progress", 222f, 14f, ColdTheme.Yellow); ring.Amount = 0f;
        Label("HOLD", button, Vector2.zero, new Vector2(170, 66), 52f, 800, true, ColdTheme.Text, TextAlignmentOptions.Midline);
        foreach (var move in moves)
        {
            if (move.choose == Vector2.zero || options.Exists(o => o.way == move.choose.normalized)) continue;
            Vector2 way = move.choose.normalized;
            var rect = Rect(move.pair.displayName, button, way * OptionDistance, Vector2.one * OptionSize);
            var option = new Option { move = move, way = way, rect = rect, plate = ColdUI.Shape(rect, ColdShape.Kind.Circle, 0, Dark(.94f)) }; option.plate.raycastTarget = true;
            option.icon = ColdHud.Centre(rect, "Icon", null, 104, 104); if (move.icon != null) option.icon.Set(move.icon); option.icon.enabled = move.icon != null;
            // Names go where no thumb or other button is: left of an icon, or under the one by the screen edge.
            bool edgeSide = way.x > 0.5f; string words = ColdUI.Title(move.pair.displayName);
            option.name = edgeSide ? Label(words, rect, new Vector2(0, -OptionSize * .5f - 44), new Vector2(150, 76), 32, 700, false, ColdTheme.Text, TextAlignmentOptions.Top)
                : Label(words, rect, new Vector2(-OptionSize * .5f - 16 - 130, 0), new Vector2(260, 42), 32, 700, false, ColdTheme.Text, TextAlignmentOptions.MidlineRight);
            if (edgeSide) option.name.textWrappingMode = TextWrappingModes.Normal;
            options.Add(option);
        }
        Label("BREAK THROUGH", button, new Vector2(0f, 394f), new Vector2(520, 80), 64f, 800, true, ColdTheme.Yellow, TextAlignmentOptions.Midline);
        PaintOptions(1f);
    }
    static Color Dark(float alpha) { var color = ColdTheme.Ink; color.a = alpha; return color; }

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
            option.plate.color = chosen ? ColdTheme.Yellow : Dark(passed ? .5f : .94f);
            var pale = ColdTheme.Text; pale.a = passed ? .45f : 1f; option.icon.color = chosen ? ColdTheme.Ink : pale; option.name.color = chosen ? ColdTheme.Yellow : pale;
            option.rect.localScale = Vector3.Lerp(option.rect.localScale, Vector3.one * (option.move == Choice ? 1.12f : 1f), ease);
        }
    }

    public void Show(float progress, float timeLeft)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        ring.Amount = Mathf.Clamp01(progress);
        timer.Amount = Mathf.Clamp01(timeLeft);
        timer.color = Color.Lerp(ColdTheme.Alert, ColdTheme.Text, Mathf.Clamp01(timeLeft * 2f));
        group.alpha = Mathf.MoveTowards(group.alpha, 1f, TakedownClock.DeltaTime * 8f);
        float pulse = Held ? 0.95f : 1f;
        PaintOptions(1f - Mathf.Exp(-20f * TakedownClock.DeltaTime));
        button.localScale = Vector3.Lerp(button.localScale, Vector3.one * pulse, 1f - Mathf.Exp(-20f * TakedownClock.DeltaTime));
    }

    public void Hide() { if (gameObject.activeSelf) gameObject.SetActive(false); }

    ColdShape Ring(string name, float size, float thick, Color color) => ColdUI.Shape(Rect(name, button, Vector2.zero, Vector2.one * size), ColdShape.Kind.Ring, thick, color);

    static TMP_Text Label(string words, Transform parent, Vector2 position, Vector2 area, float size, int weight, bool italic, Color color, TextAlignmentOptions align)
    {
        var label = ColdUI.Text(parent, words, words, 0, 0, area.x, area.y, size, weight, color, italic, align);
        var rect = label.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f; rect.anchoredPosition = position; return label;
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
