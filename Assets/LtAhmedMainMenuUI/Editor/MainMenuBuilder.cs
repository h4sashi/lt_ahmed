using System;
using System.IO;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace SixPathStudios.MainMenuUI.Editor
{
    public static class MainMenuBuilder
    {
        private const string Root="Assets/LtAhmedMainMenuUI";
        private const string Output=Root+"/Generated";
        [Serializable] private sealed class AssetList{public AssetEntry[] assets;}
        [Serializable] private sealed class AssetEntry{public string name,file;public int[] border;}
        [Serializable] private sealed class Layout{public int width,height;public Element[] elements;}
        [Serializable] private sealed class Element{public string name,parent,kind,sprite,text,color,font,action;public float x,y,w,h,size;public bool sliced;}
        private static readonly Dictionary<string,int> Actions=new Dictionary<string,int>{{"NewGame",0},{"Continue",1},{"Missions",2},{"Character",3},{"Shop",4},{"Reward",5},{"Challenges",6},{"Settings",7},{"Friends",8},{"Featured",9},{"Page0",10},{"Page1",11},{"Page2",12},{"Page3",13}};
        [MenuItem("Tools/Lt. Ahmed/Main Menu UI/Build Prefab and Atlas")]
        public static void Build()
        {
            BuildPrefab();
        }

        public static GameObject BuildPrefab()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play mode before building the menu.");
            if(Shader.Find("TextMeshPro/Distance Field")==null)throw new InvalidOperationException("Import TMP Essential Resources before building the menu.");
            Directory.CreateDirectory(Output);AssetDatabase.Refresh();ConfigureSprites();BuildAtlas();
            var bold=GetFont("OpenSans-CondBold");var regular=GetFont("OpenSans-Regular");
            var layout=JsonUtility.FromJson<Layout>(File.ReadAllText(Root+"/Data/Layout.json"));
            var root=new GameObject("LtAhmed Main Menu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(CanvasGroup),typeof(MainMenuView));
            try
            {
                var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
                var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(layout.width,layout.height);scaler.matchWidthOrHeight=.5f;
                var view=root.GetComponent<MainMenuView>();view.visibility=root.GetComponent<CanvasGroup>();
                var bg=FullImage("Optional Static Background",root.transform,Color.white);bg.sprite=Load("Art/menu_background");bg.raycastTarget=false;
                var fit=bg.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fit.aspectRatio=(float)layout.width/layout.height;bg.enabled=false;view.optionalBackground=bg;
                FullImage("Input Blocker",root.transform,Color.clear).raycastTarget=true;
                var safe=Rect("Safe Area",root.transform,0,0,1,1);Stretch(safe);
                var fitter=safe.gameObject.AddComponent<MainMenuSafeArea>();fitter.referenceSize=new Vector2(layout.width,layout.height);
                var design=Rect("Design",safe,0,0,layout.width,layout.height);design.anchorMin=design.anchorMax=design.pivot=new Vector2(.5f,.5f);design.anchoredPosition=Vector2.zero;fitter.designRoot=design;
                var nodes=new Dictionary<string,RectTransform>{{"Design",design}};
                foreach(var e in layout.elements)
                {
                    var rect=Rect(e.name,nodes[e.parent],e.x,e.y,e.w,e.h);nodes.Add(e.name,rect);
                    Color color;if(!ColorUtility.TryParseHtmlString(e.color,out color))color=Color.white;
                    if(e.kind=="text")
                    {
                        var label=rect.gameObject.AddComponent<TextMeshProUGUI>();label.text=e.text.Replace("\\n","\n");label.font=e.font=="regular"?regular:bold;label.fontSize=e.size;label.enableAutoSizing=true;label.fontSizeMin=e.size*.65f;label.fontSizeMax=e.size;label.color=color;label.raycastTarget=false;label.margin=Vector4.zero;label.alignment=TextAlignmentOptions.TopLeft;label.textWrappingMode=TextWrappingModes.NoWrap;label.overflowMode=TextOverflowModes.Ellipsis;
                    }
                    else
                    {
                        var image=rect.gameObject.AddComponent<Image>();image.sprite=Load(e.sprite);image.color=color;image.type=e.sliced?Image.Type.Sliced:Image.Type.Simple;image.raycastTarget=e.kind=="button";image.preserveAspect=e.sprite.StartsWith("Sprites/icon_") || e.sprite=="Sprites/play_ring";
                        if(e.kind=="button")
                        {
                            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
                            var colors=button.colors;colors.highlightedColor=new Color(1.25f,1.25f,1.25f,1);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.7f,.7f,.7f,1);colors.disabledColor=new Color(.4f,.4f,.4f,.65f);colors.fadeDuration=.08f;button.colors=colors;
                            UnityEventTools.AddIntPersistentListener(button.onClick,view.InvokeAction,Actions[e.action]);
                        }
                    }
                }
                view.firstButton=nodes["New Game"].GetComponent<Button>();view.continueButton=nodes["Continue"].GetComponent<Button>();
                view.continueVisuals=nodes["Continue"].gameObject.AddComponent<CanvasGroup>();view.SetContinueAvailable(false);
                view.playerName=nodes["Player Name"].GetComponent<TMP_Text>();view.playerRank=nodes["Player Rank"].GetComponent<TMP_Text>();view.currencyBalance=nodes["Currency Balance"].GetComponent<TMP_Text>();
                view.continueHint=nodes["Continue Hint"].GetComponent<TMP_Text>();view.featuredTitle=nodes["Featured Title"].GetComponent<TMP_Text>();view.featuredDescription=nodes["Featured Description"].GetComponent<TMP_Text>();
                view.avatar=nodes["Avatar"].GetComponent<Image>();view.featuredArt=nodes["Featured Art"].GetComponent<Image>();view.xpFill=nodes["XP Fill"].GetComponent<Image>();view.xpFill.type=Image.Type.Filled;view.xpFill.fillMethod=Image.FillMethod.Horizontal;view.xpFill.fillOrigin=0;view.xpFill.fillAmount=.28f;
                view.rewardBadge=nodes["Reward Badge"].gameObject;view.pageIndicators=new Image[4];for(int i=0;i<4;i++)view.pageIndicators[i]=nodes["Page "+i+" Pill"].GetComponent<Image>();
                string path=Output+"/LtAhmedMainMenu.prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(root,path);AssetDatabase.SaveAssets();Selection.activeObject=prefab;Debug.Log("Main menu created: "+path);return prefab;
            }
            finally{Object.DestroyImmediate(root);}
        }
        private static Sprite Load(string path){var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Root+"/"+path+".png");if(sprite==null)throw new InvalidOperationException("Missing sprite "+path);return sprite;}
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
            asset.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789•% .,!?&:;'-/()");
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
            string atlasPath = Output + "/MainMenu.spriteatlas";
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

    }
}
