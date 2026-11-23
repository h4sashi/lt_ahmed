using System;
using System.IO;
using TMPro;
using SixPathStudios.SettingsUI;
using SixPathStudios.SettingsUI.Editor;
using SixPathStudios.ControlsUI;
using UnityEngine.Audio;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.U2D;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.PauseUI.Editor
{
    public static class PauseMenuBuilder
    {
        private const string Root = "Assets/LtAhmedPauseUI";
        private const string Output = Root + "/Generated";
        public const string PrefabPath = Root + "/Resources/LtAhmedPauseMenu.prefab";
        private static readonly Color Ink = new Color32(17, 17, 15, 255);
        private static readonly Color Paper = new Color32(244, 242, 235, 255);
        private static readonly Color Yellow = new Color32(255, 211, 0, 255);
        private static TMP_FontAsset bold, italic, regular, headingFont;

        [Serializable] private sealed class AssetList { public AssetEntry[] assets; }
        [Serializable] private sealed class AssetEntry
        {
            public string name;
            public string file;
            public int[] border;
        }

        [MenuItem("Tools/Lt. Ahmed/Pause UI/Build Prefab and Sprite Atlas")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before building the pause UI."); return;
            }
            if (Shader.Find("TextMeshPro/Distance Field") == null)
            {
                EditorUtility.DisplayDialog("TextMeshPro resources required",
                    "Import TMP Essential Resources from Window > TextMeshPro, then run this command again.", "OK");
                return;
            }
            if (!Directory.Exists(Root + "/Sprites")) throw new DirectoryNotFoundException("Keep the imported folder at " + Root);
            Directory.CreateDirectory(Output);
            Directory.CreateDirectory(Root + "/Resources");
            AssetDatabase.Refresh();
            ConfigureSprites();
            bold = GetFont("BarlowCondensed-ExtraBold", "Assets/Sprites/All New/Desktop Fonts/Barlow Condensed");
            italic = GetFont("BarlowCondensed-MediumItalic", "Assets/Sprites/All New/Desktop Fonts/Barlow Condensed");
            regular = GetFont("BarlowCondensed-Medium", "Assets/Sprites/All New/Desktop Fonts/Barlow Condensed");
            headingFont = GetFont("Barlow-Black", "Assets/Sprites/All New/Desktop Fonts/Barlow");
            BuildAtlas();

            GameObject root = new GameObject("LtAhmed Pause Menu", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(PauseMenuView));
            try
            {
                Canvas canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                CanvasScaler scaler = root.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1671, 941);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                scaler.referencePixelsPerUnit = 100;
                PauseMenuView view = root.GetComponent<PauseMenuView>();
                view.visibility = root.GetComponent<CanvasGroup>();
                view.startVisible = false;

                RectTransform backdrop = Rect("Blurred Gameplay", root.transform, 0, 0, 1, 1);
                Stretch(backdrop);
                RawImage blurredImage = backdrop.gameObject.AddComponent<RawImage>();
                blurredImage.raycastTarget = false;
                blurredImage.enabled = false;
                view.backgroundBlur = root.AddComponent<PauseBackgroundBlur>();
                view.backgroundBlur.background = blurredImage;
                string blurMaterialPath = Output + "/PauseBlur.mat";
                Material blurMaterial = AssetDatabase.LoadAssetAtPath<Material>(blurMaterialPath);
                if (blurMaterial == null)
                {
                    Shader blurShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/PauseBlur.shader");
                    if (blurShader == null) throw new InvalidOperationException("Missing pause blur shader.");
                    blurMaterial = new Material(blurShader);
                    AssetDatabase.CreateAsset(blurMaterial, blurMaterialPath);
                }
                view.backgroundBlur.blurMaterial = blurMaterial;

                Image dim = FullImage("Screen Dimmer", root.transform, new Color(0, 0, 0, 0.55f));
                dim.raycastTarget = true;
                RectTransform safe = new GameObject("Safe Area", typeof(RectTransform), typeof(PauseSafeArea)).GetComponent<RectTransform>();
                safe.SetParent(root.transform, false); Stretch(safe);
                RectTransform design = Rect("Design 1671x941", safe, 0, 0, 1671, 941);
                design.anchorMin = design.anchorMax = new Vector2(0.5f, 0.5f);
                design.pivot = new Vector2(0.5f, 0.5f);
                design.anchoredPosition = Vector2.zero;
                safe.GetComponent<PauseSafeArea>().designRoot = design;

                RectTransform home = Rect("Pause Home", design, 0, 0, 1671, 941);
                view.mainContent = home.gameObject;
                Label(home, "Heading", "PAUSED", 82, 158, 500, 110, 80, headingFont, Paper, FontStyles.Italic);
                Picture(home, "Heading Underline", "accent_underline", 82, 244, 303, 14, Yellow, true);
                Button[] buttons = new Button[5];
                buttons[0] = MenuButton(home, "Resume", "RESUME", "BACK TO THE OPERATION", "icon_resume", 54, 282, 732, 120, true, view.RequestResume);
                buttons[1] = MenuButton(home, "Restart Mission", "RESTART MISSION", "START THE MISSION AGAIN", "icon_restart", 62, 415, 707, 104, false, view.RequestRestartMission);
                buttons[2] = MenuButton(home, "Settings", "SETTINGS", "AUDIO, CONTROLS & GRAPHICS", "icon_settings", 62, 532, 707, 104, false, view.RequestSettings);
                buttons[3] = MenuButton(home, "Controls", "CONTROLS", "CHOOSE YOUR MOVEMENT TYPE", "icon_controls", 62, 649, 707, 104, false, view.RequestControls);
                buttons[4] = MenuButton(home, "Main Menu", "MAIN MENU", "LEAVE THE OPERATION", "icon_main_menu", 62, 766, 707, 104, false, view.RequestMainMenu);
                for (int i = 0; i < buttons.Length; i++)
                {
                    Navigation n = new Navigation { mode = Navigation.Mode.Explicit,
                        selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length],
                        selectOnDown = buttons[(i + 1) % buttons.Length] };
                    buttons[i].navigation = n;
                }
                view.resumeButton = buttons[0];

                Picture(home, "Mission Panel", "panel_mission", 1088, 217, 524, 496, Color.white, true);
                view.missionThumbnail = Picture(home, "Mission Thumbnail", "mission_thumbnail", 1098, 226, 504, 222, Color.white);
                Label(home, "Mission Kicker", "CURRENT MISSION", 1120, 464, 450, 36, 28, italic, Paper);
                view.missionTitle = Label(home, "Mission Title", "PAPER TRAIL PROTOCOL", 1120, 500, 455, 47, 42, bold, Paper, FontStyles.Italic);
                view.missionTitle.enableAutoSizing = true;
                view.missionTitle.fontSizeMin = 26;
                view.missionTitle.fontSizeMax = 42;
                Picture(home, "Mission Underline", "accent_underline", 1120, 546, 175, 12, Yellow, true);
                Label(home, "Objective Label", "OBJECTIVE", 1120, 580, 455, 37, 28, italic, Paper);
                Picture(home, "Objective Marker", "icon_objective", 1123, 618, 33, 33, Yellow);
                view.objective = Label(home, "Objective Text", "Infiltrate the office and retrieve the documents.", 1164, 618, 416, 77, 28, regular, Paper);
                view.objective.enableAutoSizing = true;
                view.objective.fontSizeMin = 19;
                view.objective.fontSizeMax = 28;
                view.objective.textWrappingMode = TextWrappingModes.Normal;
                BuildSubmenus(design, view);

                string prefabPath = PrefabPath;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                AssetDatabase.SaveAssets();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Debug.Log("Pause menu built at " + prefabPath + ". PauseScript loads this shared presentation automatically.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildSubmenus(RectTransform design, PauseMenuView view)
        {
            SettingsPreferences preferences = view.gameObject.AddComponent<SettingsPreferences>();
            preferences.mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/LtAhmedSettingsUI/Generated/PauseSettings.mixer");
            if (preferences.mixer == null) throw new InvalidOperationException("Missing settings audio mixer.");
            preferences.musicGroup = preferences.mixer.FindMatchingGroups("Music")[0];
            preferences.effectsGroup = preferences.mixer.FindMatchingGroups("Sound Effects")[0];
            preferences.musicClips = new[] { AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/Sound/cinematic-sport-action-trailer-infinite-echoes-185198.mp3") };
            var settings = SettingsAudioBuilder.BuildPanel(design, preferences, bold, italic, regular, headingFont);
            view.submenu = settings.gameObject;
            view.settingsView = settings;
            view.controlsText = settings.controlsText;
            var controls = view.gameObject.AddComponent<ControlsPreferences>();
            controls.view = settings.controlsView;
            settings.controlsPreferences = controls;
            UnityEventTools.AddPersistentListener(settings.backRequested, view.CloseSubmenu);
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

        private static TMP_FontAsset GetFont(string name, string sourceFolder)
        {
            string target = Output + "/" + name + " SDF.asset";
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(target);
            if (existing != null)
            {
                existing.TryAddCharacters("%", out string missing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            Font source = AssetDatabase.LoadAssetAtPath<Font>(sourceFolder + "/" + name + ".ttf");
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
            string atlasPath = Output + "/PauseMenu.spriteatlas";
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
            TextMeshProUGUI label = Rect(name, parent, x, y, w, Mathf.Max(h, size * 1.25f)).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.text = text; label.fontSize = size; label.color = color;
            label.fontStyle = style; label.alignment = TextAlignmentOptions.TopLeft;
            label.margin = Vector4.zero; label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        private static Button MenuButton(Transform parent, string name, string title, string subtitle, string icon, float x, float y, float w, float h, bool primary, UnityAction action)
        {
            // A rectangular transparent hit target includes the slanted edges for forgiving touch input.
            RectTransform r = Rect(name, parent, x, y, w, h);
            Image hit = r.gameObject.AddComponent<Image>(); hit.color = Color.clear; hit.raycastTarget = true;
            Image skin = Picture(r, "Skin", primary ? "button_primary" : "button_secondary", 0, 0, w, h, Color.white, !primary);
            Color textColor = primary ? Ink : Paper;
            Picture(r, "Icon", icon, 60, (h - 76) * 0.5f, 80, 76, textColor).preserveAspect = true;
            Label(r, "Title", title, 180, primary ? 15 : 14, w - 237, 51, primary ? 48 : 42, bold, textColor, FontStyles.Italic);
            Label(r, "Subtitle", subtitle, 180, primary ? 65 : 59, w - 237, 35, 26, italic, textColor);
            if (!primary) Picture(r, "Chevron", "icon_chevron", w - 70, (h - 48) * 0.5f, 30, 48, Paper);
            Button b = r.gameObject.AddComponent<Button>(); b.targetGraphic = skin;
            ColorBlock colors = b.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = primary ? new Color(1.06f, 1.06f, 1.06f, 1) : new Color(1.6f, 1.6f, 1.6f, 1);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(0.74f, 0.74f, 0.74f, 1);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            colors.fadeDuration = 0.08f; b.colors = colors;
            UnityEventTools.AddPersistentListener(b.onClick, action);
            return b;
        }
    }
}
