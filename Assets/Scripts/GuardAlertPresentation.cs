using SleepySailor.ColdStateUI;
using TMPro;
using UnityEngine;

// The alert that takes the objective plate's place while guards search.
// No static subscriptions, objective replacement, input capture or world tracking.
[DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
public sealed class GuardAlertPresentation : MonoBehaviour
{
    CanvasGroup visibility;
    TMP_Text heading, seconds;
    RectTransform panel;
    string shown;
    GuardAlertCoordinator coordinator;
    int seenReports;
    float refreshRemaining, endedHold;
    bool wasSearching;
    public string Heading => heading != null ? heading.text : string.Empty;
    public bool IsShowing => visibility != null && visibility.alpha > 0f;

    public static GuardAlertPresentation Create(RectTransform page)
    {
        var plate = ColdUI.Shape(ColdUI.Rect(page, "Guard incident notice", 214, 58, 287, 72), ColdShape.Kind.Slant, 24, new Color(ColdTheme.Ink.r, ColdTheme.Ink.g, ColdTheme.Ink.b, .78f));
        var presenter = plate.gameObject.AddComponent<GuardAlertPresentation>(); presenter.panel = plate.rectTransform;
        presenter.visibility = plate.GetComponent<CanvasGroup>(); presenter.visibility.alpha = 0f; presenter.visibility.interactable = presenter.visibility.blocksRaycasts = false;
        ColdUI.Shape(ColdUI.Rect(plate.transform, "Marker", 30, 19, 19, 34), ColdShape.Kind.Slant, 12, ColdTheme.Alert);
        presenter.heading = ColdUI.Text(plate.transform, "Alert", "", 66, 17, 300, 38, 32, 600, ColdTheme.Text);
        presenter.seconds = ColdUI.Text(plate.transform, "Seconds", "", 215, 17, 60, 38, 32, 700, ColdTheme.Alert); return presenter;
    }

    void Show(string words, string left)
    {
        if (seconds.text != left) seconds.text = left;
        string key = words + left.Length; if (shown == key) return;
        shown = key; heading.text = words; float width = Mathf.Ceil(heading.GetPreferredValues(words, 9999, 38).x);
        seconds.rectTransform.anchoredPosition = new Vector2(66 + width + 22, seconds.rectTransform.anchoredPosition.y); panel.sizeDelta = new Vector2(66 + width + (left.Length > 0 ? 22 + 16 * left.Length : 0) + 42, 72);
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
            Show("Body found", remaining > 0f ? Mathf.CeilToInt(remaining).ToString() : "");
            endedHold = 4f;
        }
        else if (coordinator.BodyHeightenedRemaining > 0f)
        {
            Show("Guards on alert", "");
            endedHold = 4f;
        }
        else
        {
            if (wasSearching || changed) endedHold = 4f;
            endedHold = Mathf.Max(0f, endedHold - .2f);
            Show("Search over", "");
        }
        wasSearching = searching;
        visibility.alpha = searching || coordinator.BodyHeightenedRemaining > 0f || endedHold > 0f ? 1f : 0f;
    }
}
