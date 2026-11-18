using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A separate notice on the existing main HUD, using its imported art and fonts.
// No static subscriptions, objective replacement, input capture or world tracking.
[DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
public sealed class GuardAlertPresentation : MonoBehaviour
{
    CanvasGroup visibility;
    TextMeshProUGUI heading, status, guidance;
    GuardAlertCoordinator coordinator;
    int seenReports;
    float refreshRemaining, endedHold;
    bool wasSearching;
    public string Heading => heading != null ? heading.text : string.Empty;
    public string Guidance => guidance != null ? guidance.text : string.Empty;

    public static GuardAlertPresentation Create(RectTransform objective, TextMeshProUGUI titleStyle,
        TextMeshProUGUI bodyStyle, RectTransform accentStyle, RectTransform reticleStyle)
    {
        var root = new GameObject("Guard incident notice", typeof(RectTransform), typeof(CanvasGroup));
        root.layer = objective.gameObject.layer;
        var panel = (RectTransform)root.transform;
        panel.SetParent(objective.parent, false);
        panel.anchorMin = objective.anchorMin; panel.anchorMax = objective.anchorMax;
        panel.pivot = objective.pivot;
        panel.anchoredPosition = objective.anchoredPosition + Vector2.down * (objective.rect.height + 12f);
        panel.sizeDelta = new Vector2(Mathf.Max(360f, objective.rect.width), 140f);
        CopyArtwork(objective, panel, "Imported HUD panel", Vector2.zero, panel.sizeDelta, Color.white);
        CopyArtwork(accentStyle, panel, "Alert rail", new Vector2(4, -8), new Vector2(5, 124), new Color(1f, .72f, .3f));
        CopyArtwork(reticleStyle, panel, "Incident reticle", new Vector2(19, -14), new Vector2(30, 30), Color.white);
        var presenter = root.AddComponent<GuardAlertPresentation>();
        presenter.visibility = root.GetComponent<CanvasGroup>();
        presenter.visibility.alpha = 0f;
        presenter.visibility.interactable = presenter.visibility.blocksRaycasts = false;
        float width = panel.sizeDelta.x;
        presenter.heading = MakeText(panel, titleStyle, "Incident heading", new Vector2(61, -12), new Vector2(width - 77, 34), 28);
        presenter.heading.color = new Color(1f, .76f, .38f);
        presenter.status = MakeText(panel, bodyStyle, "Search status", new Vector2(20, -49), new Vector2(width - 40, 26), 21);
        presenter.guidance = MakeText(panel, bodyStyle, "Next action", new Vector2(20, -78), new Vector2(width - 40, 54), 23);
        return presenter;
    }

    static void CopyArtwork(RectTransform source, RectTransform parent, string name, Vector2 position, Vector2 size, Color tint)
    {
        if (source == null || !source.TryGetComponent(out Image style)) return;
        var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        image.gameObject.layer = parent.gameObject.layer;
        Place(image.rectTransform, parent, position, size);
        image.sprite = style.sprite; image.type = style.type; image.color = style.color * tint;
        image.raycastTarget = false;
    }

    static TextMeshProUGUI MakeText(RectTransform parent, TextMeshProUGUI style, string name, Vector2 position, Vector2 size, float fontSize)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<TextMeshProUGUI>();
        text.gameObject.layer = parent.gameObject.layer;
        Place(text.rectTransform, parent, position, size);
        text.font = style.font; text.fontSharedMaterial = style.fontSharedMaterial;
        text.color = style.color; text.fontSize = fontSize;
        text.enableAutoSizing = true; text.fontSizeMin = 18; text.fontSizeMax = fontSize;
        text.alignment = TextAlignmentOptions.TopLeft; text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    static void Place(RectTransform rect, RectTransform parent, Vector2 position, Vector2 size)
    {
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position; rect.sizeDelta = size;
    }

    void Update()
    {
        if (visibility == null) return;
        refreshRemaining -= Time.deltaTime;
        if (refreshRemaining > 0f) return;
        refreshRemaining = .2f;
        if (coordinator == null && !GuardAlertCoordinator.TryForScene(gameObject.scene, out coordinator))
        { visibility.alpha = 0f; return; }
        if (!coordinator.isActiveAndEnabled) { visibility.alpha = 0f; return; }
        if (coordinator.IsPaused) return;
        bool changed = seenReports != coordinator.AcceptedBodyReportCount;
        seenReports = coordinator.AcceptedBodyReportCount;
        if (seenReports == 0) { visibility.alpha = 0f; return; }
        bool searching = coordinator.TryGetBodySearchStatus(out float remaining, out bool queued);
        if (searching)
        {
            heading.text = "BODY FOUND";
            status.text = remaining > 0f ? "GUARDS SEARCHING  |  " + Mathf.CeilToInt(remaining) + "s" : "GUARDS RESPONDING";
            guidance.text = "Break sightlines. Leave the area or stay concealed.";
            endedHold = 8f;
        }
        else if (coordinator.BodyHeightenedRemaining > 0f)
        {
            heading.text = "GUARDS ON ALERT";
            status.text = "SEARCH ENDED  |  HEIGHTENED PATROLS";
            guidance.text = "Use cover and watch patrols before advancing.";
            endedHold = 8f;
        }
        else
        {
            if (wasSearching || changed) endedHold = 8f;
            endedHold = Mathf.Max(0f, endedHold - .2f);
            heading.text = "SEARCH ENDED";
            status.text = "INCIDENT STILL KNOWN";
            guidance.text = "Continue carefully. Keep out of enemy sight.";
        }
        wasSearching = searching;
        visibility.alpha = searching || coordinator.BodyHeightenedRemaining > 0f || endedHold > 0f ? 1f : 0f;
    }
}
