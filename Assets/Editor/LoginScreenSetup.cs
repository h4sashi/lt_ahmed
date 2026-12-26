using System;
using System.IO;
using SleepySailor.ColdStateUI;
using SleepySailor.ColdStateUI.EditorTools;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Builds the login screen and the account windows as ordinary, editable Unity UI.</summary>
public static class LoginScreenSetup
{
    public const string PrefabPath = "Assets/UI/LoginScreen.prefab";
    public const string IdentityPrefabPath = "Assets/UI/PlayerIdentity.prefab";
    const string ScenePath = "Assets/Scenes/Login_Screen.unity";
    static readonly string[] OldScenery = { "NPCs", "Environment", "Plane", "Campfire", "FX_Smoke_01 (5)", "--LIGHTS--", "Directional Light" };

    [MenuItem("Tools/Lt Ahmed/Rebuild Login UI Prefab")]
    public static void BuildPrefab()
    {
        Directory.CreateDirectory("Assets/UI"); ColdKitBuilder.Ensure();
        var root = Screen("LoginScreen", 10);
        var still = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ColdStateUI/Stills/still-01.jpg");
        var backdrop = ColdBackdrop.Build(root.transform, still, ColdStage.Yard);
        var controller = root.AddComponent<LoginManager>(); var data = new SerializedObject(controller); Assign(data, "backdrop", backdrop);
        var frame = ColdUI.Frame(root.transform, true); var form = ColdUI.Fill(frame, "Form"); Assign(data, "formGroup", form.gameObject.AddComponent<CanvasGroup>());

        var providers = ColdUI.Fill(form, "Login Options"); Assign(data, "providerContainer", providers.gameObject);
        ColdUI.Text(providers, "Wordmark", "COLD STATE", 96, 84, 620, 139, 116, 800, ColdTheme.Text, true); ColdUI.Bar(providers, 98, 230, 175, ColdTheme.Yellow);
        Button("Google Sign In Button", providers, "CONTINUE WITH GOOGLE", 316, 104, true, controller.LoginWithGoogle);
        Button("Email Option Button", providers, "SIGN IN WITH EMAIL", 434, 92, false, controller.LoginTab);
        Button("Guest Button", providers, "PLAY AS GUEST", 540, 92, false, controller.LoginAsGuest);
        ColdUI.Text(providers, "Guest Notice", "Guest progress stays on this device.", 100, 657, 520, 34, 28, 500, ColdTheme.Muted);

        var pages = ColdUI.Fill(form, "Account Forms"); Assign(data, "backButton", pages.gameObject);
        Click(ColdUI.Icon(pages, "Back", ColdKit.Get.back, 40, 24), controller.ShowLoginOptions);
        Assign(data, "titleText", ColdUI.Text(pages, "Heading", "EMAIL SIGN IN", 140, 40, 700, 58, 50, 800, ColdTheme.Text, true));
        var login = ColdUI.Fill(pages, "Sign In"); var register = ColdUI.Fill(pages, "Create Account"); var reset = ColdUI.Fill(pages, "Password Reset");
        Assign(data, "loginContainer", login.gameObject); Assign(data, "registerContainer", register.gameObject); Assign(data, "forgotPasswordPanel", reset.gameObject);

        Assign(data, "emailInputField", Field(login, "Email", "Email address", 88, 160, 600, false, true));
        var password = Field(login, "Password", "Password", 88, 258, 600, true); Assign(data, "passwordInputField", password); UnityEventTools.AddPersistentListener(password.onSubmit, controller.SubmitEmailLogin);
        Button("Sign In Button", login, "SIGN IN", 372, 104, true, controller.AttemptEmailLogin);
        Quiet("Forgot Password", login, "Forgot password?", 88, 484, 250, controller.OpenForgotPasswordPanel); Quiet("Create Account Link", login, "Create an account", 348, 484, 260, controller.RegisterTab);

        Assign(data, "registerUsernameInputField", Field(register, "Display Name", "Username, 3 to 20 letters, numbers or _", 88, 136, 600));
        Assign(data, "registerEmailInputField", Field(register, "Email", "Email address", 88, 234, 600, false, true));
        Assign(data, "registerPasswordInputField", Field(register, "Password", "Password, 6 characters or more", 88, 332, 600, true));
        var confirm = Field(register, "Confirm Password", "Repeat password", 88, 430, 600, true); Assign(data, "confirmPasswordInputField", confirm); UnityEventTools.AddPersistentListener(confirm.onSubmit, controller.SubmitRegistration);
        Button("Create Account Button", register, "CREATE ACCOUNT", 544, 104, true, controller.AttemptRegisterUser);

        Assign(data, "forgotEmailInputField", Field(reset, "Email", "Email address", 88, 160, 600, false, true));
        ColdUI.Text(reset, "Instructions", "We will send a link to this address.", 100, 262, 580, 40, 30, 500, ColdTheme.Muted);
        Button("Reset Password Button", reset, "SEND RESET EMAIL", 324, 104, true, controller.ResetPassword);

        var visibility = Quiet("Password Visibility", pages, "Show", 584, 258, 104, controller.TogglePasswordVisibility);
        Assign(data, "passwordVisibilityText", visibility.GetComponentInChildren<TMP_Text>()); Assign(data, "passwordVisibilityButton", visibility.gameObject);

        Assign(data, "statusText", ColdUI.Text(frame, "Status", "", 100, 694, 900, 40, 30, 600, ColdTheme.Muted));
        var loading = ColdUI.Text(frame, "Loading", "Connecting…", 100, 734, 500, 34, 28, 500, ColdTheme.Muted); Assign(data, "loadingBar", loading.gameObject);
        var cancel = ColdUI.Button(frame, "CANCEL", 624, 316, 220, 104, 38, false); cancel.name = "Cancel Google"; Click(cancel, controller.CancelGoogleLogin); Assign(data, "cancelGoogleButton", cancel.gameObject);
        data.ApplyModifiedPropertiesWithoutUndo();
        foreach (var item in new[] { pages.gameObject, loading.gameObject, cancel.gameObject }) item.SetActive(false);
        Save(root, PrefabPath);
    }

    [MenuItem("Tools/Lt Ahmed/Rebuild Player Identity UI")]
    public static void BuildPlayerIdentityPrefab()
    {
        Directory.CreateDirectory("Assets/UI"); ColdKitBuilder.Ensure();
        var root = Screen("PlayerIdentity", 300); var identity = root.AddComponent<PlayerIdentityView>(); var data = new SerializedObject(identity);

        var profile = Window(root.transform, "Player Profile", 820, 560, out var card); Assign(data, "identityCard", card);
        ColdUI.Text(profile, "Heading", "PLAYER PROFILE", 48, 34, 560, 56, 48, 800, ColdTheme.Text, true);
        var close = Quiet("Close Profile", profile, "Close", 672, 18, 120, identity.CloseProfile); Assign(data, "closeProfileButton", close);
        Assign(data, "profileUsernameText", ColdUI.Text(profile, "Username", "", 48, 112, 724, 54, 46, 700, ColdTheme.Text)); Assign(data, "profileRankText", ColdUI.Text(profile, "Rank", "", 48, 166, 724, 38, 30, 500, ColdTheme.Muted));
        Assign(data, "playerIdText", Identifier(profile, "Player ID", 226, identity.CopyPlayerId, out var copyPlayer)); Assign(data, "copyPlayerButton", copyPlayer);
        Assign(data, "storeIdText", Identifier(profile, "Store ID", 340, identity.CopyStoreId, out var copyStore)); Assign(data, "copyStoreButton", copyStore);
        ColdUI.Text(profile, "Store Hint", "Buy at store.sleepycello.xyz with your Player ID.", 48, 474, 724, 40, 28, 500, ColdTheme.Muted);

        var naming = Window(root.transform, "Username Setup", 820, 500, out var overlay); Assign(data, "usernamePanel", overlay);
        ColdUI.Text(naming, "Heading", "CHOOSE YOUR USERNAME", 48, 40, 724, 56, 48, 800, ColdTheme.Text, true);
        ColdUI.Text(naming, "Description", "This is also your Player ID. Use 3 to 20 letters, numbers or underscores.", 48, 104, 724, 72, 28, 500, ColdTheme.Muted, false, TextAlignmentOptions.TopLeft, true);
        var input = Field(naming, "Username", "Username", 48, 192, 724); Assign(data, "usernameInput", input); UnityEventTools.AddPersistentListener(input.onSubmit, identity.SubmitUsername);
        var save = ColdUI.Button(naming, "CONFIRM", 48, 304, 724, 104, 42, true, null, true); save.name = "Save Username"; Click(save, identity.SaveUsername); Assign(data, "saveButton", save);
        Assign(data, "statusText", ColdUI.Text(naming, "Status", "", 48, 420, 724, 56, 28, 500, ColdTheme.Muted, false, TextAlignmentOptions.Midline, true));
        data.ApplyModifiedPropertiesWithoutUndo(); card.SetActive(false); overlay.SetActive(false);
        Save(root, IdentityPrefabPath);
    }

    [MenuItem("Tools/Lt Ahmed/Install Login UI In Open Scene")]
    public static void InstallInOpenScene()
    {
        var scene = SceneManager.GetActiveScene(); if (scene.path != ScenePath) throw new InvalidOperationException("Open Login_Screen before installing its UI.");
        BuildPrefab();
        foreach (var item in scene.GetRootGameObjects())
        {
            if (item.name == "LoginScreen") Undo.DestroyObjectImmediate(item);
            // The old set stays in the scene, switched off: the patrolled yard replaces it.
            else if (Array.IndexOf(OldScenery, item.name) >= 0) { Undo.RecordObject(item, "Install login"); item.SetActive(false); }
        }
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), scene);
        ConfigureLegacyGoogle(); EditorSceneManager.MarkSceneDirty(scene);
    }

    /// <summary>Installs the login page in its own scene, beside whatever is already open.</summary>
    public static void Install()
    {
        var before = SceneManager.GetActiveScene(); var scene = SceneManager.GetSceneByPath(ScenePath); bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try { SceneManager.SetActiveScene(scene); InstallInOpenScene(); EditorSceneManager.SaveScene(scene); }
        finally { if (before.IsValid()) SceneManager.SetActiveScene(before); if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    static void ConfigureLegacyGoogle()
    {
        var container = GameObject.Find("LoginContainer"); if (container == null) return;
        container.SetActive(false); // The new button uses the scene's existing GoogleLogin service.
        var google = Object.FindFirstObjectByType<GoogleLogin>(); if (google != null) { google.loadingBar = null; google.signInWithGoogleButton = null; }
    }

    // ---- parts

    static GameObject Screen(string name, int order)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); root.layer = 5;
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = ColdTheme.Reference; scaler.matchWidthOrHeight = 1; return root;
    }
    static void Save(GameObject root, string path) { PrefabUtility.SaveAsPrefabAsset(root, path); Object.DestroyImmediate(root); AssetDatabase.SaveAssets(); }

    /// <summary>A dimmed screen with one quiet plate in its middle.</summary>
    static RectTransform Window(Transform root, string name, float w, float h, out GameObject whole)
    {
        var back = ColdUI.Fill(root, name); ColdUI.Shape(back, ColdShape.Kind.Box, 0, new Color(.04f, .04f, .05f, .78f)).raycastTarget = true; whole = back.gameObject;
        var plate = ColdUI.Plate(ColdUI.Frame(back, true), "Panel", (1688 - w) / 2, (780 - h) / 2, w, h, new Color(.063f, .059f, .055f, .94f)); plate.raycastTarget = true; return plate.rectTransform;
    }
    static TMP_Text Identifier(Transform parent, string label, float y, UnityAction copy, out Button button)
    {
        var plate = ColdUI.Plate(parent, label, 48, y, 724, 100, ColdTheme.Panel); ColdUI.Text(plate.transform, "Label", label, 28, 12, 460, 32, 26, 500, ColdTheme.Muted);
        var value = ColdUI.Text(plate.transform, "Value", "", 28, 46, 520, 44, 34, 700, ColdTheme.Text); button = Quiet("Copy " + label, plate.transform, "Copy", 590, 6, 120, copy); return value;
    }
    static void Click(Button button, UnityAction action) => UnityEventTools.AddPersistentListener(button.onClick, action);
    static void Button(string name, Transform parent, string label, float y, float h, bool main, UnityAction action)
    {
        var button = ColdUI.Button(parent, label, 88, y, 520, h, 38, main); button.name = name; Click(button, action);
    }
    static Button Quiet(string name, Transform parent, string label, float x, float y, float w, UnityAction action)
    {
        var hit = ColdUI.Shape(ColdUI.Rect(parent, name, x, y, w, 88), ColdShape.Kind.Box, 0, Color.clear); var text = ColdUI.Text(hit.transform, "Label", label, 12, 24, w - 24, 40, 30, 600, ColdTheme.Text);
        var button = ColdUI.Control(hit, null); button.targetGraphic = text; Click(button, action); return button;
    }
    static TMP_InputField Field(Transform parent, string name, string hint, float x, float y, float w, bool secret = false, bool email = false)
    {
        var plate = ColdUI.Plate(parent, name, x, y, w, 88, ColdTheme.Quiet); plate.raycastTarget = true; var area = ColdUI.Fill(plate.transform, "Text Area"); area.offsetMin = new Vector2(32, 0); area.offsetMax = new Vector2(secret ? -116 : -28, 0); area.gameObject.AddComponent<RectMask2D>();
        TMP_Text Line(string title, string value, Color color)
        {
            var text = ColdUI.Text(area, title, value, 0, 0, 100, 88, 32, 500, color); var rect = text.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; text.richText = false; return text;
        }
        var input = plate.gameObject.AddComponent<TMP_InputField>(); input.textViewport = area; var shown = Line("Text", "", ColdTheme.Text); shown.enableAutoSizing = false; shown.overflowMode = TextOverflowModes.Overflow; input.textComponent = shown; input.placeholder = Line("Placeholder", hint, ColdTheme.Muted);
        input.fontAsset = shown.font; input.pointSize = 32; input.targetGraphic = plate; ColdUI.Dim(input); var colors = input.colors; colors.pressedColor = Color.white; input.colors = colors;
        input.lineType = TMP_InputField.LineType.SingleLine; input.contentType = secret ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard; input.keyboardType = email ? TouchScreenKeyboardType.EmailAddress : TouchScreenKeyboardType.Default;
        input.characterLimit = secret ? 100 : email ? 254 : 20; input.richText = false; input.asteriskChar = '*'; input.customCaretColor = true; input.caretColor = ColdTheme.Yellow; input.caretWidth = 3; input.selectionColor = new Color(1, .82f, .1f, .3f); return input;
    }
    static void Assign(SerializedObject data, string name, Object value) => data.FindProperty(name).objectReferenceValue = value;
}
