using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class ShopItem
{
    public string itemId;              // Unique identifier, e.g. "char_knight" or numeric "0"
    public Button button;
    public string itemName;
    public int price;
    public TextMeshProUGUI statusText;

    [HideInInspector] public bool isPurchased;
    [HideInInspector] public bool isEquipped;
}

public class ShopManager : MonoBehaviour
{
    private TextMeshProUGUI cashText;
    private TokenService tokenService;
    private string username;
    private int currentBalance;

    // Keep track of purchased ids from server
    private List<string> purchasedIds = new List<string>();

    [Header("Character Items")]
    public ShopItem[] CharacterItems;

    [Header("Weapon Items")]
    public ShopItem[] WeaponItems;

    private const string DefaultCharacterId = "0";
    private const string DefaultWeaponId = "5";

    private void Awake()
    {
        tokenService = FindObjectOfType<TokenService>();
        if (tokenService == null)
            Debug.LogError("TokenService not found in scene.");

        if (PlayFabManager.Instance != null)
            username = PlayFabManager.Instance.UserTag;
        else
            username = string.Empty;
    }


    void Start()
    {
        cashText = GameObject.Find("TokenText").GetComponent<TextMeshProUGUI>();
        LoadBalanceAndInitialize();
    }

    private void LoadBalanceAndInitialize()
    {
        if (string.IsNullOrEmpty(username))
        {
            Debug.LogError("Username (UserTag) not set. Cannot fetch balance.");
            return;
        }

        tokenService.GetBalance(username, balance =>
        {
            currentBalance = balance;
            UpdateCashUI();

            PlayFabManager.Instance.GetPurchasedItems(ids =>
            {
                purchasedIds = new List<string>(ids);
                // Ensure free defaults by item ID
                if (!purchasedIds.Contains(DefaultCharacterId))
                    purchasedIds.Add(DefaultCharacterId);
                if (!purchasedIds.Contains(DefaultWeaponId))
                    purchasedIds.Add(DefaultWeaponId);

                InitializeItems();
            });
        });
    }

    private void InitializeItems()
    {
        var charColorCache = new Dictionary<Button, Color>();
        var weapColorCache = new Dictionary<Button, Color>();

        foreach (var item in CharacterItems)
            InitItem(item, OnCharacterItemClicked, charColorCache);

        foreach (var item in WeaponItems)
            InitItem(item, OnWeaponItemClicked, weapColorCache);

        // Auto-equip defaults by ID lookup
        var defaultChar = CharacterItems.FirstOrDefault(i => i.itemId == DefaultCharacterId && i.isPurchased);
        if (defaultChar != null)
            Equip(defaultChar, CharacterItems);

        var defaultWeap = WeaponItems.FirstOrDefault(i => i.itemId == DefaultWeaponId && i.isPurchased);
        if (defaultWeap != null)
            Equip(defaultWeap, WeaponItems);
    }

    private void InitItem(ShopItem item, Action<ShopItem> onClickCallback, Dictionary<Button, Color> colorCache)
    {
        if (item.button == null)
        {
            Debug.LogWarning($"Item '{item.itemName}' missing Button reference.");
            return;
        }

        var img = item.button.GetComponent<Image>();
        if (img != null)
            colorCache[item.button] = img.color;

        item.isPurchased = purchasedIds.Contains(item.itemId) || item.price == 0;
        item.isEquipped = false;

        item.statusText.text = item.isPurchased ? "Available" : FormatPrice(item.price);

        item.button.onClick.RemoveAllListeners();
        item.button.onClick.AddListener(() => onClickCallback(item));
    }

    private string FormatPrice(int price) => price + " ZT";

    private void UpdateCashUI()
    {
        if (cashText != null)
            cashText.text = currentBalance + " ZT";
    }

    private void OnCharacterItemClicked(ShopItem selected)
    {
        if (!selected.isPurchased)
            TryPurchase(selected, () => Equip(selected, CharacterItems));
        else
            Equip(selected, CharacterItems);
    }

    private void OnWeaponItemClicked(ShopItem selected)
    {
        if (!selected.isPurchased)
            TryPurchase(selected, () => Equip(selected, WeaponItems));
        else
            Equip(selected, WeaponItems);
    }

    private void TryPurchase(ShopItem item, Action onSuccess)
    {
        if (currentBalance < item.price)
        {
            Debug.Log($"Not enough tokens to buy {item.itemName}.");
            return;
        }

        tokenService.Spend(username, item.price, (success, remaining) =>
        {
            if (success)
            {
                currentBalance = remaining;
                UpdateCashUI();
                item.isPurchased = true;
                SyncPurchaseList();
                Debug.Log($"Purchased {item.itemName} for {item.price} ZT.");
                onSuccess?.Invoke();
            }
            else
                Debug.LogError("Token spending failed.");
        });
    }

    private void SyncPurchaseList()
    {
        purchasedIds = CharacterItems.Concat(WeaponItems)
                                      .Where(i => i.isPurchased)
                                      .Select(i => i.itemId)
                                      .ToList();
        PlayFabManager.Instance.SavePurchasedItems(purchasedIds, () =>
        {
            Debug.Log("[Shop] Purchase list synced with PlayFab");
        });
    }

    private void Equip(ShopItem selected, ShopItem[] items)
    {
        foreach (var item in items)
        {
            var img = item.button.GetComponent<Image>();
            if (img == null) continue;

            if (item == selected && item.isPurchased)
            {
                item.isEquipped = true;
                item.statusText.text = "Equipped";
                img.color = Color.white;
                PlayerPrefs.SetString($"Selected{item.itemName}Id", item.itemId);
                img.color = Color.white;
                // Save for ZCharacterSelector
                if (items == CharacterItems)
                    PlayerPrefs.SetString("SelectedCharacterName", item.itemName);
                else if (items == WeaponItems)
                    PlayerPrefs.SetString("SelectedWeaponName", item.itemName);
            }
            else
            {
                item.isEquipped = false;
                item.statusText.text = item.isPurchased ? "Available" : FormatPrice(item.price);
                img.color = Color.black;
            }
        }
        PlayerPrefs.Save();

    }


    public void ReloadPurchases(Action onComplete = null)
    {
        PlayFabManager.Instance.GetPurchasedItems(ids =>
        {
            purchasedIds = new List<string>(ids);
            if (!purchasedIds.Contains(DefaultCharacterId))
                purchasedIds.Add(DefaultCharacterId);
            if (!purchasedIds.Contains(DefaultWeaponId))
                purchasedIds.Add(DefaultWeaponId);

            UpdateCashUI();
            InitializeItems();
            onComplete?.Invoke();
        });
    }
}
