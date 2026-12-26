using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Optional Google binding in the main menu Settings, using the current signed-in account.</summary>
public sealed class GoogleAccountSettings : MonoBehaviour
{
    private Button connectButton;
    private TMP_Text label, status;
    private CanvasGroup visibility;
    private PlayFabManager account;
    private GoogleLogin google;
    private string browserPlayer;

    public void Initialize(TMP_Text theme, Button previousTab)
    {
        if (connectButton != null) return;
        visibility = GetComponent<CanvasGroup>();
        google = gameObject.AddComponent<GoogleLogin>();
        google.OnSignInFailed += Failed;
        var root = new GameObject("Connect Google (Optional)", typeof(RectTransform), typeof(Image), typeof(Button));
        root.layer = gameObject.layer;
        var home = previousTab != null ? previousTab.transform.parent : transform; // Beside the tabs, inside the safe frame.
        root.transform.SetParent(home, false);
        Place((RectTransform)root.transform, 88, 520, 330, 88);
        root.GetComponent<Image>().color = new Color32(22, 21, 18, 189);
        connectButton = root.GetComponent<Button>();
        connectButton.onClick.AddListener(Connect);
        label = Instantiate(theme, root.transform, false);
        label.name = "Connect Google Label";
        Place(label.rectTransform, 8, 0, 314, 88);
        label.fontSize = 30;
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Normal;
        label.color = new Color32(245, 240, 228, 255);
        label.enableAutoSizing = true; label.fontSizeMin = 24; label.fontSizeMax = 30;
        label.raycastTarget = false;
        status = Instantiate(theme, home, false);
        status.name = "Google Connection Status";
        Place(status.rectTransform, 88, 620, 400, 130);
        status.fontSize = 26;
        status.color = new Color32(185, 179, 166, 255);
        status.alignment = TextAlignmentOptions.TopLeft;
        status.fontStyle = FontStyles.Normal;
        status.textWrappingMode = TextWrappingModes.Normal;
        status.raycastTarget = false;
        status.text = "Optional. Keep the same player and progress when signing in with Google.";
        if (previousTab != null)
        {
            var previous = previousTab.navigation;
            previous.selectOnDown = connectButton;
            previousTab.navigation = previous;
            var navigation = connectButton.navigation;
            navigation.mode = Navigation.Mode.Explicit;
            navigation.selectOnUp = previousTab;
            connectButton.navigation = navigation;
        }
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
    }

    private void Update()
    {
        if (connectButton == null) return;
        if (account != PlayFabManager.Instance)
        {
            Unbind();
            account = PlayFabManager.Instance;
            if (account != null)
            {
                account.OnAuthenticationFailed += Failed;
                account.OnGoogleLinked += Connected;
            }
        }
        bool signedIn = account != null && !string.IsNullOrEmpty(account.StorePlayerId);
        bool waiting = google.IsWaitingForBrowser;
        if (waiting && (!signedIn || browserPlayer != account.StorePlayerId || (visibility != null && !visibility.interactable)))
        {
            google.CancelSignIn();
            browserPlayer = null;
            status.text = "Google connection cancelled. You can retry here.";
            waiting = false;
        }
        bool linked = signedIn && account.HasGoogleLinked;
        connectButton.interactable = signedIn && (!account.IsAuthenticating || waiting) && !linked;
        label.text = linked ? "GOOGLE CONNECTED" : waiting ? "CANCEL GOOGLE CONNECTION" : "CONNECT GOOGLE";
    }

    public void Connect()
    {
        if (google.IsWaitingForBrowser)
        {
            google.CancelSignIn();
            browserPlayer = null;
            status.text = "Google connection cancelled. You can retry here.";
            return;
        }
        if (account == null || account.IsAuthenticating || account.HasGoogleLinked) return;
        browserPlayer = account.StorePlayerId;
        status.text = "Complete Google sign-in in your browser.";
        google.ConnectGoogleToCurrentPlayer();
    }

    private void Failed(string message) { if (status != null) status.text = message; }
    private void Connected() { status.text = "Google connected. Your Player ID, Store ID and progress stay the same."; }
    private void Unbind()
    {
        if (google != null) google.CancelSignIn();
        browserPlayer = null;
        if (account == null) return;
        account.OnAuthenticationFailed -= Failed;
        account.OnGoogleLinked -= Connected;
    }
    private void OnDisable() { if (google != null) google.CancelSignIn(); }
    private void OnDestroy()
    {
        Unbind();
        if (google != null) google.OnSignInFailed -= Failed;
    }
}
