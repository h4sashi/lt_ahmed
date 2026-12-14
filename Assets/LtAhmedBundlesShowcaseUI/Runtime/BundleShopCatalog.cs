using System;
using SleepySailor.Economy;
using System.Collections.Generic;
using SixPathStudios.TakedownsUI;
using UnityEngine;

namespace SixPathStudios.BundlesUI
{
    [Serializable]
    public sealed class BundleShopItem
    {
        public string title, category;
        public Sprite artwork;
    }

    [Serializable]
    public sealed class BundleShopEntry
    {
        public string id, title, tagline;
        [Tooltip("Negative means no configured coin price. Sample dollar prices are never charged.")]
        public int coinPrice = -1;
        [Tooltip("Requires a verified real-money store purchase. Currently unavailable.")]
        public bool requiresRealMoney;
        [Tooltip("Enable only after the displayed contents and reward bindings have been confirmed.")]
        public bool contentsConfigured;
        public string characterId;
        public string[] additionalCharacterIds = Array.Empty<string>();
        public GameObject[] additionalPreviewPrefabs = Array.Empty<GameObject>();
        [Tooltip("Bonus credited once with a successful bundle purchase.")]
        public int bonusCoins;
        public int[] weaponIndices = Array.Empty<int>();
        public Sprite thumbnail, heroArtwork;
        public GameObject previewPrefab;
        public BundleShopItem[] items = Array.Empty<BundleShopItem>();
    }

    [CreateAssetMenu(menuName = "Lt Ahmed/Bundle Shop Catalog")]
    public sealed class BundleShopCatalog : ScriptableObject
    {
        public int offerVersion;
        public PlayableCharacterCatalog characterCatalog;
        public BundleShopEntry[] bundles = Array.Empty<BundleShopEntry>();
        static readonly HashSet<string> pending = new HashSet<string>();
        bool Valid(int index) => bundles != null && index >= 0 && index < bundles.Length && bundles[index] != null && !string.IsNullOrEmpty(bundles[index].id);
        static string Key(BundleShopEntry entry, string scope) => "BundlePurchased_" + scope + "_" + entry.id;
        public bool IsOwned(int index) => Valid(index) && (EconomyClient.Enabled ? EconomyClient.Ensure().Owns("bundle:" + bundles[index].id) : PlayerPrefs.GetInt(Key(bundles[index], TakedownShopCatalog.AccountScope), 0) == 1);
        public bool IsPending(int index) => Valid(index) && pending.Contains(Key(bundles[index], TakedownShopCatalog.AccountScope));
        public bool CanPurchase(int index) => Valid(index) && !bundles[index].requiresRealMoney && bundles[index].coinPrice >= 0 && bundles[index].contentsConfigured && RewardsValid(bundles[index]);

        bool RewardsValid(BundleShopEntry entry)
        {
            if (entry.bonusCoins < 0 || (entry.bonusCoins > 0 && entry.bonusCoins >= entry.coinPrice)) return false;
            bool hasCharacter = !string.IsNullOrEmpty(entry.characterId);
            if (hasCharacter && (characterCatalog == null || characterCatalog.characters == null ||
                !Array.Exists(characterCatalog.characters, item => item != null && item.id == entry.characterId && item.model != null))) return false;
            if (entry.additionalCharacterIds != null)
                foreach (string id in entry.additionalCharacterIds)
                    if (string.IsNullOrEmpty(id) || characterCatalog == null || characterCatalog.characters == null ||
                        !Array.Exists(characterCatalog.characters, item => item != null && item.id == id && item.model != null)) return false;
            bool hasWeapons = entry.weaponIndices != null && entry.weaponIndices.Length > 0;
            if (hasWeapons)
            {
                var selector = UnityEngine.Object.FindFirstObjectByType<WeaponSelector>(FindObjectsInactive.Include);
                if (selector == null || selector.weapons == null) return false;
                foreach (int index in entry.weaponIndices)
                    if (index < 0 || index >= selector.weapons.Length || selector.weapons[index] == null || selector.weapons[index].weapon == null) return false;
            }
            return hasCharacter || hasWeapons || (entry.additionalCharacterIds != null && entry.additionalCharacterIds.Length > 0);
        }

        public void Purchase(int index, Action<bool, string> completed)
        {
            if (!Valid(index)) { completed?.Invoke(false, "Bundle unavailable."); return; }
            if (IsOwned(index)) { completed?.Invoke(true, "OWNED"); return; }
            if (!CanPurchase(index)) { completed?.Invoke(false, "This bundle is not available yet."); return; }
            var entry = bundles[index];
            string key = Key(entry, TakedownShopCatalog.AccountScope);
            if (pending.Contains(key)) { completed?.Invoke(false, "Purchase already processing."); return; }
            var wallet = CurrencyManager.Instance;
            if (wallet == null) { completed?.Invoke(false, "Wallet unavailable."); return; }
            // Require the full displayed price, then settle price and bonus together.
            // One wallet operation works for both guests and confirmed account spending.
            if (wallet.CurrentCurrency < entry.coinPrice) { completed?.Invoke(false, "Not enough coins."); return; }
            int settledPrice = entry.coinPrice - entry.bonusCoins;
            // Capture rewards before the asynchronous wallet operation or selection changes.
            var characters = new List<string>();
            if (!string.IsNullOrEmpty(entry.characterId)) characters.Add(entry.characterId);
            if (entry.additionalCharacterIds != null) characters.AddRange(entry.additionalCharacterIds);
            int[] weapons = entry.weaponIndices == null ? Array.Empty<int>() : (int[])entry.weaponIndices.Clone();
            pending.Add(key);
            wallet.PurchaseItem("bundle:" + entry.id, settledPrice, (success, message) => {
                pending.Remove(key);
                if (success && !EconomyClient.Enabled)
                {
                    foreach (string id in characters) PlayerPrefs.SetInt("CharacterPurchased_" + id, 1);
                    foreach (int weapon in weapons) if (weapon >= 0) PlayerPrefs.SetInt("WeaponPurchased_" + weapon, 1);
                    PlayerPrefs.SetInt(key, 1);
                    PlayerPrefs.Save();
                }
                completed?.Invoke(success, success ? "OWNED" : message);
            });
        }
    }
}
