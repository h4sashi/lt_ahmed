using System;
using SleepySailor.Economy;
using System.Collections.Generic;
using SixPathStudios.DailyRewards;
using UnityEngine;

namespace SixPathStudios.TakedownsUI
{
    [Serializable]
    public sealed class TakedownShopMove
    {
        public int animatorId;
        public string title, attackerState, victimState;
        public Sprite thumbnail;
        public AnimationClip attackerClip, victimClip;
    }

    [Serializable]
    public sealed class TakedownShopPack
    {
        public string id, title;
        [Tooltip("Negative means this pack has no configured coin price.")]
        public int coinPrice = -1;
        public TakedownShopMove[] moves;
    }

    public sealed class TakedownShopCatalog : ScriptableObject
    {
        public TakedownShopPack[] packs;
        static readonly HashSet<string> pending = new HashSet<string>();
        public static string AccountScope => DailyRewardsService.Instance != null &&
            !string.IsNullOrEmpty(DailyRewardsService.Instance.AccountId) ? DailyRewardsService.Instance.AccountId : "guest";
        static string Key(TakedownShopPack pack, string scope) => "TakedownPackPurchased_" + scope + "_" + pack.id;
        public bool IsOwned(int index) => Valid(index) && (EconomyClient.Enabled ? EconomyClient.Ensure().Owns("takedown:" + packs[index].id) : PlayerPrefs.GetInt(Key(packs[index], AccountScope), 0) == 1);
        public bool IsPending(int index) => Valid(index) && pending.Contains(Key(packs[index], AccountScope));
        bool Valid(int index) => packs != null && index >= 0 && index < packs.Length && packs[index] != null;

        public void Purchase(int index, Action<bool, string> completed)
        {
            if (!Valid(index)) { completed?.Invoke(false, "Pack unavailable."); return; }
            var pack = packs[index];
            if (IsOwned(index)) { completed?.Invoke(true, "OWNED"); return; }
            if (pack.coinPrice < 0) { completed?.Invoke(false, "PRICE UNAVAILABLE"); return; }
            string key = Key(pack, AccountScope);
            if (pending.Contains(key)) return;
            if (CurrencyManager.Instance == null) { completed?.Invoke(false, "WALLET UNAVAILABLE"); return; }
            pending.Add(key);
            CurrencyManager.Instance.PurchaseItem("takedown:" + pack.id, pack.coinPrice, (success, message) => {
                pending.Remove(key);
                // Finish the captured account's purchase even if its view has closed.
                if (success && !EconomyClient.Enabled) { PlayerPrefs.SetInt(key, 1); PlayerPrefs.Save(); }
                completed?.Invoke(success, success ? "OWNED" : message);
            });
        }

        // Preserve each mission's authored availability; purchases add the matching existing pairs.
        public void ApplyOwnedMoves(List<PairedTakedown> options)
        {
            if (options == null || packs == null) return;
            for (int i = 0; i < packs.Length; i++)
                if (IsOwned(i) && packs[i].moves != null)
                    foreach (var move in packs[i].moves)
                        foreach (var option in options)
                            if (option != null && option.animatorId == move.animatorId) option.enabled = true;
        }
    }
}
