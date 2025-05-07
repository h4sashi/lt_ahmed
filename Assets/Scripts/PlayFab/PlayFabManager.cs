using System;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections.Generic;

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
    public string UserTag { get; private set; } // Separate from Username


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

         var currentDisplayName = loginResult.InfoResultPayload?.AccountInfo?.TitleInfo?.DisplayName;

         GetUserTagFromPlayerData(userTag =>
 {
     if (string.IsNullOrEmpty(userTag))
     {
         string newTag = GenerateUserTag(surname);
         SaveUserTagToPlayerData(newTag);
         UserTag = newTag;
         Debug.Log($"[PlayFab] Generated new UserTag: {UserTag}");
     }
     else
     {
         UserTag = userTag;
         Debug.Log($"[PlayFab] Loaded existing UserTag: {UserTag}");
     }

     Username = surname;
     OnDisplayNameUpdated?.Invoke(Username);
     OnPlayfabLoggedIn(loginResult.PlayFabId);

 });
     },
      loginError =>
      {
          if (loginError.Error == PlayFabErrorCode.InvalidEmailOrPassword)
          {
              Debug.LogWarning($"[PlayFab] Email exists but wrong password. Attempting silent login with existing email…");
              // Try login again or show a proper message.
              // In your case, you're using a default password, so you might skip registration entirely.
          }
          else if (loginError.Error == PlayFabErrorCode.AccountNotFound)
          {
              Debug.LogWarning("[PlayFab] No account found. Registering new user...");
              RegisterGoogleUser(email, surname);
          }
          else
          {
              Debug.LogError($"[PlayFab] Login failed: {loginError.GenerateErrorReport()}");
          }
      }
  );


    }

    private bool IsTagFormat(string displayName)
    {
        if (string.IsNullOrEmpty(displayName))
            return false;

        return displayName.Contains("#lta.");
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
            DisplayName = displayName // ONLY the real name, like "Tamara"
        };

        PlayFabClientAPI.UpdateUserTitleDisplayName(updReq,
            updResult =>
            {
                Debug.Log($"[PlayFab] Display name updated to {displayName}");
                Username = displayName; // real name
                UserTag = GenerateUserTag(displayName); // generated tag
                OnDisplayNameUpdated?.Invoke(Username);
                onComplete?.Invoke();
            },
            updError =>
            {
                Debug.LogError($"[PlayFab] Failed to update display name: {updError.GenerateErrorReport()}");
                Username = displayName; // even if fail
                UserTag = GenerateUserTag(displayName);
                OnDisplayNameUpdated?.Invoke(Username);
                onComplete?.Invoke();
            }
        );
    }


    private string GenerateUserTag(string baseName)
    {
        System.Random random = new System.Random();
        int randomNumber = random.Next(0, 1000); // 0 - 999
        string formattedNumber = randomNumber.ToString("D3"); // e.g., 024
        // return $"{baseName.ToLower()}lta.{formattedNumber}";
        return $"{baseName.ToLower()}#lta.{formattedNumber}";
    }
    private void SaveUserTagToPlayerData(string userTag)
    {
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
{
{ "UserTag", userTag }
}
        };
        PlayFabClientAPI.UpdateUserData(request, result =>
{
    Debug.Log("[PlayFab] UserTag saved to PlayerData.");
}, error =>
{
    Debug.LogError($"[PlayFab] Failed to save UserTag: {error.GenerateErrorReport()}");
});
    }

    private void GetUserTagFromPlayerData(Action<string> onTagRetrieved)
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(), result =>
        {
            if (result.Data != null && result.Data.ContainsKey("UserTag"))
            {
                string tag = result.Data["UserTag"].Value;
                Debug.Log($"[PlayFab] Retrieved UserTag from PlayerData: {tag}");
                onTagRetrieved?.Invoke(tag);
            }
            else
            {
                onTagRetrieved?.Invoke(null);
            }
        }, error =>
        {
            Debug.LogError($"[PlayFab] Failed to retrieve UserTag: {error.GenerateErrorReport()}");
            onTagRetrieved?.Invoke(null);
        });
    }





    private void OnPlayfabLoggedIn(string playFabId)
    {
        Debug.Log($"[PlayFab] PlayFabId = {playFabId}. Loading Game_Menu…");
        SceneManager.LoadScene("Game_Menu");
    }


    //////////////////////////////////////////////////////////////////////////////////////////////////////////////



    ///  <summary>
    /// Section for Playfab API virtual currency calls
    /// </summary>

    // public void GetVirtualCurrency()
    // {
    //     var request = new GetUserInventoryRequest();
    //     PlayFabClientAPI.GetUserInventory(request, OnGetVirtualCurrencySuccess, OnPlayFabError);
    // }
    // private void OnGetVirtualCurrencySuccess(GetUserInventoryResult result)
    // {
    //     // Assuming you have a UI element to display the currency
    //     int currencyAmount = result.VirtualCurrency["ZT"];
    //     tokenText.text = currencyAmount.ToString() + " ZT";
    //     Debug.Log($"[PlayFab] Virtual currency amount: {currencyAmount}");
    //     // Update your UI here
    // }
    // private void OnPlayFabError(PlayFabError error)
    // {
    //     Debug.LogError($"[PlayFab] Error: {error.GenerateErrorReport()}");
    // }

}
