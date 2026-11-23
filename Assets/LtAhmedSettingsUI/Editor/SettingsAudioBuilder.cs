using System;
using System.IO;
using TMPro;
using SixPathStudios.ControlsUI.Editor;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.SettingsUI.Editor
{
    public static class SettingsAudioBuilder
    {
        private const string Root = "Assets/LtAhmedSettingsUI";
        private const string Output = Root + "/Generated";
        private static readonly Color Ink = new Color32(17, 17, 15, 255);
        private static readonly Color Paper = new Color32(244, 242, 235, 255);
        private static readonly Color Yellow = new Color32(255, 211, 0, 255);
        private static TMP_FontAsset bold, italic, regular;
        [Serializable] private sealed class AssetList { public AssetEntry[] assets; }
        [Serializable] private sealed class AssetEntry { public string name; public string file; public int[] border; }

        // Embedded in the shared pause prefab, so every playable scene uses the same panels.
        public static SettingsAudioView BuildPanel(Transform parent, SettingsPreferences preferences,
            TMP_FontAsset boldFont, TMP_FontAsset italicFont, TMP_FontAsset regularFont, TMP_FontAsset headingFont)
        {
            Directory.CreateDirectory(Output);
            ConfigureSprites();
            bold = boldFont; italic = italicFont; regular = regularFont;
            BuildAtlas();
            RectTransform design = Rect("Settings Panels", parent, 0, 0, 1672, 941);
            SettingsAudioView view = design.gameObject.AddComponent<SettingsAudioView>();
            view.visibility = design.gameObject.AddComponent<CanvasGroup>();
            view.preferences = preferences;
            preferences.view = view;
            view.normalSkin = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/tab_default.png");
            view.selectedSkin = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/tab_selected.png");

            Picture(design, "Settings Panel", "panel_settings", 41, 186, 1589, 689, Color.white, true);
            Picture(design, "Navigation Divider", "divider", 514, 199, 4, 662, new Color32(100,93,85,255));
            view.backButton = UtilityButton(design, "Back to Pause Menu", "PAUSE MENU", "icon_back", 47,56,351,76,view.RequestBack);
            Label(design,"Heading","SETTINGS",428,42,800,100,76,headingFont,Paper,FontStyles.Italic);
            Picture(design,"Heading Underline","accent_underline",427,133,290,10,Yellow,true);
            view.tabs = new[] {
                TabButton(design,"Audio","AUDIO","icon_audio",52,243,view.SelectAudio),
                TabButton(design,"Controls","CONTROLS","icon_controls",52,375,view.RequestControls),
                TabButton(design,"Graphics","GRAPHICS","icon_graphics",52,505,view.RequestGraphics)
            };
            view.sectionHeading = Label(design,"Section Heading","AUDIO",556,210,700,90,64,bold,Paper,FontStyles.Italic);
            view.sectionUnderline = Picture(design,"Section Underline","accent_underline",554,289,176,10,Yellow,true).rectTransform;

            RectTransform audio = Rect("Audio Content", design, 0,0,1672,941);
            view.audioContent = audio.gameObject;
            Label(audio,"Music Label","MUSIC",557,337,310,60,40,bold,Paper,FontStyles.Italic);
            view.musicSlider = VolumeSlider(audio,"Music Slider",878,329,.5f);
            view.musicPercent = Label(audio,"Music Percent","50%",1482,337,125,60,40,bold,Yellow,FontStyles.Italic);
            Label(audio,"Sound Effects Label","SOUND EFFECTS",557,427,320,60,40,bold,Paper,FontStyles.Italic);
            view.soundEffectsSlider = VolumeSlider(audio,"Sound Effects Slider",878,419,1f);
            view.soundEffectsPercent = Label(audio,"Sound Effects Percent","100%",1482,427,125,60,40,bold,Yellow,FontStyles.Italic);
            Label(audio,"Auto Apply Hint","Changes apply automatically",1272,782,328,48,27,italic,Paper);

            RectTransform graphics = Rect("Graphics Content", design, 0,0,1672,941);
            view.graphicsContent = graphics.gameObject;
            Label(graphics,"Quality Label","QUALITY",557,352,310,65,44,bold,Paper,FontStyles.Italic);
            view.qualityOptions = new[] {
                OptionButton(graphics,"Low Quality","LOW",817,338,270,90,view.SelectLow),
                OptionButton(graphics,"Medium Quality","MEDIUM",1067,338,280,90,view.SelectMedium),
                OptionButton(graphics,"High Quality","HIGH",1327,338,270,90,view.SelectHigh)
            };
            Label(graphics,"Frame Rate Label","FRAME RATE",557,472,310,65,44,bold,Paper,FontStyles.Italic);
            view.frameRateOptions = new[] {
                OptionButton(graphics,"30 FPS","30 FPS",817,460,402,90,view.Select30FPS),
                OptionButton(graphics,"60 FPS","60 FPS",1197,460,400,90,view.Select60FPS)
            };
            Label(graphics,"Battery Hint","Higher settings use more battery.",557,574,900,55,30,italic,Paper);
            Label(graphics,"Auto Apply Hint","Changes apply automatically",1272,782,328,48,27,italic,Paper);

            RectTransform controls = Rect("Controls Content", design, 0,0,1672,941);
            view.controlsContent = controls.gameObject;
            view.controlsText = Label(controls,"Control Layout",
                "MOVE   Drag the left joystick\nLOOK   Drag on the right side of the screen\nTAKEDOWN   Tap the takedown button near a guard\nSKILL SELECT   Hold the takedown button\nPAUSE / BACK   Pause button or Esc",
                557,340,1000,390,32,regular,Paper);
            view.controlsText.textWrappingMode = TextWrappingModes.Normal;
            // Fixed-control game modes can opt into the instruction page instead.
            view.controlsText.gameObject.SetActive(false);
            view.controlsView = ControlsSettingsBuilder.BuildContent(controls, bold, italic, regular);
            ControlsSettingsBuilder.LinkNavigation(view.controlsView, view.backButton,
                view.tabs[0].button, view.tabs[1].button, view.tabs[2].button);
            view.resetButton = UtilityButton(design,"Reset Settings","RESET AUDIO","icon_reset",541,758,433,78,view.ResetCurrent);
            view.resetLabel = view.resetButton.transform.Find("Label").GetComponent<TMP_Text>();

            Link(view.backButton,null,view.tabs[0].button,null,view.musicSlider);
            Link(view.tabs[0].button,view.backButton,view.tabs[1].button,null,view.musicSlider);
            Link(view.tabs[1].button,view.tabs[0].button,view.tabs[2].button,null,view.musicSlider);
            Link(view.tabs[2].button,view.tabs[1].button,view.backButton,null,view.musicSlider);
            Link(view.musicSlider,view.backButton,view.soundEffectsSlider,null,null);
            Link(view.soundEffectsSlider,view.musicSlider,view.resetButton,null,null);
            Link(view.resetButton,view.soundEffectsSlider,view.backButton,view.tabs[2].button,null);
            for (int i = 0; i < 3; i++)
                Link(view.qualityOptions[i].button,view.backButton,view.frameRateOptions[i == 2 ? 1 : 0].button,
                    i == 0 ? view.tabs[2].button : view.qualityOptions[i-1].button,
                    i == 2 ? null : view.qualityOptions[i+1].button);
            for (int i = 0; i < 2; i++)
                Link(view.frameRateOptions[i].button,view.qualityOptions[i == 0 ? 0 : 2].button,view.resetButton,
                    i == 0 ? view.tabs[2].button : view.frameRateOptions[0].button,
                    i == 1 ? null : view.frameRateOptions[1].button);
            view.SetValuesWithoutNotify(.5f,1f);
            view.SetGraphicsWithoutNotify(1,60);
            for (int i = 0; i < view.tabs.Length; i++) view.tabs[i].SetSelected(i == 0,view.normalSkin,view.selectedSkin);
            graphics.gameObject.SetActive(false); controls.gameObject.SetActive(false);
            design.gameObject.SetActive(false);
            return view;
        }

        private static void Link(Selectable item, Selectable up, Selectable down, Selectable left, Selectable right)
        {
            item.navigation = new Navigation { mode=Navigation.Mode.Explicit, selectOnUp=up, selectOnDown=down, selectOnLeft=left, selectOnRight=right };
        }

        private static SettingsAudioView.Choice TabButton(Transform parent,string name,string text,string icon,float x,float y,UnityAction action)
        {
            RectTransform r=Rect(name,parent,x,y,451,104);
            Image hit=r.gameObject.AddComponent<Image>(); hit.color=Color.clear;
            Image skin=Picture(r,"Skin","tab_default",0,0,451,104,Color.white);
            Image glyph=Picture(r,"Icon",icon,48,20,80,64,Paper); glyph.preserveAspect=true;
            TMP_Text label=Label(r,"Label",text,152,19,235,70,42,bold,Paper,FontStyles.Italic);
            Image chevron=Picture(r,"Chevron","icon_chevron",385,26,28,45,Paper);
            return new SettingsAudioView.Choice { button=ButtonOn(r,skin,action), skin=skin, label=label, icons=new[] {glyph,chevron} };
        }

        private static SettingsAudioView.Choice OptionButton(Transform parent,string name,string text,float x,float y,float w,float h,UnityAction action)
        {
            RectTransform r=Rect(name,parent,x,y,w,h);
            Image hit=r.gameObject.AddComponent<Image>(); hit.color=Color.clear;
            Image skin=Picture(r,"Skin","tab_default",0,0,w,h,Color.white);
            TMP_Text label=Label(r,"Label",text,25,12,w-50,h-20,44,bold,Paper,FontStyles.Italic);
            label.alignment=TextAlignmentOptions.Center;
            return new SettingsAudioView.Choice { button=ButtonOn(r,skin,action),skin=skin,label=label,icons=new Image[0] };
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

        private static Slider VolumeSlider(Transform parent,string name,float x,float y,float value)
        {
            RectTransform r=Rect(name,parent,x,y,584,72);
            Image hit=r.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
            Picture(r,"Track","slider_track",16,24,552,24,new Color32(87,83,80,255),true);
            RectTransform fillArea=Rect("Fill Area",r,16,24,552,24);
            Image fill=Picture(fillArea,"Fill","slider_fill",0,0,552,24,Yellow,true);
            Stretch(fill.rectTransform);
            RectTransform handleArea=Rect("Handle Area",r,16,14,552,44);
            Image handle=Picture(handleArea,"Handle","slider_handle",0,0,44,44,Yellow);
            RectTransform hr=handle.rectTransform;
            hr.anchorMin=new Vector2(value,0);hr.anchorMax=new Vector2(value,1);hr.pivot=new Vector2(.5f,.5f);
            hr.sizeDelta=new Vector2(44,0);hr.anchoredPosition=Vector2.zero;
            Slider slider=r.gameObject.AddComponent<Slider>();
            slider.minValue=0;slider.maxValue=1;slider.wholeNumbers=false;slider.direction=Slider.Direction.LeftToRight;
            slider.fillRect=fill.rectTransform;slider.handleRect=hr;slider.targetGraphic=handle;
            slider.SetValueWithoutNotify(value);
            ColorBlock colors=slider.colors;colors.highlightedColor=new Color(1.1f,1.1f,1.1f,1);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.85f,.85f,.85f,1);colors.fadeDuration=.08f;slider.colors=colors;
            return slider;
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
            string atlasPath = Output + "/SettingsAudio.spriteatlas";
            if (AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath) != null) return;
            SpriteAtlas atlas = new SpriteAtlas();
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings { enableRotation = false, enableTightPacking = false, padding = 4 });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings { readable = false, generateMipMaps = false, sRGB = true, filterMode = FilterMode.Bilinear });
            AssetList list = JsonUtility.FromJson<AssetList>(File.ReadAllText(Root + "/Data/AssetManifest.json"));
            foreach (var entry in list.assets) atlas.Add(new Object[] { AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/" + entry.file) });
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
            TextMeshProUGUI label = Rect(name, parent, x, y, w, Mathf.Max(h,size*1.3f)).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.fontStyle = style; label.alignment = TextAlignmentOptions.TopLeft;
            label.margin = Vector4.zero; label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

    }
}
