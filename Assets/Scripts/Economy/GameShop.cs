using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using UnityEngine;

namespace SleepySailor.Economy
{
    /// <summary>Display catalogue and purchase routing. Paid ownership always comes from the authenticated economy.</summary>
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
        // Native adapters must validate receipts on the backend, then refresh EconomyClient before reporting delivery.
        // Never grant an entitlement from a local store success callback or redirect.
        public interface INativePurchases
        {
            bool IsAvailable(string productId);
            string LocalizedPrice(string productId);
            string CurrencyCode(string productId);
            decimal LocalizedAmount(string productId);
            void Purchase(string productId, Action<bool, string> completed);
            void Restore(Action<string> completed);
        }
        static Dictionary<string, Offer> offers;
        public static string Version { get; private set; }
        public static INativePurchases NativePurchases { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { offers = null; Version = null; NativePurchases = null; }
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
        public static bool Included(string sku) => Product(sku)?.Included == true;
        public static bool Owns(string sku) => Included(sku) || (EconomyClient.Enabled && EconomyClient.Ensure().Owns(sku));
        public static bool CatalogueReady
        {
            get { Load(); return EconomyClient.Enabled && EconomyClient.Ensure().IsReady && EconomyClient.Ensure().State.CatalogueVersion == Version; }
        }
        public static string Price(string sku)
        {
            var p = Product(sku);
            if (p == null) return "PRICE PENDING";
            if (p.Included) return "FREE";
            if (p.priceKobo.HasValue)
            {
                var local = NativePurchases?.LocalizedPrice(p.storeProductId);
                string cash = string.IsNullOrEmpty(local) ? "NGN " + (p.priceKobo.Value / 100m).ToString("N0", CultureInfo.InvariantCulture) : local;
                if (p.includedInBuild) return cash + " (PLANNED)";
                return p.coinPrice > 0 ? cash + " OR " + p.coinPrice.Value.ToString("N0") + " COINS" : cash;
            }
            return p.coinPrice >= 0 ? p.coinPrice.Value.ToString("N0") + " COINS" : "PRICE PENDING";
        }
        static bool NativeReady(Offer p)
        {
            if (p == null || !p.priceKobo.HasValue || NativePurchases?.IsAvailable(p.storeProductId) != true) return false;
            decimal amount = NativePurchases.LocalizedAmount(p.storeProductId);
            if (amount <= 0) return false;
            // The approved character cap applies to the Nigerian storefront. Other territories need their own approved cap.
            return p.category != "Characters" || (NativePurchases.CurrencyCode(p.storeProductId) == "NGN" && amount <= 300m);
        }
        public static bool CanPurchase(string sku)
        {
            var p = Product(sku);
            if (p == null || p.Included || p.includedInBuild || !CatalogueReady || Owns(sku)) return false;
            bool coins = p.coinPrice > 0 && CurrencyManager.Instance != null && CurrencyManager.Instance.CurrentCurrency >= p.coinPrice;
            return coins || NativeReady(p);
        }
        public static string ActionLabel(string sku)
        {
            var p = Product(sku);
            if (p == null) return "NOT AVAILABLE YET";
            if (p.includedInBuild) return "ALREADY PLAYABLE";
            if (Owns(sku)) return "OWNED";
            if (!CatalogueReady) return "SYNCING PRICES";
            if (p.coinPrice > 0 && CurrencyManager.Instance != null && CurrencyManager.Instance.CurrentCurrency >= p.coinPrice) return "UNLOCK / " + p.coinPrice + " COINS";
            if (p.coinPrice > 0 && !NativeReady(p)) return "NOT ENOUGH COINS";
            return CanPurchase(sku) ? "BUY / " + Price(sku) : "NOT AVAILABLE YET";
        }
        public static string Status(string sku)
        {
            if (Product(sku)?.includedInBuild == true) return "These animations are already playable in this build. No purchase is needed.";
            if (Owns(sku)) return "";
            if (!CatalogueReady) return "Your account and the current catalogue must finish syncing before purchases are available.";
            var p = Product(sku);
            if (p?.priceKobo != null && p.coinPrice == null && NativePurchases?.IsAvailable(p.storeProductId) != true)
                return "The price is shown above. In-app purchases are not enabled in this build yet.";
            return "";
        }
        public static void Purchase(string sku, Action<bool, string> completed)
        {
            var p = Product(sku);
            if (Owns(sku)) { completed?.Invoke(true, ""); return; }
            if (!CanPurchase(sku)) { completed?.Invoke(false, Status(sku) is string status && status.Length > 0 ? status : "Not enough coins or purchase unavailable."); return; }
            if (p.coinPrice > 0 && CurrencyManager.Instance != null && CurrencyManager.Instance.CurrentCurrency >= p.coinPrice) { CurrencyManager.Instance.PurchaseItem(sku, p.coinPrice.Value, completed); return; }
            NativePurchases.Purchase(p.storeProductId, (success, message) => {
                EconomyClient.Ensure()?.Refresh();
                // A native purchase callback never bypasses authoritative ownership.
                completed?.Invoke(success && Owns(sku), success && !Owns(sku) ? "Your purchase is being synchronized. Keep your store receipt." : message);
            });
        }
    }
}
