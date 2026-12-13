using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SixPathStudios.MainMenuUI;

/// <summary>Authors standard, editable Unity UI; no hierarchy is generated at runtime.</summary>
public static class LoginScreenSetup
{
    public const string PrefabPath = "Assets/UI/LoginScreen.prefab";
    private static TMP_FontAsset font, headingFont, actionFont;
    private static Texture2D characterAtlas;
    private static Sprite secondaryButton;
    private const string CharacterFonts = "Assets/Sprites/All New/Desktop Fonts/TMP/";
    private const string CharacterAtlasPath = "Assets/Sprites/Ahmed/Characters/Lt. Ahmed Character Select UI Atlas.png";
    private const string MenuSprites = "Assets/LtAhmedMainMenuUI/Sprites/";
    private static readonly Color Ink = new Color(.025f, .03f, .03f, .94f);
    private static readonly Color Muted = new Color(.65f, .66f, .65f);
    private static readonly Color Accent = new Color(1f, .82f, .08f);

    private static readonly Color TextColor = new Color32(244, 242, 235, 255);

    [MenuItem("Tools/Lt Ahmed/Rebuild Login UI Prefab")]
    public static void BuildPrefab()
    {
        System.IO.Directory.CreateDirectory("Assets/UI");
        // Reference the existing menu/character UI assets so their look stays consistent.
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CharacterFonts + "BarlowCondensed-Regular SDF.asset");
        headingFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(CharacterFonts + "BarlowCondensed-Bold SDF.asset");
        actionFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/LtAhmedTakedownsUI/Resources/BarlowCondensed-ExtraBold SDF.asset");
        characterAtlas = AssetDatabase.LoadAssetAtPath<Texture2D>(CharacterAtlasPath);
        secondaryButton = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSprites + "button_row.png");
        if (font == null || headingFont == null || actionFont == null || characterAtlas == null || secondaryButton == null)
            throw new System.InvalidOperationException("The shared menu fonts or button artwork could not be loaded.");
        var root = new GameObject("LoginScreen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.layer = 5;
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        var shade = Image("Screen Shade", root.transform, new Color(.015f, .018f, .02f, .6f));
        Stretch(shade.rectTransform);
        shade.raycastTarget = false;
        var safe = Rect("Safe Area", root.transform, Vector2.zero, Vector2.zero);
        Stretch(safe);
        var design = Rect("Design", safe, Vector2.zero, new Vector2(1280, 720));
        var fit = safe.gameObject.AddComponent<MainMenuSafeArea>();
        fit.designRoot = design;
        fit.referenceSize = new Vector2(1280, 720);
        var wordmark = Label("Wordmark", design, "COLD STATE", 420, 65, 440, 66, 54, TextColor);
        wordmark.font = actionFont;
        wordmark.fontStyle = FontStyles.Italic;
        wordmark.alignment = TextAlignmentOptions.Center;
        var studio = Label("Studio", design, "SIX PATH STUDIOS", 420, 127, 440, 18, 12, Muted);
        studio.alignment = TextAlignmentOptions.Center;
        studio.characterSpacing = 4;

        var card = Image("Access Panel", design, Ink).rectTransform;
        card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, 1);
        card.anchoredPosition = new Vector2(0, -162);
        card.sizeDelta = new Vector2(440, 430);
        var controller = root.AddComponent<LoginManager>();
        var serialized = new SerializedObject(controller);
        Assign(serialized, "accessPanel", card);
        var form = Rect("Form", card, Vector2.zero, Vector2.zero);
        Top(form, 0, 0, 440, 540);
        Assign(serialized, "formGroup", form.gameObject.AddComponent<CanvasGroup>());
        var back = TextButton("Back", form, "< BACK", 24, 12, 80, 24, controller.ShowLoginOptions);
        Assign(serialized, "backButton", back.gameObject);
        var heading = Label("Heading", card, "SIGN IN", 44, 42, 352, 32, 28, TextColor);
        heading.font = headingFont;
        heading.fontStyle = FontStyles.Italic;
        Assign(serialized, "titleText", heading);
        var underline = Art("Title Underline", card, new Rect(1095, 61, 199, 26));
        Top(underline.rectTransform, 44, 75, 52, 5);
        underline.raycastTarget = false;
        Assign(serialized, "subtitleText", Label("Subtitle", card, "Choose how you want to continue.", 44, 84, 352, 23, 18, Muted));
        var providers = Page("Login Options", form);
        var login = Page("Sign In", form);
        var register = Page("Create Account", form);
        var reset = Page("Password Reset", form);
        Assign(serialized, "providerContainer", providers.gameObject);
        Assign(serialized, "loginContainer", login.gameObject);
        Assign(serialized, "registerContainer", register.gameObject);
        Assign(serialized, "forgotPasswordPanel", reset.gameObject);

        Button("Google Sign In Button", providers, "CONTINUE WITH GOOGLE", 0, 8, 352, 46, true, controller.LoginWithGoogle);
        Button("Email Option Button", providers, "SIGN IN WITH EMAIL", 0, 68, 352, 46, false, controller.LoginTab);
        TextButton("Guest Button", providers, "PLAY AS GUEST", 0, 138, 352, 32, controller.LoginAsGuest);
        TextButton("Register Option Button", providers, "CREATE AN ACCOUNT", 0, 198, 352, 28, controller.RegisterTab);
        var guestNote = Label("Guest Notice", providers, "Guest progress is tied to this device.", 0, 224, 352, 18, 15, Muted);
        guestNote.alignment = TextAlignmentOptions.Center;

        var email = Field("Email", login, "EMAIL", "Email address", 0, false, true);
        var password = Field("Password", login, "PASSWORD", "Password", 76, true);
        Assign(serialized, "emailInputField", email);
        Assign(serialized, "passwordInputField", password);
        UnityEventTools.AddPersistentListener(password.onSubmit, controller.SubmitEmailLogin);
        TextButton("Forgot Password", login, "FORGOT PASSWORD?", 176, 142, 176, 28, controller.OpenForgotPasswordPanel);
        Button("Sign In Button", login, "SIGN IN", 0, 196, 352, 46, true, controller.AttemptEmailLogin);
        TextButton("Create Account Link", login, "CREATE AN ACCOUNT", 0, 250, 352, 28, controller.RegisterTab);

        Assign(serialized, "registerUsernameInputField", Field("Display Name", register, "DISPLAY NAME", "3-25 characters", 0));
        Assign(serialized, "registerEmailInputField", Field("Email", register, "EMAIL", "Email address", 64, false, true));
        Assign(serialized, "registerPasswordInputField", Field("Password", register, "PASSWORD", "6-100 characters", 128, true));
        var confirm = Field("Confirm Password", register, "CONFIRM PASSWORD", "Repeat password", 192, true);
        Assign(serialized, "confirmPasswordInputField", confirm);
        UnityEventTools.AddPersistentListener(confirm.onSubmit, controller.SubmitRegistration);
        Button("Create Account Button", register, "CREATE ACCOUNT", 0, 290, 352, 44, true, controller.AttemptRegisterUser);

        Assign(serialized, "forgotEmailInputField", Field("Email", reset, "EMAIL", "Email address", 0, false, true));
        Label("Instructions", reset, "Enter your account email to receive a password reset link.", 0, 88, 352, 52, 19, Muted);
        Button("Reset Password Button", reset, "SEND RESET EMAIL", 0, 176, 352, 44, true, controller.ResetPassword);

        var visibility = TextButton("Password Visibility", form, "SHOW", 44, 254, 80, 28, controller.TogglePasswordVisibility);
        Assign(serialized, "passwordVisibilityText", visibility.GetComponentInChildren<TMP_Text>());
        Assign(serialized, "passwordVisibilityButton", visibility.gameObject);
        var status = Label("Status", card, "", 0, 0, 352, 40, 17, Muted);
        Bottom(status.rectTransform, 44, 24, 352, 40);
        Assign(serialized, "statusText", status);
        var loading = Label("Loading", card, "CONNECTING...", 0, 0, 352, 18, 13, Muted);
        Bottom(loading.rectTransform, 44, 4, 352, 18);
        Assign(serialized, "loadingBar", loading.gameObject);
        var cancel = TextButton("Cancel Google", card, "CANCEL", 0, 0, 80, 24, controller.CancelGoogleLogin);
        Bottom((RectTransform)cancel.transform, 316, 3, 80, 24);
        Assign(serialized, "cancelGoogleButton", cancel.gameObject);
        cancel.gameObject.SetActive(false);
        login.gameObject.SetActive(false);
        back.gameObject.SetActive(false);
        visibility.gameObject.SetActive(false);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        register.gameObject.SetActive(false);
        reset.gameObject.SetActive(false);
        loading.gameObject.SetActive(false);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Lt Ahmed/Install Login UI In Open Scene")]
    public static void InstallInOpenScene()
    {
        if (SceneManager.GetActiveScene().name != "Login_Screen")
            throw new System.InvalidOperationException("Open Login_Screen before installing its UI.");
        BuildPrefab();
        var old = GameObject.Find("LoginScreen");
        if (old != null) Undo.DestroyObjectImmediate(old);
        PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        ConfigureLegacyGoogle();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private static void ConfigureLegacyGoogle()
    {
        var container = GameObject.Find("LoginContainer");
        if (container == null) return;
        container.SetActive(false); // The integrated button uses the scene's existing GoogleLogin service.
        var google = Object.FindFirstObjectByType<GoogleLogin>();
        if (google != null)
        {
            google.loadingBar = null;
            google.signInWithGoogleButton = null;
        }
    }

    private static RectTransform Page(string name, Transform parent)
    {
        var rect = Rect(name, parent, Vector2.zero, Vector2.zero);
        Top(rect, 44, 112, 352, 350);
        return rect;
    }

    private static TMP_InputField Field(string name, Transform parent, string label, string placeholder, float y, bool secret = false, bool email = false)
    {
        Label(name + " Label", parent, label, 0, y, 352, 17, 13, Muted);
        var image = Image(name, parent, new Color(.105f, .11f, .11f));
        Top(image.rectTransform, 0, y + 20, 352, 38);
        var input = image.gameObject.AddComponent<TMP_InputField>();
        var viewport = Rect("Text Area", image.transform, Vector2.zero, Vector2.zero);
        Stretch(viewport); viewport.offsetMin = new Vector2(12, 0); viewport.offsetMax = new Vector2(-12, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        var text = Label("Text", viewport, "", 0, 0, 328, 38, 20, TextColor);
        Stretch(text.rectTransform);
        var hint = Label("Placeholder", viewport, placeholder, 0, 0, 328, 38, 19, Muted);
        Stretch(hint.rectTransform);
        input.textViewport = viewport;
        input.textComponent = text;
        input.placeholder = hint;
        var focus = Image("Focus Rule", image.transform, Color.white);
        Bottom(focus.rectTransform, 0, 0, 352, 1);
        focus.raycastTarget = false;
        input.targetGraphic = focus;
        var inputColors = input.colors;
        inputColors.normalColor = new Color(.35f, .36f, .35f);
        inputColors.highlightedColor = new Color(.65f, .66f, .65f);
        inputColors.selectedColor = Accent;
        inputColors.pressedColor = Accent;
        inputColors.disabledColor = new Color(.2f, .2f, .2f);
        input.colors = inputColors;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = secret ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
        input.keyboardType = email ? TouchScreenKeyboardType.EmailAddress : TouchScreenKeyboardType.Default;
        input.characterLimit = secret ? 100 : email ? 254 : 25;
        input.richText = false;
        input.asteriskChar = '*';
        input.customCaretColor = true;
        input.caretColor = Accent;
        return input;
    }
    private static Button Button(string name, Transform parent, string label, float x, float y, float w, float h, bool primary, UnityAction clicked)
    {
        Graphic graphic;
        if (primary)
        {
            // The same unlabelled gold action plate used by Character Select.
            var art = Art(name, parent, new Rect(18, 979, 394, 86));
            Top(art.rectTransform, x, y, w, h);
            graphic = art;
        }
        else
        {
            var image = Image(name, parent, Color.white);
            image.sprite = secondaryButton;
            Top(image.rectTransform, x, y, w, h);
            graphic = image;
        }
        var button = graphic.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        var colors = button.colors;
        colors.highlightedColor = new Color(1f, .93f, .65f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(.78f, .67f, .3f);
        colors.disabledColor = new Color(.4f, .4f, .4f, .65f);
        button.colors = colors;
        var text = Label("Label", graphic.transform, label, 12, 0, w - 24, h, primary ? 22 : 21,
            primary ? new Color(.07f, .074f, .051f) : TextColor);
        text.font = actionFont;
        text.fontStyle = FontStyles.Italic;
        text.alignment = TextAlignmentOptions.Center;
        UnityEventTools.AddPersistentListener(button.onClick, clicked);
        return button;
    }
    private static Button TextButton(string name, Transform parent, string label, float x, float y, float w, float h, UnityAction clicked)
    {
        var text = Label(name, parent, label, x, y, w, h, 16, Color.white);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = true;
        var button = text.gameObject.AddComponent<Button>();
        button.targetGraphic = text;
        var colors = button.colors;
        colors.normalColor = Muted;
        colors.highlightedColor = colors.selectedColor = Accent;
        colors.pressedColor = new Color(.78f, .67f, .3f);
        colors.disabledColor = new Color(.35f, .36f, .35f);
        button.colors = colors;
        UnityEventTools.AddPersistentListener(button.onClick, clicked);
        return button;
    }
    private static void Bottom(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
    }
    private static TMP_Text Label(string name, Transform parent, string text, float x, float y, float w, float h, float size, Color color)
    {
        var rect = Rect(name, parent, Vector2.zero, Vector2.zero);
        Top(rect, x, y, w, h);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        label.richText = false;
        return label;
    }
    private static RawImage Art(string name, Transform parent, Rect crop)
    {
        var rect = Rect(name, parent, Vector2.zero, Vector2.zero);
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = characterAtlas;
        image.uvRect = new Rect(crop.x / characterAtlas.width, 1f - crop.yMax / characterAtlas.height,
            crop.width / characterAtlas.width, crop.height / characterAtlas.height);
        return image;
    }
    private static Image Image(string name, Transform parent, Color color)
    {
        var rect = Rect(name, parent, Vector2.zero, Vector2.zero);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }
    private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = 5;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }
    private static void Top(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    private static void Assign(SerializedObject obj, string name, Object value) => obj.FindProperty(name).objectReferenceValue = value;
}
