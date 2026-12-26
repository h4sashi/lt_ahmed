using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace SleepySailor.ColdStateUI.EditorTools
{
    /// <summary>Gathers the pack's icons and pictures into one asset the game can load.</summary>
    internal static class ColdKitBuilder
    {
        const string Folder = ColdScreenBuilder.Root + "/Resources", Path = Folder + "/" + ColdKit.Resource + ".asset";
        internal static ColdKit Ensure()
        {
            ColdPage.Prepare(); Directory.CreateDirectory(Folder);
            var kit = AssetDatabase.LoadAssetAtPath<ColdKit>(Path);
            if (kit == null) { kit = ScriptableObject.CreateInstance<ColdKit>(); AssetDatabase.CreateAsset(kit, Path); }
            kit.heavy = BarlowTypographyFonts.Get("ExtraBold"); kit.bold = BarlowTypographyFonts.Get("Bold"); kit.medium = BarlowTypographyFonts.Get("Medium");
            kit.heavyItalic = BarlowTypographyFonts.Get("ExtraBoldItalic"); kit.boldItalic = BarlowTypographyFonts.Get("BoldItalic");
            kit.mail = Image("icon-01"); kit.settings = Image("icon-02"); kit.back = Image("icon-03"); kit.left = Image("icon-04"); kit.right = Image("icon-05");
            kit.chevron = Image("icon-06"); kit.tick = Image("icon-07"); kit.hand = Image("icon-15"); kit.pause = Image("icon-16");
            kit.coin = Image("coins"); kit.coinStack = Image("main-menu-3");
            kit.guards = Image("hud-2"); kit.takedown = Image("hud-3"); kit.stone = Image("hud-4");
            kit.campfire = File.Exists(ColdScreenBuilder.Root + LiveCampfire) ? Load(LiveCampfire) : Still(2); kit.yard = Still(1); kit.lane = Still(3); kit.loading = Still(5);
            kit.weapons = Pictures(("swiss_army_nomad", "deploy-2"), ("stornguard_axe", "shop-weapons-1"), ("razorclaw_kukri", "shop-weapons-2"), ("blazeheart_knife", "shop-weapons-3"),
                ("celestial_dagger", "shop-weapons-4"), ("karambit_emberfang", "shop-weapons-5"), ("karambit_bloodthorn", "shop-weapons-6"), ("karambit_stormfang", "shop-weapons-7"));
            kit.moves = Pictures(("0", "deploy-2"), ("7", "deploy-3"), ("5", "deploy-4"), ("2", "deploy-takedowns-1"), ("3", "shop-bundles-3"), ("6", "shop-takedowns-1"),
                ("1", "shop-takedowns-2"), ("4", "shop-takedowns-2"), ("8", "shop-takedowns-2"));
            kit.silhouettes = Pictures(("0", "takedown-wheel-1"), ("7", "takedown-wheel-2"), ("5", "takedown-wheel-3"));
            string figures = ColdScreenBuilder.Root + "/Images/Moves"; // Drawn from the animations, in the pack's two tones.
            if (Directory.Exists(figures)) kit.silhouettes = kit.silhouettes.Concat(Directory.GetFiles(figures, "*.png").OrderBy(file => file).Select(file => System.IO.Path.GetFileNameWithoutExtension(file)).Select(id => new ColdKit.Picture { id = id, texture = Image("Moves/" + id) })).ToArray();
            string faces = ColdScreenBuilder.Root + "/Images/Portraits"; // Made by Tools/Cold State/3. Build 3D Scenes.
            if (Directory.Exists(faces)) kit.portraits = Directory.GetFiles(faces, "*.png").OrderBy(file => file).Select(file => System.IO.Path.GetFileNameWithoutExtension(file)).Select(id => new ColdKit.Picture { id = id, texture = Image("Portraits/" + id) }).ToArray();
            EditorUtility.SetDirty(kit); AssetDatabase.SaveAssetIfDirty(kit); return kit;
        }
        /// <summary>The live campfire as the menu draws it, so the still and the scene that fades in over it match. Saved by the campfire tour.</summary>
        internal const string LiveCampfire = "/Stills/campfire-live.jpg";
        static Texture Image(string name) => Load("/Images/" + name + ".png");
        static Texture Still(int number) => Load("/Stills/still-" + number.ToString("00") + ".jpg");
        static Texture Load(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(ColdScreenBuilder.Root + path) ?? throw new FileNotFoundException("Missing " + path);
        static ColdKit.Picture[] Pictures(params (string id, string file)[] list) => list.Select(item => new ColdKit.Picture { id = item.id, texture = Image(item.file) }).ToArray();
    }
}
