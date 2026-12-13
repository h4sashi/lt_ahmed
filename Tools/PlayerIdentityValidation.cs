using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.Internal;
using SixPathStudios.MainMenuUI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class PlayerIdentityValidation
{
    const string GooglePlayer = "A1B2C3D4E5F60708";
    static readonly List<string> report = new List<string>();
    static PlayFabManager manager;
    static Transport transport;
    static int phase, wait;
    static string clipboard;
    static PlayerIdentityValidation() { EditorApplication.update += Tick; }
    static void Check(bool valid, string label)
    {
        if (!valid) throw new Exception(label);
        report.Add("PASS: " + label);
    }
    static T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(obj);
    static UserAccountInfo Account(string player, string username) => new UserAccountInfo {
        PlayFabId = player, TitleInfo = new UserTitleInfo { DisplayName = username }
    };
    static void SuccessAccount(string player, string username) => transport.Success(new GetAccountInfoResult { AccountInfo = Account(player, username) });
    static void SetName(PlayerIdentityView view, string name)
    {
        Field<TMP_InputField>(view, "usernameInput").text = name;
        Field<Button>(view, "saveButton").onClick.Invoke();
    }

    public static void CheckInstalledScene()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/IdentitySceneIntegration.unity");
        var view = Object.FindFirstObjectByType<PlayerIdentityView>();
        Check(view != null, "Actual Game_Menu identity prefab instance imports natively");
        var serialized = new SerializedObject(view);
        var property = serialized.GetIterator();
        while (property.NextVisible(true))
            if (property.propertyType == SerializedPropertyType.ObjectReference)
                Check(property.objectReferenceValue != null, "Identity scene field resolves: " + property.name);
        foreach (var text in view.GetComponentsInChildren<TMP_Text>(true))
            Check(text.font != null, "Shared menu font resolves: " + text.name);
        var input = Field<TMP_InputField>(view, "usernameInput");
        Check(input.onSubmit.GetPersistentTarget(0) == view && input.onSubmit.GetPersistentMethodName(0) == "SubmitUsername", "Keyboard submission is wired to the username controller");
        foreach (var button in view.GetComponentsInChildren<Button>(true))
            Check(button.onClick.GetPersistentTarget(0) == view, "Identity action is wired: " + button.name);
        Check(!Field<GameObject>(view, "identityCard").activeSelf, "Profile details are hidden in the authored main-menu prefab");
        Check(!Field<GameObject>(view, "usernamePanel").activeSelf, "Username setup stays hidden until an account requires it");
        Check(Field<Button>(view, "closeProfileButton").onClick.GetPersistentMethodName(0) == "CloseProfile", "Profile close action is wired");
        File.WriteAllLines("/private/tmp/cold-state-identity-scene-validation.txt", report);
        Debug.Log("PLAYER IDENTITY SCENE VALIDATION PASSED: " + report.Count + " checks");
    }

    public static void CheckAllInstalledScenes()
    {
        CheckInstalledScene();
        LoginScreenValidation.CheckSceneWiring();
    }

    public static void Run()
    {
        LoginScreenSetup.BuildPlayerIdentityPrefab();
        Directory.CreateDirectory("Assets/Scenes");
        var menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Main Menu Profile Fixture", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup), typeof(GraphicRaycaster), typeof(MainMenuView));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var view = root.GetComponent<MainMenuView>(); view.visibility = root.GetComponent<CanvasGroup>();
        view.playerName = Label(root.transform, "Player Name", new Vector2(138, -36), 27);
        view.playerRank = Label(root.transform, "Player Rank", new Vector2(138, -72), 18);
        view.avatar = new GameObject("Player Avatar", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        view.avatar.transform.SetParent(root.transform, false);
        view.avatar.rectTransform.anchorMin = view.avatar.rectTransform.anchorMax = view.avatar.rectTransform.pivot = new Vector2(0, 1);
        view.avatar.rectTransform.anchoredPosition = new Vector2(53, -34);
        view.avatar.rectTransform.sizeDelta = new Vector2(68, 64);
        root.AddComponent<MainMenuGameBridge>().view = view;
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(LoginScreenSetup.IdentityPrefabPath));
        new GameObject("Events", typeof(EventSystem), typeof(StandaloneInputModule));
        EditorSceneManager.SaveScene(menuScene, "Assets/Scenes/Game_Menu.unity");
        var login = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(login, "Assets/Scenes/LoginFixture.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Game_Menu.unity", true), new EditorBuildSettingsScene("Assets/Scenes/LoginFixture.unity", true) };
        SessionState.SetBool("PlayerIdentity.Validation", true);
        EditorApplication.isPlaying = true;
    }
    static TMP_Text Label(Transform parent, string name, Vector2 position, int size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position; rect.sizeDelta = new Vector2(350, 32);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Regular SDF.asset");
        text.fontSize = size; return text;
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool("PlayerIdentity.Validation", false)) return;
        try
        {
            if (phase == 0)
            {
                clipboard = GUIUtility.systemCopyBuffer;
                typeof(PlayFabSettings).GetField("_playFabShared", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, ScriptableObject.CreateInstance<PlayFabSharedSettings>());
                PlayFabSettings.TitleId = "FIXTURE";
                PlayFabSettings.staticPlayer.ForgetAllCredentials();
                transport = new Transport(); PluginManager.SetPlugin(transport, PluginContract.PlayFab_Transport);
                manager = new GameObject("PlayFab Manager").AddComponent<PlayFabManager>();
                Check(PlayFabManager.TryNormalizeUsername(" Shadow_7 ", out var normalized) && normalized == "shadow_7" &&
                    !PlayFabManager.TryNormalizeUsername("bad name", out _) && !PlayFabManager.TryNormalizeUsername("ab", out _), "Public handles are normalized and validate consistently before requests");
                manager.LoginWithGoogleIdentity("fixture-id-token", PlayFabManager.GoogleConnectionId);
                Check(transport.Peek.ApiRequest is LoginWithOpenIdConnectRequest lookup && lookup.CreateAccount == true,
                    "Google login signs in or creates the player directly without account linking");
                transport.Success(new LoginResult { PlayFabId = GooglePlayer });
                Check(manager.NeedsUsernameSetup && manager.PlayerId == null && manager.StorePlayerId == GooglePlayer, "New Google account enters the menu with pending public identity and a stable store recipient");
                phase = 1; wait = 0;
            }
            else if (phase == 1 && SceneManager.GetActiveScene().name == "Game_Menu" && ++wait > 3)
            {
                var view = Object.FindFirstObjectByType<PlayerIdentityView>();
                var menu = Object.FindFirstObjectByType<MainMenuView>();
                Check(Field<GameObject>(view, "usernamePanel").activeSelf && !menu.visibility.interactable, "Google first-time username panel opens in the menu and blocks underlying controls");
                Check(menu.playerRank.text.Contains("Rank 1") && menu.playerRank.text.Contains("Recruit"), "New profiles show their starting rank instead of replacing the rank row with XP status");
                view.OpenProfile();
                Check(!Field<GameObject>(view, "identityCard").activeSelf, "Profile access cannot bypass mandatory username setup");
                Capture("choose-username");
                SetName(view, "bad name");
                Check(transport.Count == 0 && Field<TMP_Text>(view, "statusText").text.Contains("3-20"), "Username popup rejects malformed handles without a request");
                SetName(view, "taken");
                SuccessAccount("OTHER-PLAYER", "taken");
                Check(transport.Count == 0 && manager.PlayerId == null && Field<TMP_Text>(view, "statusText").text.Contains("taken"), "Names reserved by pre-existing account usernames cannot be claimed");
                SetName(view, "racing_name");
                transport.Fail(PlayFabErrorCode.AccountNotFound);
                Check(transport.Peek.ApiRequest is UpdateUserTitleDisplayNameRequest, "Final reservation uses PlayFab's server-side title-name mutation");
                view.SaveUsername();
                Check(transport.Count == 1, "Repeated username confirmation cannot send parallel mutations");
                transport.Fail(PlayFabErrorCode.NameNotAvailable);
                Check(manager.NeedsUsernameSetup && !manager.IsUpdatingUsername && Field<TMP_Text>(view, "statusText").text.Contains("taken"), "A simultaneous reservation losing on the server remains in the popup with a taken-name error");
                SetName(view, "shadow_7"); transport.Fail(PlayFabErrorCode.ConnectionError);
                Check(transport.Count == 0 && manager.PlayerId == null && Field<Button>(view, "saveButton").interactable, "Availability network errors permit retry without assuming a name is free");
                SetName(view, "shadow_7"); transport.Fail(PlayFabErrorCode.AccountNotFound);
                transport.Success(new UpdateUserTitleDisplayNameResult { DisplayName = "old_name" });
                Check(manager.PlayerId == null && manager.NeedsUsernameSetup, "An update returning an unchanged server name is never published as success");
                SetName(view, "shadow_7"); transport.Fail(PlayFabErrorCode.AccountNotFound);
                transport.Success(new UpdateUserTitleDisplayNameResult { DisplayName = "shadow_7" });
                Check(transport.Peek.ApiRequest is GetAccountInfoRequest verification && verification.TitleDisplayName == "shadow_7", "Saved display names must resolve back to the same account before becoming Player IDs");
                transport.Fail(PlayFabErrorCode.AccountNotFound);
                Check(manager.PlayerId == null && manager.NeedsUsernameSetup && !manager.IsUpdatingUsername, "Non-unique-title configuration or failed verification cannot activate an ambiguous Player ID");
                SetName(view, " Shadow_7 ");
                SuccessAccount(GooglePlayer, "shadow_7"); // Existing native name on this account is allowed.
                transport.Success(new UpdateUserTitleDisplayNameResult { DisplayName = "shadow_7" });
                SuccessAccount(GooglePlayer, "shadow_7");
                Check(transport.Peek.ApiRequest is UpdateUserDataRequest choice && choice.Data[PlayFabManager.UsernameChoiceKey] == "shadow_7", "Username setup records the player's explicit choice for subsequent Google logins");
                transport.Fail(PlayFabErrorCode.ConnectionError);
                Check(manager.NeedsUsernameSetup && !manager.IsUpdatingUsername, "Interrupted onboarding persistence keeps setup recoverable instead of falsely completing it");
                SetName(view, "shadow_7"); SuccessAccount(GooglePlayer, "shadow_7");
                transport.Success(new UpdateUserTitleDisplayNameResult { DisplayName = "shadow_7" });
                SuccessAccount(GooglePlayer, "shadow_7");
                transport.Success(new UpdateUserDataResult());
                Object.FindFirstObjectByType<MainMenuGameBridge>().SendMessage("RefreshData");
                Check(!manager.NeedsUsernameSetup && manager.Username == "shadow_7" && manager.PlayerId == "shadow_7", "Verified username is used consistently as display name and public Player ID");
                Check(!Field<GameObject>(view, "usernamePanel").activeSelf && menu.visibility.interactable, "Successful confirmation closes the popup and restores menu input");
                Check(menu.playerName.text == "shadow_7", "Top-left menu profile reads the signed-in account directly, without the disabled legacy name label");
                view.SendMessage("Update");
                Check(Field<TMP_Text>(view, "playerIdText").text == "shadow_7" && Field<TMP_Text>(view, "storeIdText").text == GooglePlayer, "Profile fields display the public Player ID and separate immutable Store ID");
                Check(!Field<GameObject>(view, "identityCard").activeSelf, "Signing in and setting a username leaves profile details hidden");
                Canvas.ForceUpdateCanvases(); view.SendMessage("LateUpdate");
                ClickProfile(menu.avatar.rectTransform);
                Check(Field<GameObject>(view, "identityCard").activeSelf && !menu.visibility.interactable && !menu.visibility.blocksRaycasts && PlayerIdentityView.BlocksMenuActions,
                    "Clicking the avatar opens the profile and blocks underlying menu actions");
                Check(Field<TMP_Text>(view, "profileUsernameText").text == "shadow_7" && Field<TMP_Text>(view, "profileRankText").text == manager.RankText,
                    "Profile popup shows the signed-in username and rank");
                Field<Button>(view, "closeProfileButton").onClick.Invoke();
                Check(!Field<GameObject>(view, "identityCard").activeSelf && menu.visibility.interactable && menu.visibility.blocksRaycasts && PlayerIdentityView.BlocksMenuActions,
                    "Close restores menu input and consumes the dismissal frame");
                ClickProfile(menu.playerName.rectTransform);
                Check(Field<GameObject>(view, "identityCard").activeSelf, "Clicking the username opens the same profile popup");
                view.CopyStoreId(); Check(GUIUtility.systemCopyBuffer == GooglePlayer, "Store copy action copies the full immutable account ID");
                view.CopyPlayerId(); Check(GUIUtility.systemCopyBuffer == "shadow_7", "Player ID copy action copies the public username");
                var xp = LtAhmed.Progression.PlayFabPlayerXPService.Ensure(); xp.PlayerId = GooglePlayer; xp.XP = 1234;
                Object.FindFirstObjectByType<MainMenuGameBridge>().SendMessage("RefreshData");
                Check(menu.playerRank.text.Contains("Rank 1") && menu.playerRank.text.Contains("1,234 XP"), "Confirmed account XP accompanies the rank without inventing rank thresholds");
                Capture("profile-and-store-id");
                menu.Hide(); view.SendMessage("Update");
                Check(!Field<GameObject>(view, "identityCard").activeSelf && !menu.visibility.interactable,
                    "Leaving the home menu dismisses the profile without re-enabling hidden controls");
                menu.Show(); view.SendMessage("Update");
                Capture("profile-collapsed");
                view.OpenProfile();
                PlayFabSettings.staticPlayer.PlayFabId = "OTHER-SESSION"; view.SendMessage("Update");
                Check(!Field<GameObject>(view, "identityCard").activeSelf, "Account changes dismiss an open profile before exposing stale IDs");
                PlayFabSettings.staticPlayer.PlayFabId = GooglePlayer; view.SendMessage("Update");
                manager.LoginWithGoogleIdentity("returning-id-token", PlayFabManager.GoogleConnectionId);
                transport.Success(new LoginResult { PlayFabId = GooglePlayer, InfoResultPayload = new GetPlayerCombinedInfoResultPayload {
                    AccountInfo = Account(GooglePlayer, "shadow_7"),
                    UserData = new Dictionary<string, UserDataRecord> { { PlayFabManager.UsernameChoiceKey, new UserDataRecord { Value = "shadow_7" } } },
                    UserReadOnlyData = new Dictionary<string, UserDataRecord> { { "PlayerRank", new UserDataRecord { Value = "{\"level\":5,\"title\":\"Captain\"}" } } }
                }});
                SuccessAccount(GooglePlayer, "shadow_7");
                Check(manager.Username == "shadow_7" && !manager.NeedsUsernameSetup && manager.RankText == "Rank 5 • Captain", "Returning Google login preserves the chosen username and loads server read-only rank");
                phase = 2; wait = 0;
            }
            else if (phase == 2 && SceneManager.GetActiveScene().name == "Game_Menu" && ++wait > 3)
            {
                var view = Object.FindFirstObjectByType<PlayerIdentityView>();
                Check(!Field<GameObject>(view, "usernamePanel").activeSelf && Object.FindFirstObjectByType<MainMenuView>().playerRank.text.Contains("Captain"), "Returning Google players see their saved profile without another username prompt");
                manager.LoginWithGoogleIdentity("second-id-token", PlayFabManager.GoogleConnectionId);
                transport.Success(new LoginResult { PlayFabId = "SECOND-PLAYER", InfoResultPayload = new GetPlayerCombinedInfoResultPayload {
                    AccountInfo = Account("SECOND-PLAYER", "borrowed_surname")
                }});
                Check(manager.NeedsUsernameSetup && manager.PlayerId == null, "A legacy Google surname without an explicit username choice still requires onboarding");
                phase = 3; wait = 0;
            }
            else if (phase == 3 && SceneManager.GetActiveScene().name == "Game_Menu" && ++wait > 3)
            {
                var view = Object.FindFirstObjectByType<PlayerIdentityView>();
                SetName(view, "stale_name");
                PlayFabSettings.staticPlayer.PlayFabId = "EXTERNALLY-SWITCHED";
                SuccessAccount("SECOND-PLAYER", "stale_name");
                Check(transport.Count == 0 && manager.PlayerId == null && manager.StorePlayerId == null, "A delayed username check after account switching cannot update or expose the previous account's identity");
                view.SendMessage("Update");
                Check(!Field<GameObject>(view, "identityCard").activeSelf && !Field<GameObject>(view, "usernamePanel").activeSelf, "Signed-out or mismatched credentials hide stale store recipient details");
                Finish(0);
            }
        }
        catch (Exception error)
        {
            report.Add("FAIL: " + error);
            Debug.LogException(error); Finish(1);
        }
    }
    static void Finish(int code)
    {
        GUIUtility.systemCopyBuffer = clipboard ?? "";
        SessionState.SetBool("PlayerIdentity.Validation", false);
        File.WriteAllLines("/private/tmp/cold-state-identity-validation.txt", report);
        if (code == 0) Debug.Log("PLAYER IDENTITY VALIDATION PASSED: " + report.Count + " checks");
        EditorApplication.Exit(code);
    }
    static void ClickProfile(RectTransform source)
    {
        var position = RectTransformUtility.WorldToScreenPoint(null, source.TransformPoint(source.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { position = position, button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Check(hits.Count > 0 && hits[0].gameObject.name == "Open Player Profile", "Profile hit area receives pointer input at " + source.name);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }
    static void Capture(string name)
    {
        const int width = 1686, height = 933;
        var camera = new GameObject("Capture Camera", typeof(Camera)).GetComponent<Camera>();
        camera.backgroundColor = new Color(.08f, .09f, .09f); camera.clearFlags = CameraClearFlags.SolidColor;
        var texture = new RenderTexture(width, height, 24); camera.targetTexture = texture;
        camera.orthographic = true; camera.orthographicSize = height / 2f; camera.transform.position = new Vector3(0, 0, -10);
        var restore = new List<Action>();
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            var originalRect = (RectTransform)canvas.transform;
            var mode = canvas.renderMode;
            var originalSize = originalRect.sizeDelta;
            var originalPosition = originalRect.position;
            var originalScale = originalRect.localScale;
            var scaler = canvas.GetComponent<CanvasScaler>();
            var scaleMode = scaler.uiScaleMode;
            restore.Add(() => {
                canvas.renderMode = mode;
                originalRect.sizeDelta = originalSize; originalRect.position = originalPosition; originalRect.localScale = originalScale;
                scaler.uiScaleMode = scaleMode;
            });
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            rect.sizeDelta = new Vector2(width, height); rect.position = Vector3.zero; rect.localScale = Vector3.one;
            canvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        }
        Canvas.ForceUpdateCanvases();
        foreach (var fit in Object.FindObjectsByType<MainMenuSafeArea>(FindObjectsSortMode.None)) fit.SendMessage("Update");
        Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = texture;
        var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
        image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
        File.WriteAllBytes("/private/tmp/cold-state-" + name + ".png", image.EncodeToPNG());
        RenderTexture.active = null; camera.targetTexture = null;
        foreach (var action in restore) action();
        Canvas.ForceUpdateCanvases();
        Object.DestroyImmediate(image); Object.DestroyImmediate(texture); Object.DestroyImmediate(camera.gameObject);
    }
    sealed class Transport : ITransportPlugin
    {
        readonly Queue<CallRequestContainer> pending = new Queue<CallRequestContainer>();
        public CallRequestContainer Peek => pending.Peek(); public int Count => pending.Count;
        public bool IsInitialized => true;
        public void Initialize() {} public void Update() {} public void OnDestroy() {}
        public int GetPendingMessages() => pending.Count;
        public void MakeApiCall(object value) => pending.Enqueue((CallRequestContainer)value);
        public void SimpleGetCall(string url, Action<byte[]> ok, Action<string> fail) => throw new NotSupportedException();
        public void SimplePutCall(string url, byte[] body, Action<byte[]> ok, Action<string> fail) => throw new NotSupportedException();
        public void SimplePostCall(string url, byte[] body, Action<byte[]> ok, Action<string> fail) => throw new NotSupportedException();
        public void Fail(PlayFabErrorCode code) => pending.Dequeue().ErrorCallback(new PlayFabError { Error = code });
        public void Success(PlayFab.SharedModels.PlayFabResultCommon result)
        {
            var request = pending.Dequeue();
            if (result is LoginResult login) PlayFabSettings.staticPlayer.PlayFabId = login.PlayFabId;
            if (result is RegisterPlayFabUserResult registration) PlayFabSettings.staticPlayer.PlayFabId = registration.PlayFabId;
            PlayFabSettings.staticPlayer.ClientSessionTicket = "fixture-session";
            request.ApiResult = result; request.InvokeSuccessCallback();
        }
    }
}
