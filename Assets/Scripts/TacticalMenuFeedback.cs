using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class TacticalMenuFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    RectTransform rect;
    Button button;
    CanvasGroup group;
    Vector3 layoutScale;
    float revealAt, reveal, emphasis = 1f;
    bool hover, selected, pressed;
    public bool ReducedMotion { get; set; }

    void Awake()
    {
        rect = (RectTransform)transform;
        button = GetComponent<Button>();
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        layoutScale = rect.localScale;
    }

    public void SetLayoutScale(float scale)
    {
        if (rect == null) Awake();
        layoutScale = Vector3.one * scale;
        rect.localScale = layoutScale;
    }

    public void Reveal(float delay)
    {
        if (group == null) Awake();
        revealAt = Time.unscaledTime + delay;
        reveal = 0f;
        group.alpha = ReducedMotion ? 1f : 0f;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (Time.unscaledTime >= revealAt) reveal = Mathf.MoveTowards(reveal, 1f, dt / .24f);
        group.alpha = ReducedMotion ? 1f : 1f - Mathf.Pow(1f - reveal, 3f);
        float target = !button.IsInteractable() || ReducedMotion ? 1f : pressed ? .985f : hover || selected ? 1.015f : 1f;
        emphasis = Mathf.Lerp(emphasis, target, 1f - Mathf.Exp(-22f * dt));
        // Fade pages in without changing their authored control sizes.
        rect.localScale = layoutScale * emphasis;
    }

    void OnDisable()
    {
        hover = selected = pressed = false;
        emphasis = 1f;
        if (rect != null) rect.localScale = layoutScale;
        if (group != null) group.alpha = 1f;
    }
    public void OnPointerEnter(PointerEventData e) => hover = true;
    public void OnPointerExit(PointerEventData e) { hover = false; pressed = false; }
    public void OnPointerDown(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) pressed = true; }
    public void OnPointerUp(PointerEventData e) => pressed = false;
    public void OnSelect(BaseEventData e) => selected = true;
    public void OnDeselect(BaseEventData e) { selected = false; pressed = false; }
}
