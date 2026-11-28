using System;
using System.IO;
using System.Reflection;
using SixPathStudios.BundlesUI;
using SixPathStudios.DailyRewards;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class BundleShopPurchaseValidation
{
    static int checks;
    static readonly System.Text.StringBuilder report = new System.Text.StringBuilder();
    static void Check(bool valid, string message) { if (!valid) throw new Exception(message); checks++; report.AppendLine("PASS: " + message); }
    public static void Run()
    {
        int exit = 0;
        try
        {
            PlayerPrefs.DeleteAll();
            var walletObject = new GameObject("Isolated wallet"); walletObject.SetActive(false);
            var wallet = walletObject.AddComponent<CurrencyManager>();
            typeof(CurrencyManager).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { wallet });
            wallet.SetAccountBalance(null, 1200);
            var model = new GameObject("Fixture character"); model.SetActive(false);
            var characters = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
            characters.characters = new[] { new PlayableCharacterCatalog.Entry { id = "fixture", model = model, price = 800 }, new PlayableCharacterCatalog.Entry { id = "second", model = model, price = 1200 } };
            var catalog = ScriptableObject.CreateInstance<BundleShopCatalog>(); catalog.characterCatalog = characters;
            catalog.bundles = new[] {
                new BundleShopEntry { id = "scout_kit", coinPrice = 800, bonusCoins = 100, characterId = "fixture", contentsConfigured = true },
                new BundleShopEntry { id = "no_price", coinPrice = -1, characterId = "fixture", contentsConfigured = true },
                new BundleShopEntry { id = "no_contents", coinPrice = 800 },
                new BundleShopEntry { id = "bad_character", coinPrice = 800, characterId = "missing", contentsConfigured = true },
                new BundleShopEntry { id = "bonus", coinPrice = 800, characterId = "fixture", contentsConfigured = true, bonusCoins = -1 },
                new BundleShopEntry { id = "bad_weapon", coinPrice = 800, weaponIndices = new[] { 999 }, contentsConfigured = true },
                new BundleShopEntry { id = "excess_bonus", coinPrice = 800, bonusCoins = 801, characterId = "fixture", contentsConfigured = true },
                new BundleShopEntry { id = "free_bonus", coinPrice = 800, bonusCoins = 800, characterId = "fixture", contentsConfigured = true }
            };
            bool success = true;
            for (int i = 1; i < catalog.bundles.Length; i++)
            {
                catalog.Purchase(i, (ok, message) => success = ok);
                Check(!success && wallet.CurrentCurrency == 1200 && !catalog.IsOwned(i), "Unconfigured/invalid offer never spends or grants: " + i);
            }
            catalog.Purchase(-1, (ok, message) => success = ok); Check(!success, "Invalid index rejected");
            catalog.Purchase(0, (ok, message) => success = ok);
            Check(success && wallet.CurrentCurrency == 500 && catalog.IsOwned(0), "Scout settles 800 coins less its 100 bonus and records ownership");
            Check(PlayerPrefs.GetInt("CharacterPurchased_fixture") == 1, "Successful bundle grants the existing character entitlement");
            catalog.Purchase(0, (ok, message) => success = ok);
            Check(success && wallet.CurrentCurrency == 500, "Repeated purchase cannot charge or grant the coin bonus twice");
            var selectorObject = new GameObject("Disabled character selector"); selectorObject.SetActive(false);
            var selector = selectorObject.AddComponent<CharacterSelector>(); selector.catalog = characters;
            selector.characters = new[] { new Character { id = "fixture", price = 800 } };
            typeof(CharacterSelector).GetField("purchasedCharacters", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(selector, new[] { false });
            typeof(CharacterSelector).GetMethod("SavePurchasedCharacters", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(selector, null);
            Check(selector.IsPurchased(0) && PlayerPrefs.GetInt("CharacterPurchased_fixture") == 1, "A stale selector cache cannot erase a bundle character grant");
            var weaponsObject = new GameObject("Disabled weapon selector"); weaponsObject.SetActive(false);
            var weapons = weaponsObject.AddComponent<WeaponSelector>();
            weapons.weapons = new[] { new WeaponDetails { weapon = model }, new WeaponDetails { weapon = model } };
            catalog.bundles[5].weaponIndices = new[] { 1 }; catalog.bundles[5].coinPrice = 100;
            catalog.Purchase(5, (ok, message) => success = ok);
            Check(success && wallet.CurrentCurrency == 400 && PlayerPrefs.GetInt("WeaponPurchased_1") == 1, "A configured weapon reward uses the existing entitlement key");
            typeof(WeaponSelector).GetField("purchasedWeapons", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(weapons, new[] { true, false });
            typeof(WeaponSelector).GetMethod("SavePurchasedWeapons", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(weapons, null);
            Check(PlayerPrefs.GetInt("WeaponPurchased_1") == 1, "A stale weapon selector cache cannot erase a bundle weapon grant");
            var premium = ScriptableObject.CreateInstance<BundleShopCatalog>(); premium.characterCatalog = characters;
            premium.bundles = new[] {
                new BundleShopEntry { id = "covert_pack", requiresRealMoney = true, coinPrice = -1, bonusCoins = 500, characterId = "fixture", additionalCharacterIds = new[] { "second" }, contentsConfigured = true },
                new BundleShopEntry { id = "operator_pack", requiresRealMoney = true, coinPrice = -1, bonusCoins = 1000, characterId = "fixture", additionalCharacterIds = new[] { "second" }, contentsConfigured = true }
            };
            wallet.SetAccountBalance(null, 10000);
            PlayerPrefs.DeleteKey("CharacterPurchased_fixture"); PlayerPrefs.DeleteKey("CharacterPurchased_second");
            for (int i = 0; i < premium.bundles.Length; i++)
            {
                premium.Purchase(i, (ok, message) => success = ok);
                Check(!success && !premium.CanPurchase(i) && wallet.CurrentCurrency == 10000 && !premium.IsOwned(i), "Real-money offer cannot spend the coin wallet: " + i);
                Check(PlayerPrefs.GetInt("CharacterPurchased_fixture", 0) == 0 && PlayerPrefs.GetInt("CharacterPurchased_second", 0) == 0, "Unavailable premium offer grants neither character nor bonus: " + i);
                premium.bundles[i].coinPrice = 2800;
                premium.Purchase(i, (ok, message) => success = ok);
                Check(!success && wallet.CurrentCurrency == 10000, "Real-money flag blocks coin purchases even if a coin price is accidentally assigned: " + i);
            }
            premium.bundles[0].requiresRealMoney = false; premium.bundles[0].coinPrice = -1;
            premium.Purchase(0, (ok, message) => success = ok);
            Check(!success && wallet.CurrentCurrency == 10000, "Missing premium coin price still prevents purchasing if the payment flag is cleared");
            Check(premium.bundles[0].bonusCoins == 500 && premium.bundles[1].bonusCoins == 1000, "Premium package benefits retain 500 and 1,000 bonus coins");
            wallet.SetAccountBalance(null, 300);
            Check(PlayerPrefs.GetInt("PlayerCurrency") == 400, "Settled guest balance persists including the Scout bonus");
            var reloaded = ScriptableObject.CreateInstance<BundleShopCatalog>(); reloaded.bundles = catalog.bundles;
            Check(reloaded.IsOwned(0), "Bundle ownership survives catalog recreation");
            var serviceObject = new GameObject("Isolated account"); serviceObject.SetActive(false);
            var service = serviceObject.AddComponent<DailyRewardsService>();
            typeof(DailyRewardsService).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { service });
            var account = typeof(DailyRewardsService).GetProperty("AccountId").GetSetMethod(true);
            account.Invoke(service, new object[] { "different-account" });
            Check(!catalog.IsOwned(0), "Bundle ownership is scoped to the purchasing account");
            PlayerPrefs.DeleteKey("CharacterPurchased_fixture");
            wallet.SetAccountBalance(null, 750);
            catalog.Purchase(0, (ok, message) => success = ok);
            Check(!success && wallet.CurrentCurrency == 750 && !catalog.IsOwned(0), "Scout requires the full 800-coin price before its bonus");
            wallet.SetAccountBalance(null, 300);
            catalog.Purchase(0, (ok, message) => success = ok);
            Check(!success && wallet.CurrentCurrency == 300 && !catalog.IsOwned(0) && PlayerPrefs.GetInt("CharacterPurchased_fixture", 0) == 0, "Insufficient balance grants neither bundle nor character");
            account.Invoke(service, new object[] { null });
            Check(catalog.IsOwned(0), "Returning to guest restores guest bundle ownership");
            Object.DestroyImmediate(serviceObject);
            Object.DestroyImmediate(selectorObject); Object.DestroyImmediate(weaponsObject);
            Object.DestroyImmediate(walletObject); Object.DestroyImmediate(model);
            report.AppendLine("COMPLETE: " + checks + " bundle purchase checks passed with isolated preferences.");
        }
        catch (Exception error) { exit = 1; report.AppendLine("FAIL: " + error); }
        File.WriteAllText("/private/tmp/lt-ahmed-bundle-shop-purchases.txt", report.ToString());
        EditorApplication.Exit(exit);
    }
}
