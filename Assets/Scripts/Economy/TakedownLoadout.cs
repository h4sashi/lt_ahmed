using System;
using System.Collections.Generic;
using System.Linq;
using PlayFab;
using UnityEngine;
using LtAhmed.Progression;

namespace SleepySailor.Economy
{
    /// <summary>Preferences select moves; authenticated inventory is the only paid ownership authority.</summary>
    public static class TakedownLoadout
    {
        public const int Capacity = 3;
        public sealed class Move
        {
            public readonly int Id;
            public readonly string Name, Pack;
            public Move(int id, string name, string pack = null) { Id = id; Name = name; Pack = pack; }
        }
        public static readonly Move[] Moves = {
            new Move(0, "DEFAULT STAB"), new Move(7, "SLEEPER CHOKE"),
            new Move(2, "HEAD STOMP", "silent_approach"), new Move(5, "NECK BREAK", "silent_approach"),
            new Move(3, "REVERSE DDT", "close_quarters"), new Move(6, "KARATE CHOP KO", "close_quarters"),
            new Move(1, "GRAB FLIP STAB", "blade_work"), new Move(4, "SPIN STAB", "blade_work"),
            new Move(8, "CLAVICLE STAB", "blade_work")
        };
        public static string Scope => PlayFabClientAPI.IsClientLoggedIn() && !string.IsNullOrEmpty(PlayFabSettings.staticPlayer.PlayFabId)
            ? CampaignSaveStore.Hash(PlayFabSettings.staticPlayer.PlayFabId) : "guest";
        static string Key => "TakedownLoadout.v1." + Scope;
        public static Move Find(int id) => Array.Find(Moves, move => move.Id == id);
        public static bool Owns(int id) => Find(id) is Move move && (move.Pack == null || GameShop.Owns("takedown:" + move.Pack));
        // Pure normalization is also used by validation. Slot one always preserves the original stab.
        public static int[] Normalize(IEnumerable<int> requested, Func<int, bool> owns)
        {
            var result = new List<int> { 0 };
            foreach (int id in requested ?? Array.Empty<int>())
                if (result.Count < Capacity && Find(id) != null && owns(id) && !result.Contains(id)) result.Add(id);
            return result.ToArray();
        }
        public static int[] Equipped
        {
            get
            {
                string value = PlayerPrefs.GetString(Key, "0,7");
                return Normalize(value.Split(',').Select(part => int.TryParse(part, out int id) ? id : -1), Owns);
            }
        }
        public static int Primary => int.TryParse(PlayerPrefs.GetString(Key + ".primary", "0"), out int id) && Equipped.Contains(id) ? id : 0;
        public static void Save(IEnumerable<int> requested, int primary)
        {
            var selected = Normalize(requested, Owns);
            PlayerPrefs.SetString(Key, string.Join(",", selected));
            PlayerPrefs.SetString(Key + ".primary", (selected.Contains(primary) ? primary : 0).ToString());
            PlayerPrefs.Save();
        }
        public static bool IsEquipped(int id) => Owns(id) && Equipped.Contains(id);
        public static void Apply(List<PairedTakedown> options)
        {
            if (options == null) return;
            var selected = Equipped;
            foreach (var option in options)
                if (option != null) option.enabled = Owns(option.animatorId) && selected.Contains(option.animatorId);
        }
    }
}
