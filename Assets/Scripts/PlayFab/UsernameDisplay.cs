using UnityEngine;
using TMPro;

public class UsernameDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI usernameText;

    private void OnEnable()
    {
        if (PlayFabManager.Instance != null)
        {
            // 1) Subscribe so we update immediately when the event fires
            PlayFabManager.Instance.OnDisplayNameUpdated += UpdateText;
            // 2) Also set it right now if it was already set
            if (!string.IsNullOrEmpty(PlayFabManager.Instance.Username))
                UpdateText(PlayFabManager.Instance.Username);
        }
    }

    private void OnDisable()
    {
        if (PlayFabManager.Instance != null)
            PlayFabManager.Instance.OnDisplayNameUpdated -= UpdateText;
    }

    private void UpdateText(string newName)
    {
        usernameText.text = newName;
    }
}
