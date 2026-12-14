using UnityEngine;

namespace SleepySailor.Economy
{
    /// <summary>Profile-scoped equipment preferences. Preferences never grant ownership.</summary>
    public static class EquipmentLoadout
    {
        public const string DefaultCharacter = "ahmed", DefaultWeapon = "swiss_army_nomad";
        static string Key(string category) => "MissionEquipment.v1." + TakedownLoadout.Scope + "." + category;
        public static bool CanEquip(string category, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var product = GameShop.Product(category + ":" + id);
            string expected = category == "character" ? "Characters" : category == "weapon" ? "Weapons" : null;
            return expected != null && product?.category == expected && GameShop.Owns(category + ":" + id);
        }
        static string Read(string category, string fallback, string legacy)
        {
            string key = Key(category);
            if (PlayerPrefs.HasKey(key))
            {
                string value = PlayerPrefs.GetString(key, fallback);
                return CanEquip(category, value) ? value : fallback;
            }
            // Import the old shared preferences for at most one profile, after validating ownership.
            const string ownerKey = "MissionEquipment.LegacyOwner";
            if (!PlayerPrefs.HasKey(ownerKey) && TakedownLoadout.Scope == "guest")
            {
                PlayerPrefs.SetString(key, fallback); PlayerPrefs.Save(); return fallback;
            }
            if (!PlayerPrefs.HasKey(ownerKey)) { PlayerPrefs.SetString(ownerKey, TakedownLoadout.Scope); PlayerPrefs.Save(); }
            string previous = PlayerPrefs.GetString(ownerKey, "") == TakedownLoadout.Scope ? PlayerPrefs.GetString(legacy, fallback) : fallback;
            PlayerPrefs.SetString(key, previous); PlayerPrefs.Save();
            return CanEquip(category, previous) ? previous : fallback;
        }
        public static string CharacterId => Read("character", DefaultCharacter, "SelectedCharacterId");
        public static string WeaponId => Read("weapon", DefaultWeapon, "SelectedWeaponId");
        public static bool SelectCharacter(string id, int index = -1)
        {
            if (!CanEquip("character", id)) return false;
            Write("character", id, "SelectedCharacterId", "SelectedCharacterIndex", index); PlayerPrefs.Save(); return true;
        }
        public static bool SelectWeapon(string id, int index = -1)
        {
            if (!CanEquip("weapon", id)) return false;
            Write("weapon", id, "SelectedWeaponId", "SelectedWeaponIndex", index); PlayerPrefs.Save(); return true;
        }
        public static bool Save(string character, string weapon, int characterIndex = -1, int weaponIndex = -1)
        {
            if (!CanEquip("character", character) || !CanEquip("weapon", weapon)) return false;
            Write("character", character, "SelectedCharacterId", "SelectedCharacterIndex", characterIndex);
            Write("weapon", weapon, "SelectedWeaponId", "SelectedWeaponIndex", weaponIndex);
            PlayerPrefs.Save(); return true;
        }
        static void Write(string category, string id, string legacyId, string legacyIndex, int index)
        {
            if (!PlayerPrefs.HasKey("MissionEquipment.LegacyOwner")) PlayerPrefs.SetString("MissionEquipment.LegacyOwner", TakedownLoadout.Scope);
            PlayerPrefs.SetString(Key(category), id);
            PlayerPrefs.SetString(legacyId, id);
            if (index >= 0) PlayerPrefs.SetInt(legacyIndex, index);
        }
    }
}
