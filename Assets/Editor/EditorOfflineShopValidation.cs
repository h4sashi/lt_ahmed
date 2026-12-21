using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using SleepySailor.Economy;
using SixPathStudios.BundlesUI;
using SixPathStudios.TakedownsUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class EditorOfflineShopValidation
{
    const string Request = "Library/EditorOfflineShopValidation.request";
    const string Output = "Library/EditorOfflineShopValidation.txt";
    static readonly StringBuilder report = new StringBuilder();
    static int checks;
    static EditorOfflineShopValidation() => EditorApplication.update += Tick;
    static void Tick()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating ||
            EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        Run();
    }
    static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
        report.AppendLine("PASS: " + message);
    }
    sealed class Preferences : IDisposable
    {
        readonly Dictionary<string, Action> restore = new Dictionary<string, Action>();
        readonly List<Func<bool>> unchanged = new List<Func<bool>>();
        public void String(string key)
        {
            if (restore.ContainsKey(key)) return;
            bool exists = PlayerPrefs.HasKey(key); string value = PlayerPrefs.GetString(key, "");
            restore[key] = () => { if (exists) PlayerPrefs.SetString(key, value); else PlayerPrefs.DeleteKey(key); };
        }
        public void Int(string key, bool readOnly = false)
        {
            if (restore.ContainsKey(key)) return;
            bool exists = PlayerPrefs.HasKey(key); int value = PlayerPrefs.GetInt(key, 0);
            restore[key] = () => { if (exists) PlayerPrefs.SetInt(key, value); else PlayerPrefs.DeleteKey(key); };
            if (readOnly) unchanged.Add(() => PlayerPrefs.HasKey(key) == exists && PlayerPrefs.GetInt(key, 0) == value);
        }
        public bool Unchanged => unchanged.All(test => test());
        public void Dispose() { foreach (var action in restore.Values) action(); PlayerPrefs.Save(); }
    }
    [MenuItem("Tools/Lt. Ahmed/Economy/Validate Offline Editor Access")]
    public static void Run()
    {
        report.Clear(); checks = 0;
        report.AppendLine(DateTime.UtcNow.ToString("O") + " | Unity " + Application.unityVersion);
        try
        {
            Check(GameShop.EditorOfflineTesting, "Free testing is enabled in the Editor");
            var clientBefore = EconomyClient.Instance;
            var walletBefore = CurrencyManager.Instance;
            int balanceBefore = walletBefore != null ? walletBefore.CurrentCurrency : 0;
            var roster = Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);
            var packs = Resources.Load<TakedownShopCatalog>("TakedownShopCatalog");
            var bundles = Resources.Load<BundleShopCatalog>("BundleShopCatalog");
            Check(roster != null && packs != null && bundles != null, "Real character, takedown and bundle catalogs resolve");
            var scene = EditorSceneManager.NewPreviewScene();
            using (var prefs = new Preferences())
            {
                try
                {
                    prefs.String("MissionEquipment.v1." + TakedownLoadout.Scope + ".character");
                    prefs.String("MissionEquipment.LegacyOwner"); prefs.String("SelectedCharacterId"); prefs.Int("SelectedCharacterIndex");
                    prefs.String("TakedownLoadout.v1." + TakedownLoadout.Scope);
                    prefs.String("TakedownLoadout.v1." + TakedownLoadout.Scope + ".primary");
                    prefs.Int("PlayerCurrency", true);
                    var root = new GameObject("Offline testing validator");
                    SceneManager.MoveGameObjectToScene(root, scene);
                    var selector = root.AddComponent<CharacterSelector>(); selector.enabled = false;
                    selector.catalog = roster;
                    selector.characters = roster.characters.Select(entry => new Character { id = entry.id }).ToArray();
                    // Isolate transaction tests from menu initialization, which migrates legacy purchases.
                    typeof(CharacterSelector).GetField("initialized", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(selector, true);
                    var activator = root.AddComponent<CharacterActivator>(); activator.enabled = false; activator.catalog = roster;
                    for (int i = 0; i < roster.characters.Length; i++)
                    {
                        string id = roster.characters[i].id;
                        prefs.Int("CharacterPurchased_" + id, true); prefs.Int("CharacterPurchased_" + i, true);
                        CheckItem("character:" + id);
                        Check(selector.IsPurchased(i) && EquipmentLoadout.SelectCharacter(id, i) && roster.SavedIndex == i,
                            "Offline menu selection and saved mission loadout: " + id);
                        typeof(CharacterSelector).GetField("currentIndex", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(selector, i);
                        bool callback = false;
                        selector.PurchaseCurrent((success, _) => callback = success);
                        Check(callback, "Character transaction completes without a wallet: " + id);
                        activator.ApplyCatalogCharacter(i);
                        Check(activator.ActiveCharacter == roster.characters[i] && activator.ActiveModel != null,
                            "Gameplay activates the selected character: " + id);
                    }
                    for (int i = 0; i < packs.packs.Length; i++)
                    {
                        string id = packs.packs[i].id;
                        prefs.Int("TakedownPackPurchased_" + TakedownShopCatalog.AccountScope + "_" + id, true);
                        CheckItem("takedown:" + id);
                        bool callback = false; packs.Purchase(i, (success, _) => callback = success);
                        Check(packs.IsOwned(i) && callback && !packs.IsPending(i), "Offline pack access: " + id);
                    }
                    foreach (var move in TakedownLoadout.Moves)
                    {
                        TakedownLoadout.Save(new[] { 0, move.Id }, move.Id);
                        var option = new PairedTakedown { animatorId = move.Id, enabled = false };
                        packs.ApplyOwnedMoves(new List<PairedTakedown> { option });
                        Check(TakedownLoadout.Owns(move.Id) && TakedownLoadout.IsEquipped(move.Id) &&
                            TakedownLoadout.Primary == move.Id && option.enabled, "Equippable gameplay takedown: " + move.Name);
                    }
                    for (int i = 0; i < bundles.bundles.Length; i++)
                    {
                        string id = bundles.bundles[i].id;
                        prefs.Int("BundlePurchased_" + TakedownShopCatalog.AccountScope + "_" + id, true);
                        CheckItem("bundle:" + id);
                        bool callback = false; bundles.Purchase(i, (success, _) => callback = success);
                        Check(bundles.IsOwned(i) && callback && !bundles.IsPending(i) && !bundles.CanPurchase(i) &&
                            GameShop.Product("bundle:" + id).itemGrants.All(GameShop.Owns), "Bundle and its items available offline: " + id);
                    }
                    Check(!selector.IsPurchased(-1) && !selector.IsPurchased(roster.characters.Length) &&
                        !packs.IsOwned(-1) && !bundles.IsOwned(bundles.bundles.Length), "Invalid catalog indices remain unavailable");
                    Check(!GameShop.IsEditorTestItem("character:missing") && !GameShop.IsEditorTestItem(null) &&
                        !GameShop.IsEditorTestItem("credits-100") && !GameShop.IsEditorTestItem("weapon:stornguard_axe"),
                        "Unknown products, coin packs and weapons receive no testing grant");
                    Check(GameShop.Product("character:kairo").priceKobo == 30000 &&
                        GameShop.Product("bundle:operator_pack").priceKobo == 250000 &&
                        GameShop.Price("weapon:stornguard_axe").Contains("NGN"), "Configured build prices remain intact");
                    Check(prefs.Unchanged && CurrencyManager.Instance == walletBefore &&
                        (walletBefore == null || walletBefore.CurrentCurrency == balanceBefore), "Purchases and balances are unchanged; no bonus coins persisted");
                    Check(EconomyClient.Instance == clientBefore, "Access checks and transactions do not create an economy client");
                    EconomyPricingValidation.Validate();
                    Check(true, "Existing economy pricing and loadout validation passes");
                }
                finally { EditorSceneManager.ClosePreviewScene(scene); }
            }
            report.AppendLine("PASS: " + checks + " checks. Original equipment preferences restored.");
            Debug.Log("Offline Editor shop validation passed: " + checks + " checks.");
        }
        catch (Exception error) { report.AppendLine("FAIL: " + error); Debug.LogException(error); }
        File.WriteAllText(Output, report.ToString());
    }
    static void CheckItem(string sku)
    {
        bool callback = false; GameShop.Purchase(sku, (success, _) => callback = success);
        Check(GameShop.IsEditorTestItem(sku) && GameShop.Owns(sku) && GameShop.Price(sku) == "FREE" &&
            GameShop.ActionLabel(sku) == "OWNED" && !GameShop.CanPurchase(sku) && callback,
            "Free offline access and transaction: " + sku);
    }
}
