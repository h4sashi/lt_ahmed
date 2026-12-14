using System;
using System.IO;
using System.Linq;
using SleepySailor.Economy;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class EconomyPricingValidation
{
    static EconomyPricingValidation() { EditorApplication.update += Tick; }
    static void Tick()
    {
        const string request = "Library/EconomyPricingValidation.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try { Validate(); File.WriteAllText("Library/EconomyPricingValidation.txt", "PASS: Unity catalogue, labels, free roster, native billing gate and stable weapon bindings.\n"); }
        catch (Exception error) { File.WriteAllText("Library/EconomyPricingValidation.txt", error.ToString()); Debug.LogException(error); }
    }
    [MenuItem("Tools/Lt. Ahmed/Economy/Validate Pricing")]
    public static void Validate()
    {
        foreach (string id in new[] { "ahmed", "dial", "yaaz" })
            if (!GameShop.Included("character:" + id) || GameShop.Price("character:" + id) != "FREE") throw new Exception("Free roster mismatch: " + id);
        foreach (string id in new[] { "lowtide", "rook", "switch", "kenji", "papyrus", "octane", "taji", "kairo" })
        {
            var offer = GameShop.Product("character:" + id);
            if (offer == null || offer.priceKobo <= 0 || offer.priceKobo > 30000 || offer.storeProductId == null) throw new Exception("Character cash price mismatch: " + id);
        }
        foreach (string id in new[] { "silent_approach", "close_quarters", "blade_work" })
        {
            string label = GameShop.Price("takedown:" + id);
            if (!label.Contains("NGN") || label.Contains("UNAVAILABLE")) throw new Exception("Missing takedown price: " + id);
            if (GameShop.CanPurchase("takedown:" + id)) throw new Exception("Already playable takedowns must not charge players.");
        }
        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab").GetComponent<WeaponActivator>();
        if (player.weapons.Length != 9 || player.weapons.Select(w => w.id).Distinct().Count() != 9) throw new Exception("Weapon mapping mismatch.");
        foreach (var weapon in player.weapons) if (GameShop.Product("weapon:" + weapon.id) == null) throw new Exception("Unknown weapon " + weapon.id);
        if (GameShop.NativePurchases == null && GameShop.CanPurchase("character:kairo")) throw new Exception("A missing native provider must fail closed.");
        Debug.Log("PASS: Economy pricing validation.");
    }
}
