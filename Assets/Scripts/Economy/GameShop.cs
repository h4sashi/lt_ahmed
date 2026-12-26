using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using UnityEngine;

namespace SleepySailor.Economy
{
    /// <summary>Display catalogue and purchase routing, with temporary free access in the Editor.</summary>
    public static class GameShop
    {
        [Serializable] public sealed class Offer
        {
            public string sku, name, category, storeProductId;
            public long? priceKobo;
            public int? coinPrice;
            public bool testOnly, includedInBuild;
            public int coinGrant;
            public string[] itemGrants;
            public bool Included => priceKobo == null && coinPrice == 0;
        }
        [Serializable] sealed class Catalogue { public string version; public Offer[] products; }
        static Dictionary<string, Offer> offers;
        public static string Version { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { offers = null; Version = null; }
        static void Load()
        {
            if (offers != null) return;
            offers = new Dictionary<string, Offer>(StringComparer.Ordinal);
            var resource = Resources.Load<TextAsset>("EconomyCatalogue");
            if (resource == null) return;
            try
            {
                var data = JsonConvert.DeserializeObject<Catalogue>(resource.text);
                Version = data.version;
                foreach (var offer in data.products) offers.Add(offer.sku, offer);
            }
            catch (Exception) { offers.Clear(); Debug.LogError("The game shop catalogue could not be loaded."); }
        }
        public static Offer Product(string sku) { Load(); return sku != null && offers.TryGetValue(sku, out var offer) ? offer : null; }
        // Editor access is evaluated, never saved as a purchase or sent to the economy.
        // Player builds, including Development Builds, retain normal ownership rules.
        public static bool EditorOfflineTesting
        {
            get
            {
#if UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }
        public static bool IsEditorTestItem(string sku)
        {
            if (!EditorOfflineTesting) return false;
            string category = Product(sku)?.category;
            return category == "Characters" || category == "Takedowns" || category == "Bundles";
        }
        public static bool Included(string sku) => Product(sku)?.Included == true;
        public static bool Owns(string sku) => IsEditorTestItem(sku) || Included(sku) || (EconomyClient.Enabled && EconomyClient.Ensure().Owns(sku));
        public static bool CatalogueReady
        {
            get { Load(); return EconomyClient.Enabled && EconomyClient.Ensure().IsReady && EconomyClient.Ensure().State.CatalogueVersion == Version; }
        }
        public static string Price(string sku)
        {
            var p = Product(sku);
            if (p == null) return "PRICE PENDING";
            if (IsEditorTestItem(sku)) return "FREE";
            if (p.Included) return "FREE";
            if (p.priceKobo.HasValue)
            {
                string cash = "NGN " + (p.priceKobo.Value / 100m).ToString("N0", CultureInfo.InvariantCulture);
                if (p.includedInBuild) return cash + " (PLANNED)";
                return p.coinPrice > 0 ? cash + " OR " + p.coinPrice.Value.ToString("N0") + " COINS" : cash;
            }
            return p.coinPrice >= 0 ? p.coinPrice.Value.ToString("N0") + " COINS" : "PRICE PENDING";
        }
        /// <summary>The price in the redesigned shop's words, such as "₦2,000" or "300 coins".</summary>
        public static string Cost(string sku)
        {
            var p = Product(sku);
            if (p == null) return "";
            if (Owns(sku)) return "Owned";
            if (p.priceKobo.HasValue) return Naira(p.priceKobo.Value);
            return p.coinPrice > 0 ? p.coinPrice.Value.ToString("N0", CultureInfo.InvariantCulture) + " coins" : "";
        }
        public static string Naira(long kobo) => "\u20A6" + (kobo / 100m).ToString("N0", CultureInfo.InvariantCulture);
        [Serializable] sealed class WebSettings { public bool approvedMobileExternalLinks; }
        // Mobile store eligibility must be reviewed for the actual distribution and storefront.
        public static bool WebsiteLinksAllowed => Application.isEditor || !Application.isMobilePlatform ||
            JsonUtility.FromJson<WebSettings>(Resources.Load<TextAsset>("WebsitePurchaseSettings")?.text ?? "{}").approvedMobileExternalLinks;
        public static string ProductUrl(string sku) => Product(sku) == null ? null :
            "https://store.sleepysailor.xyz/?sku=" + Uri.EscapeDataString(sku);
        public static bool OpenWebsite(string sku)
        {
            if (!WebsiteLinksAllowed || ProductUrl(sku) == null) return false;
            Application.OpenURL(ProductUrl(sku));
            return true;
        }
        public static bool CanPurchase(string sku)
        {
            if (IsEditorTestItem(sku)) return false;
            var p = Product(sku);
            if (p == null || p.Included || p.includedInBuild || !CatalogueReady || Owns(sku)) return false;
            bool coins = p.coinPrice > 0 && CurrencyManager.Instance != null && CurrencyManager.Instance.CurrentCurrency >= p.coinPrice;
            return coins || (p.priceKobo.HasValue && WebsiteLinksAllowed);
        }
        /// <summary>The words on the shop's one main button.</summary>
        public static string ActionLabel(string sku)
        {
            var p = Product(sku);
            if (p == null) return "NOT SOLD YET";
            if (p.includedInBuild) return "ALREADY YOURS";
            if (Owns(sku)) return "OWNED";
            if (!CatalogueReady) return "SYNCING";
            if (p.coinPrice > 0 && CurrencyManager.Instance != null && CurrencyManager.Instance.CurrentCurrency >= p.coinPrice)
                return "BUY " + p.coinPrice.Value.ToString("N0", CultureInfo.InvariantCulture) + " COINS";
            return p.priceKobo.HasValue && WebsiteLinksAllowed ? "BUY " + Naira(p.priceKobo.Value) : "LOCKED";
        }
        /// <summary>One short line under the main button, or nothing.</summary>
        public static string Note(string sku)
        {
            if (IsEditorTestItem(sku)) return "Free while testing in the Editor.";
            var p = Product(sku);
            if (p == null) return "";
            if (p.includedInBuild) return "Already playable. Nothing to buy.";
            if (Owns(sku)) return Status(sku);
            if (!CatalogueReady) return "Sign in and stay online to see prices.";
            if (p.priceKobo.HasValue) return WebsiteLinksAllowed ? "You pay on our website, then come back here." : "Items you own appear when you sign in.";
            return "";
        }
        public static string Status(string sku)
        {
            if (IsEditorTestItem(sku)) return "Free for offline Editor testing.";
            if (Product(sku)?.includedInBuild == true) return "These animations are already playable in this build. No purchase is needed.";
            if (Owns(sku))
            {
                var owned = Product(sku);
                if (owned?.category == "Bundles" && owned.itemGrants != null)
                    foreach (string item in owned.itemGrants)
                        if (!Owns(item)) return "Earlier purchase: original contents only.";
                return "";
            }
            if (!CatalogueReady) return "Your account and the current catalogue must finish syncing before purchases are available.";
            var p = Product(sku);
            if (p?.priceKobo != null) return WebsiteLinksAllowed
                ? "Cash purchases are completed on the website. Return here to sync your items."
                : "This item is locked. Owned items sync when you sign in.";
            return "";
        }
        public static void Purchase(string sku, Action<bool, string> completed)
        {
            var p = Product(sku);
            if (Owns(sku)) { completed?.Invoke(true, ""); return; }
            if (!CanPurchase(sku)) { completed?.Invoke(false, Status(sku) is string status && status.Length > 0 ? status : "Not enough coins yet."); return; }
            if (p.coinPrice > 0 && CurrencyManager.Instance != null && CurrencyManager.Instance.CurrentCurrency >= p.coinPrice) { CurrencyManager.Instance.PurchaseItem(sku, p.coinPrice.Value, completed); return; }
            OpenWebsite(sku);
            // Opening a browser is not payment or delivery. Refresh on app resume verifies ownership.
            completed?.Invoke(false, "Finish paying on the website, then come back here.");
        }
    }
}
