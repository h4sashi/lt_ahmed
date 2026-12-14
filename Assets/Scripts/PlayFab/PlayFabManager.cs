using System;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine.SceneManagement;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using Newtonsoft.Json;
using LtAhmed.Progression;

public class PlayFabManager : MonoBehaviour
{
    public static PlayFabManager Instance;

    public const string GoogleConnectionId = "google-cold-state";
    // A migration guard, not a usable credential. Legacy shared-password accounts must recover by email.
    private const string LegacyPasswordHash = "eb7f24b991e936b51336b22a3ae59725b6aed6035dce5ec0cf85af80edbbb0e8";
    public bool HasGoogleLinked { get; private set; }
    public event Action OnGoogleLinked;
    public const string GuestIdPreferenceKey = "GuestCustomId";
    public const string UsernameChoiceKey = "ColdStateUsernameChosen";

    public bool IsAuthenticating { get; private set; }
    public bool IsGuest { get; private set; }
    public event Action<bool> OnAuthenticationStateChanged;
    public event Action<string> OnAuthenticationFailed;
    public event Action OnLoginSucceeded;

    public string ProfilePictureUrl { get; private set; }
    public event Action<string> OnProfilePictureUpdated;
    private string _playfabID;



    /// <summary>
    /// Fired whenever the PlayFab display name is set or updated.
    /// </summary>
    public event Action<string> OnDisplayNameUpdated;

    /// <summary>
    /// The most-recently set display name.
    /// </summary>
    public string Username { get; private set; }
    // Public handle and immutable store recipient are deliberately separate.
    public string PlayerId { get; private set; }
    public string StorePlayerId => CurrentAccount(_playfabID) ? _playfabID : null;
    public string UserTag => PlayerId; // Compatibility with existing profile displays.
    public bool NeedsUsernameSetup { get; private set; }
    public bool IsUpdatingUsername { get; private set; }
    public string UsernameSetupMessage { get; private set; }
    public string RankText { get; private set; } = "Rank 1 • Recruit";
    public event Action OnIdentityChanged;
    public event Action<string> OnUsernameFailed;
    public event Action<bool> OnUsernameBusyChanged;
    private static readonly Regex UsernamePattern = new Regex("^[a-zA-Z0-9_]{3,20}$", RegexOptions.CultureInvariant);

    public static bool TryNormalizeUsername(string value, out string normalized)
    {
        normalized = value?.Trim().ToLowerInvariant();
        return normalized != null && UsernamePattern.IsMatch(normalized);
    }

    // Null until this signed-in player's server data has loaded; never a locally calculated reward.
    public int? PlayerXP
    {
        get
        {
            var profile = PlayFabPlayerXPService.Instance;
            return profile != null && profile.PlayerId == _playfabID ? profile.XP : null;
        }
    }


    private void Awake()
    {
        // Singleton setup
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else Destroy(gameObject);
    }

    private void OnEnable() {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }
    private void OnDisable() {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void LoginWithEmail(string email, string password)
    {
        if (RejectLegacyPassword(password)) return;
        Authenticate(() => PlayFabClientAPI.LoginWithEmailAddress(new LoginWithEmailAddressRequest
        {
            Email = email.Trim(),
            Password = password, // Passwords must never be trimmed or saved locally.
            InfoRequestParameters = LoginInfo()
        }, result => CompleteLogin(result, false), AuthenticationFailed));
    }

    public void LoginAsGuest()
    {
        if (IsAuthenticating) return;
        // A random installation ID avoids sharing an account on devices with identical hardware IDs.
        string customId = PlayerPrefs.GetString(GuestIdPreferenceKey, "");
        if (string.IsNullOrEmpty(customId))
        {
            customId = Guid.NewGuid().ToString("N");
            PlayerPrefs.SetString(GuestIdPreferenceKey, customId);
            PlayerPrefs.Save(); // Keep the ID even when the first request fails or the app closes.
        }
        Authenticate(() => PlayFabClientAPI.LoginWithCustomID(new LoginWithCustomIDRequest
        {
            CustomId = customId,
            CreateAccount = true,
            InfoRequestParameters = LoginInfo()
        }, result => CompleteLogin(result, true), AuthenticationFailed));
    }

    public void RegisterUser(string displayName, string email, string password)
    {
        if (!TryNormalizeUsername(displayName, out var username))
        {
            OnAuthenticationFailed?.Invoke("Use 3-20 letters, numbers or underscores for your username.");
            return;
        }
        Authenticate(() => PlayFabClientAPI.RegisterPlayFabUser(new RegisterPlayFabUserRequest
        {
            Username = username, // PlayFab reserves account usernames atomically.
            DisplayName = username,
            Email = email.Trim(),
            Password = password,
            RequireBothUsernameAndEmail = true
        }, result =>
        {
            PrepareIdentity(result.PlayFabId, false);
            SetProfilePicture(null);
            VerifyExistingUsername(username, () => OnPlayfabLoggedIn(result.PlayFabId), true);
        }, AuthenticationFailed));
    }

    public void ResetPassword(string email, Action onSuccess = null)
    {
        Authenticate(() => PlayFabClientAPI.SendAccountRecoveryEmail(new SendAccountRecoveryEmailRequest
        {
            Email = email.Trim(),
            TitleId = PlayFabSettings.TitleId
        }, result =>
        {
            SetAuthenticating(false);
            onSuccess?.Invoke();
        }, AuthenticationFailed));
    }

    private static GetPlayerCombinedInfoRequestParams LoginInfo() => new GetPlayerCombinedInfoRequestParams
    {
        GetUserAccountInfo = true,
        GetUserData = true,
        GetUserReadOnlyData = true,
        UserDataKeys = new List<string> { "PlayerRank", UsernameChoiceKey }
    };

    private void PrepareIdentity(string playFabId, bool guest)
    {
        _playfabID = playFabId;
        IsGuest = guest;
        HasGoogleLinked = false;
        Username = guest ? "Guest" : "Choose username";
        PlayerId = null;
        NeedsUsernameSetup = !guest;
        IsUpdatingUsername = false;
        UsernameSetupMessage = "Choose a unique username. This will be your public Player ID.";
        RankText = "Rank 1 • Recruit";
        OnIdentityChanged?.Invoke();
    }

    private void CompleteLogin(LoginResult result, bool guest, bool googleRoute = false)
    {
        PrepareIdentity(result.PlayFabId, guest);
        if (!googleRoute) SetProfilePicture(null);
        HasGoogleLinked = googleRoute || result.InfoResultPayload?.AccountInfo?.OpenIdInfo?.Exists(
            identity => identity.ConnectionId == GoogleConnectionId) == true;
        var readOnly = result.InfoResultPayload?.UserReadOnlyData;
        if (readOnly != null && readOnly.TryGetValue("PlayerRank", out var rank))
        {
            try
            {
                var record = Newtonsoft.Json.Linq.JObject.Parse(rank.Value);
                int level = record.Value<int>("level");
                string title = record.Value<string>("title");
                if (level < 1 || string.IsNullOrWhiteSpace(title) || title.Length > 48) throw new FormatException();
                RankText = $"Rank {level} • {title}";
            }
            catch { RankText = "Rank unavailable"; }
        }
        string saved = result.InfoResultPayload?.AccountInfo?.TitleInfo?.DisplayName;
        var data = result.InfoResultPayload?.UserData;
        bool chosen = data != null && data.TryGetValue(UsernameChoiceKey, out var choice) && choice.Value == saved;
        if (!guest && TryNormalizeUsername(saved, out _) && (!googleRoute || chosen))
            VerifyExistingUsername(saved, () => OnPlayfabLoggedIn(result.PlayFabId));
        else OnPlayfabLoggedIn(result.PlayFabId);
    }

    // A lookup by TitleDisplayName only works with unique display names enabled.
    // Fail closed if the title is configured for duplicates; never publish an unverified Player ID.
    private void VerifyExistingUsername(string candidate, Action finished, bool recordChoice = false)
    {
        string player = _playfabID;
        PlayFabClientAPI.GetAccountInfo(new GetAccountInfoRequest { TitleDisplayName = candidate }, result =>
        {
            if (!CurrentAccount(player)) return;
            if (result.AccountInfo?.PlayFabId == player &&
                string.Equals(result.AccountInfo.TitleInfo?.DisplayName, candidate, StringComparison.OrdinalIgnoreCase))
            {
                string verified = result.AccountInfo.TitleInfo.DisplayName;
                if (recordChoice)
                {
                    PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest
                    {
                        Data = new Dictionary<string, string> { { UsernameChoiceKey, verified } }
                    }, saved =>
                    {
                        if (!CurrentAccount(player)) return;
                        AcceptUsername(verified);
                        finished?.Invoke();
                    }, error =>
                    {
                        if (!CurrentAccount(player)) return;
                        UsernameSetupMessage = "Your name was saved, but setup could not finish. Please retry.";
                        finished?.Invoke();
                    });
                    return;
                }
                AcceptUsername(verified);
            }
            else UsernameSetupMessage = "This username could not be verified. Please choose another.";
            finished?.Invoke();
        }, error =>
        {
            if (!CurrentAccount(player)) return;
            if (error.Error == PlayFabErrorCode.AccountNotFound)
                Debug.LogWarning("[PlayFab] Username lookup failed. Verify that non-unique title display names are disabled.");
            UsernameSetupMessage = error.Error == PlayFabErrorCode.AccountNotFound
                ? "Username verification is unavailable. Please try again later."
                : "Could not verify your username. Check your connection and try again.";
            finished?.Invoke();
        });
    }

    private bool CurrentAccount(string player) => this != null && !string.IsNullOrEmpty(player) && _playfabID == player &&
        PlayFabClientAPI.IsClientLoggedIn() && PlayFabSettings.staticPlayer.PlayFabId == player;

    private void AcceptUsername(string username)
    {
        Username = username;
        PlayerId = username;
        NeedsUsernameSetup = false;
        UsernameSetupMessage = null;
        OnDisplayNameUpdated?.Invoke(Username);
        OnIdentityChanged?.Invoke();
        if (SleepySailor.Economy.EconomyClient.Enabled) SleepySailor.Economy.EconomyClient.Ensure().Refresh();
    }

    public void SetUsername(string requested)
    {
        if (IsUpdatingUsername || !NeedsUsernameSetup || IsGuest || !CurrentAccount(_playfabID)) return;
        if (!TryNormalizeUsername(requested, out var username))
        {
            OnUsernameFailed?.Invoke("Use 3-20 letters, numbers or underscores.");
            return;
        }
        string player = _playfabID;
        SetUsernameBusy(true);
        void Failed(string message)
        {
            if (!CurrentAccount(player)) return;
            UsernameSetupMessage = message;
            SetUsernameBusy(false);
            OnUsernameFailed?.Invoke(message);
        }
        void Claim()
        {
            if (!CurrentAccount(player)) return;
            // This server mutation is the final collision check, including simultaneous claims.
            PlayFabClientAPI.UpdateUserTitleDisplayName(new UpdateUserTitleDisplayNameRequest { DisplayName = username }, result =>
            {
                if (!CurrentAccount(player)) return;
                if (!string.Equals(result.DisplayName, username, StringComparison.Ordinal))
                { Failed("That username was not saved. Please choose another."); return; }
                VerifyExistingUsername(username, () =>
                {
                    if (NeedsUsernameSetup) Failed(UsernameSetupMessage);
                    else SetUsernameBusy(false);
                }, true);
            }, error => Failed(UsernameError(error)));
        }
        try
        {
            // Also protect usernames reserved by older email/Google accounts without a display name.
            PlayFabClientAPI.GetAccountInfo(new GetAccountInfoRequest { Username = username }, result =>
            {
                if (!CurrentAccount(player)) return;
                if (result.AccountInfo?.PlayFabId == player) Claim();
                else Failed("That username is already taken. Please choose another.");
            }, error =>
            {
                if (!CurrentAccount(player)) return;
                if (error.Error == PlayFabErrorCode.AccountNotFound) Claim();
                else Failed("Could not check that username. Please try again.");
            });
        }
        catch (Exception) { Failed("Could not connect. Please try again."); }
    }

    private void SetUsernameBusy(bool busy)
    {
        IsUpdatingUsername = busy;
        OnUsernameBusyChanged?.Invoke(busy);
    }

    private static string UsernameError(PlayFabError error)
    {
        if (error.Error == PlayFabErrorCode.NameNotAvailable || error.Error == PlayFabErrorCode.UsernameNotAvailable)
            return "That username is already taken. Please choose another.";
        if (error.Error == PlayFabErrorCode.ProfaneDisplayName || error.Error == PlayFabErrorCode.InvalidUsername)
            return "Please choose a different username using letters, numbers or underscores.";
        return "Could not save your username. Check your connection and try again.";
    }

    private void Authenticate(Action request, string googleOperation = null)
    {
        if (IsAuthenticating) return;
        SetAuthenticating(true);
        try { request(); }
        catch (Exception exception)
        {
            if (googleOperation != null)
                Debug.LogWarning($"[GoogleAuth] PlayFab {googleOperation} could not start ({exception.GetType().Name}). Check PlayFab SDK initialization, network access, and the game's Title ID; exception details omitted.");
            else Debug.LogWarning($"[PlayFab] Authentication could not start ({exception.GetType().Name}).");
            SetAuthenticating(false);
            OnAuthenticationFailed?.Invoke("Unable to connect. Please check your connection and try again.");
        }
    }

    private void SetAuthenticating(bool value)
    {
        IsAuthenticating = value;
        OnAuthenticationStateChanged?.Invoke(value);
    }

    private void AuthenticationFailed(PlayFabError error)
    {
        // Do not put credentials, addresses or backend error details into the UI/log.
        Debug.LogWarning($"[PlayFab] Authentication failed: {error.Error}");
        SetAuthenticating(false);
        string message;
        switch (error.Error)
        {
            case PlayFabErrorCode.InvalidEmailOrPassword:
            case PlayFabErrorCode.AccountNotFound:
                message = "Email or password is incorrect. Try again or create an account."; break;
            case PlayFabErrorCode.EmailAddressNotAvailable:
                message = "This email is already registered. Sign in or reset your password."; break;
            case PlayFabErrorCode.InvalidEmailAddress:
                message = "Please enter a valid email address."; break;
            case PlayFabErrorCode.InvalidPassword:
                message = "Please use a password between 6 and 100 characters."; break;
            case PlayFabErrorCode.NameNotAvailable:
            case PlayFabErrorCode.UsernameNotAvailable:
                message = "That username is already taken. Please choose another."; break;
            case PlayFabErrorCode.InvalidUsername:
                message = "Use 3-20 letters, numbers or underscores for your username."; break;
            case PlayFabErrorCode.ProfaneDisplayName:
                message = "Please choose a different username."; break;
            case PlayFabErrorCode.APIClientRequestRateLimitExceeded:
                message = "Too many attempts. Please wait a moment and try again."; break;
            default:
                message = "Sign-in service unavailable. Check your connection and try again."; break;
        }
        OnAuthenticationFailed?.Invoke(message);
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Game_Menu" && IsAuthenticating) SetAuthenticating(false);
        // Check if the scene is the one you want to load
        if (scene.name == "ZDOMAINMENU")
        {
            // Call your method here
            // LoadPurchases(_playfabID);
        }
    }



    /// <summary>Signs in or creates a Google-only player using a verified OIDC credential.</summary>
    public void LoginWithGoogleIdentity(string idToken, string connectionId, string emailHint = null, string picture = null)
    {
        if (IsAuthenticating || !ValidGoogleIdentity(idToken, connectionId)) return;
        Debug.Log("[GoogleAuth] PlayFab LoginWithOpenIdConnect starting; connection=google-cold-state; CreateAccount=true.");
        Authenticate(() => PlayFabClientAPI.LoginWithOpenIdConnect(new LoginWithOpenIdConnectRequest {
            ConnectionId = GoogleConnectionId, IdToken = idToken, CreateAccount = true, InfoRequestParameters = LoginInfo()
        }, result => {
            SetProfilePicture(picture);
            CompleteLogin(result, false, true);
        }, error => {
            LogGoogleAuthenticationError("LoginWithOpenIdConnect", error);
            AuthenticationFailed(error);
        }), "LoginWithOpenIdConnect");
    }

    /// <summary>Optional Settings action: attach Google to the current player without signing into another player.</summary>
    public void LinkGoogleIdentity(string idToken, string connectionId, string expectedPlayerId)
    {
        if (IsAuthenticating || !ValidGoogleIdentity(idToken, connectionId)) return;
        if (!CurrentAccount(expectedPlayerId))
        {
            OnAuthenticationFailed?.Invoke("Account changed. Open Settings and try connecting Google again.");
            return;
        }
        Authenticate(() => PlayFabClientAPI.LinkOpenIdConnect(new LinkOpenIdConnectRequest {
            ConnectionId = GoogleConnectionId, IdToken = idToken, ForceLink = false
        }, result => {
            SetAuthenticating(false);
            if (!CurrentAccount(expectedPlayerId)) return;
            HasGoogleLinked = true;
            if (IsGuest)
            {
                IsGuest = false;
                NeedsUsernameSetup = true;
                Username = "Choose username";
            }
            OnIdentityChanged?.Invoke();
            OnGoogleLinked?.Invoke();
        }, error => {
            SetAuthenticating(false);
            if (!CurrentAccount(expectedPlayerId)) return;
            LogGoogleAuthenticationError("LinkOpenIdConnect", error);
            OnAuthenticationFailed?.Invoke(error.Error == PlayFabErrorCode.LinkedIdentifierAlreadyClaimed
                ? "This Google account belongs to another player. Choose a different Google account."
                : "Google could not be connected. Please try again.");
        }), "LinkOpenIdConnect");
    }

    private bool ValidGoogleIdentity(string idToken, string connectionId)
    {
        if (connectionId == GoogleConnectionId && !string.IsNullOrEmpty(idToken)) return true;
        Debug.LogWarning("[GoogleAuth] PlayFab handoff rejected: missing identity credential or unexpected connection ID. Check the google-cold-state OpenID configuration; credential values omitted.");
        OnAuthenticationFailed?.Invoke("Google sign-in configuration is unavailable. Please use email.");
        return false;
    }

    private static void LogGoogleAuthenticationError(string operation, PlayFabError error)
    {
        string help;
        switch (error.Error)
        {
            case PlayFabErrorCode.InvalidIdentityProviderId:
            case PlayFabErrorCode.MisconfiguredIdentityProvider:
            case PlayFabErrorCode.FeatureNotConfiguredForTitle:
                help = "Check the game's PlayFab Title ID and that title's google-cold-state OpenID connection, Google client ID, issuer/discovery settings, and backend nonce setup."; break;
            case PlayFabErrorCode.InvalidAuthToken:
            case PlayFabErrorCode.InvalidGoogleToken:
            case PlayFabErrorCode.InvalidSignature:
            case PlayFabErrorCode.TokenSigningKeyNotFound:
            case PlayFabErrorCode.ExpiredAuthToken:
            case PlayFabErrorCode.AuthTokenExpired:
                help = "Restart Google sign-in for a fresh token. Check the PlayFab OpenID audience/client ID, Google issuer/signing configuration, nonce setup, and device clock."; break;
            case PlayFabErrorCode.LinkedIdentifierAlreadyClaimed:
                help = "This Google identity already belongs to another player. Sign into that account; do not force-link or move the identity."; break;
            case PlayFabErrorCode.InvalidEmailOrPassword:
                help = "Use the existing Cold State account password, or reset it before linking Google."; break;
            case PlayFabErrorCode.ConnectionError:
                help = "Check internet/DNS access to PlayFab and the game's Title ID; the Google backend handoff already completed."; break;
            case PlayFabErrorCode.APIClientRequestRateLimitExceeded:
                help = "Wait before retrying; PlayFab rate-limited this request."; break;
            default:
                help = "Check this error code in PlayFab and confirm the game's Title ID and google-cold-state OpenID configuration. Provider message/details omitted to protect credentials."; break;
        }
        // ErrorMessage, ErrorDetails and GenerateErrorReport can contain credentials or account data.
        Debug.LogWarning($"[GoogleAuth] PlayFab {operation} failed: HTTP={error.HttpCode}; code={error.Error} ({(int)error.Error}). {help}");
    }
    private bool RejectLegacyPassword(string password)
    {
        if (IsAuthenticating) return true;
        string hash;
        using (var sha = System.Security.Cryptography.SHA256.Create())
            hash = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password ?? ""))).Replace("-", "").ToLowerInvariant();
        if (hash != LegacyPasswordHash) return false;
        OnAuthenticationFailed?.Invoke("This account needs a private password. Use Reset Password, then sign in with your private password.");
        return true;
    }
    public void SetProfilePicture(string pictureUrl)
    {
        ProfilePictureUrl = pictureUrl;
        OnProfilePictureUpdated?.Invoke(pictureUrl);
    }

    private void OnPlayfabLoggedIn(string playFabId)
    {
        Debug.Log($"[PlayFab] PlayFabId = {playFabId}. Loading Game_Menu…");
        _playfabID = playFabId;
        OnIdentityChanged?.Invoke();
        OnLoginSucceeded?.Invoke();
        PlayFabPlayerXPService.Ensure().Refresh();
        SceneManager.LoadScene("Game_Menu");
    }

    /// <summary>
    /// Purchase and Save Item System
    /// </summary>

    public void SavePurchasedItems(List<string> itemIds, Action onComplete = null)
    {
        var json = JsonConvert.SerializeObject(itemIds);
        var req = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string> {
            { "PurchasedItems", json }
        }
        };
        PlayFabClientAPI.UpdateUserData(req,
            result =>
            {
                Debug.Log("[PlayFab] Saved PurchasedItems.");
                onComplete?.Invoke();
            },
            error => Debug.LogError($"[PlayFab] Failed to save purchases: {error.GenerateErrorReport()}")
        );
    }

    public void GetPurchasedItems(Action<List<string>> onSuccess)
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(),
            result =>
            {
                if (result.Data != null && result.Data.ContainsKey("PurchasedItems"))
                {
                    var json = result.Data["PurchasedItems"].Value;
                    var list = JsonConvert.DeserializeObject<List<string>>(json);
                    onSuccess?.Invoke(list);
                }
                else onSuccess?.Invoke(new List<string>());
            },
            error =>
            {
                Debug.LogError($"[PlayFab] Failed to get purchases: {error.GenerateErrorReport()}");
                onSuccess?.Invoke(new List<string>());
            }
        );
    }
    // private void LoadPurchases(string playFabId)
    // {

    //     Debug.Log($"[PlayFab] PlayFabId = {playFabId}. Loading data…");
    //     ShopManager shopManager = FindObjectOfType<ShopManager>();

    //    shopManager.LoadPlayerPurchases(() =>
    //     {
    //         // Now that purchases are loaded, you can safely show the menu
    //         Debug.Log("[PlayFab] Purchases loaded. Showing menu...");
    //     });
    // }



    //////////////////////////////////////////////////////////////////////////////////////////////////////////////



    ///  <summary>
    /// Section for Playfab API virtual currency calls
    /// </summary>

    //Dont remove or touch the comment section below


    // public void GetVirtualCurrency()
    // {
    //     var request = new GetUserInventoryRequest();
    //     PlayFabClientAPI.GetUserInventory(request, OnGetVirtualCurrencySuccess, OnPlayFabError);
    // }
    // private void OnGetVirtualCurrencySuccess(GetUserInventoryResult result)
    // {
    //     // Assuming you have a UI element to display the currency
    //     int currencyAmount = result.VirtualCurrency["ZT"];
    //     tokenText.text = currencyAmount.ToString() + " ZT";
    //     Debug.Log($"[PlayFab] Virtual currency amount: {currencyAmount}");
    //     // Update your UI here
    // }
    // private void OnPlayFabError(PlayFabError error)
    // {
    //     Debug.LogError($"[PlayFab] Error: {error.GenerateErrorReport()}");
    // }

    //////////////////////////////////////////////////////////

}
