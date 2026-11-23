using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.ControlsUI.Editor
{
    public static class ControlsSettingsBuilder
    {
        private const string Root = "Assets/LtAhmedControlsUI";
        private const string Output = Root + "/Generated";
        private static readonly Color Ink = new Color32(17, 17, 15, 255);
        private static readonly Color Paper = new Color32(244, 242, 235, 255);
        private static readonly Color Yellow = new Color32(255, 211, 0, 255);
        private static TMP_FontAsset bold, italic, regular;
        [Serializable] private sealed class AssetList { public AssetEntry[] assets; }
        [Serializable] private sealed class AssetEntry { public string name; public string file; public int[] border; }

        // Reuse the pause settings shell, fonts and safe area for the embedded page.
        public static ControlsSettingsView BuildContent(Transform parent, TMP_FontAsset boldFont,
            TMP_FontAsset italicFont, TMP_FontAsset regularFont)
        {
            Directory.CreateDirectory(Output);
            ConfigureSprites();
            BuildAtlas();
            bold = boldFont; italic = italicFont; regular = regularFont;
            RectTransform content = Rect("Movement Choices", parent, 0, 0, 1672, 941);
            var view = content.gameObject.AddComponent<ControlsSettingsView>();
            view.visibility = content.gameObject.GetComponent<CanvasGroup>();
            PopulateMovement(content, view);
            return view;
        }

        private static void PopulateMovement(RectTransform design, ControlsSettingsView view)
        {
            Label(design,"Movement Type","MOVEMENT TYPE",557,310,600,54,40,bold,Paper,FontStyles.Italic);
            view.selectedSkin=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Sprites/card_selected.png");
            view.unselectedSkin=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Sprites/card_default.png");
            view.checkedIcon=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Sprites/radio_checked.png");
            view.emptyIcon=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/Sprites/radio_empty.png");
            var click=MovementCard(design,"Click to Move","CLICK TO MOVE","Tap a destination to move.","preview_click_to_move",548,366,0,false,view.SelectClickToMove);
            var joystick=MovementCard(design,"Joystick","JOYSTICK","Drag the joystick to move.","preview_joystick",1085,366,1,true,view.SelectJoystick);
            view.choices=new[]{click,joystick};
            view.resetButton=UtilityButton(design,"Reset Controls","RESET CONTROLS","icon_reset",541,782,432,76,view.ResetControls);
            Label(design,"Auto Apply Hint","Changes apply automatically",1272,805,328,40,25,italic,Paper);
        }

        public static void LinkNavigation(ControlsSettingsView view, Button back, Button audio, Button controls, Button graphics)
        {
            view.backButton = back;
            Button click = view.choices[0].button, joystick = view.choices[1].button, reset = view.resetButton;
            Link(click,back,reset,controls,joystick);
            Link(joystick,back,reset,click,null);
            Link(reset,click,back,graphics,joystick);
        }

        [MenuItem("Tools/Lt. Ahmed/Controls UI/Build Prefab and Atlas")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Exit Play Mode before building the settings UI."); return; }
            if (Shader.Find("TextMeshPro/Distance Field") == null)
            {
                EditorUtility.DisplayDialog("TextMeshPro resources required", "Import TMP Essential Resources from Window > TextMeshPro, then run this command again.", "OK");
                return;
            }
            if (!Directory.Exists(Root + "/Sprites")) throw new DirectoryNotFoundException("Keep the imported folder at " + Root);
            Directory.CreateDirectory(Output); AssetDatabase.Refresh();
            ConfigureSprites();
            bold = GetFont("OpenSans-CondBold"); italic = GetFont("OpenSans-CondLightItalic"); regular = GetFont("OpenSans-Regular");
            BuildAtlas();
            GameObject root = new GameObject("LtAhmed Settings Controls", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(ControlsSettingsView));
            try
            {
                Canvas canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 110;
                CanvasScaler scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1672, 941); scaler.matchWidthOrHeight = 0.5f; scaler.referencePixelsPerUnit = 100;
                ControlsSettingsView view = root.GetComponent<ControlsSettingsView>();
                view.visibility = root.GetComponent<CanvasGroup>(); view.startVisible = false;
                FullImage("Screen Dimmer", root.transform, new Color(0,0,0,0.60f)).raycastTarget = true;
                RectTransform safe = new GameObject("Safe Area", typeof(RectTransform), typeof(ControlsSafeArea)).GetComponent<RectTransform>();
                safe.SetParent(root.transform, false); Stretch(safe);
                RectTransform design = Rect("Design 1672x941", safe, 0, 0, 1672, 941);
                design.anchorMin = design.anchorMax = design.pivot = new Vector2(0.5f, 0.5f); design.anchoredPosition = Vector2.zero;
                safe.GetComponent<ControlsSafeArea>().designRoot = design;

                Picture(design, "Settings Panel", "panel_settings", 41,186,1589,689,new Color(1,1,1,0.95f),true);
                Picture(design, "Navigation Divider", "divider", 514,199,4,662,new Color32(100,93,85,255));
                view.backButton = UtilityButton(design,"Back to Pause Menu","PAUSE MENU","icon_back",47,56,351,76,view.RequestBack);
                Label(design,"Heading","SETTINGS",428,45,650,85,76,bold,Paper,FontStyles.Italic);
                Picture(design,"Heading Underline","accent_underline",427,133,290,14,Yellow,true);
                Button audio = TabButton(design,"Audio","AUDIO","icon_audio",52,243,false,view.RequestAudio);
                Button controls = TabButton(design,"Controls","CONTROLS","icon_controls",52,375,true,null);
                Button graphics = TabButton(design,"Graphics","GRAPHICS","icon_graphics",52,505,false,view.RequestGraphics);
                Label(design,"Controls Heading","CONTROLS",556,216,500,72,64,bold,Paper,FontStyles.Italic);
                Picture(design,"Controls Underline","accent_underline",554,285,260,14,Yellow,true);
                PopulateMovement(design,view);
                Button click = view.choices[0].button, reset = view.resetButton;
                Link(view.backButton,null,audio,null,click);
                Link(audio,view.backButton,controls,null,click);
                Link(controls,audio,graphics,null,click);
                Link(graphics,controls,reset,null,click);
                LinkNavigation(view,view.backButton,audio,controls,graphics);

                string path = AssetDatabase.GenerateUniqueAssetPath(Output + "/LtAhmedSettingsControls.prefab");
                PrefabUtility.SaveAsPrefabAsset(root,path); AssetDatabase.SaveAssets();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Debug.Log("Controls settings prefab created at " + path + ". Use your scene's EventSystem. Connect movementChanged and navigation events to your game.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void Link(Selectable item, Selectable up, Selectable down, Selectable left, Selectable right)
        {
            item.navigation = new Navigation { mode=Navigation.Mode.Explicit, selectOnUp=up, selectOnDown=down, selectOnLeft=left, selectOnRight=right };
        }

        private static Button TabButton(Transform parent,string name,string text,string icon,float x,float y,bool selected,UnityAction action)
        {
            RectTransform r=Rect(name,parent,x,y,451,104);
            Image hit=r.gameObject.AddComponent<Image>(); hit.color=Color.clear;
            Image skin=Picture(r,"Skin",selected?"tab_selected":"tab_default",0,0,451,104,Color.white);
            Color tint=selected?Ink:Paper;
            Picture(r,"Icon",icon,48,20,80,64,tint).preserveAspect=true;
            Label(r,"Label",text,152,21,235,60,42,bold,tint,FontStyles.Italic);
            Picture(r,"Chevron","icon_chevron",385,26,39,51,tint);
            return ButtonOn(r,skin,action);
        }

        private static Button UtilityButton(Transform parent,string name,string text,string icon,float x,float y,float w,float h,UnityAction action)
        {
            RectTransform r=Rect(name,parent,x,y,w,h);
            Image hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;
            Image skin=Picture(r,"Skin","button_utility",0,0,w,h,Color.white);
            Picture(r,"Icon",icon,40,9,60,60,Paper).preserveAspect=true;
            Label(r,"Label",text,111,17,w-130,49,34,bold,Paper,FontStyles.Italic);
            return ButtonOn(r,skin,action);
        }

        private static Button ButtonOn(RectTransform r,Image skin,UnityAction action)
        {
            Button b=r.gameObject.AddComponent<Button>();b.targetGraphic=skin;
            ColorBlock colors=b.colors;colors.highlightedColor=new Color(1.4f,1.4f,1.4f,1);colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=new Color(.72f,.72f,.72f,1);colors.fadeDuration=.08f;b.colors=colors;
            if(action!=null)UnityEventTools.AddPersistentListener(b.onClick,action);
            return b;
        }

        private static ControlsSettingsView.Choice MovementCard(Transform parent,string name,string title,string hint,string preview,float x,float y,int value,bool selected,UnityAction action)
        {
            RectTransform r=Rect(name,parent,x,y,520,400);
            Image hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;
            Image skin=Picture(r,"Frame",selected?"card_selected":"card_default",0,0,520,400,Color.white,true);
            Image header=Picture(r,"Selected Header","card_header_selected",8,7,504,62,Color.white,true);
            header.enabled=selected;
            Picture(r,"Preview",preview,9,69,503,273,Color.white);
            Image radio=Picture(r,"Selection Indicator",selected?"radio_checked":"radio_empty",26,10,52,52,selected?Ink:Paper);
            TextMeshProUGUI label=Label(r,"Title",title,104,9,400,59,40,bold,selected?Ink:Paper,FontStyles.Italic);
            label.alignment=TextAlignmentOptions.MidlineLeft;
            TextMeshProUGUI caption=Label(r,"Hint",hint,14,348,492,42,28,italic,Paper);
            caption.alignment=TextAlignmentOptions.Center;
            Button button=ButtonOn(r,skin,action);
            return new ControlsSettingsView.Choice{value=value,button=button,skin=skin,label=label,header=header,indicator=radio};
        }

        private static void ConfigureSprites()
        {
            AssetList list = JsonUtility.FromJson<AssetList>(File.ReadAllText(Root + "/Data/AssetManifest.json"));
            foreach (AssetEntry entry in list.assets)
            {
                TextureImporter importer = AssetImporter.GetAtPath(Root + "/" + entry.file) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing sprite: " + entry.file);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.spritePivot = new Vector2(0.5f, 0.5f);
                importer.spriteBorder = new Vector4(entry.border[0], entry.border[1], entry.border[2], entry.border[3]);
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.isReadable = false;
                importer.sRGBTexture = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static TMP_FontAsset GetFont(string name)
        {
            string target = Output + "/" + name + " SDF.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(target);
            if (existing != null) return existing;
            Font source = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/" + name + ".ttf");
            if (source == null) throw new InvalidOperationException("Missing font " + name);
            TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(source, 72, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            asset.name = name + " SDF";
            asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789% .,!?&:;'-/()");
            AssetDatabase.CreateAsset(asset, target);
            if (asset.material != null) AssetDatabase.AddObjectToAsset(asset.material, asset);
            foreach (Texture2D texture in asset.atlasTextures)
                if (texture != null) AssetDatabase.AddObjectToAsset(texture, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void BuildAtlas()
        {
            string atlasPath = Output + "/SettingsControls.spriteatlas";
            if (AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath) != null) return;
            SpriteAtlas atlas = new SpriteAtlas();
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings { readable = false, generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear });
            atlas.Add(new Object[] { AssetDatabase.LoadAssetAtPath<Object>(Root + "/Sprites") });
            atlas.SetIncludeInBuild(true);
            AssetDatabase.CreateAsset(atlas, atlasPath);
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            RectTransform r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private static Image FullImage(string name, Transform parent, Color color)
        {
            RectTransform r = Rect(name, parent, 0, 0, 1, 1); Stretch(r);
            Image image = r.gameObject.AddComponent<Image>(); image.color = color;
            return image;
        }

        private static Image Picture(Transform parent, string name, string sprite, float x, float y, float w, float h, Color color, bool sliced = false)
        {
            RectTransform r = Rect(name, parent, x, y, w, h);
            Image image = r.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/" + sprite + ".png");
            if (image.sprite == null) throw new InvalidOperationException("Missing imported sprite " + sprite);
            image.color = color;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI Label(Transform parent, string name, string text, float x, float y, float w, float h, float size, TMP_FontAsset font, Color color, FontStyles style = FontStyles.Normal)
        {
            TextMeshProUGUI label = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.fontStyle = style; label.alignment = TextAlignmentOptions.TopLeft;
            label.margin = Vector4.zero; label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

    }
}
