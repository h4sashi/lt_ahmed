using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using SixPathStudios.DailyRewards;
using SixPathStudios.TakedownsUI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Isolated project/product preferences only; never run against the user's wallet.
public static class TakedownShopPurchaseValidation
{
    static int checks;
    static void Check(bool valid, string message) { checks++; if (!valid) throw new Exception(message); }
    public static void Run()
    {
        int exit = 0;
        try
        {
            PlayerPrefs.DeleteAll();
            var walletObject = new GameObject("Fixture wallet"); walletObject.SetActive(false);
            var wallet = walletObject.AddComponent<CurrencyManager>();
            typeof(CurrencyManager).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { wallet });
            wallet.SetAccountBalance(null, 1200);
            var catalog = ScriptableObject.CreateInstance<TakedownShopCatalog>();
            catalog.packs = new[] {
                new TakedownShopPack { id = "silent", coinPrice = 600, moves = new[] { new TakedownShopMove { animatorId = 2 }, new TakedownShopMove { animatorId = 5 } } },
                new TakedownShopPack { id = "unconfigured", coinPrice = -1 }
            };
            bool success = true;
            catalog.Purchase(1, (ok, message) => success = ok);
            Check(!success && wallet.CurrentCurrency == 1200 && !catalog.IsOwned(1), "Unconfigured price never spends or grants ownership");
            catalog.Purchase(0, (ok, message) => success = ok);
            Check(success && wallet.CurrentCurrency == 600 && catalog.IsOwned(0), "Coin purchase debits the existing wallet and saves ownership");
            catalog.Purchase(0, (ok, message) => success = ok);
            Check(success && wallet.CurrentCurrency == 600, "Repeated purchase never charges an owned pack");
            var options = new List<PairedTakedown> { new PairedTakedown { animatorId = 2, enabled = false }, new PairedTakedown { animatorId = 3, enabled = true }, new PairedTakedown { animatorId = 5, enabled = false }, new PairedTakedown { animatorId = 8, enabled = false } };
            catalog.ApplyOwnedMoves(options);
            Check(options[0].enabled && options[1].enabled && options[2].enabled && !options[3].enabled, "Ownership enables matching moves and preserves other mission settings");
            var reloaded = ScriptableObject.CreateInstance<TakedownShopCatalog>(); reloaded.packs = catalog.packs;
            Check(reloaded.IsOwned(0), "Ownership survives catalog recreation");
            var serviceObject = new GameObject("Account fixture"); serviceObject.SetActive(false);
            var service = serviceObject.AddComponent<DailyRewardsService>();
            typeof(DailyRewardsService).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { service });
            var account = typeof(DailyRewardsService).GetProperty("AccountId").GetSetMethod(true);
            account.Invoke(service, new object[] { "different-account" });
            Check(!catalog.IsOwned(0), "Guest ownership does not transfer to another account");
            wallet.SetAccountBalance("different-account", 100);
            catalog.Purchase(0, (ok, message) => success = ok);
            Check(!success && wallet.CurrentCurrency == 100 && !catalog.IsOwned(0), "Insufficient coins never unlock a pack");
            catalog.Purchase(-1, (ok, message) => success = ok); Check(!success, "Invalid pack index is rejected");
            account.Invoke(service, new object[] { null });
            Check(catalog.IsOwned(0), "Returning to guest restores that scope's ownership");
            File.WriteAllText("/private/tmp/lt-ahmed-takedown-shop-purchases.txt", "PASS: " + checks + " purchase and ownership checks.\n");
            Object.DestroyImmediate(serviceObject); Object.DestroyImmediate(walletObject);
        }
        catch (Exception error) { exit = 1; File.WriteAllText("/private/tmp/lt-ahmed-takedown-shop-purchases.txt", "FAIL: " + error); }
        EditorApplication.Exit(exit);
    }
}
