// using UnityEngine;
// using UnityEngine.Networking;
// using System.Collections;

// [System.Serializable]
// public class TwitterUserProfile
// {
//     public string id;
//     public string name;
//     public string username;
//     public string profile_image_url;
// }

// public class TwitterLogin : MonoBehaviour
// {
//     // Replace with your Twitter Client ID (from your Twitter Developer Portal)
//     private string clientId = "bGFSZ1M1X2xkSjdtaFFMbE02bW86MTpjaQ";
//     private string redirectUri = "https://twitter-auth-unity.onrender.com/auth/twitter/callback";
//     // Base URL of your Node.js server on Render
//     private string serverBaseUrl = "https://twitter-auth-unity.onrender.com";

//     private string codeVerifier; // Also used as state
//     public TwitterUserProfile userProfile;

//     public void LoginWithTwitter()
//     {
//         // Generate a code verifier and use it as state
//         codeVerifier = PKCEUtil.GenerateCodeVerifier();
//         string codeChallenge = PKCEUtil.GenerateCodeChallenge(codeVerifier);

//         // Build the Twitter OAuth URL
//         // Make sure to URL-encode parameters as needed.
//         string authUrl = "https://twitter.com/i/oauth2/authorize?" +
//                          "response_type=code" +
//                          "&client_id=" + clientId +
//                          "&redirect_uri=" + UnityWebRequest.EscapeURL(redirectUri) +
//                          "&scope=" + UnityWebRequest.EscapeURL("tweet.read users.read") +
//                          "&state=" + codeVerifier +  // We pass the code verifier as state.
//                          "&code_challenge=" + codeChallenge +
//                          "&code_challenge_method=S256";

//         Application.OpenURL(authUrl);

//         // Start polling for profile data
//         StartCoroutine(PollForUserProfile());
//     }

//     IEnumerator PollForUserProfile()
//     {
//         string profileEndpoint = $"{serverBaseUrl}/getProfile?state={codeVerifier}";
//         float timeout = 120f;
//         float elapsed = 0f;

//         while (elapsed < timeout)
//         {
//             UnityWebRequest request = UnityWebRequest.Get(profileEndpoint);
//             yield return request.SendWebRequest();

//             if (request.result == UnityWebRequest.Result.Success)
//             {
//                 userProfile = JsonUtility.FromJson<TwitterUserProfile>(request.downloadHandler.text);
//                 Debug.Log($"Twitter User: {userProfile.name} (@{userProfile.username})");

//                 // Call PlayFabManager to handle Twitter login
//                 PlayfabManager.Instance.LoginWithTwitterPlayfab(userProfile);
//                 yield break;
//             }

//             yield return new WaitForSeconds(2f);
//             elapsed += 2f;
//         }

//         Debug.LogError("Twitter profile retrieval timed out.");
//     }

// }
