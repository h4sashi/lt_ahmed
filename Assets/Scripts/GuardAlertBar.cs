using SleepySailor.ColdStateUI;
using UnityEngine;

// The bar over a guard who has seen something. It fills in the time he needs to be sure; full means he acts.
// It only reads the guard, stays the same size on screen, and shows through roofs so it is never missed.
[DisallowMultipleComponent, DefaultExecutionOrder(130)]
public sealed class GuardAlertBar : MonoBehaviour
{
    const float Width = 200, Height = 30, Border = 5, Lean = 12, OverHead = .95f, ScreenShare = .105f, FullHold = .35f;
    static Material always;
    NPCController guard;
    Transform head, plate;
    Canvas canvas;
    CanvasGroup group;
    ColdShape fill;
    float hold, warned;
    // Where being seen ends the mission, he takes a moment to recognise the player first. The bar shows that moment.
    FieldOfView sight;
    public bool Showing => canvas != null && canvas.enabled && group.alpha > 0f;
    public float Amount { get; private set; }
    public RectTransform Plate => (RectTransform)plate;

    public static void Show(NPCController guard, Transform head)
    {
        var bar = Over(guard); bar.head = head; bar.hold = FullHold; bar.enabled = true; bar.LateUpdate();
    }
    public static void Warn(NPCController guard, FieldOfView sight)
    {
        var bar = Over(guard); bar.sight = sight; bar.hold = FullHold;
        if (bar.head == null && guard.TryGetComponent(out Animator body) && body.isHuman) bar.head = body.GetBoneTransform(HumanBodyBones.Head);
        bar.enabled = true;
    }
    static GuardAlertBar Over(NPCController guard)
    {
        if (!guard.TryGetComponent(out GuardAlertBar bar)) { bar = guard.gameObject.AddComponent<GuardAlertBar>(); bar.guard = guard; bar.Build(); }
        return bar;
    }

    void Build()
    {
        var go = new GameObject("Alert bar", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup)); plate = go.transform; plate.SetParent(transform, false);
        canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace; canvas.sortingOrder = 60; group = go.GetComponent<CanvasGroup>(); group.interactable = group.blocksRaycasts = false;
        ((RectTransform)plate).sizeDelta = new Vector2(Width, Height);
        if (always == null) { always = new Material(Canvas.GetDefaultCanvasMaterial()) { name = "Alert bar, over everything", hideFlags = HideFlags.DontSave }; always.SetInt("unity_GUIZTestMode", (int)UnityEngine.Rendering.CompareFunction.Always); }
        var rim = Part("Rim", ColdTheme.Text, 0); Part("Back", ColdTheme.Ink, 2.5f); fill = Part("Fill", ColdTheme.Yellow, Border);
        rim.color = new Color(ColdTheme.Text.r, ColdTheme.Text.g, ColdTheme.Text.b, .95f);
    }
    ColdShape Part(string title, Color color, float border)
    {
        var shape = new GameObject(title, typeof(RectTransform)).AddComponent<ColdShape>(); shape.transform.SetParent(plate, false); shape.Set(ColdShape.Kind.Slant, Lean * (Height - 2 * border) / Height); shape.color = color; shape.material = always; shape.raycastTarget = false;
        var r = shape.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, .5f); r.anchoredPosition = new Vector2(border * 1.3f, 0); r.sizeDelta = new Vector2(Width - 2.6f * border, Height - 2 * border); return shape;
    }

    void LateUpdate()
    {
        var view = Camera.main; if (guard == null || plate == null || view == null) return;
        bool alert = guard.IsBecomingSure;
        float suspicion = sight != null && sight.isActiveAndEnabled && !alert ? sight.Suspicion : 0f;
        if (alert) { Amount = guard.AlertProgress; warned = 0f; }
        // Sight is checked five times a second; the bar moves evenly between the checks.
        else if (suspicion > 0f || warned > 0f && !guard.SeesPlayer && guard.isActiveAndEnabled) Amount = warned = Mathf.MoveTowards(warned, suspicion, Time.deltaTime / Mathf.Max(.2f, sight.recognitionDelay) * 1.25f);
        // Recognised, and the mission ends with it: full and red for the moment that is left.
        else if (warned > 0f && hold > 0f && !guard.isDead) { Amount = 1f; hold -= Time.unscaledDeltaTime; }
        // Seen for certain: the full bar stays a moment in red. Anything else simply ends it.
        else if (hold > 0f && guard.enemyState == EnemyState.ShootAtSight && !guard.isDead) { Amount = 1f; hold -= Time.deltaTime; }
        // Held by a cutscene in the middle of it: out of sight, and back afterwards.
        else if (guard.enemyState == EnemyState.Alert && !guard.isDead && !guard.IsBeingExecuted) { canvas.enabled = false; return; }
        else { Hide(); return; }
        canvas.enabled = true; group.alpha = 1f;
        const float inside = Width - 2.6f * Border; fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(Lean, inside * Amount), Height - 2 * Border);
        // Grey while he has lost sight of the player: he will come and look, but he has not made up his mind.
        fill.color = Amount >= 1f ? ColdTheme.Alert : alert && !guard.SeesPlayer ? ColdTheme.Muted : Color.Lerp(ColdTheme.Yellow, ColdTheme.Alert, Mathf.InverseLerp(.45f, 1f, Amount));
        var at = (head != null ? head.position : transform.position + Vector3.up * 2.4f) + Vector3.up * OverHead;
        float depth = Mathf.Max(1f, Vector3.Dot(at - view.transform.position, view.transform.forward)), across = 2f * depth * Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad) * view.aspect;
        float size = across * ScreenShare / Width * (alert ? 1f : 1f + .12f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(hold / FullHold))); var scale = transform.lossyScale;
        plate.localScale = new Vector3(size / Safe(scale.x), size / Safe(scale.y), size / Safe(scale.z)); plate.SetPositionAndRotation(at, view.transform.rotation);
    }
    static float Safe(float value) => Mathf.Abs(value) < .001f ? 1f : value;
    void Hide() { Amount = warned = 0f; if (canvas != null) canvas.enabled = false; enabled = false; }
    void OnDisable() { if (canvas != null) canvas.enabled = false; }
}
