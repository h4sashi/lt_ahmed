using UnityEngine;
using UnityEngine.EventSystems;

// One pointer owns the stick, leaving a second finger free for camera look or actions.
[RequireComponent(typeof(RectTransform))]
public class PlayerJoystick : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IDragHandler, IInitializePotentialDragHandler
{
    [SerializeField] PlayerScript player;
    [SerializeField] RectTransform knob;
    [SerializeField, Range(0f, 0.9f)] float deadZone = 0.12f;
    [SerializeField, Min(1f)] float returnSpeed = 20f;
    RectTransform rect;
    int? pointer;
    public Vector2 Value { get; private set; }

    bool CanUse => player != null && !player.enableClickToMove && player.CanAcceptGameplayInput;

    void Awake()
    {
        rect = (RectTransform)transform;
        if (knob == null) knob = transform.Find("Knob") as RectTransform;
        if (knob != null)
        {
            knob.anchorMin = knob.anchorMax = knob.pivot = Vector2.one * 0.5f;
            knob.anchoredPosition = Vector2.zero;
        }
    }

    public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;

    public void OnPointerDown(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || pointer.HasValue || !CanUse) return;
        pointer = data.pointerId;
        UpdateKnob(data);
    }

    public void OnDrag(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        if (!CanUse) { ResetInput(); return; }
        UpdateKnob(data);
    }

    void UpdateKnob(PointerEventData data)
    {
        if (knob == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect, data.position, data.pressEventCamera, out Vector2 local)) return;
        // The existing artwork uses a left-edge pivot. Its visual centre is rect.center, not zero.
        float radius = Mathf.Max(1f, Mathf.Min(rect.rect.width - knob.rect.width,
            rect.rect.height - knob.rect.height) * 0.5f);
        Vector2 raw = Vector2.ClampMagnitude((local - rect.rect.center) / radius, 1f);
        knob.anchoredPosition = raw * radius;
        float strength = Mathf.InverseLerp(deadZone, 1f, raw.magnitude);
        Value = raw.normalized * strength;
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (pointer == data.pointerId) ResetInput();
    }

    public void ResetInput()
    {
        pointer = null;
        Value = Vector2.zero;
    }

    void Update()
    {
        if (!CanUse) ResetInput();
        if (pointer.HasValue && pointer.Value >= 0)
        {
            bool alive = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.fingerId == pointer && touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled)
                    alive = true;
            }
            if (!alive) ResetInput();
        }
        if (!pointer.HasValue && knob != null)
            knob.anchoredPosition = Vector2.Lerp(knob.anchoredPosition, Vector2.zero,
                1f - Mathf.Exp(-returnSpeed * Time.unscaledDeltaTime));
    }

    void OnDisable()
    {
        ResetInput();
        if (knob != null) knob.anchoredPosition = Vector2.zero;
    }
    void OnApplicationFocus(bool focused) { if (!focused) ResetInput(); }
}
