using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// One finger owns the aim stick. Release after dragging to throw; return to centre to cancel.
[RequireComponent(typeof(Button))]
public sealed class StoneThrowButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IDragHandler, IInitializePotentialDragHandler, ICancelHandler
{
    [SerializeField] StoneThrow thrower;
    [SerializeField, Min(10f)] float dragRadius = 90f;
    [SerializeField, Range(.05f, .5f)] float deadZone = .15f;
    int? pointer;
    Vector2 pressPosition, value;
    RectTransform icon;
    Vector2 iconRest;
    Button button;
    CanvasGroup group;
    TMP_Text hint;

    public void Bind(StoneThrow owner) => thrower = owner;
    void Awake()
    {
        button = GetComponent<Button>();
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        icon = transform.Find("_ico") as RectTransform;
        if (icon != null) iconRest = icon.anchoredPosition;
        var label = new GameObject("Stone Aim Hint", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(transform, false);
        hint = label.GetComponent<TMP_Text>(); hint.fontSize = 18; hint.alignment = TextAlignmentOptions.Center;
        hint.color = new Color(1f, .83f, .35f); hint.raycastTarget = false;
        var existing = GetComponentInChildren<TMP_Text>();
        if (existing != hint && existing != null) hint.font = existing.font;
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(.5f, 1f);
        hint.rectTransform.anchoredPosition = new Vector2(-60f, 38f);
        hint.rectTransform.sizeDelta = new Vector2(260f, 60f);
        hint.gameObject.SetActive(false);
    }
    public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;
    public void OnPointerDown(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || pointer.HasValue || thrower == null ||
            !thrower.BeginAim()) return;
        pointer = data.pointerId; pressPosition = data.position; value = Vector2.zero;
        hint.gameObject.SetActive(true);
        hint.text = "DRAG TO AIM\nCENTRE TO CANCEL";
    }
    public void OnDrag(PointerEventData data)
    {
        if (pointer != data.pointerId || thrower == null) return;
        // Work in button space so the aiming radius follows the player's chosen HUD size.
        var rect = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out var current) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, pressPosition, data.pressEventCamera, out var start)) return;
        value = Vector2.ClampMagnitude((current - start) / Mathf.Max(1f, dragRadius), 1f);
        thrower.SetAim(value.magnitude >= deadZone ? value : Vector2.zero);
        if (icon != null) icon.anchoredPosition = iconRest + value * 32f;
        hint.text = value.magnitude < deadZone ? "DRAG TO AIM\nCENTRE TO CANCEL" :
            (thrower.HasLanding ? $"{thrower.AimDistance:0.0} m • RELEASE TO THROW" : "NO LANDING SURFACE") + "\nCENTRE TO CANCEL";
    }
    public void OnPointerUp(PointerEventData data)
    {
        if (pointer != data.pointerId) return;
        // A cancelled touch must never become a throw.
        bool cancelled = false;
        for (int i = 0; i < Input.touchCount; i++)
            if (Input.GetTouch(i).fingerId == data.pointerId && Input.GetTouch(i).phase == TouchPhase.Canceled) cancelled = true;
        if (!cancelled && value.magnitude >= deadZone && thrower != null) thrower.Release();
        else if (thrower != null) thrower.CancelAim();
        ResetVisuals();
    }
    void Update()
    {
        bool available = thrower != null && (thrower.CanBeginAim || thrower.IsAiming);
        button.interactable = available; group.interactable = available;
        group.alpha = available ? 1f : .35f;
        if (!pointer.HasValue) return;
        if (thrower == null || !thrower.IsAiming) { Cancel(); return; }
        if (pointer.Value < 0) return;
        bool alive = false;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.fingerId == pointer.Value && touch.phase != TouchPhase.Canceled) alive = true;
            // Ended stays owned until EventSystem delivers OnPointerUp this frame.
        }
        if (!alive) Cancel();
    }
    void ResetVisuals()
    {
        pointer = null; value = Vector2.zero;
        if (icon != null) icon.anchoredPosition = iconRest;
        if (hint != null) hint.gameObject.SetActive(false);
    }
    void Cancel() { if (thrower != null) thrower.CancelAim(); ResetVisuals(); }
    public void OnCancel(BaseEventData data) => Cancel();
    void OnDisable() => Cancel();
    void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
}
