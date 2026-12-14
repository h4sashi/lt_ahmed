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
            string id = EquipmentLoadout.CharacterId;
            for (int i = 0; i < characters.Length; i++) if (characters[i].id == id) return i;
            return 0;
        }
    }
}
