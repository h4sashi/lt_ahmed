using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.Internal;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class GoogleAccountValidation
{
    static readonly List<string> report = new List<string>();
    static PlayFabManager manager;
    static Transport transport;
    static int phase, wait;
    const string Existing = "EXISTING-PLAYER";
    static GoogleAccountValidation() { EditorApplication.update += Tick; }
    static void Check(bool condition, string label) { if (!condition) throw new Exception(label); report.Add("PASS: " + label); }
    static T Field<T>(object value, string name) => (T)value.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
    static void Set(object value, string name, object field) => value.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(value, field);
    static LoginResult Login(string id) => new LoginResult { PlayFabId = id, InfoResultPayload = new GetPlayerCombinedInfoResultPayload {
        AccountInfo = new UserAccountInfo { PlayFabId = id, TitleInfo = new UserTitleInfo { DisplayName = "email_player" } },
        UserData = new Dictionary<string, UserDataRecord> { { PlayFabManager.UsernameChoiceKey, new UserDataRecord { Value = "email_player" } } }
    }};
    public static void Run()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(menu, "Assets/Scenes/Game_Menu.unity");
        var login = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(login, "Assets/Scenes/LoginFixture.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Game_Menu.unity", true), new EditorBuildSettingsScene("Assets/Scenes/LoginFixture.unity", true) };
        SessionState.SetBool("GoogleAccount.Validation", true);
        EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool("GoogleAccount.Validation", false)) return;
        try {
            if (phase == 0) {
                typeof(PlayFabSettings).GetField("_playFabShared", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, ScriptableObject.CreateInstance<PlayFabSharedSettings>());
                PlayFabSettings.TitleId = "FIXTURE"; PlayFabSettings.staticPlayer.ForgetAllCredentials();
                transport = new Transport(); PluginManager.SetPlugin(transport, PluginContract.PlayFab_Transport);
                manager = new GameObject("PlayFab Manager").AddComponent<PlayFabManager>();
                new GameObject("Events", typeof(EventSystem), typeof(StandaloneInputModule));
                new GameObject("Google service", typeof(GoogleLogin));
                var ui = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LoginScreenSetup.PrefabPath)).GetComponent<LoginManager>();
                ui.SendMessage("Start");
                Check(Array.TrueForAll(ui.GetComponentsInChildren<Button>(true), button => button.name != "Connect Existing Account"), "Login prefab no longer contains the existing-account linking panel");
                Check(ui.GetComponentsInChildren<TMP_InputField>(true).Length == 7, "Login retains only email, registration and recovery inputs");
                manager.LoginWithGoogleIdentity("token", "wrong-connection");
                Check(transport.Count == 0, "Provider configuration mismatch is rejected without sending credentials");
                manager.LoginWithEmail("player@example.invalid", string.Concat("Default", "Pass", 123, "!"));
                Check(transport.Count == 0 && Field<TMP_Text>(ui, "statusText").text.Contains("Reset Password"), "Legacy shared-password login still directs the owner to recovery");
                manager.LoginWithGoogleIdentity("verified-token", PlayFabManager.GoogleConnectionId, "hint@example.invalid");
                Check(transport.Peek.ApiRequest is LoginWithOpenIdConnectRequest request && request.CreateAccount == true && request.IdToken == "verified-token", "Google immediately signs in or creates a player using the verified provider identity");
                manager.LoginWithGoogleIdentity("repeated-token", PlayFabManager.GoogleConnectionId);
                Check(transport.Count == 1, "Repeated clicks cannot start parallel Google login requests");
                transport.Fail(PlayFabErrorCode.ConnectionError);
                Check(!manager.IsAuthenticating && Field<CanvasGroup>(ui, "formGroup").interactable && Field<TMP_Text>(ui, "statusText").text.Length > 0, "A Google service failure unlocks the login form for retry");
                manager.LoginWithGoogleIdentity("retry-token", PlayFabManager.GoogleConnectionId);
                transport.Success(new LoginResult { PlayFabId = "NEW-GOOGLE-PLAYER" });
                phase = 1; wait = 0;
            } else if (phase == 1 && SceneManager.GetActiveScene().name == "Game_Menu" && ++wait > 3) {
                Check(manager.StorePlayerId == "NEW-GOOGLE-PLAYER" && manager.NeedsUsernameSetup && manager.PlayerId == null && manager.HasGoogleLinked,
                    "First Google sign-in reaches Game_Menu with a Store ID and mandatory username setup");
                manager.LoginWithEmail("player@example.invalid", "private-password");
                Check(transport.Peek.ApiRequest is LoginWithEmailAddressRequest, "Email remains an independent sign-in route");
                transport.Success(Login(Existing)); phase = 2; wait = 0;
            } else if (phase == 2 && SceneManager.GetActiveScene().name == "Game_Menu" && ++wait > 3) {
                Check(manager.StorePlayerId == Existing && manager.PlayerId == "email_player" && manager.Username == manager.PlayerId && !manager.HasGoogleLinked,
                    "Email login publishes username as Player ID without requiring Google");
                CheckSettingsUI(false);
                string failed = null; int linked = 0;
                manager.OnAuthenticationFailed += text => failed = text;
                manager.OnGoogleLinked += () => linked++;
                manager.LinkGoogleIdentity("token", PlayFabManager.GoogleConnectionId, "OTHER-PLAYER");
                Check(transport.Count == 0 && failed.Contains("Account changed"), "Settings linking rejects a browser flow whose player has changed");
                manager.LinkGoogleIdentity("token", PlayFabManager.GoogleConnectionId, Existing);
                Check(transport.Peek.ApiRequest is LinkOpenIdConnectRequest link && link.ForceLink == false && link.ConnectionId == PlayFabManager.GoogleConnectionId,
                    "Optional binding uses LinkOpenIdConnect on the current session with ForceLink disabled");
                manager.LinkGoogleIdentity("token", PlayFabManager.GoogleConnectionId, Existing);
                Check(transport.Count == 1, "Repeated binding clicks cannot queue another mutation");
                transport.Fail(PlayFabErrorCode.LinkedIdentifierAlreadyClaimed);
                Check(manager.StorePlayerId == Existing && manager.PlayerId == "email_player" && PlayFabClientAPI.IsClientLoggedIn() && !manager.IsAuthenticating && failed.Contains("another player"),
                    "A conflicting link keeps the email player signed in with unchanged IDs and allows retry");
                manager.LinkGoogleIdentity("token", PlayFabManager.GoogleConnectionId, Existing);
                transport.Fail(PlayFabErrorCode.ConnectionError);
                Check(!manager.IsAuthenticating && manager.StorePlayerId == Existing && !manager.HasGoogleLinked, "A failed optional link preserves the current player");
                manager.LinkGoogleIdentity("token", PlayFabManager.GoogleConnectionId, Existing);
                PlayFabSettings.staticPlayer.PlayFabId = "NEWER-SESSION";
                transport.Success(new EmptyResult());
                Check(linked == 0 && !manager.HasGoogleLinked && PlayFabSettings.staticPlayer.PlayFabId == "NEWER-SESSION", "A stale successful link cannot publish identity for a newer session");
                PlayFabSettings.staticPlayer.PlayFabId = Existing;
                manager.LinkGoogleIdentity("token", PlayFabManager.GoogleConnectionId, Existing);
                PlayFabSettings.staticPlayer.PlayFabId = "NEWER-SESSION";
                transport.Fail(PlayFabErrorCode.ConnectionError);
                Check(PlayFabClientAPI.IsClientLoggedIn() && PlayFabSettings.staticPlayer.PlayFabId == "NEWER-SESSION", "A stale failed link cannot clear a newer player's credentials");
                PlayFabSettings.staticPlayer.PlayFabId = Existing;
                manager.LinkGoogleIdentity("token", PlayFabManager.GoogleConnectionId, Existing);
                transport.Success(new EmptyResult());
                Check(linked == 1 && manager.HasGoogleLinked && manager.StorePlayerId == Existing && manager.PlayerId == "email_player" && SceneManager.GetActiveScene().name == "Game_Menu",
                    "Successful optional linking preserves both IDs and stays in the menu without a new login");
                CheckSettingsUI(true);
                manager.LoginWithGoogleIdentity("returning-token", PlayFabManager.GoogleConnectionId);
                Check(transport.Peek.ApiRequest is LoginWithOpenIdConnectRequest returning && returning.CreateAccount == true, "Returning Google login uses the same direct sign-in route");
                transport.Success(Login(Existing)); phase = 3; wait = 0;
            } else if (phase == 3 && SceneManager.GetActiveScene().name == "Game_Menu" && ++wait > 3) {
                Check(manager.StorePlayerId == Existing && manager.PlayerId == "email_player" && manager.HasGoogleLinked && !manager.NeedsUsernameSetup && !manager.IsAuthenticating,
                    "Returning Google sign-in loads the existing player and chosen username without another prompt");
                Finish(0);
            }
        } catch (Exception error) { report.Add("FAIL: " + error); Debug.LogException(error); Finish(1); }
    }
    static void CheckSettingsUI(bool connected)
    {
        var root = new GameObject("Settings", typeof(RectTransform), typeof(CanvasGroup));
        var theme = new GameObject("Theme", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        theme.transform.SetParent(root.transform, false);
        theme.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Regular SDF.asset");
        var settings = root.AddComponent<GoogleAccountSettings>(); settings.Initialize(theme, null); settings.SendMessage("Update");
        Check(Field<TMP_Text>(settings, "label").text == (connected ? "GOOGLE CONNECTED" : "CONNECT GOOGLE") &&
            Field<Button>(settings, "connectButton").interactable == !connected,
            connected ? "Settings shows Google connected and disables redundant binding" : "Settings offers optional binding for an email-only player");
        Check(root.GetComponentsInChildren<TMP_InputField>(true).Length == 0, "Optional binding never asks for another email or password");
        var google = root.GetComponent<GoogleLogin>();
        Set(google, "<IsWaitingForBrowser>k__BackingField", true); Set(settings, "browserPlayer", Existing);
        root.GetComponent<CanvasGroup>().interactable = false; settings.SendMessage("Update");
        Check(!google.IsWaitingForBrowser, "Leaving Settings cancels a pending browser connection");
        Object.Destroy(root);
    }
    static void Finish(int code)
    {
        SessionState.SetBool("GoogleAccount.Validation", false);
        File.WriteAllLines("/private/tmp/cold-state-google-account-validation.txt", report);
        if (code == 0) Debug.Log("GOOGLE ACCOUNT VALIDATION PASSED: " + report.Count + " checks");
        EditorApplication.Exit(code);
    }
    sealed class Transport : ITransportPlugin
    {
        readonly Queue<CallRequestContainer> requests = new Queue<CallRequestContainer>();
        public int Count => requests.Count; public CallRequestContainer Peek => requests.Peek();
        public bool IsInitialized => true;
        public void Initialize() {} public void Update() {} public void OnDestroy() {}
        public int GetPendingMessages() => requests.Count;
        public void SimpleGetCall(string url, Action<byte[]> ok, Action<string> fail) => throw new NotSupportedException();
        public void SimplePutCall(string url, byte[] value, Action<byte[]> ok, Action<string> fail) => throw new NotSupportedException();
        public void SimplePostCall(string url, byte[] value, Action<byte[]> ok, Action<string> fail) => throw new NotSupportedException();
        public void MakeApiCall(object value)
        {
            var request = (CallRequestContainer)value;
            if (request.ApiRequest is GetAccountInfoRequest lookup && !string.IsNullOrEmpty(lookup.TitleDisplayName)) {
                request.ApiResult = new GetAccountInfoResult { AccountInfo = new UserAccountInfo { PlayFabId = PlayFabSettings.staticPlayer.PlayFabId, TitleInfo = new UserTitleInfo { DisplayName = lookup.TitleDisplayName } } };
                request.InvokeSuccessCallback();
            } else requests.Enqueue(request);
        }
        public void Fail(PlayFabErrorCode code) => requests.Dequeue().ErrorCallback(new PlayFabError { Error = code });
        public void Success(PlayFab.SharedModels.PlayFabResultCommon result)
        {
            var request = requests.Dequeue();
            if (result is LoginResult login) { PlayFabSettings.staticPlayer.PlayFabId = login.PlayFabId; PlayFabSettings.staticPlayer.ClientSessionTicket = "fixture-session"; }
            request.ApiResult = result; request.InvokeSuccessCallback();
        }
    }
}
