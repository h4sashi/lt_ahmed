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
        public string characterId, takedownPackId;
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
        public bool IsOwned(int index) => Valid(index) && (GameShop.IsEditorTestItem("bundle:" + bundles[index].id) || (EconomyClient.Enabled ? EconomyClient.Ensure().Owns("bundle:" + bundles[index].id) : PlayerPrefs.GetInt(Key(bundles[index], TakedownShopCatalog.AccountScope), 0) == 1));
        public bool IsPending(int index) => Valid(index) && pending.Contains(Key(bundles[index], TakedownShopCatalog.AccountScope));
        public bool CanPurchase(int index) => Valid(index) && bundles[index].contentsConfigured && GameShop.CanPurchase("bundle:" + bundles[index].id);

        public void Purchase(int index, Action<bool, string> completed)
        {
            if (!Valid(index)) { completed?.Invoke(false, "Bundle unavailable."); return; }
            if (IsOwned(index)) { completed?.Invoke(true, "OWNED"); return; }
            if (!CanPurchase(index)) { completed?.Invoke(false, "This bundle is not available yet."); return; }
            var entry = bundles[index];
            string key = Key(entry, TakedownShopCatalog.AccountScope);
            if (pending.Contains(key)) { completed?.Invoke(false, "Purchase already processing."); return; }
            pending.Add(key);
            GameShop.Purchase("bundle:" + entry.id, (success, message) => {
                pending.Remove(key);
                completed?.Invoke(success, success ? "OWNED" : message);
            });
        }
    }
}
