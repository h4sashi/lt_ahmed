using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Run in the isolated fixture prepared by prepare_shop_debug_validation.py.
public static class ShopDebugValidation
{
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static int checks;
    static readonly List<GameObject> objects = new List<GameObject>();

    static void Check(bool valid, string message)
    {
        checks++;
        if (!valid) throw new Exception(message);
    }

    static GameObject Inactive(string name)
    {
        var item = new GameObject(name);
        item.SetActive(false);
        objects.Add(item);
        return item;
    }

    static CharacterSelector Selector(bool free)
    {
        var selector = Inactive("Shop fixture").AddComponent<CharacterSelector>();
        selector.characters = new[] {
            new Character { id = "debug_ahmed", name = "Ahmed", price = 0 },
            new Character { id = "debug_octane", name = "Octane", price = 800 },
            new Character { id = "debug_rook", name = "Rook", price = 1200 }
        };
        selector.nameText = Inactive("Name").AddComponent<TextMeshProUGUI>();
        selector.priceText = Inactive("Price").AddComponent<TextMeshProUGUI>();
        selector.aliasText = Inactive("Alias").AddComponent<TextMeshProUGUI>();
        selector.purchaseButton = Inactive("Purchase");
        selector.selectButton = Inactive("Select");
        selector.PresentationOwnsInput = true;
        Toggle(selector, free);
        return selector;
    }

    static void Toggle(CharacterSelector selector, bool free)
    {
        typeof(CharacterSelector).GetField("freeCharactersForTesting", Private).SetValue(selector, free);
        typeof(CharacterSelector).GetMethod("Update", Private).Invoke(selector, null);
    }

    public static void Run()
    {
        Exception error = null;
        try
        {
            PlayerPrefs.DeleteAll(); // This fixture has its own company/product preferences.
            var currency = Inactive("Currency").AddComponent<CurrencyManager>();
            typeof(CurrencyManager).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { currency });
            var selector = Selector(true);
            selector.PreviewCharacter(1);
            Check(selector.FreeCharactersForTesting && selector.IsPurchased(1), "Debug access works before initialization");
            Check(!selector.IsPurchased(-1) && !selector.IsPurchased(3), "Debug access still rejects invalid indices");
            Check(selector.priceText.text == "FREE" && selector.selectButton.activeSelf && !selector.purchaseButton.activeSelf,
                "Legacy shop shows free selection instead of a purchase");
            Check(selector.TryPurchaseCurrent() && currency.CurrentCurrency == 0, "Debug access requires no credits");
            selector.SaveSelectedCharacter();
            Check(PlayerPrefs.GetString("SelectedCharacterId") == "debug_octane" && PlayerPrefs.GetInt("SelectedCharacterIndex") == 1,
                "Debug selection persists for gameplay testing");
            Check(PlayerPrefs.GetInt("CharacterPurchased_debug_octane") == 0 && PlayerPrefs.GetInt("CharacterPurchased_debug_rook") == 0,
                "Initializing and equipping never persist debug ownership");
            int changed = 0;
            selector.Changed += () => changed++;
            Toggle(selector, false);
            Check(changed == 1 && !selector.IsPurchased(1) && selector.purchaseButton.activeSelf && !selector.selectButton.activeSelf && selector.priceText.text == "800",
                "Live toggle restores locks, prices, buttons, and refresh event while dossier owns input");
            Check(!selector.TryPurchaseCurrent() && currency.CurrentCurrency == 0, "Normal purchase still rejects insufficient credits");
            Toggle(selector, true);
            Check(changed == 2 && selector.IsPurchased(1) && selector.selectButton.activeSelf, "Live toggle restores free access");
            Toggle(selector, false);
            currency.AddCurrency(800);
            Check(selector.TryPurchaseCurrent() && currency.CurrentCurrency == 0 && PlayerPrefs.GetInt("CharacterPurchased_debug_octane") == 1,
                "Normal paid purchase still deducts credits and saves ownership");
            Check(selector.TryPurchaseCurrent() && currency.CurrentCurrency == 0, "Owned character cannot charge twice");
            Toggle(selector, true);
            selector.PreviewCharacter(2);
            Check(selector.TryPurchaseCurrent(), "Another locked character can be tested freely");
            Toggle(selector, false);
            Check(selector.IsPurchased(1) && !selector.IsPurchased(2), "Turning debug off preserves paid ownership only");
            var reopened = Selector(false);
            reopened.PreviewCharacter(2);
            Check(reopened.IsPurchased(1) && !reopened.IsPurchased(2), "Fresh selector retains purchases without inheriting debug unlocks");
            Check(reopened.characters[1].price == 800 && reopened.characters[2].price == 1200, "Authored prices remain intact");
        }
        catch (Exception e) { error = e; }
        finally
        {
            foreach (var item in objects) if (item != null) Object.DestroyImmediate(item);
            typeof(CurrencyManager).GetProperty("Instance").GetSetMethod(true).Invoke(null, new object[] { null });
            PlayerPrefs.DeleteAll();
        }
        string report = (error == null ? "PASS" : "FAIL") + $": {checks} shop debug checks\n" +
            "Validated free access before initialization, live Inspector refresh, zero-credit selection, persistent gameplay selection, " +
            "temporary ownership, paid purchases, duplicate purchase protection, restored locks, and selector recreation.\n" + error;
        File.WriteAllText("/private/tmp/lt-ahmed-shop-debug-result.txt", report);
        Debug.Log(report);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
