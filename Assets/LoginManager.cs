using System;
using System.Collections.Generic;
using System.Net.Mail;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Scene UI for Google, email, or persistent device guest authentication.</summary>
public class LoginManager : MonoBehaviour
{
    [SerializeField] private GameObject providerContainer;
    [SerializeField] private SleepySailor.ColdStateUI.ColdBackdrop backdrop;
    [SerializeField] private GameObject backButton;
    [SerializeField] private GameObject cancelGoogleButton;
    [SerializeField] private GameObject loginContainer;
    [SerializeField] private GameObject registerContainer;
    [SerializeField] private GameObject forgotPasswordPanel;
    [SerializeField] private TMP_InputField emailInputField;
    [SerializeField] private TMP_InputField passwordInputField;
    [SerializeField] private TMP_InputField registerUsernameInputField;
    [SerializeField] private TMP_InputField registerEmailInputField;
    [SerializeField] private TMP_InputField registerPasswordInputField;
    [SerializeField] private TMP_InputField confirmPasswordInputField;
    [SerializeField] private TMP_InputField forgotEmailInputField;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private GameObject loadingBar;
    [SerializeField] private CanvasGroup formGroup;
    [SerializeField] private TMP_Text passwordVisibilityText;
    [SerializeField] private GameObject passwordVisibilityButton;
    private PlayFabManager manager;
    private GoogleLogin google;
    private bool busy;
    private bool showPassword;
    private int page;
    private static readonly Color ErrorColor = SleepySailor.ColdStateUI.ColdTheme.Alert;
    private static readonly Color InfoColor = SleepySailor.ColdStateUI.ColdTheme.Text;

    private void Start()
    {
        manager = PlayFabManager.Instance;
        if (backdrop != null) backdrop.Show(true);
        if (manager == null)
        {
            Debug.LogWarning("[GoogleAuth] Login UI cannot initialize: PlayFabManager is missing from the scene.", this);
            SetBusy(true);
            ShowStatus("Sign-in service is missing from this scene.", true);
            return;
        }
        manager.OnAuthenticationStateChanged += SetBusy;
        manager.OnAuthenticationFailed += OnFailure;
        manager.OnLoginSucceeded += ClearPasswords;
        google = FindFirstObjectByType<GoogleLogin>();
        if (google != null) google.OnSignInFailed += OnGoogleFailure;
        ShowLoginOptions();
        SetBusy(manager.IsAuthenticating);
    }

    private void OnDestroy()
    {
        if (google != null) google.OnSignInFailed -= OnGoogleFailure;
        if (manager == null) return;
        manager.OnAuthenticationStateChanged -= SetBusy;
        manager.OnAuthenticationFailed -= OnFailure;
        manager.OnLoginSucceeded -= ClearPasswords;
    }

    public void AttemptEmailLogin()
    {
        if (busy || manager == null) return;
        if (!ValidEmail(emailInputField.text)) { ShowStatus("Enter a valid email address.", true); return; }
        if (string.IsNullOrEmpty(passwordInputField.text)) { ShowStatus("Enter your password.", true); return; }
        ShowStatus("Signing in...");
        manager.LoginWithEmail(emailInputField.text.Trim(), passwordInputField.text);
    }

    public void SubmitEmailLogin(string value) => AttemptEmailLogin();
    public void SubmitRegistration(string value) => AttemptRegisterUser();

    public void LoginWithGoogle()
    {
        Debug.Log("[GoogleAuth] Login UI received a Google sign-in click.", this);
        if (busy) { Debug.LogWarning("[GoogleAuth] Login UI ignored the click because authentication is already busy. Cancel the current attempt before retrying.", this); return; }
        if (manager == null) { Debug.LogWarning("[GoogleAuth] Login UI has no PlayFabManager. Check the Login_Screen scene components.", this); return; }
        if (google == null) {
            Debug.LogWarning("[GoogleAuth] No active GoogleLogin component was found when the login UI initialized. Enable the Google service object in Login_Screen.", this);
            ShowStatus("Google sign-in is unavailable. Please use email or guest.", true); return;
        }
        google.LoginWithGoogle();
        SetBusy(google.IsWaitingForBrowser);
        if (busy) ShowStatus("Complete sign-in in your browser.");
    }

    public void CancelGoogleLogin()
    {
        if (google == null || !google.IsWaitingForBrowser) return;
        google.CancelSignIn();
        SetBusy(false);
        ShowStatus("");
    }

    private void OnGoogleFailure(string message)
    {
        SetBusy(false);
        ShowStatus(message, true);
    }

    public void LoginAsGuest()
    {
        if (busy || manager == null) return;
        ShowStatus("Connecting your guest account...");
        manager.LoginAsGuest();
    }

    public void AttemptRegisterUser()
    {
        if (busy || manager == null) return;
        string displayName = registerUsernameInputField.text.Trim();
        if (!PlayFabManager.TryNormalizeUsername(displayName, out displayName))
        { ShowStatus("Use 3-20 letters, numbers or underscores for your username.", true); return; }
        if (!ValidEmail(registerEmailInputField.text)) { ShowStatus("Enter a valid email address.", true); return; }
        string password = registerPasswordInputField.text;
        if (password.Length < 6 || password.Length > 100)
        { ShowStatus("Use a password between 6 and 100 characters.", true); return; }
        if (!string.Equals(password, confirmPasswordInputField.text, StringComparison.Ordinal))
        { ShowStatus("Your passwords do not match.", true); return; }
        ShowStatus("Creating your account...");
        manager.RegisterUser(displayName, registerEmailInputField.text.Trim(), password);
    }

    public void ResetPassword()
    {
        if (busy || manager == null) return;
        if (!ValidEmail(forgotEmailInputField.text)) { ShowStatus("Enter a valid email address.", true); return; }
        ShowStatus("Sending reset instructions...");
        manager.ResetPassword(forgotEmailInputField.text.Trim(), () =>
        {
            if (this != null) ShowStatus("Check your inbox for password reset instructions.");
        });
    }

    public static bool ValidEmail(string value)
    {
        string email = value?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 254 || email.Contains(" ")) return false;
        try { return new MailAddress(email).Address == email && email.LastIndexOf('.') > email.LastIndexOf('@') + 1; }
        catch (FormatException) { return false; }
    }

    public void LoginTab() => SwitchPage(0);
    public void RegisterTab() => SwitchPage(1);
    public void ShowLoginOptions() => SwitchPage(-1);
    public void OpenForgotPasswordPanel()
    {
        if (busy) return;
        forgotEmailInputField.text = emailInputField.text.Trim();
        SwitchPage(2);
    }
    public void CloseForgotPasswordPanel() => LoginTab();

    private void SwitchPage(int value)
    {
        if (busy) return;
        page = value;
        ClearPasswords();
        providerContainer.SetActive(page == -1);
        backButton.SetActive(page != -1);
        loginContainer.SetActive(page == 0);
        registerContainer.SetActive(page == 1);
        forgotPasswordPanel.SetActive(page == 2);
        passwordVisibilityButton.SetActive(page == 0 || page == 1);
        // The button sits at the end of whichever page's password field.
        var eye = (RectTransform)passwordVisibilityButton.transform; eye.anchoredPosition = new Vector2(eye.anchoredPosition.x, page == 0 ? -258 : -332);
        if (backdrop != null) backdrop.Show(true, page == -1 ? 0 : .45f);
        titleText.text = page == 0 ? "EMAIL SIGN IN" : page == 1 ? "CREATE ACCOUNT" : "RESET PASSWORD";
        ShowStatus("");
    }

    public void TogglePasswordVisibility()
    {
        if (busy) return;
        showPassword = !showPassword;
        ApplyPasswordVisibility();
    }

    private void ApplyPasswordVisibility()
    {
        foreach (var input in new[] { passwordInputField, registerPasswordInputField, confirmPasswordInputField })
        {
            input.contentType = showPassword ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            input.ForceLabelUpdate();
        }
        passwordVisibilityText.text = showPassword ? "Hide" : "Show";
    }

    private void ClearPasswords()
    {
        passwordInputField.text = registerPasswordInputField.text = confirmPasswordInputField.text = "";
        showPassword = false;
        ApplyPasswordVisibility();
    }

    private void SetBusy(bool value)
    {
        busy = value;
        formGroup.interactable = !value;
        loadingBar.SetActive(value);
        cancelGoogleButton.SetActive(value && google != null && google.IsWaitingForBrowser);
        // Keep the status readable while the form is locked.
        if (value) EventSystem.current?.SetSelectedGameObject(null);
    }

    private void OnFailure(string message)
    {
        ShowStatus(message, true);
    }

    private void ShowStatus(string message, bool error = false)
    {
        statusText.text = message;
        statusText.color = error ? ErrorColor : InfoColor;
    }

    private void Update()
    {
        if (busy || page == -1 || !Input.GetKeyDown(KeyCode.Tab) || EventSystem.current == null) return;
        var inputs = new List<TMP_InputField>();
        var root = page == 0 ? loginContainer : page == 1 ? registerContainer : forgotPasswordPanel;
        inputs.AddRange(root.GetComponentsInChildren<TMP_InputField>());
        if (inputs.Count == 0) return;
        int index = inputs.FindIndex(input => input.gameObject == EventSystem.current.currentSelectedGameObject);
        int step = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1;
        inputs[(index + step + inputs.Count) % inputs.Count].Select();
    }
}
