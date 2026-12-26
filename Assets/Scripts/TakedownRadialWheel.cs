using SleepySailor.ColdStateUI;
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
    [Header("Interaction")]
    [SerializeField] GameObject[] buttonsToHide = Array.Empty<GameObject>();
    [SerializeField, Min(0.1f)] float holdDuration = 0.35f;
    [SerializeField, Min(0.05f)] float animationDuration = 0.22f;

    // The design's numbers, on its 780-unit-tall page.
    const float Radius = 232, Tile = 136, Chosen = 1.12f, Main = 172;

    sealed class View
    {
        public RectTransform rect;
        public CanvasGroup group;
        public Button button;
        public ColdShape plate, line;
        public ColdArt art;
        public string name, detail;
        public Vector2 destination;
        public float highlight;
        public bool available;
    }

    View[] views;
    Button trigger;
    RectTransform triggerRect, overlay, wheel;
    Canvas canvas;
    CanvasGroup overlayGroup, triggerGroup;
    bool triggerInteractable;
    ColdShape plate, holdRing, openRing;
    ColdArt triggerArt;
    float readyFade;
    TMP_Text hint, moveName, moveDetail;
    Texture shownArt;
    Sprite originalIcon;
    Vector3 originalScale;
    Vector2 pointerPosition;
    Camera eventCamera;
    int activePointer = int.MinValue;
    int hovered = -1;
    bool holding, open, built, hiddenForStage;
    float pressedAt, reveal, feedbackUntil;
    string feedback;
    GameObject[] hiddenButtons;
    bool[] previousButtonStates;

    public bool IsOpen => open;
    public bool IsTakedownReady { get; private set; }

    void Start() => Build();

    void Build()
    {
        if (built) return;
        ColdHud.For(gameObject.scene); // The button takes its new place and plate first.
        trigger = GetComponent<Button>();
        triggerRect = (RectTransform)transform;
        originalScale = triggerRect.localScale;
        canvas = GetComponentInParent<Canvas>()?.rootCanvas;
        if (canvas == null || player == null) return;
        triggerGroup = GetComponent<CanvasGroup>();
        if (triggerGroup == null) triggerGroup = gameObject.AddComponent<CanvasGroup>();
        triggerInteractable = triggerGroup.interactable;
        plate = trigger.targetGraphic as ColdShape;
        if (plate == null) plate = ColdHud.Plate(triggerRect, ColdShape.Kind.Circle, 0, Dark(.72f));
        // The plate shows readiness itself, so the button must not fade it as well.
        trigger.transition = Selectable.Transition.None;
        if (transform.Find("_ico") is Transform old && old.TryGetComponent(out Image image)) originalIcon = image.sprite;
        triggerArt = ColdHud.Centre(transform, "Move", ColdUI.Kit?.takedown, 104, 95);
        if (triggerArt.Picture == null) triggerArt.Set(originalIcon);

        overlay = Rect("Takedown Radial Overlay", canvas.transform, Vector2.zero, Vector2.zero);
        overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        overlayGroup = overlay.gameObject.AddComponent<CanvasGroup>();
        var backdrop = ColdUI.Shape(overlay, ColdShape.Kind.Box, 0, new Color(0, 0, 0, .3f)); backdrop.raycastTarget = true;
        overlay.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (!holding) Cancel(); });
        wheel = Rect("Skill Fan", overlay, Vector2.zero, Vector2.zero);
        // Only the moves equipped before the mission.
        Skill[] artwork = skills;
        var catalog = Resources.Load<SixPathStudios.TakedownsUI.TakedownShopCatalog>("TakedownShopCatalog");
        var ids = TakedownLoadout.Equipped; skills = ids.Select(id => Array.Find(artwork, skill => skill.animatorId == id) ?? new Skill { animatorId = id }).ToArray();
        views = new View[skills.Length]; var lines = Rect("Lines", wheel, Vector2.zero, Vector2.zero);
        for (int i = 0; i < views.Length; i++)
        {
            int index = i, id = skills[i].animatorId; var point = TakedownFanLayout.Position(i, views.Length, Radius, Tile);
            var move = catalog?.packs?.Where(pack => pack.moves != null).SelectMany(pack => pack.moves).FirstOrDefault(item => item.animatorId == id);
            var view = views[i] = new View { destination = new Vector2(point.X, point.Y), name = id == 0 ? "DEFAULT STAB" : TakedownLoadout.Find(id).Name.ToUpperInvariant(), detail = id == 0 ? "Blade" : MissionLoadoutScreen.MoveDetail(move, id) };
            Vector2 way = view.destination.normalized; var line = Rect("Line", lines, way * (Radius * .5f + 9), new Vector2(Radius - Tile * .5f - Main * .5f, 5)); line.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg); view.line = ColdUI.Shape(line, ColdShape.Kind.Box, 0, ColdTheme.Muted);
            view.rect = Rect("Skill " + id, wheel, Vector2.zero, Vector2.one * Tile); view.group = view.rect.gameObject.AddComponent<CanvasGroup>();
            view.plate = ColdUI.Shape(view.rect, ColdShape.Kind.Circle, 0, Dark(.88f)); view.plate.raycastTarget = true;
            view.art = ColdHud.Centre(view.rect, "Move", ColdUI.Kit?.Silhouette(id), 96, 96); if (view.art.Picture == null) view.art.Set(skills[i].icon != null ? skills[i].icon : move != null ? move.thumbnail : originalIcon);
            view.button = view.rect.gameObject.AddComponent<Button>(); view.button.targetGraphic = view.plate; view.button.transition = Selectable.Transition.None; view.button.onClick.AddListener(() => Commit(index));
        }
        moveName = Words("Move Name", 72, 800, true, 640, 86); moveDetail = Words("Move Detail", 34, 500, false, 640, 42);
        holdRing = Ring("Hold Progress"); holdRing.Amount = 0; openRing = Ring("Open Ring"); openRing.enabled = false;
        hint = ColdUI.Text(transform, "Takedown Hint", "", 0, 0, 420, 34, 26, 600, ColdTheme.Text, false, TextAlignmentOptions.MidlineRight);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(1, 0); hint.rectTransform.pivot = new Vector2(1, 1); hint.rectTransform.anchoredPosition = new Vector2(0, -6);
        built = true;
        overlay.gameObject.SetActive(false);
        RefreshSkills(); HideReadiness();
    }
    static Color Dark(float alpha) { var color = ColdTheme.Ink; color.a = alpha; return color; }
    ColdShape Ring(string name)
    {
        var rect = Rect(name, transform, Vector2.zero, Vector2.one * (Main + 14)); return ColdUI.Shape(rect, ColdShape.Kind.Ring, 6, ColdTheme.Yellow);
    }
    TMP_Text Words(string name, float size, int weight, bool italic, float w, float h)
    {
        var text = ColdUI.Text(wheel, name, "", 0, 0, w, h, size, weight, ColdTheme.Text, italic, TextAlignmentOptions.MidlineRight); var rect = text.rectTransform; rect.anchorMin = rect.anchorMax = Vector2.one * .5f; rect.pivot = new Vector2(1, .5f); return text;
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
            if (!views[i].available) continue;
            if (firstAvailable < 0) firstAvailable = i;
            selectionAvailable |= player.SelectedTakedownId == skills[i].animatorId;
        }
        if (!selectionAvailable && firstAvailable >= 0)
            player.SelectTakedown(skills[firstAvailable].animatorId);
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
            overlayGroup.blocksRaycasts = open;
            int chosen = -1;
            for (int i = 0; i < views.Length; i++)
            {
                View view = views[i];
                float t = Mathf.Clamp01((reveal - i * 0.045f) / (1f - i * 0.045f));
                float ease = 1f - Mathf.Pow(1f - t, 3);
                bool selected = view.available && (hovered >= 0 ? hovered == i : player.SelectedTakedownId == skills[i].animatorId);
                if (selected) chosen = i;
                view.highlight = Mathf.MoveTowards(view.highlight, selected ? 1 : 0, Time.unscaledDeltaTime * 10);
                view.rect.anchoredPosition = Vector2.Lerp(view.destination * 0.18f, view.destination, ease);
                view.rect.localScale = Vector3.one * Mathf.Lerp(0.45f, 1f, ease) * Mathf.Lerp(1, Chosen, view.highlight);
                view.group.alpha = t * (view.available ? 1f : 0.3f);
                view.plate.color = Color.Lerp(Dark(.88f), ColdTheme.Yellow, view.highlight); view.art.color = Color.Lerp(ColdTheme.Text, ColdTheme.Ink, view.highlight);
                var line = Color.Lerp(ColdTheme.Muted, ColdTheme.Yellow, view.highlight); line.a = Mathf.Lerp(.3f, 1, view.highlight) * t; view.line.color = line;
            }
            Describe(chosen);
            if (!open && reveal <= 0) overlay.gameObject.SetActive(false);
        }
        float pressScale = holding && !open ? 0.94f : 1f;
        triggerRect.localScale = Vector3.Lerp(triggerRect.localScale, originalScale * pressScale, 1f - Mathf.Exp(-18 * Time.unscaledDeltaTime));
        holdRing.Amount = holding && !open ? Mathf.Clamp01((Time.unscaledTime - pressedAt) / holdDuration) : 0; openRing.enabled = open;
        hint.text = Time.unscaledTime < feedbackUntil ? feedback : "";
    }

    // The chosen move's name and length stand to the left of the fan, level with it.
    void Describe(int index)
    {
        moveName.enabled = moveDetail.enabled = index >= 0; if (index < 0) return;
        var view = views[index]; if (moveName.text != view.name) { moveName.text = view.name; moveDetail.text = view.detail; }
        moveName.rectTransform.anchoredPosition = new Vector2(-326, view.destination.y - 6); moveDetail.rectTransform.anchoredPosition = new Vector2(-326, view.destination.y - 71);
        ShowOnButton(view.art);
    }
    void ShowOnButton(ColdArt move)
    {
        var picture = move != null ? move.Picture : ColdUI.Kit?.takedown; if (picture == null || picture == shownArt) return;
        shownArt = picture; triggerArt.Set(picture); triggerArt.rectTransform.sizeDelta = move != null ? Vector2.one * 118 : new Vector2(104, 95);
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
            else Cancel(); // Letting go in the middle changes nothing.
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
            Cancel(); ShowFeedback("No takedown is ready"); return;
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
        float nearest = Tile * 0.75f; int result = -1;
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
        Cancel();
        // Sliding to a move uses it straight away. With no guard in reach it simply becomes the starting move.
        if (player.CanUseTakedownControls && player.TryGetSelectedTakedownTarget(out _)) player.TryExecuteSelectedTakedown();
    }

    void Execute()
    {
        if (!player.CanUseTakedownControls || Time.timeScale <= 0f) return;
        RefreshSkills();
        if (!player.TryExecuteSelectedTakedown()) ShowFeedback("Get close behind a guard");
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
        triggerGroup.interactable = triggerInteractable && CanChooseSkill(); triggerGroup.alpha = 1f;
        if (!open && reveal <= 0) ShowOnButton(null);
        // Evaluate after actors move/turn. Holding the button still opens the wheel anywhere.
        if (open || holding || !player.CanAcceptGameplayInput || !trigger.IsInteractable())
        {
            HideReadiness();
            if (open || holding) triggerArt.color = ColdTheme.Text;
            return;
        }
        IsTakedownReady = player.TryGetSelectedTakedownTarget(out _);
        readyFade = Mathf.MoveTowards(readyFade, IsTakedownReady ? 1f : 0f, Time.unscaledDeltaTime * 10f); PaintReadiness();
    }

    // Solid yellow with a guard in reach, a dim plate without one.
    void PaintReadiness()
    {
        var dim = ColdTheme.Text; dim.a = .38f; plate.color = Color.Lerp(Dark(.72f), ColdTheme.Yellow, readyFade); triggerArt.color = Color.Lerp(dim, ColdTheme.Ink, readyFade);
    }
    void HideReadiness() { IsTakedownReady = false; readyFade = 0f; if (built) PaintReadiness(); }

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
        hiddenButtons = buttonsToHide.Concat(ColdHud.For(gameObject.scene).Others).Where(item => item != null).Distinct().ToArray();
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
        if (holdRing != null) holdRing.Amount = 0;
    }
    void OnDestroy() { if (overlay != null) Destroy(overlay.gameObject); }
    void ShowFeedback(string message) { feedback = message; feedbackUntil = Time.unscaledTime + 1.8f; }

    void PlaceWheel()
    {
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 center = RectTransformUtility.WorldToScreenPoint(camera, triggerRect.TransformPoint(triggerRect.rect.center));
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, center, camera, out Vector2 local);
        wheel.anchoredPosition = local;
        // Drawn at the button's own size, and smaller only if the fan would leave the safe area.
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, Screen.safeArea.min, camera, out Vector2 min);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(overlay, Screen.safeArea.max, camera, out Vector2 max);
        float unit = triggerRect.rect.width * triggerRect.lossyScale.x / Mathf.Max(.0001f, overlay.lossyScale.x) / Main;
        float reach = Radius + Tile * 0.6f;
        wheel.localScale = Vector3.one * Mathf.Max(.2f, Mathf.Min(unit, (local.x - min.x - 10) / reach, (max.y - local.y - 10) / reach));
    }

    static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = position; rect.sizeDelta = size; return rect;
    }
}
