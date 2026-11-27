using TMPro;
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
        CurrentCurrency = PlayerPrefs.GetInt(CURRENCY_KEY, 3000); // Default starting currency
    }

    public bool TryPurchase(int amount)
    {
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
        string currentAccount = service != null ? service.AccountId : null;
        if (accountId != currentAccount)
        {
            accountId = currentAccount;
            CurrentCurrency = currentAccount == null ? PlayerPrefs.GetInt(CURRENCY_KEY, 3000) : 0;
            OnCurrencyChanged?.Invoke(CurrentCurrency);
            UpdateCurrencyDisplay(CurrentCurrency);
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
