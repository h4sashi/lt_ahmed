using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.Networking;

public class UsernameDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI usernameText;
    [SerializeField] private RawImage profileImage;

    private void OnEnable()
    {
        if (PlayFabManager.Instance != null)
        {
            // 1) Subscribe so we update immediately when the event fires
            PlayFabManager.Instance.OnDisplayNameUpdated += UpdateText;
            // 2) Also set it right now if it was already set
            if (!string.IsNullOrEmpty(PlayFabManager.Instance.Username))
                UpdateText(PlayFabManager.Instance.Username);

            PlayFabManager.Instance.OnProfilePictureUpdated += UpdateProfileImage;
            if (!string.IsNullOrEmpty(PlayFabManager.Instance.ProfilePictureUrl))
                UpdateProfileImage(PlayFabManager.Instance.ProfilePictureUrl);
        }
    }

    private void OnDisable()
    {
        if (PlayFabManager.Instance != null)
        {
            PlayFabManager.Instance.OnDisplayNameUpdated -= UpdateText;
            PlayFabManager.Instance.OnProfilePictureUpdated -= UpdateProfileImage;
        }
    }

    private void UpdateProfileImage(string url)
    {
        if (profileImage == null) return;
        if (string.IsNullOrEmpty(url))
        {
            profileImage.texture = null;
            return;
        }
        StartCoroutine(LoadImageFromUrl(url));
    }

    private void UpdateText(string newName)
    {
        if (usernameText != null) usernameText.text = newName;
    }

    private IEnumerator LoadImageFromUrl(string url)
    {
        using UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            profileImage.texture = ((DownloadHandlerTexture)request.downloadHandler).texture;
            profileImage.uvRect = new Rect(0f, 0f, 1f, 1f);
        }
        else
        {
            Debug.LogWarning($"Failed to load profile picture: {request.error}");
        }
    }
}
