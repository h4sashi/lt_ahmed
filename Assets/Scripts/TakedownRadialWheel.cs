using SleepySailor.Economy;
using System.Linq;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Tap to execute; hold, drag and release to choose an enabled paired takedown.</summary>
[RequireComponent(typeof(Button))]
public sealed class TakedownRadialWheel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IDragHandler, IInitializePotentialDragHandler, ICancelHandler, ISubmitHandler
{
    [Serializable]
    public sealed class Skill
    {
        public int animatorId;
        public Sprite plate;
        public Sprite icon;
    }

    [SerializeField] PlayerScript player;
    [SerializeField] Skill[] skills = {
        new Skill { animatorId = 2 }, new Skill { animatorId = 3 },
        new Skill { animatorId = 7 }, new Skill { animatorId = 5 }
    };
    [Header("Radial HUD artwork")]
    [SerializeField] Sprite selectedRim;
    [SerializeField] Sprite selectedPointer;
    [SerializeField] Sprite fanArc;
    [SerializeField] Sprite fanSpoke;
    [SerializeField] TMP_FontAsset font;
    [Header("Interaction")]
    [SerializeField] GameObject[] buttonsToHide = Array.Empty<GameObject>();
    [SerializeField, Min(0.1f)] float holdDuration = 0.35f;
    [SerializeField, Min(0.05f)] float animationDuration = 0.22f;
    [SerializeField, Min(100f)] float radius = 245f;
    [SerializeField, Min(50f)] float skillSize = 108f;
    [Header("Takedown availability")]
    [SerializeField] Color readyGlowColor = new Color(1f, 0.85f, 0.3f, 1f);
    [SerializeField, Min(0.1f)] float readyPulseSpeed = 1.5f;

    sealed class View
    {
        public RectTransform rect;
        public CanvasGroup group;
        public Button button;
        public Image rim, pointer;
        public TMP_Text label;
        public Vector2 destination;
        public float highlight;
        public bool available;
    }

    static readonly Color Gold = new Color(1f, 0.79f, 0.22f);
    View[] views;
    Button trigger;
    RectTransform triggerRect, overlay, wheel;
    Canvas canvas;
    CanvasGroup overlayGroup, guideGroup, triggerGroup;
    float triggerAlpha;
    bool triggerInteractable;
    Image holdRing;
    Image readyRim, readyHalo;
    float readyFade;
    TMP_Text hint;
    Image triggerIcon;
    Sprite originalIcon;
    Vector3 originalScale;
    Vector2 pointerPosition;
    Camera eventCamera;
    int activePointer = int.MinValue;
    int hovered = -1;
    bool holding, open, built, hiddenForStage;
    float pressedAt, reveal, feedbackUntil, equippedRadius;
    string feedback;
    GameObject[] hiddenButtons;
    bool[] previousButtonStates;

    public bool IsOpen => open;
    public bool IsTakedownReady { get; private set; }

    void Start() => Build();

    void Build()
    {
        if (built) return;
        trigger = GetComponent<Button>();
        triggerRect = (RectTransform)transform;
        originalScale = triggerRect.localScale;
        canvas = GetComponentInParent<Canvas>()?.rootCanvas;
        if (canvas == null || player == null) return;
        triggerGroup = GetComponent<CanvasGroup>();
        if (triggerGroup == null) triggerGroup = gameObject.AddComponent<CanvasGroup>();
        triggerAlpha = triggerGroup.alpha;
        triggerInteractable = triggerGroup.interactable;
        if (font == null) font = GetComponentInChildren<TMP_Text>(true)?.font;
        Transform icon = transform.Find("_ico");
        if (icon != null) triggerIcon = icon.GetComponent<Image>();
        if (triggerIcon != null) originalIcon = triggerIcon.sprite;

        overlay = Rect("Takedown Radial Overlay", canvas.transform, Vector2.zero, Vector2.zero);
        overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlayGroup = overlay.gameObject.AddComponent<CanvasGroup>();
        var backdrop = overlay.gameObject.AddComponent<Image>();
        backdrop.color = new Color(0, 0, 0, 0.035f);
        overlay.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (!holding) Cancel(); });
        wheel = Rect("Skill Fan", overlay, Vector2.zero, Vector2.zero);
        var guides = Rect("Guides", wheel, Vector2.zero, Vector2.zero);
        guideGroup = guides.gameObject.AddComponent<CanvasGroup>();
        Graphic("Fan Arc", guides, fanArc, new Vector2(-115, 72), new Vector2(220, 138));
        Graphic("Upper Spoke", guides, fanSpoke, new Vector2(0, 130), new Vector2(5, 72));
        // Reuse the existing attack control, showing only the pre-mission equipped moves.
        Skill[] artwork = skills;
        var moveArt = Resources.Load<SixPathStudios.TakedownsUI.TakedownShopCatalog>("TakedownShopCatalog");
        skills = TakedownLoadout.Equipped.Select(id => {
            var existing = Array.Find(artwork, skill => skill.animatorId == id);
            var thumbnail = moveArt?.packs?.Where(pack => pack.moves != null).SelectMany(pack => pack.moves).FirstOrDefault(move => move.animatorId == id)?.thumbnail;
            return new Skill { animatorId = id, plate = existing?.plate ?? artwork.FirstOrDefault()?.plate ?? selectedRim,
                icon = id == 0 ? originalIcon : existing?.icon ?? thumbnail };
        }).ToArray();
        views = new View[skills.Length];
        equippedRadius = TakedownFanLayout.Radius(views.Length, radius, skillSize);
        guides.gameObject.SetActive(views.Length > 2);
        for (int i = 0; i < views.Length; i++)
        {
            int index = i;
            var point = TakedownFanLayout.Position(i, views.Length, radius, skillSize);
            float angle = Mathf.Atan2(point.Y, point.X);
            var view = new View { destination = new Vector2(point.X, point.Y) };
            views[i] = view;
            view.rect = Rect("Skill " + skills[i].animatorId, wheel, Vector2.zero, Vector2.one * skillSize);
            view.group = view.rect.gameObject.AddComponent<CanvasGroup>();
            var plate = view.rect.gameObject.AddComponent<Image>(); plate.sprite = skills[i].plate; plate.preserveAspect = true;
            view.button = view.rect.gameObject.AddComponent<Button>();
            view.button.targetGraphic = plate; view.button.transition = Selectable.Transition.None;
            view.button.onClick.AddListener(() => Commit(index));
            Graphic("Icon", view.rect, skills[i].icon, new Vector2(0, 18), new Vector2(66, 49));
            view.label = Label("Skill Name", view.rect, new Vector2(0, -26), new Vector2(95, 36), 18);
            view.rim = Graphic("Selected Rim", view.rect, selectedRim, Vector2.zero, Vector2.one * (skillSize + 3));
            view.pointer = Graphic("Selected Pointer", view.rect, selectedPointer, -view.destination.normalized * (skillSize * 0.5f + 5), new Vector2(17, 19));
            view.pointer.rectTransform.localEulerAngles = new Vector3(0, 0, angle * Mathf.Rad2Deg - 90f);
            var events = view.rect.gameObject.AddComponent<EventTrigger>();
            Listen(events, EventTriggerType.PointerEnter, () => { if (open && !holding) hovered = index; });
            Listen(events, EventTriggerType.PointerExit, () => { if (!holding && hovered == index) hovered = -1; });
        }
        // Stretch around the parent's bounds: adding rect.center to a centered
        // anchor offsets the ring twice when the button has a noncentral pivot.
        readyHalo = ButtonRim("Takedown Ready Halo", 10f);
        readyRim = ButtonRim("Takedown Ready Rim", 3f);
        HideReadiness();
        holdRing = Graphic("Hold Progress", transform, selectedRim, Vector2.zero, Vector2.zero);
        holdRing.rectTransform.anchorMin = Vector2.zero;
        holdRing.rectTransform.anchorMax = Vector2.one;
        holdRing.rectTransform.offsetMin = Vector2.one * -2.5f;
        holdRing.rectTransform.offsetMax = Vector2.one * 2.5f;
        holdRing.type = Image.Type.Filled; holdRing.fillMethod = Image.FillMethod.Radial360;
        holdRing.fillOrigin = (int)Image.Origin360.Top; holdRing.fillAmount = 0;
        hint = Label("Takedown Hint", transform, new Vector2(-45, -20), new Vector2(250, 30), 13);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0);
        hint.color = Gold;
        built = true;
        overlay.gameObject.SetActive(false);
        RefreshSkills();
    }

    bool CanChooseSkill()
    {
        if (!player.CanUseTakedownControls || Time.timeScale <= 0f) return false;
        foreach (Skill skill in skills)
            if (skill.animatorId == 0 || player.GetAvailableTakedown(skill.animatorId) != null) return true;
        return false;
    }

    void RefreshSkills()
    {
        int firstAvailable = -1;
        bool selectionAvailable = false;
        for (int i = 0; i < views.Length; i++)
        {
            PairedTakedown option = player.GetAvailableTakedown(skills[i].animatorId);
            views[i].available = skills[i].animatorId == 0 || option != null;
            views[i].button.interactable = views[i].available;
            views[i].label.text = skills[i].animatorId == 0 ? "DEFAULT STAB" : option == null ? "UNAVAILABLE" : ShortName(option.displayName);
            if (!views[i].available) continue;
            if (firstAvailable < 0) firstAvailable = i;
            selectionAvailable |= player.SelectedTakedownId == skills[i].animatorId;
        }
        if (!selectionAvailable && firstAvailable >= 0)
            player.SelectTakedown(skills[firstAvailable].animatorId);
        UpdateTriggerIcon();
    }

    void Update()
    {
        if (!built) { Build(); return; }
        if (!player.CanUseTakedownControls || !trigger.IsInteractable() || Time.timeScale <= 0f)
        {
            if (open || holding) Cancel();
        }
        if (holding)
            for (int i = 0; i < Input.touchCount; i++)
                if (Input.GetTouch(i).fingerId == activePointer && Input.GetTouch(i).phase == TouchPhase.Canceled)
                    Cancel();
        if (holding && !open && Time.unscaledTime - pressedAt >= holdDuration)
            Open();
        if (open && Input.GetKeyDown(KeyCode.Escape)) Cancel();
        float speed = Time.unscaledDeltaTime / Mathf.Max(0.05f, animationDuration);
        reveal = Mathf.MoveTowards(reveal, open ? 1 : 0, speed);
        if (overlay.gameObject.activeSelf)
        {
            PlaceWheel();
            overlayGroup.alpha = Mathf.SmoothStep(0, 1, reveal);
            guideGroup.alpha = reveal * reveal;
            overlayGroup.blocksRaycasts = open;
            for (int i = 0; i < views.Length; i++)
            {
                View view = views[i];
                float t = Mathf.Clamp01((reveal - i * 0.045f) / (1f - i * 0.045f));
                float ease = 1f - Mathf.Pow(1f - t, 3);
                bool selected = hovered >= 0 ? hovered == i : player.SelectedTakedownId == skills[i].animatorId;
                view.highlight = Mathf.MoveTowards(view.highlight, selected && view.available ? 1 : 0, Time.unscaledDeltaTime * 10);
                view.rect.anchoredPosition = Vector2.Lerp(view.destination * 0.18f, view.destination, ease);
                view.rect.localScale = Vector3.one * (Mathf.Lerp(0.45f, 1f, ease) + view.highlight * 0.08f);
                view.group.alpha = t * (view.available ? 1f : 0.3f);
                view.rim.color = new Color(1, 1, 1, view.highlight);
                view.pointer.color = new Color(1, 1, 1, view.highlight);
                view.label.color = Color.Lerp(Color.white, Gold, view.highlight);
            }
            if (!open && reveal <= 0) overlay.gameObject.SetActive(false);
        }
        float pressScale = holding && !open ? 0.94f : 1f;
        triggerRect.localScale = Vector3.Lerp(triggerRect.localScale, originalScale * pressScale, 1f - Mathf.Exp(-18 * Time.unscaledDeltaTime));
        holdRing.fillAmount = holding && !open ? Mathf.Clamp01((Time.unscaledTime - pressedAt) / holdDuration) : 0;
        hint.text = Time.unscaledTime < feedbackUntil ? feedback : open ? "DRAG TO CHOOSE  /  RELEASE" : "";
    }

    public void OnPointerDown(PointerEventData data)
    {
        Build();
        if (!built || holding || data.button != PointerEventData.InputButton.Left || !player.CanUseTakedownControls || !trigger.IsInteractable() || Time.timeScale <= 0f) return;
        if (open) { Cancel(); return; }
        RefreshSkills();
        HideReadiness();
        activePointer = data.pointerId; holding = true; pressedAt = Time.unscaledTime;
        pointerPosition = data.position; eventCamera = data.pressEventCamera;
        player.SetTakedownSelectionOpen(true);
    }

    public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;
    public void OnDrag(PointerEventData data)
    {
        if (!holding || data.pointerId != activePointer) return;
        pointerPosition = data.position;
        if (open) hovered = HitSkill(pointerPosition);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (!holding || data.pointerId != activePointer) return;
        holding = false; activePointer = int.MinValue;
        if (open)
        {
            int index = HitSkill(data.position);
            if (index >= 0) Commit(index);
            else if (!RectTransformUtility.RectangleContainsScreenPoint(triggerRect, data.position, data.pressEventCamera)) Cancel();
            // Releasing on the main button leaves the wheel open for a second tap.
        }
        else
        {
            player.SetTakedownSelectionOpen(false);
            if (RectTransformUtility.RectangleContainsScreenPoint(triggerRect, data.position, data.pressEventCamera)) Execute();
        }
    }

    void Open()
    {
        RefreshSkills();
        if (Array.FindIndex(views, view => view.available) < 0)
        {
            Cancel(); ShowFeedback("NO ENABLED SKILLS"); return;
        }
        open = true; hovered = -1;
        HideOtherButtons();
        overlay.gameObject.SetActive(true); overlay.SetAsLastSibling();
        overlayGroup.blocksRaycasts = true;
        PlaceWheel(); hovered = HitSkill(pointerPosition);
    }

    int HitSkill(Vector2 screenPoint)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(wheel, screenPoint, eventCamera, out Vector2 point)) return -1;
        float nearest = skillSize * 0.75f; int result = -1;
        for (int i = 0; i < views.Length; i++)
        {
            float distance = Vector2.Distance(point, views[i].destination);
            if (views[i].available && distance < nearest) { nearest = distance; result = i; }
        }
        return result;
    }

    void Commit(int index)
    {
        if (!open || holding || !player.CanUseTakedownControls || !player.SelectTakedown(skills[index].animatorId)) return;
        ShowFeedback(ShortName(TakedownLoadout.Find(skills[index].animatorId).Name).Replace('\n', ' ') + " SELECTED");
        UpdateTriggerIcon(); Cancel();
    }

    void Execute()
    {
        if (!player.CanUseTakedownControls || Time.timeScale <= 0f) return;
        RefreshSkills();
        if (!player.TryExecuteSelectedTakedown()) ShowFeedback("GET CLOSE BEHIND AN ENEMY");
    }

    void UpdateTriggerIcon()
    {
        if (triggerIcon == null) return;
        int index = Array.FindIndex(skills, skill => skill.animatorId == player.SelectedTakedownId);
        triggerIcon.sprite = index >= 0 && skills[index].icon != null ? skills[index].icon : originalIcon;
    }

    void LateUpdate()
    {
        if (!built) return;
        // The hold button takes this corner of the screen while a takedown can still be saved.
        bool staged = player.IsTakedownFailing || player.IsSecondaryTakedown;
        if (staged != hiddenForStage)
        {
            hiddenForStage = staged;
            if (staged) HideOtherButtons(); else RestoreOtherButtons();
        }
        if (staged)
        {
            HideReadiness();
            triggerGroup.interactable = false;
            triggerGroup.alpha = 0f;
            return;
        }
        triggerGroup.interactable = triggerInteractable && CanChooseSkill();
        // Evaluate after actors move/turn. Holding the button still opens the wheel anywhere.
        if (open || holding || !player.CanAcceptGameplayInput || !trigger.IsInteractable())
        {
            HideReadiness();
            triggerGroup.alpha = triggerAlpha * (trigger.IsInteractable() && (open || holding) ? 1f : .35f);
            return;
        }
        IsTakedownReady = player.TryGetSelectedTakedownTarget(out _);
        triggerGroup.alpha = triggerAlpha * (IsTakedownReady ? 1f : .35f);
        readyFade = Mathf.MoveTowards(readyFade, IsTakedownReady ? 1f : 0f, Time.unscaledDeltaTime * 10f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * readyPulseSpeed * Mathf.PI * 2f);
        Color color = readyGlowColor;
        color.a *= readyFade * Mathf.Lerp(0.65f, 1f, pulse);
        readyRim.color = color;
        color.a *= Mathf.Lerp(0.25f, 0.45f, pulse);
        readyHalo.color = color;
    }

    Image ButtonRim(string name, float margin)
    {
        Image image = Graphic(name, transform, selectedRim, Vector2.zero, Vector2.zero);
        image.rectTransform.anchorMin = Vector2.zero;
        image.rectTransform.anchorMax = Vector2.one;
        image.rectTransform.offsetMin = Vector2.one * -margin;
        image.rectTransform.offsetMax = Vector2.one * margin;
        return image;
    }

    void HideReadiness()
    {
        IsTakedownReady = false;
        readyFade = 0f;
        if (readyRim != null) readyRim.color = Color.clear;
        if (readyHalo != null) readyHalo.color = Color.clear;
    }

    public void Cancel()
    {
        open = holding = false; hovered = -1; activePointer = int.MinValue;
        RestoreOtherButtons();
        if (player != null) player.SetTakedownSelectionOpen(false);
        if (overlayGroup != null) overlayGroup.blocksRaycasts = false;
    }

    void HideOtherButtons()
    {
        if (hiddenButtons != null) return;
        hiddenButtons = (GameObject[])buttonsToHide.Clone();
        previousButtonStates = new bool[hiddenButtons.Length];
        for (int i = 0; i < hiddenButtons.Length; i++)
        {
            GameObject button = hiddenButtons[i];
            if (button == null || button == gameObject) continue;
            previousButtonStates[i] = button.activeSelf;
            button.SetActive(false);
        }
    }

    void RestoreOtherButtons()
    {
        if (hiddenButtons == null) return;
        GameObject[] buttons = hiddenButtons;
        hiddenButtons = null;
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] != null && buttons[i] != gameObject)
                buttons[i].SetActive(previousButtonStates[i]);
    }
    public void OnCancel(BaseEventData data) => Cancel();
    public void OnSubmit(BaseEventData data)
    {
        Build();
        if (!built || !trigger.IsInteractable()) return;
        if (open || holding) Cancel(); else Execute();
    }
    void OnApplicationFocus(bool focus) { if (!focus) Cancel(); }
    void OnApplicationPause(bool paused) { if (paused) Cancel(); }
    void OnDisable()
    {
        HideReadiness();
        Cancel(); reveal = 0;
        if (overlay != null) overlay.gameObject.SetActive(false);
        if (triggerRect != null) triggerRect.localScale = originalScale;
        if (holdRing != null) holdRing.fillAmount = 0;
    }
    void OnDestroy() { if (overlay != null) Destroy(overlay.gameObject); }
    void ShowFeedback(string message) { feedback = message; feedbackUntil = Time.unscaledTime + 1.8f; }

    void PlaceWheel()
    {
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 center = RectTransformUtility.WorldToScreenPoint(camera, triggerRect.TransformPoint(triggerRect.rect.center));
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, center, camera, out Vector2 local);
        wheel.anchoredPosition = local;
        // Keep the fan within the device safe area while preserving the button as its origin.
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, Screen.safeArea.min, camera, out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, Screen.safeArea.max, camera, out Vector2 max);
        float reach = equippedRadius + skillSize * 0.65f;
        float scale = Mathf.Min(1f, (local.x - min.x - 10) / reach, (max.y - local.y - 10) / reach);
        wheel.localScale = Vector3.one * Mathf.Clamp(scale, 0.35f, 1f);
    }

    static string ShortName(string name)
    {
        string value = (name ?? "TAKEDOWN").Replace("Hand To Hand ", "").Replace("Grab Flip ", "").ToUpperInvariant();
        int split = value.LastIndexOf(' ');
        return split > 0 ? value.Substring(0, split) + "\n" + value.Substring(split + 1) : value;
    }
    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
    }
    static Image Graphic(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size)
    {
        var image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
        image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
        if (sprite == null) image.enabled = false;
        return image;
    }
    TMP_Text Label(string name, Transform parent, Vector2 position, Vector2 size, float fontSize)
    {
        var label = Rect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.fontSize = fontSize; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
        label.enableAutoSizing = true; label.fontSizeMin = fontSize - 3; label.fontSizeMax = fontSize;
        label.textWrappingMode = TextWrappingModes.NoWrap; return label;
    }
    static void Listen(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction action)
    {
        var entry = new EventTrigger.Entry { eventID = type }; entry.callback.AddListener(_ => action()); trigger.triggers.Add(entry);
    }
}
