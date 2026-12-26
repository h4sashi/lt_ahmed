using System.Collections;
using System.Text.RegularExpressions;
using SleepySailor.ColdStateUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared tactical HUD; survives mission objects being disabled during a handoff.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(CanvasGroup))]
public sealed class ObjectivePresentation : MonoBehaviour
{
    [Header("Existing objective artwork")]
    [SerializeField] RectTransform panel;
    [SerializeField] CanvasGroup visibility;
    [SerializeField] TextMeshProUGUI heading;
    [SerializeField] TextMeshProUGUI body;
    [SerializeField] RectTransform accentRail;
    [SerializeField] RectTransform reticle;

    [Header("Briefing timing")]
    [SerializeField, Min(0f)] float arrivalDelay = .2f;
    [SerializeField, Min(.01f)] float revealDuration = .45f;
    [SerializeField, Min(0f)] float completionHold = 1.25f;
    [SerializeField, Min(.01f)] float fadeOutDuration = 1.2f;
    [SerializeField, Min(0f)] float slideDistance = 28f;
    [SerializeField] bool reducedMotion;

    sealed class Briefing
    {
        public MissionObjective owner;
        public string title, text;
        public float hold;
        public bool completed;
        public bool dismissed;
    }

    static readonly Regex LegacyPrefix = new Regex(
        @"^\s*Objective\s*(?:\(\s*(\d+)\s*/\s*(\d+)\s*\))?\s*:\s*",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    Briefing active, pending;
    Coroutine sequence;
    Vector2 restingPosition;
    bool initialized;
    GuardAlertPresentation guardNotice;
    RectTransform page;
    CanvasGroup briefings;
    ColdArt done;
    ColdShape bar;
    string plateText;

    Canvas shotCanvas;

    void Awake() => Initialize();

    // Keep the briefing running but undrawn while a close cinematic shot fills the screen.
    public void SetHiddenForShot(bool hidden)
    {
        if (!Initialize() || (shotCanvas == null && !hidden)) return;
        if (shotCanvas == null && !panel.TryGetComponent(out shotCanvas))
            shotCanvas = panel.gameObject.AddComponent<Canvas>();
        shotCanvas.enabled = !hidden;
    }

    bool Initialize()
    {
        if (initialized) return true;
        if (panel == null) panel = transform as RectTransform;
        if (visibility == null) visibility = GetComponent<CanvasGroup>();
        if (panel == null || visibility == null || heading == null || body == null)
        {
            Debug.LogError("ObjectivePresentation needs its panel, heading and body references.", this);
            return false;
        }

        // The imported HUD is authored at 1280x720. Older minimap canvases kept Constant Pixel Size.
        var canvas = panel.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.TryGetComponent(out CanvasScaler scaler) && scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize) UICanvasScaling.Configure(scaler);

        // One quiet plate beside the map. The guard alert takes the same place while it lasts.
        page = ColdHud.PageIn(panel.parent); var slot = ColdUI.Fill(page, "Objective Slot"); briefings = slot.gameObject.AddComponent<CanvasGroup>(); briefings.interactable = briefings.blocksRaycasts = false;
        foreach (Transform child in panel) child.gameObject.SetActive(child == body.transform);
        panel.SetParent(slot, false); panel.localScale = Vector3.one; ColdTheme.Place(panel, 214, 58, 362, 72); restingPosition = panel.anchoredPosition;
        ColdHud.Plate(panel, ColdShape.Kind.Slant, 24, new Color(ColdTheme.Ink.r, ColdTheme.Ink.g, ColdTheme.Ink.b, .78f));
        bar = ColdUI.Shape(ColdUI.Rect(panel, "Marker", 30, 19, 19, 34), ColdShape.Kind.Slant, 12, ColdTheme.Yellow);
        done = ColdUI.Art(panel, "Done", ColdUI.Kit?.tick, 24, 20, 32, 32, true); done.color = ColdTheme.Yellow; done.enabled = false;
        visibility.interactable = false;
        visibility.blocksRaycasts = false;
        if (ColdUI.Kit != null) body.font = ColdUI.Kit.bold;
        ColdTheme.Place(body.rectTransform, 66, 0, 252, 72); ColdTheme.Style(body, 32, ColdTheme.Text, false); body.rectTransform.localScale = Vector3.one; body.margin = Vector4.zero;
        body.characterSpacing = body.lineSpacing = 0; body.overflowMode = TextOverflowModes.Ellipsis; body.enableAutoSizing = false;
        foreach (Graphic graphic in panel.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
        visibility.alpha = 0f;
        if (Application.isPlaying && guardNotice == null) guardNotice = GuardAlertPresentation.Create(page);
        initialized = true;
        return true;
    }

    void LateUpdate()
    {
        if (initialized && briefings != null) briefings.alpha = guardNotice != null && guardNotice.IsShowing ? 0f : 1f;
    }

    // The plate is as wide as its words. A long order takes two lines instead of running under the other controls.
    void Fit()
    {
        if (plateText == body.text) return;
        plateText = body.text; const float most = 720; body.textWrappingMode = TextWrappingModes.NoWrap; body.fontSize = 32; float width = body.GetPreferredValues(body.text, 9999, 72).x; bool rows = body.text.Trim().Contains("\n"), two = rows || width > most;
        if (rows) { body.fontSize = 28; width = body.GetPreferredValues(body.text, 9999, 88).x; if (width > most) { body.textWrappingMode = TextWrappingModes.Normal; width = most; } }
        else if (two) { body.fontSize = 28; body.textWrappingMode = TextWrappingModes.Normal; width = Mathf.Min(most, body.GetPreferredValues(body.text, 9999, 72).x * .5f + 90); }
        float height = two ? 88 : 72; panel.sizeDelta = new Vector2(Mathf.Ceil(width) + 112, height); body.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(width) + 4, height);
        bar.rectTransform.anchoredPosition = new Vector2(30, -(height - 34) * .5f); done.rectTransform.anchoredPosition = new Vector2(24, -(height - 32) * .5f);
    }

    void OnDestroy()
    {
        if (guardNotice != null) Destroy(guardNotice.gameObject);
    }

    public void Present(MissionObjective owner, string objective, float emphasisSeconds)
    {
        if (!Initialize()) return;
        string text = objective ?? string.Empty;
        Match prefix = LegacyPrefix.Match(text);
        string title = "OBJECTIVE"; // Kept for the mission checks; the plate shows only the order itself.
        if (prefix.Success)
        {
            if (prefix.Groups[1].Success)
                title += " <size=65%>" + prefix.Groups[1].Value.PadLeft(2, '0') +
                    " / " + prefix.Groups[2].Value.PadLeft(2, '0') + "</size>";
            text = text.Substring(prefix.Length);
        }
        var request = new Briefing { owner = owner, title = title, text = text, hold = Mathf.Max(0f, emphasisSeconds) };
        // UnityEvents can activate the next mission in the same frame as completion.
        if (active != null && active.completed) pending = request;
        else Begin(request);
    }

    public void Complete(MissionObjective owner)
    {
        if (pending != null && pending.owner == owner) pending.completed = true;
        if (active == null || active.owner != owner || active.completed) return;
        active.completed = true;
        Restart();
    }

    [ContextMenu("Replay Current Briefing (Play Mode)")]
    public void ReplayCurrentBriefing()
    {
        if (Application.isPlaying && active != null && !active.completed)
        {
            active.dismissed = false;
            Restart();
        }
    }

    public void SetReducedMotion(bool value)
    {
        reducedMotion = value;
        if (active != null) Restart();
    }

    void Begin(Briefing request)
    {
        active = request;
        Restart();
    }

    void Restart()
    {
        if (sequence != null) StopCoroutine(sequence);
        sequence = null;
        if (active.dismissed && !active.completed)
        {
            visibility.alpha = 0f;
            return;
        }
        if (isActiveAndEnabled) sequence = StartCoroutine(active.completed ? CompleteSequence() : BriefingSequence());
    }

    void OnEnable()
    {
        if (initialized && active != null) Restart();
    }

    void OnDisable()
    {
        if (sequence != null) StopCoroutine(sequence);
        sequence = null;
        if (!initialized) return;
        RestoreArtwork();
        visibility.alpha = 0f;
    }

    IEnumerator BriefingSequence()
    {
        RestoreArtwork();
        visibility.alpha = 0f;
        heading.text = active.title;
        body.text = active.text; body.maxVisibleCharacters = int.MaxValue; bar.enabled = true; done.enabled = false; Fit();
        if (!reducedMotion) yield return Wait(arrivalDelay);
        float elapsed = 0f;
        float duration = reducedMotion ? .01f : Mathf.Max(.01f, revealDuration);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(elapsed / duration), 3f);
            visibility.alpha = ease; panel.anchoredPosition = restingPosition + Vector2.left * (reducedMotion ? 0 : slideDistance * (1f - ease));
            yield return null;
        }
        RestoreArtwork();
        visibility.alpha = 1f;
        yield return Wait(active.hold);
        yield return FadeTo(0f, Mathf.Max(.01f, fadeOutDuration));
        active.dismissed = true;
        sequence = null;
    }

    IEnumerator CompleteSequence()
    {
        RestoreArtwork();
        visibility.alpha = 1f;
        heading.text = "OBJECTIVE SECURED";
        body.text = active.text;
        body.maxVisibleCharacters = int.MaxValue; bar.enabled = false; done.enabled = true; Fit();
        RestoreArtwork();
        yield return Wait(completionHold);
        yield return FadeTo(0f, .22f);
        active = null;
        sequence = null;
        if (pending != null)
        {
            Briefing next = pending;
            pending = null;
            Begin(next);
        }
    }

    IEnumerator FadeTo(float target, float duration)
    {
        float initial = visibility.alpha;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            visibility.alpha = Mathf.Lerp(initial, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        visibility.alpha = target;
    }

    static IEnumerator Wait(float duration)
    {
        // Gameplay time freezes all briefing phases when the player pauses.
        float elapsed = 0f;
        while (elapsed < duration) { elapsed += Time.deltaTime; yield return null; }
    }

    void RestoreArtwork() => panel.anchoredPosition = restingPosition;
}
