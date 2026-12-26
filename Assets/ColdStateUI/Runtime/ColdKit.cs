using System;
using TMPro;
using UnityEngine;

namespace SleepySailor.ColdStateUI
{
    /// <summary>The fonts, icons and pictures the Cold State screens share. Built by Tools > Cold State.</summary>
    public sealed class ColdKit : ScriptableObject
    {
        public const string Resource = "ColdKit";
        [Serializable] public sealed class Picture { public string id; public Texture texture; }
        public TMP_FontAsset heavy, bold, medium, heavyItalic, boldItalic;
        public Texture back, left, right, chevron, tick, coin, coinStack, settings, mail, pause, hand;
        public Texture guards, takedown, stone;
        public Texture campfire, yard, lane, loading;
        public Picture[] weapons = Array.Empty<Picture>(), moves = Array.Empty<Picture>(), portraits = Array.Empty<Picture>(), silhouettes = Array.Empty<Picture>();
        static ColdKit loaded;
        public static ColdKit Get => loaded != null ? loaded : loaded = Resources.Load<ColdKit>(Resource);
        public Texture Weapon(string id) => Array.Find(weapons, item => item.id == id)?.texture;
        public Texture Move(int id) => Array.Find(moves, item => item.id == id.ToString())?.texture;
        /// <summary>The two-tone figure the takedown wheel shows.</summary>
        public Texture Silhouette(int id) => Array.Find(silhouettes, item => item.id == id.ToString())?.texture;
        /// <summary>The operative's picture in the pack's light, or the roster's own thumbnail.</summary>
        public static Texture Portrait(PlayableCharacterCatalog.Entry person) => person == null ? null : Portrait(person.id, person.portrait);
        public static Texture Portrait(string id, Texture fallback)
        {
            var made = Get != null ? Array.Find(Get.portraits, item => item.id == id)?.texture : null; return made != null ? made : fallback;
        }
        public TMP_FontAsset Font(int weight, bool italic = false) =>
            italic && weight >= 800 && heavyItalic != null ? heavyItalic : italic && weight >= 600 && boldItalic != null ? boldItalic : weight >= 800 ? heavy : weight >= 600 ? bold : medium;
    }
}
