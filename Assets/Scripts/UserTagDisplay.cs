using TMPro;
using UnityEngine;

public class UserTagDisplay : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI userTagText;

    private void Start()
    {
        if (userTagText == null)
        {
            Debug.LogError("[UserTagDisplay] TextMeshProUGUI reference is missing!");
            return;
        }

        if (PlayFabManager.Instance != null && !string.IsNullOrEmpty(PlayFabManager.Instance.UserTag))
        {
            userTagText.text = PlayFabManager.Instance.UserTag;
        }
        else
        {
            userTagText.text = "guest#lta.000"; // fallback
            Debug.LogWarning("[UserTagDisplay] No user tag found, showing default tag.");
        }
    }
}
