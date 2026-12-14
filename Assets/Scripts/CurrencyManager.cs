using TMPro;
using SleepySailor.Economy;
using UnityEngine;
using UnityEngine.SceneManagement; // For handling scene changes
using System;
using SixPathStudios.DailyRewards;

public class CurrencyManager : MonoBehaviour
{
    private const string CURRENCY_KEY = "PlayerCurrency";

    public static CurrencyManager Instance { get; private set; }

    public int CurrentCurrency { get; private set; }

    public delegate void CurrencyChangedDelegate(int newAmount);
    public event CurrencyChangedDelegate OnCurrencyChanged;

    [SerializeField] private TextMeshProUGUI currencyText;
    string accountId;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadCurrency();
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        ReassignUIElements();
        UpdateCurrencyDisplay(CurrentCurrency);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded; // Register to sceneLoaded event
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded; // Unregister to avoid memory leaks
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ReassignUIElements(); // Reassign UI elements after scene load
        UpdateCurrencyDisplay(CurrentCurrency);
    }

    private void ReassignUIElements()
    {
        // Reassign the TextMeshProUGUI object, if it has been lost
        if (SceneManager.GetActiveScene().name == "Game_Menu")
        {


            if (currencyText == null)
            {
                currencyText = GameObject.Find("currencyText")?.GetComponent<TextMeshProUGUI>();
            }
        }
    }

    private void LoadCurrency()
    {
        CurrentCurrency = EconomyClient.Enabled ? 0 : PlayerPrefs.GetInt(CURRENCY_KEY, 3000); // Default starting currency
    }

    public bool TryPurchase(int amount)
    {
        if (EconomyClient.Enabled) return false;
        // Signed-in purchases must await the account transaction before unlocking an item.
        if (PlayFab.PlayFabClientAPI.IsClientLoggedIn() || amount < 0) return false;
        if (CurrentCurrency >= amount)
        {
            CurrentCurrency -= amount;
            PlayerPrefs.SetInt(CURRENCY_KEY, CurrentCurrency);
            PlayerPrefs.Save();
            OnCurrencyChanged?.Invoke(CurrentCurrency);
            UpdateCurrencyDisplay(CurrentCurrency);
            return true;
        }
        return false;
    }

    public void AddCurrency(int amount)
    {
        if (amount <= 0) return;
        if (EconomyClient.Enabled) { Debug.LogWarning("Cash rewards require a verified gameplay event in the new economy."); return; }
        if (PlayFab.PlayFabClientAPI.IsClientLoggedIn())
        {
            DailyRewardsService.Instance?.AddGameplayCash(amount);
            return;
        }
        CurrentCurrency += amount;
        PlayerPrefs.SetInt(CURRENCY_KEY, CurrentCurrency);
        PlayerPrefs.Save();
        OnCurrencyChanged?.Invoke(CurrentCurrency);
        UpdateCurrencyDisplay(CurrentCurrency);
    }

    public void Purchase(int amount, Action<bool, string> completed)
    {
        if (EconomyClient.Enabled) { completed?.Invoke(false, "This purchase is not available yet."); return; }
        if (!PlayFab.PlayFabClientAPI.IsClientLoggedIn())
        {
            bool purchased = TryPurchase(amount);
            completed?.Invoke(purchased, purchased ? "" : "Not enough coins.");
            return;
        }
        if (DailyRewardsService.Instance == null)
        { completed?.Invoke(false, "Your account balance is unavailable."); return; }
        DailyRewardsService.Instance.Spend(amount, completed);
    }

    public void PurchaseItem(string sku, int legacyPrice, Action<bool, string> completed)
    {
        if (EconomyClient.Enabled)
        {
            EconomyClient.Ensure().Purchase(sku, completed);
            return;
        }
        Purchase(legacyPrice, completed);
    }

    public void SetAccountBalance(string playerAccountId, int balance)
    {
        accountId = playerAccountId;
        CurrentCurrency = balance;
        OnCurrencyChanged?.Invoke(CurrentCurrency);
        UpdateCurrencyDisplay(CurrentCurrency);
    }

    void Update()
    {
        var service = DailyRewardsService.Instance;
        string currentAccount = EconomyClient.Enabled ? EconomyClient.Ensure()?.AccountId : service != null ? service.AccountId : null;
        if (accountId != currentAccount)
        {
            accountId = currentAccount;
            CurrentCurrency = !EconomyClient.Enabled && currentAccount == null ? PlayerPrefs.GetInt(CURRENCY_KEY, 3000) : 0;
            OnCurrencyChanged?.Invoke(CurrentCurrency);
            UpdateCurrencyDisplay(CurrentCurrency);
        }
        if (EconomyClient.Enabled)
        {
            var remote = EconomyClient.Ensure();
            if (remote != null && remote.IsReady && (CurrentCurrency != remote.State.Balance || accountId != remote.AccountId))
                SetAccountBalance(remote.AccountId, remote.State.Balance);
            return;
        }
        if (service != null && service.IsReady && CurrentCurrency != service.State.Balance)
            SetAccountBalance(currentAccount, service.State.Balance);
    }

    private void UpdateCurrencyDisplay(int newAmount)
    {
        if (currencyText != null)
        {
            currencyText.text = $"{newAmount}";
        }
    }
}
