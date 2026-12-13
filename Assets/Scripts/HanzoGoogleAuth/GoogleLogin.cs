using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System;

[System.Serializable]
public class GoogleUserProfile
{
    public string id;
    public string email;
    public string name;
    public string picture; // <-- profile picture URL
}


public class GoogleLogin : MonoBehaviour
{
    // Your Google Client ID
    private string clientId = "434648444201-bntcggnvdq35095mf6h1sgfbneba5sog.apps.googleusercontent.com";
    private string redirectUri = "https://lt-ahmed-1jc5.onrender.com/auth/google/callback";

    private string state; // Unique state for each login
    private string authUrl;

    public GameObject loadingBar;
    public GameObject signInWithGoogleButton;


    public GoogleUserProfile userProfile;
    public bool IsWaitingForBrowser { get; private set; }
    public event Action<string> OnSignInFailed;
    private Coroutine pollRoutine;
    private UnityWebRequest activeRequest;
    

    public void LoginWithGoogle()
    {
        if (IsWaitingForBrowser || (PlayFabManager.Instance != null && PlayFabManager.Instance.IsAuthenticating)) return;
        IsWaitingForBrowser = true;
        // Generate a unique state for this login session (can use GUID)
        state = System.Guid.NewGuid().ToString();

        authUrl = $"https://accounts.google.com/o/oauth2/v2/auth?" +
                  $"client_id={clientId}" +
                  $"&redirect_uri={redirectUri}" +
                  $"&response_type=code" +
                  $"&scope=email%20profile" +
                  $"&access_type=offline" +
                  $"&state={state}"; // Pass state to the server

        Application.OpenURL(authUrl);

        // Start polling for user profile after redirect
        pollRoutine = StartCoroutine(PollForUserProfile());
    }

    public void CancelSignIn()
    {
        if (pollRoutine != null) StopCoroutine(pollRoutine);
        pollRoutine = null;
        if (activeRequest != null)
        {
            activeRequest.Abort();
            activeRequest.Dispose();
            activeRequest = null;
        }
        IsWaitingForBrowser = false;
    }

    private void OnDisable() => CancelSignIn();

    private void Failed(string message)
    {
        IsWaitingForBrowser = false;
        pollRoutine = null;
        OnSignInFailed?.Invoke(message);
    }

    IEnumerator PollForUserProfile()
    {
        string profileEndpoint = $"https://lt-ahmed-1jc5.onrender.com/getProfile?state={state}";
        double deadline = Time.realtimeSinceStartupAsDouble + 120;
        while (Time.realtimeSinceStartupAsDouble < deadline)
        {
            activeRequest = UnityWebRequest.Get(profileEndpoint);
            activeRequest.timeout = 10;
            yield return activeRequest.SendWebRequest();
            bool success = activeRequest.result == UnityWebRequest.Result.Success;
            string response = success ? activeRequest.downloadHandler.text : null;
            activeRequest.Dispose();
            activeRequest = null;
            if (success)
            {
                GoogleUserProfile profile = null;
                try { profile = JsonUtility.FromJson<GoogleUserProfile>(response); }
                catch (ArgumentException) { }
                if (profile == null || string.IsNullOrWhiteSpace(profile.email))
                {
                    Failed("Google sign-in could not be completed. Please try again.");
                    yield break;
                }
                IsWaitingForBrowser = false;
                pollRoutine = null;
                if (PlayFabManager.Instance == null)
                {
                    Failed("Sign-in service is unavailable. Please try again.");
                    yield break;
                }
                userProfile = profile;
                if (loadingBar != null) loadingBar.SetActive(true);
                if (signInWithGoogleButton != null) signInWithGoogleButton.SetActive(false);
                PlayFabManager.Instance.SetProfilePicture(userProfile.picture);
                PlayFabManager.Instance.LoginWithGooglePlayfab(userProfile.email, userProfile.name ?? "Player");
                yield break;
            }
            yield return new WaitForSecondsRealtime(2f);
        }
        Failed("Google sign-in timed out. Please try again or use email.");
    }
}
