using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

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
    

    public void LoginWithGoogle()
    {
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
        StartCoroutine(PollForUserProfile());
    }

    IEnumerator PollForUserProfile()
    {
        string profileEndpoint = $"https://lt-ahmed-1jc5.onrender.com/getProfile?state={state}";

        while (true)
        {
            UnityWebRequest request = UnityWebRequest.Get(profileEndpoint);
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                loadingBar.SetActive(true);
                signInWithGoogleButton.SetActive(false);
                userProfile = JsonUtility.FromJson<GoogleUserProfile>(request.downloadHandler.text);
                Debug.Log($"User Profile: {userProfile.name}, {userProfile.email}, {userProfile.picture}");


                // Initiate PlayFab login using Google credentials.
                PlayFabManager.Instance.SetProfilePicture(userProfile.picture);
                PlayFabManager.Instance.LoginWithGooglePlayfab(userProfile.email, userProfile.name);
                break;
            }

            yield return new WaitForSeconds(2f);
        }
    }

}
