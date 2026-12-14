using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using PlayFab;
using SixPathStudios.DailyRewards;
using SixPathStudios.TakedownsUI;
using SixPathStudios.BundlesUI;
using SleepySailor.Economy;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class EconomyClientValidation
{
    static readonly List<string> report = new List<string>();
    static void Check(bool value, string text) { if (!value) throw new Exception(text); report.Add("PASS: " + text); }
    static FieldInfo Field(string name) => typeof(EconomyClient).GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
    static object Call(EconomyClient client, string name, params object[] args) => typeof(EconomyClient).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(client, args);
    static DailyRewardsState State(string version, int balance, params string[] inventory) => new DailyRewardsState {
        Success = true, Balance = balance, Version = version, Inventory = inventory, DailyCoins = new[] { 20, 25, 30, 35, 40, 50, 100 },
        CurrentDay = 1, ClaimedCount = 0, CanClaim = true, ServerUtc = "2026-12-13T12:00:00Z", NextResetUtc = "2026-12-14T00:00:00Z"
    };
    public static void Run()
    {
        int exit = 0; string pendingPath = null;
        var objects = new List<Object>();
        try
        {
            Check(!EconomyClient.Enabled, "Missing settings leave the existing PlayFab economy selected");
            typeof(PlayFabSettings).GetField("_playFabShared", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, ScriptableObject.CreateInstance<PlayFabSharedSettings>());
            PlayFabSettings.TitleId = "FIXTURE"; PlayFabSettings.staticPlayer.PlayFabId = "ECONOMY-FIXTURE-ACCOUNT"; PlayFabSettings.staticPlayer.ClientSessionTicket = "fixture-ticket";
            var settings = ScriptableObject.CreateInstance<EconomySettings>(); objects.Add(settings); settings.useSupabaseEconomy = true;
            Field("settings").SetValue(null, settings);
            var go = new GameObject("Economy transport fixture"); objects.Add(go);
            var client = go.AddComponent<EconomyClient>(); client.enabled = false; Field("<Instance>k__BackingField").SetValue(null, client);
            Call(client, "Bind");
            Check(EconomyClient.Enabled && client.AccountId == "ECONOMY-FIXTURE-ACCOUNT", "Enabled adapter binds the immutable PlayFab account, independently of public username");
            Check(!client.Owns("character:kairo"), "Ownership is unavailable before server state arrives");
            Check((string)typeof(DailyRewardsService).GetMethod("CurrentAccount", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null) == client.AccountId,
                "API daily rewards use the PlayFab session account without requiring an entity token");
            var valid = State("3", 400, "character:ahmed"); Check(EconomyClient.Valid(valid), "A complete versioned server response is accepted");
            Check(!EconomyClient.Valid(State("invalid", 400)) && !EconomyClient.Valid(State("1", -1)), "Malformed versions and negative balances cannot become confirmed state");
            Call(client, "Finish", valid, null, true);
            Check(client.Owns("character:ahmed") && !client.Owns("character:kairo"), "Confirmed inventory alone authorizes ownership");
            Call(client, "Finish", State("2", 9999, "character:kairo"), null, true);
            Check(client.State.Balance == 400 && !client.Owns("character:kairo"), "An older wallet version cannot replace newer balance or ownership");
            client.Refresh();Call(client, "Finish", State("3", 400, "character:ahmed"), null, true);
            Check((double)Field("refreshAt").GetValue(client) <= Time.realtimeSinceStartupAsDouble, "A profile/resume refresh requested during a response is not lost");
            var selectorGo = new GameObject("Character ownership fixture"); objects.Add(selectorGo);var selector = selectorGo.AddComponent<CharacterSelector>();
            selector.characters = new[] { new Character { id = "ahmed", price = 0 }, new Character { id = "kairo", price = 2600 } };
            bool hadKey = PlayerPrefs.HasKey("CharacterPurchased_kairo"); int oldValue = PlayerPrefs.GetInt("CharacterPurchased_kairo", 0);
            PlayerPrefs.SetInt("CharacterPurchased_kairo", 1);
            Check(!selector.IsPurchased(1), "A device purchase flag cannot unlock a character under Supabase authority");
            var packs = ScriptableObject.CreateInstance<TakedownShopCatalog>(); objects.Add(packs);packs.packs = new[] { new TakedownShopPack { id = "silent_approach" } };
            var bundles = ScriptableObject.CreateInstance<BundleShopCatalog>(); objects.Add(bundles);bundles.bundles = new[] { new BundleShopEntry { id = "scout_kit" } };
            Check(!packs.IsOwned(0) && !bundles.IsOwned(0), "Takedown and bundle ownership also require confirmed inventory");
            Call(client, "Finish", State("4", 100, "character:ahmed", "character:kairo", "takedown:silent_approach", "bundle:scout_kit"), null, true);
            Check(selector.IsPurchased(1) && packs.IsOwned(0) && bundles.IsOwned(0), "One server state refresh exposes delivered characters, packs and bundles");
            PlayFabSettings.staticPlayer.PlayFabId = "DIFFERENT-PLAYER";
            Check(!client.Owns("character:kairo"), "A changed session cannot use the previous player's inventory");
            PlayFabSettings.staticPlayer.PlayFabId = client.AccountId;
            var type = typeof(EconomyClient).GetNestedType("Pending", BindingFlags.NonPublic); var pending = Activator.CreateInstance(type);
            type.GetField("account").SetValue(pending, client.AccountId);type.GetField("id").SetValue(pending, "durable-operation");type.GetField("kind").SetValue(pending, "spend");type.GetField("sku").SetValue(pending, "character:kairo");
            Field("pending").SetValue(client, pending);Call(client, "PersistPending");
            pendingPath = (string)typeof(EconomyClient).GetProperty("RequestPath", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(client);
            string saved = File.ReadAllText(pendingPath);Check(saved.Contains("durable-operation") && !saved.Contains("fixture-ticket"), "Pending commands are durable and contain no session credential");
            Call(client, "Bind");Check(Field("pending").GetValue(client) != null, "Relaunch/account binding reloads the same pending operation identity");
            File.WriteAllText(pendingPath, "invalid-json");Call(client, "Bind");
            Check((bool)Field("pendingCorrupt").GetValue(client) && File.Exists(pendingPath), "A corrupt pending receipt is retained for recovery and blocks new mutations");
            settings.useSupabaseEconomy = false;Check(selector.IsPurchased(1), "Disabling the adapter preserves the existing device ownership behavior");
            if (hadKey) PlayerPrefs.SetInt("CharacterPurchased_kairo", oldValue); else PlayerPrefs.DeleteKey("CharacterPurchased_kairo");
        }
        catch (Exception error) { report.Add("FAIL: " + error); Debug.LogException(error); exit = 1; }
        finally
        {
            if (pendingPath != null && File.Exists(pendingPath)) File.Delete(pendingPath);
            Field("settings").SetValue(null, null);Field("<Instance>k__BackingField").SetValue(null, null);
            foreach (var item in objects) Object.DestroyImmediate(item);
            File.WriteAllLines("/private/tmp/sleepy-economy-unity-validation.txt", report);
        }
        Debug.Log("ECONOMY UNITY VALIDATION: " + report.Count + " checks; exit=" + exit);EditorApplication.Exit(exit);
    }
}
