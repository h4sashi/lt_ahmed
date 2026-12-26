using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI.EditorTools
{
    /// <summary>Turns layout.json into one plain prefab per screen, with every element at its measured place.
    /// The prefabs hold no game logic: use them to restyle or replace the existing views.</summary>
    public static class ColdScreenBuilder
    {
        internal const string Root = "Assets/ColdStateUI";

        [Serializable] internal sealed class File_ { public Screen_[] screens = Array.Empty<Screen_>(); }
        [Serializable] internal sealed class Screen_ { public string id = "", still = ""; public Item[] items = Array.Empty<Item>(); }
        [Serializable] internal sealed class Item
        {
            public int parent = -1;
            public string kind = "", name = "", text = "", align = "", color = "", shape = "", fill = "", image = "", goes = "";
            public float x, y, w, h, size, alpha = 1, fillAlpha;
            public int weight;
            public bool italic;
        }

        [MenuItem("Tools/Cold State/Build Screens From Layout")]
        public static void Build()
        {
            var data = JsonUtility.FromJson<File_>(File.ReadAllText(Root + "/layout.json"));
            ImportSprites();
            Directory.CreateDirectory(Root + "/Prefabs");
            foreach (var screen in data.screens) BuildScreen(screen);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("Cold State: built " + data.screens.Length + " screens in " + Root + "/Prefabs");
        }

        internal static void ImportSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Images", Root + "/Stills" }))
            {
                var importer = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (importer == null || (importer.textureType == TextureImporterType.Default && !importer.mipmapEnabled && importer.npotScale == TextureImporterNPOTScale.None)) continue;
                importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None; importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport();
            }
        }

        static void BuildScreen(Screen_ screen)
        {
            var root = new GameObject(screen.id, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = ColdTheme.Reference; scaler.matchWidthOrHeight = 1;
                if (screen.still.Length > 0)
                {
                    var back = Child(root.transform, "Still background (replace with the live 3D view)");
                    back.anchorMin = Vector2.zero; back.anchorMax = Vector2.one; back.offsetMin = back.offsetMax = Vector2.zero;
                    var raw = back.gameObject.AddComponent<RawImage>();
                    raw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Stills/" + screen.still); raw.raycastTarget = false;
                }
                var frame = Child(root.transform, "Frame");
                frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(.5f, .5f); frame.sizeDelta = ColdTheme.Reference;
                var made = new RectTransform[screen.items.Length];
                for (int i = 0; i < screen.items.Length; i++)
                {
                    Item item = screen.items[i];
                    bool nested = item.parent >= 0 && item.parent < i;
                    Item owner = nested ? screen.items[item.parent] : null;
                    made[i] = Make(item, nested ? made[item.parent] : frame, owner);
                }
                PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + screen.id + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        internal static RectTransform Make(Item item, Transform parent, Item owner)
        {
            var rect = Child(parent, string.IsNullOrEmpty(item.name) ? item.kind : item.name);
            ColdTheme.Place(rect, item.x - (owner?.x ?? 0), item.y - (owner?.y ?? 0), item.w, item.h);
            switch (item.kind)
            {
                case "text":
                    var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
                    label.font = FontFor(item.weight, item.italic); label.text = item.text;
                    ColdTheme.Style(label, item.size, WithAlpha(item.color, item.alpha), item.italic,
                        item.align == "right" ? TextAlignmentOptions.MidlineRight : item.align == "center" ? TextAlignmentOptions.Midline : TextAlignmentOptions.MidlineLeft);
                    bool oneLine = item.h < item.size * 1.6f;
                    label.textWrappingMode = oneLine ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
                    label.overflowMode = TextOverflowModes.Overflow;
                    break;
                case "image":
                    var picture = rect.gameObject.AddComponent<RawImage>(); picture.raycastTarget = false;
                    picture.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Images/" + item.image);
                    if (picture.texture != null) picture.uvRect = Cover(picture.texture, item.w / item.h);
                    break;
                case "icon":
                    var icon = rect.gameObject.AddComponent<RawImage>(); icon.raycastTarget = false;
                    icon.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Images/" + item.image);
                    break;
                case "slider":
                    rect.gameObject.AddComponent<Slider>(); // Reuse the existing slider's track and handle.
                    break;
                default: // button and shape
                    var plate = rect.gameObject.AddComponent<ColdShape>();
                    plate.color = item.fill.Length > 0 ? WithAlpha(item.fill, item.fillAlpha) : Color.clear;
                    string[] parts = item.shape.Split(' ');
                    float amount = parts.Length > 1 && float.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float n) ? n : 0;
                    plate.Set(parts[0] == "slant" ? ColdShape.Kind.Slant : parts[0] == "cut" ? ColdShape.Kind.CutCorner : parts[0] == "circle" ? ColdShape.Kind.Circle : ColdShape.Kind.Box, amount);
                    plate.raycastTarget = item.kind == "button";
                    if (item.kind == "button") rect.gameObject.AddComponent<Button>().targetGraphic = plate;
                    break;
            }
            return rect;
        }

        internal static RectTransform Child(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); return rect;
        }

        static Color WithAlpha(string hex, float alpha) { Color color = ColdTheme.Hex(hex); color.a = alpha; return color; }

        // Fills the frame and crops the rest, slightly above centre so faces stay in view.
        static Rect Cover(Texture texture, float aspect)
        {
            float own = texture.width / (float)texture.height;
            if (own > aspect) { float w = aspect / own; return new Rect((1 - w) / 2, 0, w, 1); }
            float h = own / aspect; return new Rect(0, (1 - h) * .7f, 1, h);
        }

        internal static TMP_FontAsset FontFor(int weight, bool italic = false)
        {
            // The shared helper, so rebuilt screens use the same font assets as the rest of the game.
            return BarlowTypographyFonts.Get((weight >= 800 ? "ExtraBold" : weight >= 600 ? "Bold" : "Medium") + (italic && weight >= 600 ? "Italic" : ""));
        }
    }
}
