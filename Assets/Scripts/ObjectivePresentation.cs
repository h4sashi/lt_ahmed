using System.Collections;
using System.Text.RegularExpressions;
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
    [SerializeField, Min(1f)] float charactersPerSecond = 48f;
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
    Vector3 railScale, reticleScale;
    Quaternion reticleRotation;
    bool initialized;
    GuardAlertPresentation guardNotice;
    Rect lastSafeArea, lastParentRect;
    Vector2Int lastScreenSize;
    Vector3 lastParentScale;
    bool layoutReady;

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

        // The imported HUD is authored at 1280x720. Older minimap canvases kept
        // Constant Pixel Size, placing the incident panel below shorter screens.
        var canvas = panel.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.TryGetComponent(out CanvasScaler scaler) &&
            scaler.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
        {
            UICanvasScaling.Configure(scaler);
        }

        // Keep briefings above the right-hand actions and away from the movement stick.
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
        restingPosition = new Vector2(-24f, -80f);
        panel.anchoredPosition = restingPosition;
        if (accentRail != null) railScale = accentRail.localScale;
        if (reticle != null)
        {
            reticleScale = reticle.localScale;
            reticleRotation = reticle.localRotation;
        }
        visibility.interactable = false;
        visibility.blocksRaycasts = false;
        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;

        // Fit the actual briefing inside the artist's panel, including two-line orders.
        float availableWidth = panel.rect.width - body.rectTransform.anchoredPosition.x - 24f;
        body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(100f, availableWidth));
        body.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 46f);
        body.enableAutoSizing = true;
        body.fontSizeMax = body.fontSize;
        body.fontSizeMin = Mathf.Min(18f, body.fontSize);
        body.overflowMode = TextOverflowModes.Ellipsis;
        heading.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Max(100f, availableWidth));
        heading.enableAutoSizing = true;
        heading.fontSizeMax = heading.fontSize;
        heading.fontSizeMin = Mathf.Min(22f, heading.fontSize);
        visibility.alpha = 0f;
        if (Application.isPlaying && guardNotice == null)
            guardNotice = GuardAlertPresentation.Create(panel, heading, body, accentRail, reticle);
        initialized = true;
        return true;
    }

    void LateUpdate()
    {
        if (!initialized || !(panel.parent is RectTransform parent)) return;
        var screenSize = new Vector2Int(Screen.width, Screen.height);
        Rect safe = Screen.safeArea;
        if (layoutReady && lastSafeArea == safe && lastScreenSize == screenSize &&
            lastParentRect == parent.rect && lastParentScale == parent.lossyScale) return;
        // Intro-hidden canvases can have zero scale until gameplay begins.
        if (Mathf.Abs(parent.lossyScale.x) < .0001f || Mathf.Abs(parent.lossyScale.y) < .0001f) return;
        var canvas = panel.GetComponentInParent<Canvas>();
        var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, camera, out var topRight)) return;
        Vector2 animationOffset = panel.anchoredPosition - restingPosition;
        restingPosition = topRight - parent.rect.max + new Vector2(-24f, -80f);
        panel.anchoredPosition = restingPosition + animationOffset;
        if (guardNotice != null)
            ((RectTransform)guardNotice.transform).anchoredPosition = restingPosition + Vector2.down * (panel.rect.height + 12f);
        lastSafeArea = safe; lastScreenSize = screenSize;
        lastParentRect = parent.rect; lastParentScale = parent.lossyScale;
        layoutReady = true;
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
        string title = "OBJECTIVE";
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
        heading.alpha = 0f;
        body.text = active.text;
        body.maxVisibleCharacters = 0;
        body.ForceMeshUpdate();
        if (!reducedMotion)
        {
            panel.anchoredPosition = restingPosition + Vector2.left * slideDistance;
            if (accentRail != null) accentRail.localScale = Vector3.Scale(railScale, new Vector3(1f, 0f, 1f));
            yield return Wait(arrivalDelay);
        }

        float elapsed = 0f;
        float duration = reducedMotion ? .15f : Mathf.Max(.01f, revealDuration);
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - Mathf.Pow(1f - t, 3f);
            visibility.alpha = ease;
            heading.alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, .9f, t));
            if (!reducedMotion)
            {
                panel.anchoredPosition = restingPosition + Vector2.left * (slideDistance * (1f - ease));
                if (accentRail != null) accentRail.localScale = Vector3.Scale(railScale, new Vector3(1f, ease, 1f));
                if (reticle != null)
                {
                    reticle.localScale = reticleScale * Mathf.Lerp(1.18f, 1f, ease);
                    reticle.localRotation = reticleRotation * Quaternion.Euler(0f, 0f, Mathf.Lerp(-25f, 0f, ease));
                }
            }
            yield return null;
        }
        RestoreArtwork();
        visibility.alpha = 1f;
        heading.alpha = 1f;

        // TMP visibility preserves rich text and lays out the whole sentence from frame one.
        int count = body.textInfo.characterCount;
        float visible = 0f;
        while (!reducedMotion && visible < count)
        {
            visible += Time.deltaTime * Mathf.Max(1f, charactersPerSecond);
            body.maxVisibleCharacters = Mathf.Min(count, Mathf.FloorToInt(visible));
            yield return null;
        }
        body.maxVisibleCharacters = int.MaxValue;
        yield return Wait(active.hold);
        yield return FadeTo(0f, Mathf.Max(.01f, fadeOutDuration));
        active.dismissed = true;
        sequence = null;
    }

    IEnumerator CompleteSequence()
    {
        RestoreArtwork();
        visibility.alpha = 1f;
        heading.alpha = 1f;
        heading.text = "OBJECTIVE SECURED";
        body.text = active.text;
        body.maxVisibleCharacters = int.MaxValue;
        float elapsed = 0f;
        while (!reducedMotion && elapsed < .28f)
        {
            elapsed += Time.deltaTime;
            if (reticle != null) reticle.localScale = reticleScale * (1f + .12f * Mathf.Sin(Mathf.Clamp01(elapsed / .28f) * Mathf.PI));
            yield return null;
        }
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

    void RestoreArtwork()
    {
        panel.anchoredPosition = restingPosition;
        if (accentRail != null) accentRail.localScale = railScale;
        if (reticle != null)
        {
            reticle.localScale = reticleScale;
            reticle.localRotation = reticleRotation;
        }
    }
}
