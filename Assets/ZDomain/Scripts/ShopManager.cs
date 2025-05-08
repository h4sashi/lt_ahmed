using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class ShopItem
{
    public Button button;
    public string itemName;
    public int price;
    public TextMeshProUGUI statusText;
    [HideInInspector] public bool isPurchased;
    [HideInInspector] public bool isEquipped;
}

public class ShopManager : MonoBehaviour
{
    public int currentCash;
    private TextMeshProUGUI cashText;

    [Header("Character Items")]
    public ShopItem[] CharacterItems;

    [Header("Weapon Items")]
    public ShopItem[] WeaponItems;

    private TokenService tokenService;

    private Dictionary<Button, Color> characterBtnOriginalColors = new Dictionary<Button, Color>();
    private Dictionary<Button, Color> weaponBtnOriginalColors = new Dictionary<Button, Color>();

    void Start()
    {
        cashText = GameObject.Find("TokenText").GetComponent<TextMeshProUGUI>();
        UpdateCashUI();

        foreach (var item in CharacterItems)
            InitItem(item, OnCharacterItemClicked, characterBtnOriginalColors, "Character");

        foreach (var item in WeaponItems)
            InitItem(item, OnWeaponItemClicked, weaponBtnOriginalColors, "Weapon");

        // Equip the first character item by default
        if (CharacterItems.Length > 0)
        {
            var firstCharacter = CharacterItems[0];
            firstCharacter.price = 0; // Ensure it's free
            firstCharacter.isPurchased = true;
            OnCharacterItemClicked(firstCharacter);
        }

        // Equip the first weapon item by default
        if (WeaponItems.Length > 0)
        {
            var firstWeapon = WeaponItems[0];
            firstWeapon.price = 0; // Ensure it's free
            firstWeapon.isPurchased = true;
            OnWeaponItemClicked(firstWeapon);
        }
    }


    private void InitItem(ShopItem item, Action<ShopItem> onClickCallback, Dictionary<Button, Color> colorCache, string itemType)
    {
        if (item.button == null)
        {
            Debug.LogWarning($"{itemType} item '{item.itemName}' missing Button reference.");
            return;
        }

        var img = item.button.GetComponent<Image>();
        if (img != null)
            colorCache[item.button] = img.color;

        if (item.statusText != null)
            item.statusText.text = item.price + " ZT";
        else
            Debug.LogWarning($"{itemType} item '{item.itemName}' missing StatusText reference.");

        item.isPurchased = false;
        item.isEquipped = false;
        item.button.onClick.AddListener(() => onClickCallback(item));
    }

    private void UpdateCashUI()
    {
        if (cashText != null)
            cashText.text = currentCash + " ZT";
    }

    private void OnCharacterItemClicked(ShopItem selected)
    {
        if (!selected.isPurchased)
            Purchase(selected);

        Equip(selected, CharacterItems, characterBtnOriginalColors);
        Debug.Log($"Character {selected.itemName} equipped.");

        // Persist selection across scenes
        PlayerPrefs.SetString("SelectedCharacterName", selected.itemName);
        PlayerPrefs.SetInt("SelectedCharacterPrice", selected.price);
        PlayerPrefs.Save();
    }

    private void OnWeaponItemClicked(ShopItem selected)
    {
        if (!selected.isPurchased)
            Purchase(selected);

        Equip(selected, WeaponItems, weaponBtnOriginalColors);
        Debug.Log($"Weapon {selected.itemName} equipped.");

        PlayerPrefs.SetString("SelectedWeaponName", selected.itemName);
        PlayerPrefs.SetInt("SelectedWeaponPrice", selected.price);
        PlayerPrefs.Save();
    }

    private void Purchase(ShopItem item)
    {
        if (currentCash < item.price)
        {
            Debug.Log($"Not enough cash to buy {item.itemName}.");
            return;
        }

        currentCash -= item.price;
        item.isPurchased = true;
        UpdateCashUI();
        Debug.Log($"Purchased {item.itemName} for {item.price} ZT.");
    }

    private void Equip(ShopItem selected, ShopItem[] items, Dictionary<Button, Color> colorCache)
    {
        foreach (var item in items)
        {
            var img = item.button.GetComponent<Image>();
            if (img == null) continue;

            if (item == selected && item.isPurchased)
            {
                item.isEquipped = true;
                if (item.statusText != null) item.statusText.text = "Equipped";
                img.color = colorCache[item.button];
            }
            else
            {
                item.isEquipped = false;
                if (item.statusText != null)
                    item.statusText.text = item.isPurchased ? "Available" : item.price + " ZT";
                img.color = Color.black;
            }
        }
    }

    // Existing TokenService integration (leave untouched)
    public void GetBalance() { tokenService.GetBalance("dorcas", OnBalanceReceived); }
    public void TrySpend() { tokenService.Spend("dorcas", 2, OnSpendComplete); }
    void OnBalanceReceived(int balance) { Debug.Log("dorcas's Balance:" + balance); }
    void OnSpendComplete(bool success, int remaining)
    { if (success) Debug.Log($"Spend successful. Remaining tokens: {remaining}"); else Debug.Log("Spend failed."); }
}