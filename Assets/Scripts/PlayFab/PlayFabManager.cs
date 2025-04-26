using System;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine.SceneManagement;

public class PlayFabManager : MonoBehaviour
{
    public static PlayFabManager Instance;

    private const string DefaultPassword = "DefaultPass123!";

    public string ProfilePictureUrl { get; private set; }
    public event Action<string> OnProfilePictureUpdated;

    /// <summary>
    /// Fired whenever the PlayFab display name is set or updated.
    /// </summary>
    public event Action<string> OnDisplayNameUpdated;

    /// <summary>
    /// The most-recently set display name.
    /// </summary>
    public string Username { get; private set; }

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

    /// <summary>
    /// Call this once you've got the Google email & full name.
    /// </summary>
    public void LoginWithGooglePlayfab(string email, string fullName)
    {
        // Derive a simple "surname" to use as display name
        var parts = fullName.Split(' ');
        var surname = parts.Length > 1 ? parts[^1] : fullName;

        var loginReq = new LoginWithEmailAddressRequest
        {
            Email = email,
            Password = DefaultPassword,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetUserAccountInfo = true
            }
        };

        PlayFabClientAPI.LoginWithEmailAddress(loginReq,
            loginResult =>
            {
                Debug.Log($"[PlayFab] Login succeeded for {email}");
                // Update the display name, then load scene
                UpdateDisplayNameAndContinue(surname, () => OnPlayfabLoggedIn(loginResult.PlayFabId));
            },
            loginError =>
            {
                Debug.LogWarning($"[PlayFab] Login failed ({loginError.ErrorMessage}), registering…");
                RegisterGoogleUser(email, surname);
            }
        );
    }
    public void SetProfilePicture(string pictureUrl)
    {
        ProfilePictureUrl = pictureUrl;
        OnProfilePictureUpdated?.Invoke(pictureUrl);
    }

    private void RegisterGoogleUser(string email, string surname)
    {
        var regReq = new RegisterPlayFabUserRequest
        {
            Email = email,
            Password = DefaultPassword,
            Username = surname,
            RequireBothUsernameAndEmail = false
        };

        PlayFabClientAPI.RegisterPlayFabUser(regReq,
            regResult =>
            {
                Debug.Log($"[PlayFab] Registration succeeded for {email}");
                // Immediately fire the event and load scene
                Username = surname;
                OnDisplayNameUpdated?.Invoke(Username);
                LoginWithGooglePlayfab(email, surname);
            },
            regError =>
            {
                Debug.LogError($"[PlayFab] Registration failed: {regError.GenerateErrorReport()}");
            }
        );
    }

    /// <summary>
    /// Updates the PlayFab display name, fires OnDisplayNameUpdated, then calls onComplete.
    /// </summary>
    private void UpdateDisplayNameAndContinue(string displayName, Action onComplete)
    {
        var updReq = new UpdateUserTitleDisplayNameRequest
        {
            DisplayName = displayName
        };

        PlayFabClientAPI.UpdateUserTitleDisplayName(updReq,
            updResult =>
            {
                Debug.Log($"[PlayFab] Display name updated to {displayName}");
                Username = displayName;
                OnDisplayNameUpdated?.Invoke(Username);
                onComplete?.Invoke();
            },
            updError =>
            {
                Debug.LogError($"[PlayFab] Failed to update display name: {updError.GenerateErrorReport()}");
                // Even on failure, proceed
                Username = displayName;
                OnDisplayNameUpdated?.Invoke(Username);
                onComplete?.Invoke();
            }
        );
    }

    private void OnPlayfabLoggedIn(string playFabId)
    {
        Debug.Log($"[PlayFab] PlayFabId = {playFabId}. Loading Game_Menu…");
        SceneManager.LoadScene("Game_Menu");
    }
}
