using System;
using SleepySailor.Economy;
using UnityEngine;

[CreateAssetMenu(menuName = "Lt Ahmed/Playable Character Catalog")]
public sealed class PlayableCharacterCatalog : ScriptableObject
{
    public const string ResourcePath = "PlayableCharacters";
    [Serializable]
    public sealed class Entry
    {
        public string id, displayName, alias;
        public int price;
        public GameObject model;
        public Texture2D portrait;
    }
    public Entry[] characters = Array.Empty<Entry>();

    public int SavedIndex
    {
        get
        {
            string id = PlayerPrefs.GetString("SelectedCharacterId", "");
            if (!string.IsNullOrEmpty(id))
                for (int i = 0; i < characters.Length; i++) if (characters[i].id == id) return !EconomyClient.Enabled || EconomyClient.Ensure().Owns("character:" + id) ? i : 0;
            int index = PlayerPrefs.GetInt("SelectedCharacterIndex", 0);
            if (EconomyClient.Enabled && index >= 0 && index < characters.Length && !EconomyClient.Ensure().Owns("character:" + characters[index].id)) return 0;
            return index >= 0 && index < characters.Length ? index : 0;
        }
    }
}
