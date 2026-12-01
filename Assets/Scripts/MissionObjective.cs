using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class MissionObjective : MonoBehaviour
{
    [Tooltip("Seconds to emphasize the briefing after its text is revealed.")]
    public float timer = 35f;
    [TextArea] public string Objectives;
    public TextMeshProUGUI objectiveText;
    public ObjectivePresentation presentation;

    public UnityEvent onStart;
    public UnityEvent onComplete;
    bool started;
    bool completed;
    public bool IsCompleted => completed;
    Coroutine legacyRoutine;

    void Start()
    {
        started = true;
        ShowObjective();
        onStart?.Invoke();
    }

    void OnEnable()
    {
        if (started && !completed) ShowObjective();
    }

    void OnDisable()
    {
        if (legacyRoutine != null) StopCoroutine(legacyRoutine);
        legacyRoutine = null;
    }

    public void ShowObjective()
    {
        if (completed) return;
        if (presentation == null && objectiveText != null)
            presentation = objectiveText.GetComponentInParent<ObjectivePresentation>(true);

        if (presentation != null)
            presentation.Present(this, Objectives, timer);
        else if (objectiveText != null && isActiveAndEnabled)
        {
            if (legacyRoutine != null) StopCoroutine(legacyRoutine);
            legacyRoutine = StartCoroutine(ShowLegacyText());
        }
    }

    public void TaskComplete()
    {
        if (completed || !GameManager.CanProgressInScene(gameObject.scene)) return;
        completed = true;
        if (legacyRoutine != null) StopCoroutine(legacyRoutine);
        legacyRoutine = null;
        if (presentation != null) presentation.Complete(this);
        // Gameplay advances immediately; the shared HUD owns the visual handoff.
        onComplete?.Invoke();
    }

    // Scenes with the old text-only HUD keep their existing timed presentation.
    IEnumerator ShowLegacyText()
    {
        objectiveText.text = Objectives ?? string.Empty;
        objectiveText.maxVisibleCharacters = 0;
        objectiveText.ForceMeshUpdate();
        int count = objectiveText.textInfo.characterCount;
        float visible = 0f;
        while (visible < count)
        {
            visible += Time.deltaTime * 48f;
            objectiveText.maxVisibleCharacters = Mathf.Min(count, Mathf.FloorToInt(visible));
            yield return null;
        }
        objectiveText.maxVisibleCharacters = int.MaxValue;
        yield return new WaitForSeconds(Mathf.Max(0f, timer));
        objectiveText.text = string.Empty;
        legacyRoutine = null;
    }
}
