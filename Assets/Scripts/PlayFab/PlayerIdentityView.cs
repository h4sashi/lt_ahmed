using SixPathStudios.MainMenuUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Opens account details from the menu profile and requires first-time username setup.</summary>
public sealed class PlayerIdentityView : MonoBehaviour
{
    [SerializeField] private GameObject identityCard, usernamePanel;
    [SerializeField] private TMP_Text profileUsernameText, profileRankText, playerIdText, storeIdText, statusText;
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private Button closeProfileButton, saveButton, copyPlayerButton, copyStoreButton;
    private PlayFabManager account;
    private MainMenuView menu;
    private Button profileButton;
    private readonly Vector3[] corners = new Vector3[4];
    private bool modal, usernameModal, profileOpen;
    private bool previousInteractable, previousRaycasts;
    private string shownMessage, boundPlayer;
    private static PlayerIdentityView activeView;
    private int dismissedFrame = -1;

    // Also consumes the dismissal frame, regardless of the controllers' Update order.
    public static bool BlocksMenuActions => activeView != null &&
        (activeView.modal || activeView.dismissedFrame == Time.frameCount);

    void OnEnable() { activeView = this; }
    void Start() { Bind(); Render(); }
    void Update()
    {
        if (account != PlayFabManager.Instance) Bind();
        Render();
        if (profileOpen && Input.GetKeyDown(KeyCode.Escape)) CloseProfile();
    }

    void LateUpdate() { PositionProfileButton(); }

    private void Bind()
    {
        if (account != null)
        {
            account.OnIdentityChanged -= IdentityChanged;
            account.OnUsernameFailed -= Failed;
            account.OnUsernameBusyChanged -= BusyChanged;
        }
        account = PlayFabManager.Instance;
        boundPlayer = null;
        profileOpen = false;
        if (account == null) return;
        account.OnIdentityChanged += IdentityChanged;
        account.OnUsernameFailed += Failed;
        account.OnUsernameBusyChanged += BusyChanged;
    }

    private void BindMenu()
    {
        if (menu != null) return;
        menu = FindFirstObjectByType<MainMenuView>();
        if (menu == null || menu.playerName == null) return;
        // Keep the hit target inside the existing menu's safe-area hierarchy so it follows its layout.
        var target = new GameObject("Open Player Profile", typeof(RectTransform), typeof(Image), typeof(Button));
        target.layer = menu.playerName.gameObject.layer;
        target.transform.SetParent(menu.playerName.transform.parent, false);
        var image = target.GetComponent<Image>();
        // This is only a hit target; preserve the avatar and name's authored colors in every state.
        image.color = Color.clear;
        profileButton = target.GetComponent<Button>();
        profileButton.targetGraphic = image;
        profileButton.transition = Selectable.Transition.None;
        profileButton.onClick.AddListener(OpenProfile);
        PositionProfileButton();
    }

    private void PositionProfileButton()
    {
        if (profileButton == null || menu == null) return;
        var rect = (RectTransform)profileButton.transform;
        var parent = (RectTransform)rect.parent;
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        IncludeBounds(menu.playerName.rectTransform, parent, ref min, ref max);
        if (menu.avatar != null) IncludeBounds(menu.avatar.rectTransform, parent, ref min, ref max);
        if (menu.portrait != null) IncludeBounds(menu.portrait.rectTransform, parent, ref min, ref max);
        if (menu.playerRank != null) IncludeBounds(menu.playerRank.rectTransform, parent, ref min, ref max);
        rect.anchorMin = rect.anchorMax = parent.pivot;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = min - Vector2.one * 8;
        rect.sizeDelta = max - min + Vector2.one * 16;
    }

    private void IncludeBounds(RectTransform source, RectTransform parent, ref Vector2 min, ref Vector2 max)
    {
        source.GetWorldCorners(corners);
        foreach (var corner in corners)
        {
            Vector2 point = parent.InverseTransformPoint(corner);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
    }

    private void IdentityChanged() { shownMessage = null; Render(); }
    private void Failed(string message) { shownMessage = message; Render(); }
    private void BusyChanged(bool busy) { if (busy) shownMessage = "Checking username..."; Render(); }

    private void Render()
    {
        BindMenu();
        bool signedIn = account != null && !string.IsNullOrEmpty(account.StorePlayerId);
        if (signedIn && boundPlayer != account.StorePlayerId)
        {
            boundPlayer = account.StorePlayerId;
            usernameInput.text = "";
            shownMessage = null;
            profileOpen = false;
        }
        bool needsUsername = signedIn && account.NeedsUsernameSetup;
        if (!signedIn || needsUsername || menu == null || !menu.IsVisible) profileOpen = false;
        if (profileButton != null) profileButton.interactable = signedIn && !needsUsername && !profileOpen;
        identityCard.SetActive(profileOpen);
        usernamePanel.SetActive(needsUsername);
        profileUsernameText.text = signedIn ? account.Username : "";
        profileRankText.text = signedIn ? account.RankText : "";
        playerIdText.text = signedIn && !string.IsNullOrEmpty(account.PlayerId) ? account.PlayerId : "NOT SET";
        storeIdText.text = signedIn ? account.StorePlayerId : "—";
        copyPlayerButton.interactable = signedIn && !string.IsNullOrEmpty(account.PlayerId);
        copyStoreButton.interactable = signedIn;
        SetModal(needsUsername || profileOpen, needsUsername);
        if (!needsUsername) return;
        bool busy = account.IsUpdatingUsername;
        saveButton.interactable = !busy;
        usernameInput.interactable = !busy;
        statusText.text = shownMessage ?? account.UsernameSetupMessage ?? "";
    }

    private void SetModal(bool visible, bool isUsername)
    {
        bool changed = modal != visible || usernameModal != isUsername;
        if (modal != visible && menu != null && menu.visibility != null)
        {
            if (visible)
            {
                previousInteractable = menu.visibility.interactable;
                previousRaycasts = menu.visibility.blocksRaycasts;
                menu.visibility.interactable = menu.visibility.blocksRaycasts = false;
            }
            else
            {
                menu.visibility.interactable = menu.IsVisible && previousInteractable;
                menu.visibility.blocksRaycasts = menu.IsVisible && previousRaycasts;
            }
        }
        modal = visible;
        usernameModal = isUsername;
        if (!changed) return;
        if (isUsername) usernameInput.Select();
        else if (visible) closeProfileButton.Select();
        else if (menu != null && menu.IsVisible)
        {
            if (profileButton != null && profileButton.interactable) profileButton.Select();
            else menu.FocusFirst();
        }
    }

    public void OpenProfile()
    {
        if (SleepySailor.Economy.EconomyClient.Enabled) SleepySailor.Economy.EconomyClient.Ensure().Refresh();
        if (account == null || string.IsNullOrEmpty(account.StorePlayerId) || account.NeedsUsernameSetup ||
            menu == null || !menu.IsVisible || menu.visibility == null || !menu.visibility.interactable) return;
        profileOpen = true;
        Render();
    }
    public void CloseProfile()
    {
        if (!profileOpen) return;
        profileOpen = false;
        dismissedFrame = Time.frameCount;
        Render();
    }
    public void SaveUsername()
    {
        if (account == null || account.IsUpdatingUsername) return;
        account.SetUsername(usernameInput.text);
    }
    public void SubmitUsername(string value) => SaveUsername();
    public void CopyPlayerId()
    {
        if (account != null && !string.IsNullOrEmpty(account.PlayerId)) GUIUtility.systemCopyBuffer = account.PlayerId;
    }
    public void CopyStoreId()
    {
        if (account != null && !string.IsNullOrEmpty(account.StorePlayerId)) GUIUtility.systemCopyBuffer = account.StorePlayerId;
    }

    void OnDisable()
    {
        profileOpen = false;
        if (identityCard != null) identityCard.SetActive(false);
        if (usernamePanel != null) usernamePanel.SetActive(false);
        if (profileButton != null) profileButton.interactable = false;
        SetModal(false, false);
        if (activeView == this) activeView = null;
    }
    void OnDestroy()
    {
        if (profileButton != null) Destroy(profileButton.gameObject);
        if (account == null) return;
        account.OnIdentityChanged -= IdentityChanged;
        account.OnUsernameFailed -= Failed;
        account.OnUsernameBusyChanged -= BusyChanged;
    }
}
