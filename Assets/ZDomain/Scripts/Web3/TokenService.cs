using UnityEngine;
using UnityEngine.Networking;
using System;
using System.Collections;
using System.Text;

public class TokenService : MonoBehaviour
{
    [Header("API Settings")]
    [SerializeField] private string projectUrl = "https://stgerbqwwmvouqprlwzn.supabase.co";
    [SerializeField] private string gameSecret = "sixpath"; // Use secure loading in production

    // Public wrapper methods
    public void GetBalance(string username, Action<int> onResult)
    {
        StartCoroutine(RetrieveBalance(username, onResult));
    }

    public void Spend(string username, int amount, Action<bool, int> onResult)
    {
        StartCoroutine(SpendTokens(username, amount, onResult));
    }

    // Retrieve Balance
    private IEnumerator RetrieveBalance(string username, Action<int> callback)
    {
        string url = $"{projectUrl}/functions/v1/retrieve-user-tokens";
        string body = JsonUtility.ToJson(new TokenRequest { username = username });

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(body);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", $"Bearer {gameSecret}");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            var resp = JsonUtility.FromJson<BalanceResponse>(req.downloadHandler.text);
            callback?.Invoke(resp.balance);
        }
        else
        {
            Debug.LogError($"RetrieveBalance failed: {req.error}");
            callback?.Invoke(0);
        }
    }

    // Spend Tokens
    private IEnumerator SpendTokens(string username, int amount, Action<bool, int> callback)
    {
        string url = $"{projectUrl}/functions/v1/spend-user-tokens";
        string body = JsonUtility.ToJson(new SpendRequest { username = username, amount = amount });

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(body);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", $"Bearer {gameSecret}");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            var resp = JsonUtility.FromJson<SpendResponse>(req.downloadHandler.text);
            callback?.Invoke(true, resp.remaining);
        }
        else
        {
            Debug.LogError($"SpendTokens failed: {req.error}");
            callback?.Invoke(false, 0);
        }
    }

    // Add to TokenService.cs
    public void AddUserTokens(string username, int amount, Action<bool> onResult)
    {
        StartCoroutine(AddTokensCoroutine(username, amount, onResult));
    }

    private IEnumerator AddTokensCoroutine(string username, int amount, Action<bool> callback)
    {
        string url = $"{projectUrl}/functions/v1/add-user-tokens";
        string body = JsonUtility.ToJson(new AddTokenRequest
        {
            username = username,
            amount = amount
        });

        using UnityWebRequest req = new UnityWebRequest(url, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(body);
        req.uploadHandler = new UploadHandlerRaw(bodyRaw);
        req.downloadHandler = new DownloadHandlerBuffer();
        req.SetRequestHeader("Content-Type", "application/json");
        req.SetRequestHeader("Authorization", $"Bearer {gameSecret}");

        yield return req.SendWebRequest();

        if (req.result == UnityWebRequest.Result.Success)
        {
            Debug.Log($"Added {amount} tokens to {username}'s account.");
            callback?.Invoke(true);
            
        }
        else
        {
            Debug.LogError($"AddUserTokens failed: {req.error}");
            callback?.Invoke(false);
        }
    }

    // Add to internal models
    [Serializable]
    private class AddTokenRequest
    {
        public string username;
        public int amount;
    }

    // Internal Models
    [Serializable]
    private class TokenRequest { public string username; }

    [Serializable]
    private class SpendRequest { public string username; public int amount; }

    [Serializable]
    private class BalanceResponse { public int balance; }

    [Serializable]
    private class SpendResponse { public int remaining; }
}
