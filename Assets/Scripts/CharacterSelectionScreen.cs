using System;
using SleepySailor.Economy;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Native, editable character selection UI. Dossier ratings describe the UI;
/// they do not change the gameplay balance or the order of saved character indices.</summary>
public class CharacterSelectionScreen : MonoBehaviour
{
    [Serializable]
    public class Dossier
    {
        public string role;
        [TextArea] public string description;
        public int level, attack, defense, mobility, control;
        public Rect portrait;
    }
    [Serializable]
    public class RosterRow
    {
        public RectTransform root;
        public Button button;
        public RawImage background, portrait;
        public TMP_Text name, role, level, state;
    }

    public Texture2D atlas, backdrop;
    public TMP_FontAsset regularFont, boldFont;
    public Dossier[] dossiers;
    [Header("3D Character Preview")]
    [SerializeField] CharacterModelPreview.Settings previewSettings = new CharacterModelPreview.Settings();
    [Header("Screen References")]
    [SerializeField] RectTransform frame, content;
    [SerializeField] ScrollRect roster;
    [SerializeField] Scrollbar scrollbar;
    [SerializeField] RosterRow[] rows;
    [SerializeField] Button[] tabs, skills;
    [SerializeField] Button back, shop, squad, settings, addCurrency, select;
    [SerializeField] TMP_Text title, roleTag, description, specialties, count, balance, actionLabel, notice;
    [SerializeField] TMP_Text[] statValues;
    [SerializeField] RawImage[] statFills;
    [SerializeField] RawImage hero, modelImage, equippedCheck;
    [SerializeField] RectTransform detailPanel;

    CharacterSelector selector;
    NewMenuManager manager;
    int filter;
    Vector2 lastSize;
    Rect lastSafe;
    bool bound;
    CharacterModelPreview modelPreview;
    static readonly Color Gold = new Color(1f, .82f, .08f);
    static readonly Color Muted = new Color(.65f, .66f, .65f);
    static readonly Rect SelectedRow = new Rect(279, 350, 414, 110);
    static readonly Rect IdleRow = new Rect(279, 478, 414, 91);

    public int VisibleCount { get; private set; }
    public int ActiveFilter => filter;
    public Button SelectControl => select;
    public ScrollRect Roster => roster;

    public void Show(CharacterSelector source, NewMenuManager owner, int preview = -1)
    {
        selector = source;
        manager = owner;
        gameObject.SetActive(true);
        Bind();
        selector.PresentationOwnsInput = true;
        selector.Changed += Refresh;
        if (CurrencyManager.Instance != null) CurrencyManager.Instance.OnCurrencyChanged += RefreshBalance;
        filter = 0;
        selector.PreviewCharacter(preview >= 0 ? preview : selector.SavedIndex);
        Filter(0);
        RefreshBalance(CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentCurrency : 0);
        Layout();
        ScrollToSelection();
    }

    public void Hide()
    {
        if (selector != null) { selector.Changed -= Refresh; selector.PresentationOwnsInput = false; }
        if (CurrencyManager.Instance != null) CurrencyManager.Instance.OnCurrencyChanged -= RefreshBalance;
        modelPreview?.Clear();
        gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (selector != null) selector.Changed -= Refresh;
        if (CurrencyManager.Instance != null) CurrencyManager.Instance.OnCurrencyChanged -= RefreshBalance;
        modelPreview?.Dispose();
    }
    void OnDisable() { modelPreview?.Clear(); }

    void Bind()
    {
        if (bound) return;
        bound = true;
        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            rows[i].button.onClick.AddListener(() => Preview(index));
        }
        for (int i = 0; i < tabs.Length; i++) { int index = i; tabs[i].onClick.AddListener(() => Filter(index)); }
        back.onClick.AddListener(() => manager.OnAction("Back"));
        shop.onClick.AddListener(() => manager.OnAction("Shop"));
        squad.onClick.AddListener(() => ShowNotice("Choose an operative from the roster to inspect their dossier."));
        settings.onClick.AddListener(() => manager.OnAction("Settings"));
        addCurrency.onClick.AddListener(() => manager.OnAction("Shop"));
        select.onClick.AddListener(Confirm);
        string[] tips = { "FIELDCRAFT  /  Move quickly between cover and extraction points.", "PRECISION  /  Line up your approach before engaging a target.", "RECON  /  Observe enemy patrols and plan your route." };
        for (int i = 0; i < skills.Length; i++) { string tip = tips[i]; skills[i].onClick.AddListener(() => ShowNotice(tip)); }
    }

    public void Preview(int index)
    {
        if (selector == null || manager.IsTransitioning) return;
        notice.text = "";
        selector.PreviewCharacter(index);
        ScrollToSelection();
    }

    public void Filter(int index)
    {
        filter = Mathf.Clamp(index, 0, 3);
        VisibleCount = 0;
        for (int i = 0; i < rows.Length; i++)
        {
            bool visible = i < selector.characters.Length && (filter == 0 || dossiers[i].role == Role(filter));
            rows[i].root.gameObject.SetActive(visible);
            if (!visible) continue;
            Put(rows[i].root, 0, VisibleCount * 121, 548, 110);
            VisibleCount++;
        }
        content.sizeDelta = new Vector2(548, Mathf.Max(474, VisibleCount * 121 - 11));
        roster.StopMovement();
        Canvas.ForceUpdateCanvases();
        content.anchoredPosition = Vector2.zero;
        roster.verticalNormalizedPosition = 1f;
        for (int i = 0; i < tabs.Length; i++)
        {
            var art = tabs[i].GetComponent<RawImage>();
            Crop(art, i == filter ? new Rect(17,133,163,65) : new Rect(195,137,174,60));
            tabs[i].GetComponentInChildren<TMP_Text>().color = i == filter ? Color.black : Color.white;
        }
        count.text = VisibleCount + " / " + selector.characters.Length + "   C H A R A C T E R S";
        Refresh();
        ScrollToSelection();
    }

    void ScrollToSelection()
    {
        if (selector == null || selector.CurrentIndex >= rows.Length) return;
        var row = rows[selector.CurrentIndex].root;
        if (!row.gameObject.activeSelf) return;
        Canvas.ForceUpdateCanvases();
        float height = roster.viewport.rect.height;
        float overflow = Mathf.Max(0, content.rect.height - height);
        if (overflow <= 0) return;
        float top = -row.anchoredPosition.y, bottom = top + row.rect.height;
        float offset = content.anchoredPosition.y;
        float target = top < offset ? top : bottom > offset + height ? bottom - height : offset;
        roster.StopMovement();
        roster.verticalNormalizedPosition = 1f - Mathf.Clamp01(target / overflow);
    }

    static string Role(int index) => index == 1 ? "OPERATIVE" : index == 2 ? "SPECIALIST" : "SUPPORT";

    void RefreshBalance(int amount) { balance.text = amount.ToString("N0"); }

    void Refresh()
    {
        if (selector == null || selector.characters.Length == 0) return;
        int index = selector.CurrentIndex;
        var character = selector.characters[index];
        var data = dossiers[index];
        title.text = character.name;
        roleTag.text = data.role;
        description.text = data.description + "\n\nAppearance only. Operatives share combat, movement and health.";
        specialties.text = data.role == "SUPPORT" ? "FIELD SUPPORT    //    RECOVERY    //    INTEL" : data.role == "SPECIALIST" ? "SPECIAL OPERATIONS    //    PRECISION    //    RECON" : "FIELD OPERATIVE    //    INFILTRATION    //    RECON";
        int[] values = { data.attack, data.defense, data.mobility, data.control };
        for (int i = 0; i < 4; i++)
        {
            statValues[i].text = "BASE";
            statFills[i].rectTransform.sizeDelta = new Vector2(198 * .5f, 9);
        }
        for (int i = 0; i < rows.Length && i < selector.characters.Length; i++)
        {
            bool active = i == index;
            Crop(rows[i].background, active ? SelectedRow : IdleRow);
            rows[i].role.color = active ? Gold : Muted;
            if (selector.characters[i].portrait != null)
            {
                rows[i].portrait.texture = selector.characters[i].portrait;
                rows[i].portrait.uvRect = new Rect(0, 0, 1, 1);
            }
            rows[i].state.text = selector.IsPurchased(i) ? (selector.SavedIndex == i ? "EQUIPPED" : "") : GameShop.Price("character:" + selector.characters[i].id);
            rows[i].state.color = active ? Gold : Muted;
        }
        bool owned = selector.IsPurchased(index);
        bool equipped = owned && selector.SavedIndex == index;
        equippedCheck.gameObject.SetActive(equipped);
        actionLabel.text = equipped ? "SELECTED" : owned ? "SELECT OPERATIVE" : GameShop.ActionLabel("character:" + character.id);
        select.interactable = !equipped && (owned || GameShop.CanPurchase("character:" + character.id));
        if (string.IsNullOrEmpty(notice.text)) notice.text = GameShop.Status("character:" + character.id);
        // CharacterSelector owns the body/accessory activation on PlayerCharacterSelect.
        // Composite those live scene renderers over the existing outpost background.
        if (hero != null) hero.gameObject.SetActive(false);
        modelImage.gameObject.SetActive(true);
        if (modelPreview == null) modelPreview = new CharacterModelPreview();
        modelPreview.Show(character, modelImage, selector.characterParent, previewSettings);
    }

    void Confirm()
    {
        if (manager.IsTransitioning) return;
        if (!selector.IsPurchased(selector.CurrentIndex))
        {
            int index = selector.CurrentIndex;
            ShowNotice("CONFIRMING PURCHASE…");
            selector.PurchaseCurrent((success, message) => {
                if (this == null || selector == null) return;
                if (!success) { ShowNotice(message); return; }
                if (selector.CurrentIndex == index)
                {
                    selector.SaveSelectedCharacter();
                    ShowNotice("OPERATIVE EQUIPPED  /  Ready for deployment.");
                }
                Refresh();
            });
            return;
        }
        selector.SaveSelectedCharacter();
        ShowNotice("OPERATIVE EQUIPPED  /  Ready for deployment.");
        Refresh();
    }

    void ShowNotice(string text) { notice.text = text; }

    void Update()
    {
        if (selector == null || manager.IsTransitioning || manager.CurrentPage != "Character") return;
        if (Input.GetKeyDown(KeyCode.RightArrow)) Move(1);
        if (Input.GetKeyDown(KeyCode.LeftArrow)) Move(-1);
    }

    void Move(int direction)
    {
        int start = selector.CurrentIndex;
        for (int n = 1; n <= rows.Length; n++)
        {
            int i = (start + n * direction + rows.Length) % rows.Length;
            if (!rows[i].root.gameObject.activeSelf) continue;
            Preview(i);
            rows[i].button.Select();
            break;
        }
    }

    void LateUpdate()
    {
        modelPreview?.UpdateFraming(previewSettings);
        if (frame == null) return;
        var size = ((RectTransform)transform).rect.size;
        if (size != lastSize || Screen.safeArea != lastSafe) Layout();
    }

    public void Layout()
    {
        var root = (RectTransform)transform;
        lastSize = root.rect.size; lastSafe = Screen.safeArea;
        Vector2 safeSize = lastSize;
        Vector2 offset = Vector2.zero;
        if (Screen.width > 0 && Screen.height > 0)
        {
            safeSize = new Vector2(lastSize.x * lastSafe.width / Screen.width, lastSize.y * lastSafe.height / Screen.height);
            offset = new Vector2((lastSafe.center.x / Screen.width - .5f) * lastSize.x, (lastSafe.center.y / Screen.height - .5f) * lastSize.y);
        }
        float scale = Mathf.Min(safeSize.x / 1672f, safeSize.y / 941f);
        frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
        frame.anchoredPosition = offset; frame.sizeDelta = new Vector2(1672, 941);
        frame.localScale = Vector3.one * scale;
    }

    public void Build(Character[] characters)
    {
        // Used by the editor setup command; all resulting controls are serialized.
        var rootBacking = gameObject.AddComponent<Image>(); rootBacking.color = Color.black;
        frame = Rect("Character Select Reference Frame", transform, 0, 0, 1672, 941);
        frame.gameObject.AddComponent<RectMask2D>();
        Art("Midnight Outpost", frame, 0, 0, 1672, 941, new Rect(0,0,1672,941), backdrop);
        Rect("Outpost Readability Vignette",frame,0,0,1672,941).gameObject.AddComponent<CharacterScreenVeil>().raycastTarget = false;
        // Keep hero null on newly authored screens; older scenes retain a disabled image.
        hero = null;
        modelImage = Rect("Live Operative Preview", frame, 600, 145, 600, 795).gameObject.AddComponent<RawImage>();
        modelImage.raycastTarget = false; modelImage.gameObject.SetActive(false);
        back = ArtButton("Back", frame, 0, 25, 126, 60, new Rect(21,28,154,79));
        Label("Back Chevron", back.transform, 43, 1, 45, 54, "‹", 55, false);
        var eyebrow = Label("Brand", frame, 160, 17, 360, 30, "L T.   A H M E D", 22, false); eyebrow.fontStyle = FontStyles.Italic;
        var heading = Label("Screen Title", frame, 148, 40, 540, 48, "CHARACTER SELECT", 39, true); heading.fontStyle = FontStyles.Bold | FontStyles.Italic;
        Art("Title Underline", frame, 148, 97, 83, 9, new Rect(1095,61,199,26));
        Panel("Currency Frame", frame, 1195, 33, 192, 47, new Color(.025f,.03f,.03f,.9f));
        Art("Coin", frame, 1207, 39, 38, 35, new Rect(40,228,77,62));
        balance = Label("Live Balance", frame, 1254, 37, 82, 38, "3000", 28, true);
        addCurrency = ArtButton("Add Currency", frame, 1338, 38, 47, 37, new Rect(466,227,86,56));
        Art("Plus Icon", addCurrency.transform, 12, 6, 23, 23, new Rect(580,231,49,47));
        shop = Utility("Shop", 1420, new Rect(1080,232,62,51));
        squad = Utility("Squad", 1504, new Rect(1202,227,75,56));
        settings = Utility("Settings", 1589, new Rect(1334,226,67,60));
        tabs = new Button[4];
        string[] tabNames = { "ALL " + characters.Length, "OPERATIVE", "SPECIALIST", "SUPPORT" };
        for (int i = 0; i < 4; i++)
        {
            tabs[i] = ArtButton("Filter " + tabNames[i], frame, 56 + i * 136, 157, i == 0 ? 120 : 132, 43, new Rect(195,137,174,60));
            var label = Label("Label", tabs[i].transform, 8, 4, i == 0 ? 103 : 120, 32, tabNames[i], 21, i == 0);
            label.alignment = TextAlignmentOptions.Center;
        }
        var viewport = Rect("Roster Viewport", frame, 42, 257, 548, 474);
        viewport.gameObject.AddComponent<RectMask2D>();
        var hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear;
        content = Rect("Roster Content", viewport, 0, 0, 548, characters.Length * 121 - 11);
        roster = viewport.gameObject.AddComponent<ScrollRect>();
        roster.viewport = viewport; roster.content = content; roster.horizontal = false;
        roster.movementType = ScrollRect.MovementType.Clamped; roster.scrollSensitivity = 45;
        scrollbar = BuildScrollbar(); roster.verticalScrollbar = scrollbar;
        rows = new RosterRow[characters.Length];
        if (dossiers == null || dossiers.Length != characters.Length) dossiers = CreateDossiers(characters);
        for (int i = 0; i < rows.Length; i++)
        {
            var row = new RosterRow(); rows[i] = row;
            row.root = Rect("Operative " + i + " - " + characters[i].name, content, 0, i * 121, 548, 110);
            row.background = Art("Row Surface", row.root, 0, 0, 548, 110, i == 0 ? SelectedRow : IdleRow);
            row.background.raycastTarget = true;
            row.button = row.root.gameObject.AddComponent<Button>(); row.button.targetGraphic = row.background; Style(row.button);
            row.portrait = Art("Portrait", row.root, 35, 4, 139, 101, dossiers[i].portrait);
            if (characters[i].portrait != null)
            {
                row.portrait.texture = characters[i].portrait;
                row.portrait.uvRect = new Rect(0, 0, 1, 1);
            }
            row.name = Label("Name", row.root, 188, 17, 205, 39, characters[i].name, 30, true); row.name.fontStyle = FontStyles.Bold | FontStyles.Italic;
            row.role = Label("Role", row.root, 190, 57, 185, 29, dossiers[i].role, 21, false); row.role.characterSpacing = 3;
            Art("Rank Signal", row.root, 387, 47, 25, 19, new Rect(356,745,68,36));
            row.level = Label("Level", row.root, 420, 39, 83, 29, "LV. " + dossiers[i].level, 21, false);
            row.state = Label("Ownership", row.root, 393, 74, 112, 21, "", 14, false); row.state.alignment = TextAlignmentOptions.Right;
            Label("Chevron", row.root, 499, 28, 30, 47, "›", 41, false);
        }
        count = Label("Character Count", frame, 62, 859, 400, 32, characters.Length + " / " + characters.Length + "   C H A R A C T E R S", 21, false);
        count.fontStyle = FontStyles.Italic;
        Panel("Footer Rule", frame, 326, 873, 234, 1, new Color(.5f,.51f,.5f,.65f));
        detailPanel = Rect("Operative Dossier", frame, 1223, 148, 417, 680);
        Panel("Role Plate", detailPanel, 0, 0, 138, 31, new Color(.58f,.58f,.56f));
        roleTag = Label("Role", detailPanel, 16, 0, 120, 29, "OPERATIVE", 22, true); roleTag.color = Color.black;
        Label("Role Stripes", detailPanel, 145, -1, 62, 30, "///", 25, true).color = Muted;
        title = Label("Operative Name", detailPanel, 0, 31, 417, 76, characters[0].name, 58, true); title.fontStyle = FontStyles.Bold | FontStyles.Italic;
        Art("Name Underline", detailPanel, 0, 103, 170, 10, new Rect(1095,61,199,26));
        specialties = Label("Specialties", detailPanel, 0, 120, 417, 29, "FIELD OPERATIVE    //    INFILTRATION    //    RECON", 18, false);
        Panel("Dossier Rule", detailPanel, 0, 152, 417, 1, new Color(.6f,.61f,.6f,.8f));
        description = Label("Description", detailPanel, 0, 163, 417, 67, dossiers[0].description, 21, false); description.textWrappingMode = TextWrappingModes.Normal; description.characterSpacing = 1.2f;
        string[] statNames = { "ATTACK", "DEFENSE", "MOBILITY", "CONTROL" };
        Rect[] icons = { new Rect(859,610,69,39), new Rect(860,657,69,37), new Rect(860,702,69,37), new Rect(861,748,69,36) };
        statValues = new TMP_Text[4]; statFills = new RawImage[4];
        for (int i = 0; i < 4; i++)
        {
            int y = 245 + i * 39;
            Art(statNames[i] + " Icon", detailPanel, 10, y, 39, 28, icons[i]);
            Label(statNames[i] + " Label", detailPanel, 68, y - 2, 103, 30, statNames[i], 21, false);
            Panel(statNames[i] + " Track", detailPanel, 169, y + 9, 198, 9, new Color(.21f,.22f,.22f));
            statFills[i] = Art(statNames[i] + " Fill", detailPanel, 169, y + 9, 150, 9, new Rect(1200,618,119,24));
            statValues[i] = Label(statNames[i] + " Value", detailPanel, 382, y - 2, 35, 30, "78", 21, false); statValues[i].alignment = TextAlignmentOptions.Right;
        }
        var skillTitle = Label("Skills Label", detailPanel, 16, 411, 200, 35, "S K I L L S  ///", 22, false); skillTitle.fontStyle = FontStyles.Italic;
        skills = new Button[3];
        Rect[] skillIcons = { new Rect(1005,873,67,58), new Rect(1117,873,71,58), new Rect(1231,871,84,61) };
        for (int i = 0; i < 3; i++)
        {
            skills[i] = ArtButton("Skill " + i, detailPanel, 17 + i * 124, 451, 89, 79, new Rect(886,862,85,79));
            Art("Skill Icon", skills[i].transform, 19, 19, 52, 42, skillIcons[i]);
        }
        select = ArtButton("Select Operative", detailPanel, 8, 598, 405, 80, new Rect(18,979,394,86));
        actionLabel = Label("Action Label", select.transform, 28, 11, 350, 57, "SELECTED", 36, true); actionLabel.color = Color.black; actionLabel.alignment = TextAlignmentOptions.Center; actionLabel.fontStyle = FontStyles.Bold | FontStyles.Italic;
        equippedCheck = Art("Equipped Check", select.transform, 83, 22, 32, 31, new Rect(441,986,60,58));
        notice = Label("Selection Feedback", detailPanel, 12, 686, 400, 62, "", 18, false); notice.color = Gold; notice.textWrappingMode = TextWrappingModes.Normal;
        frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.one * .5f;
        frame.anchoredPosition = Vector2.zero; frame.localScale = Vector3.one;
    }

    public static Dossier[] CreateDossiers(Character[] characters)
    {
        var result = new Dossier[characters.Length];
        Rect[] portraits = { new Rect(702,350,106,107), new Rect(701,471,111,105), new Rect(703,592,106,106), new Rect(702,709,109,110) };
        string[] roles = { "OPERATIVE", "SPECIALIST", "SUPPORT", "OPERATIVE" };
        for (int i = 0; i < result.Length; i++) result[i] = new Dossier {
            role = roles[i % 4], portrait = portraits[i % 4], level = i == 0 ? 78 : i == 1 ? 71 : i == 2 ? 67 : 64 - i + 3,
            attack = i == 0 ? 78 : 64 + i * 3 % 29, defense = i == 0 ? 62 : 58 + i * 7 % 34,
            mobility = i == 0 ? 84 : 60 + i * 5 % 32, control = i == 0 ? 70 : 62 + i * 4 % 28,
            description = i == 0 ? "A veteran operative skilled in infiltration\nand high-risk extractions across the region." : characters[i].alias + ".\nA field-ready " + roles[i % 4].ToLowerInvariant() + " prepared for the next operation."
        };
        for (int i = 0; i < characters.Length; i++)
            if (characters[i].id == "switch")
            {
                result[i].role = "SPECIALIST";
                result[i].description = "Tactical Specialist.\nAn adaptable operative prepared for precision approaches and changing field conditions.";
            }
            else if (characters[i].id == "yaaz")
            {
                result[i].role = "SUPPORT";
                result[i].description = "Support Specialist.\nA resourceful operative focused on field support, recovery, and keeping the squad moving.";
            }
            else if (characters[i].id == "kenji")
            {
                result[i].role = "SPECIALIST";
                result[i].description = "Infiltration Specialist.\nAn agile operative focused on stealth, reconnaissance, and precise approaches.";
            }
            else if (characters[i].id == "papyrus")
            {
                result[i].role = "OPERATIVE";
                result[i].description = "Recon Operative.\nA resourceful operative focused on reconnaissance, navigation, and field readiness.";
            }
            else if (characters[i].id == "octane")
            {
                result[i].role = "SPECIALIST";
                result[i].description = "Mobility Specialist.\nA fast-moving operative focused on reconnaissance, rapid approaches, and extraction.";
            }
            else if (characters[i].id == "taji")
            {
                result[i].role = "OPERATIVE";
                result[i].description = "Assault Operative.\nA determined operative focused on close approaches, decisive action, and squad protection.";
            }
            else if (characters[i].id == "kairo")
            {
                result[i].role = "SPECIALIST";
                result[i].description = "Recon Specialist.\nAn alert operative focused on scouting, precise movement, and secure extractions.";
            }
        return result;
    }

    Scrollbar BuildScrollbar()
    {
        var track = Rect("Roster Scrollbar", frame, 600, 270, 10, 454);
        var image = track.gameObject.AddComponent<Image>(); image.color = new Color(.6f,.61f,.6f,.7f);
        var inset = Rect("Track Inset", track, 2, 2, 6, 450); inset.gameObject.AddComponent<Image>().color = new Color(.025f,.03f,.03f);
        var area = Rect("Sliding Area", track, 0, 0, 10, 454);
        var handle = Rect("Handle", area, 0, 0, 10, 100);
        handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one; handle.pivot = Vector2.one * .5f; handle.sizeDelta = Vector2.zero;
        var graphic = handle.gameObject.AddComponent<Image>(); graphic.color = Gold;
        var bar = track.gameObject.AddComponent<Scrollbar>(); bar.handleRect = handle; bar.targetGraphic = graphic; bar.direction = Scrollbar.Direction.BottomToTop;
        return bar;
    }
    Button Utility(string name, float x, Rect crop)
    {
        var button = ArtButton(name, frame, x, 26, 58, 58, new Rect(702,214,87,85));
        Art("Icon", button.transform, 13, 13, 32, 32, crop); return button;
    }
    public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.gameObject.layer = 5; rect.SetParent(parent, false); Put(rect,x,y,w,h); return rect;
    }
    static void Put(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1); rect.anchoredPosition = new Vector2(x,-y); rect.sizeDelta = new Vector2(w,h);
    }
    RawImage Art(string name, Transform parent, float x, float y, float w, float h, Rect crop, Texture2D texture = null)
    {
        var image = Rect(name,parent,x,y,w,h).gameObject.AddComponent<RawImage>(); image.texture = texture != null ? texture : atlas; image.raycastTarget = false; Crop(image,crop); return image;
    }
    static void Crop(RawImage image, Rect crop)
    {
        image.uvRect = new Rect(crop.x / image.texture.width, 1 - crop.yMax / image.texture.height, crop.width / image.texture.width, crop.height / image.texture.height);
    }
    void Panel(string name, Transform parent, float x,float y,float w,float h, Color color)
    {
        var panel = Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>(); panel.color = color; panel.raycastTarget = false;
    }
    TMP_Text Label(string name, Transform parent, float x,float y,float w,float h,string text,float size,bool bold)
    {
        var label = Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>(); label.font = bold ? boldFont : regularFont;
        label.text = text; label.fontSize = size; label.fontSizeMin = size * .65f; label.fontSizeMax = size; label.enableAutoSizing = true;
        label.color = Color.white; label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Ellipsis; return label;
    }
    Button ArtButton(string name, Transform parent, float x,float y,float w,float h,Rect crop)
    {
        var graphic = Art(name,parent,x,y,w,h,crop); graphic.raycastTarget = true;
        var button = graphic.gameObject.AddComponent<Button>(); button.targetGraphic = graphic; Style(button); return button;
    }
    static void Style(Button button)
    {
        var colors = button.colors; colors.highlightedColor = new Color(1,.93f,.65f); colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(.78f,.67f,.3f); colors.disabledColor = Color.white; colors.fadeDuration = .1f; button.colors = colors;
    }
}
