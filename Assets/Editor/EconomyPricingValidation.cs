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
        try { Validate(); File.WriteAllText("Library/EconomyPricingValidation.txt", "PASS: Unity catalogue, labels, free roster, website routing and stable weapon bindings.\n"); }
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
            if (GameShop.EditorOfflineTesting ? label != "FREE" : !label.Contains("NGN") || label.Contains("UNAVAILABLE")) throw new Exception("Missing takedown price: " + id);
            if ((GameShop.Product("takedown:" + id).priceKobo < 150000 || GameShop.Product("takedown:" + id).priceKobo > 250000)) throw new Exception("Takedown price exceeds the approved pack cap.");
        }
        foreach (string id in new[] { "scout_kit", "covert_pack", "operator_pack" })
        {
            long? price = GameShop.Product("bundle:" + id)?.priceKobo;
            if (!price.HasValue || price < 150000 || price > 250000) throw new Exception("Bundle cash price mismatch: " + id);
        }
        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab").GetComponent<WeaponActivator>();
        if (player.weapons.Length != 9 || player.weapons.Select(w => w.id).Distinct().Count() != 9) throw new Exception("Weapon mapping mismatch.");
        foreach (var weapon in player.weapons) if (GameShop.Product("weapon:" + weapon.id) == null) throw new Exception("Unknown weapon " + weapon.id);
        if (GameShop.ProductUrl("takedown:blade_work") != "https://store.sleepysailor.xyz/?sku=takedown%3Ablade_work") throw new Exception("Website link mismatch.");
        if (GameShop.ProductUrl("unknown") != null) throw new Exception("Unknown product link must fail closed.");
        if (!TakedownLoadout.Normalize(new[] {7, 1, 2, 3, 8}, id => true).SequenceEqual(new[] {0, 7, 1})) throw new Exception("Loadout must cap at three slots.");
        if (!TakedownLoadout.Normalize(new[] {8, 7, 7, 100}, id => id == 0 || id == 7).SequenceEqual(new[] {0, 7})) throw new Exception("Unowned and invalid moves must remain locked.");
        if (TakedownLoadout.Moves.Count(move => move.Pack == null) != 2) throw new Exception("Only stab and choke are free.");
        if (TakedownLoadout.Find(7).Pack != null) throw new Exception("Choke must never require a paid pack.");
        Debug.Log("PASS: Economy pricing validation.");
    }
}
