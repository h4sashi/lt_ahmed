// In-memory platform bindings for exercising the production loadout policy outside Unity.
using System.Collections.Generic;
namespace UnityEngine
{
    public static class PlayerPrefs
    {
        static readonly Dictionary<string,string> values = new();
        public static string GetString(string key,string fallback) => values.GetValueOrDefault(key,fallback);
        public static void SetString(string key,string value) => values[key]=value;
        public static bool HasKey(string key) => values.ContainsKey(key);
        public static void SetInt(string key,int value) => values[key]=value.ToString();
        public static int GetInt(string key,int fallback) => int.TryParse(GetString(key,""),out int value)?value:fallback;
        public static void Save() { }
    }
}
namespace PlayFab
{
    public static class PlayFabClientAPI { public static bool IsClientLoggedIn() => PlayFabSettings.staticPlayer.PlayFabId != null; }
    public static class PlayFabSettings
    {
        public static readonly Profile staticPlayer = new();
        public sealed class Profile { public string PlayFabId; }
    }
}
namespace LtAhmed.Progression
{
    public static class CampaignSaveStore
    {
        public static string Hash(string value) => System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    }
}
namespace SleepySailor.Economy
{
    public static class GameShop
    {
        public static readonly HashSet<string> Entitlements = new();
        public sealed class Offer { public string category; public bool included; }
        public static readonly Dictionary<string,Offer> Products = new();
        public static Offer Product(string sku) => Products.GetValueOrDefault(sku);
        public static bool Owns(string sku) => Product(sku)?.included==true || Entitlements.Contains(PlayFab.PlayFabSettings.staticPlayer.PlayFabId+"/"+sku);
    }
}
public sealed class PairedTakedown { public int animatorId; public bool enabled; }
