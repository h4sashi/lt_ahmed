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
public static class LoginScreenValidation
{
    static readonly List<string> report = new List<string>();
    static Transport transport;
    static int stage;
    static string guestId;
    static PlayFabManager manager;
    static LoginScreenValidation() { EditorApplication.update += Tick; }

    public static void CheckSceneWiring()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/LoginSceneIntegration.unity");
        var ui = Object.FindFirstObjectByType<LoginManager>();
        Check(ui != null && ui.GetComponentsInChildren<TMP_InputField>(true).Length == 7, "Installed scene prefab imports with every input and its controller");
        var serialized = new SerializedObject(ui);
        var iterator = serialized.GetIterator();
        while (iterator.NextVisible(true))
            if (iterator.propertyType == SerializedPropertyType.ObjectReference)
                Check(iterator.objectReferenceValue != null, "Scene field resolves: " + iterator.name);
        var google = Array.Find(ui.GetComponentsInChildren<Button>(true), button => button.name == "Google Sign In Button");
        Check(google.onClick.GetPersistentTarget(0) == ui && google.onClick.GetPersistentMethodName(0) == "LoginWithGoogle", "Integrated Google button routes through the login controller");
        Check(GameObject.Find("GoogleButton") == null && Object.FindFirstObjectByType<GoogleLogin>() != null, "Legacy image button is hidden while the Google service remains available");
        Check(Object.FindFirstObjectByType<PlayFabManager>() != null && Object.FindFirstObjectByType<EventSystem>() != null, "Installed scene retains its PlayFab manager and event system");
        File.WriteAllLines("/private/tmp/lt-ahmed-login-scene-validation.txt", report);
        Debug.Log("LOGIN SCENE VALIDATION PASSED: " + report.Count + " checks");
    }

    public static void Run()
    {
        RunFixture(true);
    }
    public static void RunInstalled()
    {
        RunFixture(false);
    }
    private static void RunFixture(bool rebuild)
    {
        if (rebuild)
        {
            LoginScreenSetup.BuildPrefab();
            LoginScreenSetup.BuildPlayerIdentityPrefab();
        }
        Directory.CreateDirectory("Assets/Scenes");
        var menu = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(menu, "Assets/Scenes/Game_Menu.unity");
        var login = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSceneManager.SaveScene(login, "Assets/Scenes/LoginFixture.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Game_Menu.unity", true), new EditorBuildSettingsScene("Assets/Scenes/LoginFixture.unity", true) };
        SessionState.SetBool("Login.Validation", true);
        EditorApplication.isPlaying = true;
    }
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        report.Add("PASS: " + message);
    }
    static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    static LoginManager UI()
    {
        new GameObject("Events", typeof(EventSystem), typeof(StandaloneInputModule));
        new GameObject("Google service", typeof(GoogleLogin));
        var ui = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(LoginScreenSetup.PrefabPath)).GetComponent<LoginManager>();
        typeof(LoginManager).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(ui, null);
        return ui;
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool("Login.Validation", false)) return;
        try
        {
            if (stage == 0)
            {
                typeof(PlayFabSettings).GetField("_playFabShared", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, ScriptableObject.CreateInstance<PlayFabSharedSettings>());
                PlayFabSettings.TitleId = "FIXTURE";
                PlayFabSettings.staticPlayer.ForgetAllCredentials();
                transport = new Transport();
                PluginManager.SetPlugin(transport, PluginContract.PlayFab_Transport);
                PlayerPrefs.DeleteKey(PlayFabManager.GuestIdPreferenceKey);
                manager = new GameObject("PlayFab Manager").AddComponent<PlayFabManager>();
                var ui = UI();
                Check(transport.Pending.Count == 0, "Opening login does not auto-authenticate or hide choices");
                Check(Get<GameObject>(ui, "providerContainer").activeSelf && !Get<GameObject>(ui, "loginContainer").activeSelf,
                    "Opening screen presents only login choices with email fields behind one action");
                Check(LoginManager.ValidEmail(" player@example.com ") && !LoginManager.ValidEmail("invalid") && !LoginManager.ValidEmail("Name <a@example.com>"), "Email validation accepts addresses and rejects malformed input");
                var inputs = ui.GetComponentsInChildren<TMP_InputField>(true);
                Check(inputs.Length == 7 && Get<TMP_InputField>(ui, "passwordInputField").contentType == TMP_InputField.ContentType.Password, "All seven form inputs are authored and passwords start masked");
                foreach (var button in ui.GetComponentsInChildren<Button>(true))
                    Check(button.onClick.GetPersistentEventCount() == 1 && !string.IsNullOrEmpty(button.onClick.GetPersistentMethodName(0)), "Button is wired: " + button.name);
                Capture(ui, "sign-in", 1280, 720);
                Capture(ui, "tablet", 1024, 768);
                Capture(ui, "ultrawide", 2340, 1080);
                var googleService = Object.FindFirstObjectByType<GoogleLogin>();
                typeof(GoogleLogin).GetField("<IsWaitingForBrowser>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(googleService, true);
                typeof(LoginManager).GetMethod("SetBusy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, new object[] { true });
                Check(Get<GameObject>(ui, "cancelGoogleButton").activeSelf, "Browser sign-in exposes a cancel action outside the locked form");
                ui.CancelGoogleLogin();
                Check(!googleService.IsWaitingForBrowser && Get<CanvasGroup>(ui, "formGroup").interactable, "Cancel restores login choices without opening a browser or sending a request");
                Array.Find(ui.GetComponentsInChildren<Button>(true), button => button.name == "Email Option Button").onClick.Invoke();
                Check(Get<GameObject>(ui, "loginContainer").activeSelf && !Get<GameObject>(ui, "providerContainer").activeSelf,
                    "The email choice opens the email form through its actual button event");
                Capture(ui, "email", 1280, 720);
                ui.AttemptEmailLogin();
                Check(transport.Pending.Count == 0 && Get<TMP_Text>(ui, "statusText").text.Contains("valid email"), "Empty sign-in is rejected locally");
                Get<TMP_InputField>(ui, "emailInputField").text = " player@example.com ";
                Get<TMP_InputField>(ui, "passwordInputField").text = " secret123 ";
                ui.TogglePasswordVisibility();
                Check(Get<TMP_InputField>(ui, "passwordInputField").contentType == TMP_InputField.ContentType.Standard, "Password visibility can be toggled");
                ui.AttemptEmailLogin(); ui.AttemptEmailLogin(); ui.LoginAsGuest();
                Check(transport.Pending.Count == 1 && manager.IsAuthenticating && !Get<CanvasGroup>(ui, "formGroup").interactable, "Repeated taps and alternate login choices cannot queue parallel requests");
                var emailRequest = (LoginWithEmailAddressRequest)transport.Pending.Peek().ApiRequest;
                Check(emailRequest.Email == "player@example.com" && emailRequest.Password == " secret123 ", "Email is trimmed and password whitespace is preserved in the actual SDK request");
                transport.Fail(PlayFabErrorCode.InvalidEmailOrPassword);
                Check(!manager.IsAuthenticating && Get<CanvasGroup>(ui, "formGroup").interactable && Get<TMP_Text>(ui, "statusText").text.Contains("incorrect"), "Invalid credentials restore the form with an actionable error");
                ui.OpenForgotPasswordPanel();
                Check(Get<TMP_InputField>(ui, "forgotEmailInputField").text == "player@example.com", "Password recovery carries over the entered email");
                Capture(ui, "reset", 1280, 720);
                ui.ResetPassword();
                Check(transport.Pending.Peek().ApiRequest is SendAccountRecoveryEmailRequest recovery && recovery.TitleId == "FIXTURE", "Reset uses the configured PlayFab title and account email");
                transport.Succeed(new SendAccountRecoveryEmailResult());
                Check(!manager.IsAuthenticating && Get<TMP_Text>(ui, "statusText").text.Contains("inbox"), "Reset completion restores controls and confirms email instructions");
                ui.RegisterTab();
                Check(Get<TMP_InputField>(ui, "passwordInputField").text == "", "Switching forms clears password fields");
                Capture(ui, "register", 1280, 720);
                Get<TMP_InputField>(ui, "registerUsernameInputField").text = "Operative";
                Get<TMP_InputField>(ui, "registerEmailInputField").text = "new@example.com";
                Get<TMP_InputField>(ui, "registerPasswordInputField").text = "secret123";
                Get<TMP_InputField>(ui, "confirmPasswordInputField").text = "different";
                ui.AttemptRegisterUser();
                Check(transport.Pending.Count == 0 && Get<TMP_Text>(ui, "statusText").text.Contains("match"), "Registration blocks mismatched passwords");
                Get<TMP_InputField>(ui, "confirmPasswordInputField").text = "secret123";
                ui.AttemptRegisterUser();
                Check(transport.Pending.Peek().ApiRequest is RegisterPlayFabUserRequest register && register.DisplayName == "operative" && register.Username == "operative" && register.Password == "secret123" && register.RequireBothUsernameAndEmail == true, "Registration sends a display name, email and chosen password");
                transport.Fail(PlayFabErrorCode.UsernameNotAvailable);
                Check(!manager.IsAuthenticating && Get<TMP_Text>(ui, "statusText").text.Contains("already taken"), "Email registration reports a server-reserved username and permits another choice");
                ui.AttemptRegisterUser();
                transport.Fail(PlayFabErrorCode.EmailAddressNotAvailable);
                Check(!manager.IsAuthenticating && Get<TMP_Text>(ui, "statusText").text.Contains("already registered"), "Duplicate email errors permit retry or password recovery");
                ui.LoginTab();
                Get<TMP_InputField>(ui, "passwordInputField").text = "secret123";
                ui.AttemptEmailLogin();
                transport.Succeed(new LoginResult { PlayFabId = "email-player", InfoResultPayload = new GetPlayerCombinedInfoResultPayload {
                    AccountInfo = new UserAccountInfo { TitleInfo = new UserTitleInfo { DisplayName = "returning_player" } },
                    UserData = new Dictionary<string, UserDataRecord> { { "UserTag", new UserDataRecord { Value = "returning#lta.007" } } }
                }});
                Check(manager.Username == "returning_player" && manager.PlayerId == "returning_player" && manager.StorePlayerId == "email-player" && !manager.IsGuest, "Email login restores the server display name and tag");
                Check(Get<TMP_InputField>(ui, "passwordInputField").text == "", "Successful sign-in clears passwords before scene navigation");
                Check(manager.IsAuthenticating && !Get<CanvasGroup>(ui, "formGroup").interactable, "The form stays locked until Game_Menu finishes loading");
                stage = 1;
            }
            else if (stage == 1 && SceneManager.GetActiveScene().name == "Game_Menu")
            {
                Check(true, "Successful email sign-in opens Game_Menu");
                SceneManager.SetActiveScene(SceneManager.CreateScene("RegisterFixture"));
                var ui = UI(); ui.RegisterTab();
                Get<TMP_InputField>(ui, "registerUsernameInputField").text = "new_operative";
                Get<TMP_InputField>(ui, "registerEmailInputField").text = "new@example.com";
                Get<TMP_InputField>(ui, "registerPasswordInputField").text = " secret123 ";
                Get<TMP_InputField>(ui, "confirmPasswordInputField").text = " secret123 ";
                ui.AttemptRegisterUser();
                transport.Succeed(new RegisterPlayFabUserResult { PlayFabId = "new-player" });
                Check(manager.Username == "new_operative" && manager.PlayerId == "new_operative" && !manager.IsGuest && transport.Pending.Count == 0, "New account initializes its profile without sending a second login");
                stage = 2;
            }
            else if (stage == 2 && SceneManager.GetActiveScene().name == "Game_Menu")
            {
                Check(true, "Successful registration opens Game_Menu");
                SceneManager.SetActiveScene(SceneManager.CreateScene("GuestFixture"));
                var ui = UI();
                Array.Find(ui.GetComponentsInChildren<Button>(true), button => button.name == "Guest Button").onClick.Invoke();
                var request = (LoginWithCustomIDRequest)transport.Pending.Peek().ApiRequest;
                guestId = request.CustomId;
                Check(request.CreateAccount == true && guestId.Length == 32 && PlayerPrefs.GetString(PlayFabManager.GuestIdPreferenceKey) == guestId, "First guest request creates and persists a random installation ID");
                transport.Fail(PlayFabErrorCode.ConnectionError);
                Check(!manager.IsAuthenticating && Get<CanvasGroup>(ui, "formGroup").interactable, "Guest connection failure restores retry controls");
                ui.LoginAsGuest();
                Check(((LoginWithCustomIDRequest)transport.Pending.Peek().ApiRequest).CustomId == guestId, "Guest retry reuses the persisted ID");
                transport.Succeed(new LoginResult { PlayFabId = "guest-player" });
                Check(manager.IsGuest && manager.Username == "Guest" && manager.PlayerId == null && manager.StorePlayerId == "guest-player", "Guest success initializes a usable profile and tag");
                stage = 3;
            }
            else if (stage == 3 && SceneManager.GetActiveScene().name == "Game_Menu")
            {
                Check(true, "Successful guest sign-in opens Game_Menu");
                SceneManager.SetActiveScene(SceneManager.CreateScene("ReturningGuestFixture"));
                var ui = UI();
                Check(transport.Pending.Count == 0 && Get<CanvasGroup>(ui, "formGroup").interactable, "Saved guest account still presents explicit login choices on return");
                ui.LoginAsGuest();
                Check(((LoginWithCustomIDRequest)transport.Pending.Peek().ApiRequest).CustomId == guestId, "Returning guest uses the same PlayFab account identifier");
                transport.Succeed(new LoginResult { PlayFabId = "guest-player", InfoResultPayload = new GetPlayerCombinedInfoResultPayload {
                    UserData = new Dictionary<string, UserDataRecord> { { "UserTag", new UserDataRecord { Value = "guest#lta.008" } } }
                }});
                Check(manager.PlayerId == null && manager.StorePlayerId == "guest-player", "Returning guest retains its immutable store account without fabricating a public username");
                stage = 4;
            }
            else if (stage == 4 && SceneManager.GetActiveScene().name == "Game_Menu")
            {
                File.WriteAllLines("/private/tmp/lt-ahmed-login-validation.txt", report);
                PlayerPrefs.DeleteKey(PlayFabManager.GuestIdPreferenceKey);
                SessionState.SetBool("Login.Validation", false);
                Debug.Log("LOGIN VALIDATION PASSED: " + report.Count + " checks");
                EditorApplication.Exit(0);
            }
        }
        catch (Exception error)
        {
            File.WriteAllText("/private/tmp/lt-ahmed-login-validation.txt", string.Join("\n", report) + "\nFAIL: " + error);
            SessionState.SetBool("Login.Validation", false);
            Debug.LogException(error); EditorApplication.Exit(1);
        }
    }
    static void Capture(LoginManager ui, string name, int width, int height)
    {
        var camera = new GameObject("Capture Camera", typeof(Camera)).GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f, .16f, .15f);
        var canvas = ui.GetComponent<Canvas>();
        var texture = new RenderTexture(width, height, 24); camera.targetTexture = texture;
        canvas.renderMode = RenderMode.WorldSpace;
        var rect = (RectTransform)canvas.transform;
        rect.sizeDelta = new Vector2(width, height); rect.position = Vector3.zero; rect.localScale = Vector3.one;
        camera.orthographic = true; camera.orthographicSize = height / 2f; camera.transform.position = new Vector3(0, 0, -10);
        canvas.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        Canvas.ForceUpdateCanvases();
        foreach (var fit in canvas.GetComponentsInChildren<SixPathStudios.MainMenuUI.MainMenuSafeArea>()) fit.SendMessage("Update");
        Canvas.ForceUpdateCanvases(); camera.Render();
        RenderTexture.active = texture;
        var png = new Texture2D(width, height, TextureFormat.RGBA32, false);
        png.ReadPixels(new Rect(0, 0, width, height), 0, 0); png.Apply();
        File.WriteAllBytes("/private/tmp/lt-ahmed-login-" + name + ".png", png.EncodeToPNG());
        RenderTexture.active = null; camera.targetTexture = null;
        Object.DestroyImmediate(png); Object.DestroyImmediate(texture); Object.DestroyImmediate(camera.gameObject);
    }
    sealed class Transport : ITransportPlugin
    {
        public readonly Queue<CallRequestContainer> Pending = new Queue<CallRequestContainer>();
        public bool IsInitialized => true;
        public void Initialize() {} public void Update() {} public void OnDestroy() {}
        public int GetPendingMessages() => Pending.Count;
        public void SimpleGetCall(string url, Action<byte[]> ok, Action<string> error) => throw new NotSupportedException();
        public void SimplePutCall(string url, byte[] body, Action<byte[]> ok, Action<string> error) => throw new NotSupportedException();
        public void SimplePostCall(string url, byte[] body, Action<byte[]> ok, Action<string> error) => throw new NotSupportedException();
        public void MakeApiCall(object value)
        {
            var request = (CallRequestContainer)value;
            if (request.ApiRequest is GetAccountInfoRequest lookup && !string.IsNullOrEmpty(lookup.TitleDisplayName))
            {
                request.ApiResult = new GetAccountInfoResult { AccountInfo = new UserAccountInfo {
                    PlayFabId = PlayFabSettings.staticPlayer.PlayFabId,
                    TitleInfo = new UserTitleInfo { DisplayName = lookup.TitleDisplayName }
                }};
                request.InvokeSuccessCallback();
            }
            else if (request.ApiRequest is UpdateUserDataRequest) { request.ApiResult = new UpdateUserDataResult(); request.InvokeSuccessCallback(); }
            else Pending.Enqueue(request);
        }
        public void Fail(PlayFabErrorCode code) => Pending.Dequeue().ErrorCallback(new PlayFabError { Error = code });
        public void Succeed(PlayFab.SharedModels.PlayFabResultCommon result)
        {
            var request = Pending.Dequeue(); request.ApiResult = result;
            // The native transport normally populates these credentials before invoking the callback.
            PlayFabSettings.staticPlayer.ClientSessionTicket = "fixture-session";
            if (result is LoginResult login) PlayFabSettings.staticPlayer.PlayFabId = login.PlayFabId;
            if (result is RegisterPlayFabUserResult registration) PlayFabSettings.staticPlayer.PlayFabId = registration.PlayFabId;
            request.InvokeSuccessCallback();
        }
    }
}
