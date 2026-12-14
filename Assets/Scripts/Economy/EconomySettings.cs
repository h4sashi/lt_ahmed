using UnityEngine;

namespace SleepySailor.Economy
{
    [CreateAssetMenu(fileName = "EconomySettings", menuName = "Sleepy Sailor/Economy Settings")]
    public sealed class EconomySettings : ScriptableObject
    {
        public const string ResourcePath = "EconomySettings";
        [Tooltip("Enable only in a coordinated staging/cutover build. Missing settings preserve the existing PlayFab economy.")]
        public bool useSupabaseEconomy;
        public string apiBaseUrl;
        public string playFabTitleId;
    }
}
