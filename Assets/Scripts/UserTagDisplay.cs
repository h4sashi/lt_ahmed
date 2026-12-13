using TMPro;
using UnityEngine;

public class UserTagDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI userTagText;
    private PlayFabManager account;

    private void OnEnable()
    {
        account = PlayFabManager.Instance;
        if (account != null) account.OnIdentityChanged += Refresh;
        Refresh();
    }
    private void OnDisable()
    {
        if (account != null) account.OnIdentityChanged -= Refresh;
    }
    private void Refresh()
    {
        if (userTagText != null)
            userTagText.text = account != null && !string.IsNullOrEmpty(account.PlayerId)
                ? account.PlayerId : "PLAYER ID NOT SET";
    }
}
