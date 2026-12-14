using LtAhmed.Progression;
using System;
using System.Collections;
using TMPro;
using SixPathStudios.SettingsUI;
using SixPathStudios.MainMenuUI;
using SixPathStudios.DailyRewards;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Adapts the redesigned home screen to the existing scene's menu events and selectors.
[DefaultExecutionOrder(-100)]
public class NewMenuManager : MonoBehaviour
{
    public GameObject environmentModel;
    public GameObject NPCModel;
    [SerializeField] MenuSelect menu;
    [SerializeField] MainMenuView revampedHome;
    [SerializeField] CharacterSelector characters;
    [SerializeField] CharacterSelectionScreen characterScreen;
    [SerializeField] WeaponSelector weapons;
    [SerializeField] SixPathStudios.TakedownsUI.TakedownShopView takedownShop;
    [SerializeField] SixPathStudios.BundlesUI.BundleShopView bundleShop;
    [SerializeField] MissionSelector missions;
    [SerializeField] MissionSelectScreen missionScreen;
    [SerializeField] RectTransform leftMenu, bottomCards, featuredMission, header;
    [SerializeField] GameObject[] legacyHome;
    [SerializeField] GameObject[] legacySections;
    [SerializeField] GameObject[] legacyTitles;
    [SerializeField] RectTransform settingsPanel;
    [SerializeField] GameObject settingsPage;
    [SerializeField] SettingsAudioView settingsView;
    [SerializeField] DailyRewardsView rewardsView;
    [SerializeField] GameObject[] selectedPortraits;
    [SerializeField] TMP_Text characterName;
    [SerializeField] RawImage menuBackdrop;
    [SerializeField] TMP_FontAsset interfaceFont;
    [SerializeField] TMP_Text featuredTitle, featuredBody;
    [SerializeField] string featuredMissionScene = "PAPER TRAIL PROTOCOL";
    [SerializeField, TextArea] string featuredMissionDescription = "Infiltrate the office, gather intel\nand retrieve the documents.";
    [SerializeField, Range(.1f, .6f)] float transitionDuration = .22f;
    [SerializeField] bool reducedMotion;

    public string CurrentPage { get; private set; } = "Home";
    public bool IsTransitioning { get; private set; }
    public bool IsDeparting { get; private set; }
    public bool ReducedMotion { get => reducedMotion; set => reducedMotion = value; }
    public MainMenuView RevampedHome => revampedHome;
    public MissionSelectScreen MissionScreen => missionScreen;

    CanvasGroup homeGroup, sectionGroup, veil;
    RectTransform safeFrame, homeContent;
    ScrollRect homeScroll;
    Button backButton, closeButton, confirmButton;
    GameObject dialog;
    TMP_Text dialogTitle, dialogBody, status, continueStatus;
    TMP_FontAsset font;
    Action confirmation;
    Coroutine flow;
    string infoReturn = "Home";
    TacticalMenuFeedback[] feedback;
    Vector2 previousSize;
    Rect previousSafeArea;

    void Awake()
    {
        Time.timeScale = 1f;
        if (menu != null) menu.enabled = false;
        font = interfaceFont != null ? interfaceFont : GetComponentInChildren<TMP_Text>(true)?.font;
        if (takedownShop == null)
        {
            var prefab = Resources.Load<GameObject>("LtAhmedTakedownShop");
            if (prefab != null) takedownShop = Instantiate(prefab, transform, false).GetComponent<SixPathStudios.TakedownsUI.TakedownShopView>();
        }
        if (bundleShop == null)
        {
            var prefab = Resources.Load<GameObject>("LtAhmedBundleShop");
            if (prefab != null) bundleShop = Instantiate(prefab, transform, false).GetComponent<SixPathStudios.BundlesUI.BundleShopView>();
        }
        if (missionScreen == null)
        {
            var prefab = Resources.Load<GameObject>(MissionSelectScreen.Resource);
            if (prefab != null) missionScreen = Instantiate(prefab, transform, false).GetComponent<MissionSelectScreen>();
        }
        BuildFrames();
        BuildChrome();
        if (settingsView != null)
        {
            AudioListener.volume = 1f;
            var accountSettings = settingsView.GetComponent<GoogleAccountSettings>();
            if (accountSettings == null) accountSettings = settingsView.gameObject.AddComponent<GoogleAccountSettings>();
            accountSettings.Initialize(settingsView.sectionHeading, settingsView.tabs[settingsView.tabs.Length - 1].button);
        }
        foreach (Button button in GetComponentsInChildren<Button>(true))
        {
            if (settingsPage != null && button.transform.IsChildOf(settingsPage.transform)) continue;
            if (missionScreen != null && button.transform.IsChildOf(missionScreen.transform)) continue;
            if (button.GetComponent<TacticalMenuFeedback>() == null)
                button.gameObject.AddComponent<TacticalMenuFeedback>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, .9f, .63f);
            colors.selectedColor = new Color(1f, .9f, .63f);
            colors.pressedColor = new Color(.72f, .65f, .4f);
            colors.fadeDuration = .1f;
            button.colors = colors;
        }
        feedback = GetComponentsInChildren<TacticalMenuFeedback>(true);
        ApplyHome();
        Layout();
    }

    void Start()
    {
        menu.gfxManager.EnableGFX();
        RevealHome();
        if (GameManager.ConsumeMissionSelectionRequest()) OnAction("Missions");
    }

    void Update()
    {
        foreach (var item in feedback) item.ReducedMotion = reducedMotion;
        if (Input.GetKeyDown(KeyCode.Escape) && !IsDeparting && !IsTransitioning)
            OnAction(CurrentPage == "Home" ? "Quit" : "Back");
    }

    void LateUpdate()
    {
        var canvas = (RectTransform)transform;
        if (canvas.rect.size != previousSize || Screen.safeArea != previousSafeArea) Layout();
    }

    public void OnAction(string action)
    {
        if (PlayerIdentityView.BlocksMenuActions) return;
        if (PlayFabManager.Instance != null && PlayFabManager.Instance.NeedsUsernameSetup &&
            !string.IsNullOrEmpty(PlayFabManager.Instance.StorePlayerId)) return;
        if (IsDeparting || IsTransitioning) return;
        switch (action)
        {
            case "NewGame": Deploy(MenuCampaignProgress.FirstMission, menu.Play); break;
            case "Continue":
                string resume = MenuCampaignProgress.ResumeMission;
                if (resume == null && CampaignProgressionManager.Current.CampaignCompleted) Open("Missions");
                else Deploy(resume, () => CampaignProgressionManager.LaunchScene(resume, RecoverDeparture)); break;
            case "FeaturedMission":
                string featured = ResolvedFeaturedMission();
                Deploy(featured, () => CampaignProgressionManager.LaunchScene(featured, RecoverDeparture)); break;
            case "Missions": Open("Missions"); break;
            case "Character": case "Squad": Open("Character"); break;
            case "Shop": Open("Shop"); break;
            case "ShopWeapons": Open("Weapons"); break;
            case "ShopBundles": Open("Bundles"); break;
            case "Settings": Open("Settings"); break;
            case "Rewards": Open("Rewards"); break;
            case "Credits": Open("Credits"); break;
            case "Back": case "Close": Back(); break;
            case "SaveSettings": Back(); break;
            case "LoadMission":
                if (missionScreen != null) break; // Only the imported carousel may deploy its selected card.
                string mission = missions.CurrentMission;
                Deploy(mission, missions.LoadCurrentMission); break;
            case "Challenges":
                int complete = 0;
                foreach (var entry in CampaignProgressionManager.Current.ReleaseMissions)
                    if (CampaignProgressionManager.Current.GetMissionState(entry.missionId) == MissionState.Completed) complete++;
                ShowInformation("FIELD RECORD", complete + " operations recorded.\nReplay unlocked operations from Missions. New challenges will appear when available."); break;
            case "Profile":
                ShowInformation("OPERATIVE DOSSIER", "Active operative: " + SelectedCharacterName() + "\nUse Character Select to equip an unlocked operative."); break;
            case "Friends":
                ShowInformation("FRIENDS", "Friends and squad invites are not available yet."); break;
            case "Quit":
                ShowInformation("END SESSION", "Leave the operations room?", menu.Quit); break;
            default:
                if (action != null && action.StartsWith("Character", StringComparison.Ordinal) &&
                    int.TryParse(action.Substring("Character".Length), out int index) &&
                    characters.characters != null && index >= 0 && index < characters.characters.Length)
                    Open("Character", index);
                break;
        }
    }

    void Open(string page, int portrait = -1)
    {
        if (page == CurrentPage) return;
        flow = StartCoroutine(ChangePage(page, portrait));
    }

    IEnumerator ChangePage(string page, int portrait)
    {
        IsTransitioning = true;
        SetInteraction(false);
        yield return Fade(CurrentPage == "Home" ? homeGroup : sectionGroup, 0f);
        ExitLegacy();
        CurrentPage = page;
        SetHomeVisible(false);
        sectionGroup.gameObject.SetActive(true);
        sectionGroup.alpha = 0f;
        menu.SelectPage(page == "Character" ? 2 : (page == "Shop" || page == "Weapons" || page == "Bundles") ? 3 : page == "Missions" ? 1 : 0);
        switch (page)
        {
            case "Character": menu.TriggerCharacterSelect(); break;
            case "Shop": case "Weapons": case "Bundles": menu.TriggerShopSelect(); break;
            case "Missions":
                if (missionScreen == null) { menu.TriggerMissionSelect(); missions.RefreshMissions(); }
                break;
            case "Settings":
                if (settingsView == null) menu.TriggerSettingsSelect();
                break;
            case "Credits": menu.TriggerCreditSelect(); break;
        }
        // Legacy events also switch these behaviours; only the active selector owns swipes.
        menu.enabled = false;
        characters.enabled = page == "Character";
        bool customTakedowns = takedownShop != null && (page == "Shop" || page == "Weapons");
        bool customBundles = bundleShop != null && page == "Bundles";
        bool customShop = customTakedowns || customBundles;
        bool weaponShop = page == "Weapons" || (page == "Shop" && takedownShop == null);
        weapons.enabled = weaponShop;
        bool customMissions = page == "Missions" && missionScreen != null;
        missions.enabled = page == "Missions" && !customMissions;
        bool customCharacter = page == "Character" && characterScreen != null;
        legacySections[0].SetActive(!customCharacter && (page == "Character" || weaponShop || (page == "Missions" && !customMissions)));
        legacySections[1].SetActive(!customCharacter && (page == "Character" || weaponShop));
        bool customSettings = page == "Settings" && settingsView != null;
        legacySections[2].SetActive(page == "Settings" && !customSettings);
        if (settingsPage != null) settingsPage.SetActive(customSettings);
        if (rewardsView != null) rewardsView.gameObject.SetActive(page == "Rewards");
        if (missionScreen != null)
        {
            if (customMissions) missionScreen.Show(this); else missionScreen.Hide();
        }
        if (customSettings)
        {
            settingsView.gameObject.SetActive(true);
            settingsView.Show();
        }
        legacySections[3].SetActive(page == "Credits");
        for (int i = 5; i < legacyTitles.Length; i++) legacyTitles[i].SetActive(false);
        foreach (var go in legacyHome) go.SetActive(false);
        bool customRewards = page == "Rewards" && rewardsView != null;
        if (takedownShop != null)
        {
            if (customTakedowns) takedownShop.Show(this, weaponShop); else takedownShop.Hide();
        }
        if (bundleShop != null)
        {
            if (customBundles) bundleShop.Show(this); else bundleShop.Hide();
        }
        backButton.gameObject.SetActive(!customCharacter && !customSettings && !customRewards && !customShop && !customMissions);
        if (customCharacter || customSettings || customRewards || customShop || customMissions) foreach (var go in legacyTitles) go.SetActive(false);
        status.text = "OPERATIONS / " + page.ToUpperInvariant();
        status.gameObject.SetActive(!customCharacter && !customSettings && !customRewards && !customShop && !customMissions);
        Layout();
        yield return null; // Allow newly enabled selectors to initialize their authored data.
        if (customCharacter) characterScreen.Show(characters, this, portrait);
        else if (portrait >= 0) characters.PreviewCharacter(portrait);
        yield return Fade(sectionGroup, 1f);
        SetInteraction(true);
        IsTransitioning = false;
        SelectFirstControl();
    }

    void ExitLegacy()
    {
        switch (CurrentPage)
        {
            case "Character":
                if (characterScreen != null) characterScreen.Hide();
                menu.TriggerCharacterUnselect(); break;
            case "Shop":
            case "Weapons":
            case "Bundles":
                if (bundleShop != null) bundleShop.Hide();
                if (takedownShop != null) takedownShop.Hide();
                menu.TriggerShopUnselect(); break;
            case "Missions":
                if (missionScreen != null) missionScreen.Hide(); else menu.TriggerMissionUnselect();
                break;
            case "Settings":
                if (settingsView != null) settingsView.Hide();
                else menu.TriggerSettingsUnselect();
                break;
            case "Credits": menu.TriggerCreditUnselect(); break;
        }
    }

    void ApplyHome()
    {
        if (environmentModel != null) environmentModel.SetActive(true);
        if (NPCModel != null) NPCModel.SetActive(true);
        CurrentPage = "Home";
        characters.enabled = weapons.enabled = missions.enabled = false;
        menu.enabled = false;
        menu.SelectPage(0);
        foreach (GameObject go in menu.canvasGO) if (go != null) go.SetActive(false);
        foreach (GameObject go in legacySections) go.SetActive(false);
        if (settingsPage != null) settingsPage.SetActive(false);
        if (rewardsView != null) rewardsView.gameObject.SetActive(false);
        if (takedownShop != null) takedownShop.Hide();
        if (bundleShop != null) bundleShop.Hide();
        if (missionScreen != null) missionScreen.Hide();
        foreach (GameObject go in legacyTitles) go.SetActive(false);
        foreach (GameObject go in legacyHome) go.SetActive(false);
        sectionGroup.gameObject.SetActive(false);
        SetHomeVisible(true);
        backButton.gameObject.SetActive(false);
        status.text = "OPERATIONS / STANDBY";
        status.gameObject.SetActive(false);
        RefreshHomeData();
    }

    void SetHomeVisible(bool visible)
    {
        homeScroll.gameObject.SetActive(visible && revampedHome == null);
        if (revampedHome != null)
        {
            if (visible) revampedHome.Show(); else revampedHome.Hide();
            revampedHome.SetStaticBackground(false);
        }
        header.gameObject.SetActive(revampedHome == null && (visible || CurrentPage != "Character" || characterScreen == null));
        if (menuBackdrop != null)
            menuBackdrop.gameObject.SetActive(visible || CurrentPage == "Settings" || CurrentPage == "Credits");
        // The header holds the existing live account and currency displays.
        foreach (string name in new[] { "UsernameContainer", "CurrencyContainer", "shopButton_1", "NetworkButton", "LoginButton" })
        {
            Transform item = header.Find(name);
            if (item != null) item.gameObject.SetActive(visible);
        }
    }

    void RefreshHomeData()
    {
        int selected = characters.SavedIndex;
        for (int i = 0; i < selectedPortraits.Length; i++) selectedPortraits[i].SetActive(i == selected);
        if (characterName != null) characterName.text = SelectedCharacterName();
        string resume = MenuCampaignProgress.ResumeMission;
        continueStatus.text = resume == null ? (CampaignProgressionManager.Current.CampaignCompleted ? "CAMPAIGN COMPLETE" : "NO OPERATION AVAILABLE") : resume;
        string featured = ResolvedFeaturedMission();
        var featuredEntry = CampaignProgressionManager.Catalog?.ForScene(featured);
        string featuredName = featuredEntry?.displayName ?? "NO OPERATION AVAILABLE";
        if (featuredTitle != null) featuredTitle.text = featuredName;
        if (featuredBody != null) featuredBody.text = featuredEntry?.description ?? featuredMissionDescription;
        if (revampedHome != null)
        {
            revampedHome.SetContinueAvailable(resume != null || CampaignProgressionManager.Current.CampaignCompleted);
            revampedHome.SetContinueLabel(resume == null ? (CampaignProgressionManager.Current.CampaignCompleted ? "CAMPAIGN COMPLETE | REPLAY MISSIONS" : "NO OPERATION AVAILABLE") : resume + " | RESTART MISSION");
            revampedHome.SetFeatured(featuredName, featuredEntry?.description ?? featuredMissionDescription, featuredEntry?.Thumbnail, 0);
        }
    }

    string SelectedCharacterName()
    {
        int index = characters.SavedIndex;
        return characters.characters != null && index >= 0 && index < characters.characters.Length
            ? characters.characters[index].name : "LT. AHMED";
    }

    void Back()
    {
        if (dialog.activeSelf)
        {
            dialog.SetActive(false);
            CurrentPage = infoReturn;
            confirmation = null;
            SetInteraction(true);
            SelectFirstControl();
            return;
        }
        if (CurrentPage == "Home") return;
        flow = StartCoroutine(ReturnHome());
    }

    public void BackToOperations()
    {
        environmentModel.SetActive(true);
        NPCModel.SetActive(true);
        OnAction("Back");
    }

    IEnumerator ReturnHome()
    {
        IsTransitioning = true;
        SetInteraction(false);
        yield return Fade(sectionGroup, 0f);
        ExitLegacy();
        ApplyHome();
        Layout();
        homeGroup.alpha = 0f;
        RevealHome();
        yield return Fade(homeGroup, 1f);
        SetInteraction(true);
        IsTransitioning = false;
        SelectFirstControl();
    }

    void RevealHome()
    {
        homeGroup.alpha = 1f;
        if (revampedHome != null)
        {
            int order = 0;
            foreach (var item in revampedHome.GetComponentsInChildren<TacticalMenuFeedback>()) item.Reveal(order++ * .02f);
            return;
        }
        int i = 0;
        foreach (var item in leftMenu.GetComponentsInChildren<TacticalMenuFeedback>()) item.Reveal(i++ * .045f);
        foreach (var item in bottomCards.GetComponentsInChildren<TacticalMenuFeedback>()) item.Reveal(.14f + i++ * .025f);
        foreach (var item in featuredMission.GetComponentsInChildren<TacticalMenuFeedback>()) item.Reveal(.2f);
    }

    IEnumerator Fade(CanvasGroup group, float target)
    {
        float from = group.alpha;
        float duration = reducedMotion ? 0f : transitionDuration;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            group.alpha = Mathf.Lerp(from, target, k * k * (3f - 2f * k));
            yield return null;
        }
        group.alpha = target;
    }

    void SetInteraction(bool enabled)
    {
        // The transparent modern home stays active behind section pages. Ending
        // a fade must not let its invisible controls intercept section input.
        bool homeActive = enabled && CurrentPage == "Home";
        homeGroup.interactable = homeGroup.blocksRaycasts = homeActive;
        sectionGroup.interactable = sectionGroup.blocksRaycasts = enabled && CurrentPage != "Home";
        backButton.interactable = enabled;
    }

    void SelectFirstControl()
    {
        if (EventSystem.current == null) return;
        Button button = dialog.activeSelf ? closeButton : CurrentPage == "Home"
            ? (revampedHome != null ? revampedHome.firstButton : leftMenu.GetComponentInChildren<Button>()) : backButton;
        if (CurrentPage == "Character" && characterScreen != null) button = characterScreen.Roster.GetComponentInChildren<Button>();
        if ((CurrentPage == "Shop" || CurrentPage == "Weapons") && takedownShop != null)
        {
            environmentModel.SetActive(false);
            NPCModel.SetActive(false); button = takedownShop.backButton;
        }
        if (CurrentPage == "Bundles" && bundleShop != null)
        {
            environmentModel.SetActive(false); NPCModel.SetActive(false); button = bundleShop.backButton;
        }
        if (CurrentPage == "Settings" && settingsView != null) button = settingsView.backButton;
        if (CurrentPage == "Rewards" && rewardsView != null) button = rewardsView.backButton;
        if (CurrentPage == "Missions" && missionScreen != null) button = missionScreen.Controller.back;
        EventSystem.current.SetSelectedGameObject(button != null ? button.gameObject : null);
    }

    void ShowInformation(string title, string body, Action confirm = null)
    {
        infoReturn = CurrentPage;
        CurrentPage = "Information";
        SetInteraction(false);
        dialogTitle.text = title;
        dialogBody.text = body;
        confirmation = confirm;
        confirmButton.gameObject.SetActive(confirm != null);
        dialog.SetActive(true);
        closeButton.Select();
        foreach (var item in dialog.GetComponentsInChildren<TacticalMenuFeedback>()) item.Reveal(0f);
    }

    public void ShowNotice(string title, string body)
    {
        if (!IsDeparting && !IsTransitioning && CurrentPage == "Home") ShowInformation(title, body);
    }

    public void DeploySelectedMission(string scene)
    {
        if (CurrentPage != "Missions" || IsDeparting || IsTransitioning) return;
        Deploy(scene, () => CampaignProgressionManager.LaunchScene(scene, RecoverDeparture));
    }

    string ResolvedFeaturedMission()
    {
        if (CampaignProgressionManager.CanLaunchScene(featuredMissionScene)) return featuredMissionScene;
        return MenuCampaignProgress.ResumeMission ?? MenuCampaignProgress.FirstMission;
    }

    void Deploy(string mission, Action load)
    {
        if (!CampaignProgressionManager.CanLaunchScene(mission))
        {
            if (missionScreen != null) missionScreen.Controller.NavigationFailed("MISSION LOCKED OR UNAVAILABLE");
            ShowInformation("OPERATION UNAVAILABLE", CampaignProgressionManager.Current.Ready ? "This operation is locked or unavailable. Choose an available operation from Missions." : "Saved campaign progress is unavailable. Check local storage and relaunch.");
            return;
        }
        IsDeparting = true; // Set before the first yield: repeated presses cannot load twice.
        SetInteraction(false);
        flow = StartCoroutine(Departure(load));
    }

    void RecoverDeparture()
    {
        IsDeparting = false;
        veil.alpha = 0f; veil.gameObject.SetActive(false);
        SetInteraction(true);
        if (missionScreen != null) missionScreen.Controller.NavigationFailed("");
    }

    IEnumerator Departure(Action load)
    {
        veil.gameObject.SetActive(true);
        yield return Fade(veil, 1f);
        try { load(); }
        catch (Exception error)
        {
            IsDeparting = false;
            veil.alpha = 0f; veil.gameObject.SetActive(false);
            SetInteraction(true);
            if (missionScreen != null) missionScreen.Controller.NavigationFailed("UNABLE TO LOAD — TRY AGAIN");
            status.text = "Unable to load operation. Try again.";
            Debug.LogException(error, this);
        }
    }

    void BuildFrames()
    {
        safeFrame = NewRect("Menu Safe Area", transform);
        safeFrame.anchorMin = Vector2.zero; safeFrame.anchorMax = Vector2.one;
        safeFrame.offsetMin = safeFrame.offsetMax = Vector2.zero;
        // Move existing content without replacing any scene object references.
        var children = new Transform[transform.childCount];
        for (int i = 0; i < children.Length; i++) children[i] = transform.GetChild(i);
        foreach (var child in children)
            if (child != safeFrame && child is RectTransform && child.GetComponent<CanvasGroup>() == null &&
                (child == header || child == leftMenu || child == bottomCards || child == featuredMission ||
                 Array.Exists(legacySections, x => x != null && x.transform == child))) child.SetParent(safeFrame, false);
        var viewport = NewRect("Home Viewport", safeFrame);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();
        homeGroup = viewport.gameObject.AddComponent<CanvasGroup>();
        homeScroll = viewport.gameObject.AddComponent<ScrollRect>();
        homeContent = NewRect("Home Content", viewport);
        homeScroll.viewport = viewport; homeScroll.content = homeContent;
        homeScroll.horizontal = false; homeScroll.movementType = ScrollRect.MovementType.Clamped;
        homeScroll.scrollSensitivity = 45f;
        leftMenu.SetParent(homeContent, false); bottomCards.SetParent(homeContent, false); featuredMission.SetParent(homeContent, false);
        var sections = NewRect("Legacy Sections", safeFrame); Stretch(sections);
        sectionGroup = sections.gameObject.AddComponent<CanvasGroup>();
        foreach (var go in legacySections) go.transform.SetParent(sections, false);
        // Keep existing heading/back objects in this group so they fade with their page.
        foreach (var go in legacyTitles) go.transform.SetParent(sections, false);
        if (settingsPage != null)
        {
            settingsPage.transform.SetParent(sections, false);
            Stretch((RectTransform)settingsPage.transform);
        }
        if (rewardsView != null)
        {
            rewardsView.transform.SetParent(sections, false);
            Stretch((RectTransform)rewardsView.transform);
        }
        if (takedownShop != null)
        {
            takedownShop.transform.SetParent(sections, false);
            Stretch((RectTransform)takedownShop.transform);
            takedownShop.GetComponentInChildren<MainMenuSafeArea>(true).useScreenSafeArea = false;
            takedownShop.gameObject.SetActive(false);
        }
        if (bundleShop != null)
        {
            bundleShop.transform.SetParent(sections, false);
            Stretch((RectTransform)bundleShop.transform);
            bundleShop.GetComponentInChildren<MainMenuSafeArea>(true).useScreenSafeArea = false;
            bundleShop.gameObject.SetActive(false);
        }
        if (characterScreen != null)
        {
            characterScreen.transform.SetParent(sections, false);
            Stretch((RectTransform)characterScreen.transform);
            characterScreen.gameObject.SetActive(false);
        }
        if (missionScreen != null)
        {
            missionScreen.transform.SetParent(sections, false);
            missionScreen.transform.localScale = Vector3.one;
            Stretch((RectTransform)missionScreen.transform);
            missionScreen.GetComponentInChildren<LtAhmed.MissionSelectUI.MissionSelectSafeFrame>(true).useScreenSafeArea = false;
            var nestedCanvas = missionScreen.GetComponent<Canvas>();
            if (nestedCanvas != null) nestedCanvas.overrideSorting = false;
            missionScreen.Hide();
        }
        if (revampedHome != null)
        {
            revampedHome.transform.SetParent(safeFrame, false);
            // A standalone overlay prefab can serialize a zero scale before its first render.
            // Nested canvases need an explicit unit scale to render under the scene Canvas.
            revampedHome.transform.localScale = Vector3.one;
            Stretch((RectTransform)revampedHome.transform);
            // The parent safe frame already applies the device cutout insets.
            revampedHome.GetComponentInChildren<MainMenuSafeArea>(true).useScreenSafeArea = false;
            var nestedCanvas = revampedHome.GetComponent<Canvas>();
            if (nestedCanvas != null) nestedCanvas.overrideSorting = false;
            homeGroup = revampedHome.visibility;
        }
        header.SetAsLastSibling();
    }

    void BuildChrome()
    {
        if (characterName == null)
        {
            Transform name = bottomCards.Find("CharacterSelect/characterName");
            if (name != null)
            {
                var oldLabel = name.GetComponent<Graphic>();
                if (oldLabel != null) oldLabel.enabled = false;
                characterName = Text("Equipped Operative", name, "", 28f);
                Stretch(characterName.rectTransform);
            }
        }
        status = Text("Menu Status", safeFrame, "OPERATIONS / STANDBY", 22f);
        status.color = new Color(.67f, .7f, .65f);
        backButton = Control("Back to Operations", safeFrame, "‹  OPERATIONS", () => OnAction("Back"));
        RectTransform continueButton = (RectTransform)leftMenu.Find("ContinueButton");
        var backing = NewRect("Live Mission Status", continueButton);
        backing.anchorMin = new Vector2(.2f, .06f); backing.anchorMax = new Vector2(.87f, .4f);
        backing.offsetMin = backing.offsetMax = Vector2.zero;
        backing.gameObject.AddComponent<Image>().color = new Color(.025f, .028f, .026f, .97f);
        continueStatus = Text("Resume Mission", backing, "", 14f); Stretch(continueStatus.rectTransform);
        continueStatus.alignment = TextAlignmentOptions.MidlineLeft;
        continueStatus.color = new Color(.7f, .72f, .67f); continueStatus.raycastTarget = false;
        dialog = NewRect("Operations Brief", safeFrame).gameObject;
        Stretch((RectTransform)dialog.transform);
        dialog.AddComponent<Image>().color = new Color(0f, 0f, 0f, .82f);
        var box = NewRect("Brief Panel", dialog.transform);
        Place(box, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(900f, 440f));
        box.gameObject.AddComponent<Image>().color = new Color(.035f, .045f, .04f, 1f);
        var rail = NewRect("Signal Rail", box);
        Place(rail, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(900f, 4f));
        rail.anchorMax = Vector2.one; rail.sizeDelta = new Vector2(0f, 4f);
        rail.gameObject.AddComponent<Image>().color = new Color(1f, .8f, .13f);
        dialogTitle = Text("Brief Title", box, "", 38f);
        Place(dialogTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -34f), new Vector2(820f, 60f));
        dialogTitle.color = new Color(1f, .8f, .13f);
        dialogBody = Text("Brief Body", box, "", 31f);
        Place(dialogBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -110f), new Vector2(820f, 200f));
        closeButton = Control("Close Brief", box, "BACK", () => OnAction("Close"));
        Place((RectTransform)closeButton.transform, Vector2.zero, Vector2.zero, new Vector2(40f, 32f), new Vector2(270f, 76f));
        confirmButton = Control("Confirm Brief", box, "CONFIRM", () => { var action = confirmation; dialog.SetActive(false); action?.Invoke(); });
        Place((RectTransform)confirmButton.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40f, 32f), new Vector2(270f, 76f));
        dialog.SetActive(false);
        var blackout = NewRect("Deployment Fade", transform); Stretch(blackout);
        blackout.gameObject.AddComponent<Image>().color = Color.black;
        veil = blackout.gameObject.AddComponent<CanvasGroup>(); veil.alpha = 0f;
        blackout.gameObject.SetActive(false);
    }

    void Layout()
    {
        MenuResponsiveLayout.Apply(this, safeFrame, homeScroll, homeContent, leftMenu,
            bottomCards, featuredMission, header, settingsPanel, status.rectTransform, (RectTransform)backButton.transform,
            dialog.transform.GetChild(0) as RectTransform, ref previousSize, ref previousSafeArea);
        MenuResponsiveLayout.CoverBackground(menuBackdrop, ((RectTransform)transform).rect.size);
        for (int i = 0; i < 5 && i < legacyTitles.Length; i++)
        {
            var title = (RectTransform)legacyTitles[i].transform;
            Place(title, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -130f), title.sizeDelta);
            title.localScale = Vector3.one * Mathf.Min(1f, (safeFrame.rect.width - 80f) / Mathf.Max(1f, title.sizeDelta.x));
        }
    }

    public static RectTransform NewRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false); return rect;
    }
    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor; rect.pivot = pivot;
        rect.anchoredPosition = position; rect.sizeDelta = size;
    }
    TMP_Text Text(string name, Transform parent, string text, float size)
    {
        var label = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text; label.fontSize = size; label.enableAutoSizing = true;
        label.fontSizeMin = size * .65f; label.fontSizeMax = size;
        label.color = new Color(.9f, .92f, .88f); label.raycastTarget = false;
        return label;
    }
    Button Control(string name, Transform parent, string text, UnityEngine.Events.UnityAction action)
    {
        var rect = NewRect(name, parent);
        rect.gameObject.AddComponent<Image>().color = new Color(.12f, .15f, .12f, 1f);
        var button = rect.gameObject.AddComponent<Button>(); button.onClick.AddListener(action);
        var label = Text("Label", rect, text, 28f); Stretch(label.rectTransform);
        label.alignment = TextAlignmentOptions.Center;
        return button;
    }
    void OnDisable()
    {
        if (flow != null) StopCoroutine(flow);
        IsTransitioning = false;
    }
}
