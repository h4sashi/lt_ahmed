using System;
using System.IO;
using System.Linq;
using SixPathStudios.MainMenuUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.BundlesUI.Editor
{
    [InitializeOnLoad]
    public static class BundleShopBuilder
    {
        const string Root = "Assets/LtAhmedBundlesShowcaseUI";
        const string Output = Root + "/Resources";
        [Serializable] sealed class Offers { public int version; public Offer[] offers; }
        [Serializable] sealed class Offer { public string id, title, tagline, takedownPackId; public int coinPrice, bonusCoins; public bool requiresRealMoney; public string[] characters; }
        [Serializable] sealed class Layout { public Element[] elements; }
        [Serializable] sealed class Element { public string name, sprite, text, font, color, imageType; public float[] rect; public float fontSize; }
        static BundleShopBuilder() { EditorApplication.update += Tick; }
        static void Tick()
        {
            const string request = "Library/BundleShopBuild.request";
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request)) return;
            File.Delete(request);
            try { Build(); File.WriteAllText("Library/BundleShopBuild.txt", "PASS: Imported Bundles UI built with Barlow Condensed and connected through NewMenuManager.\n"); }
            catch (Exception error) { File.WriteAllText("Library/BundleShopBuild.txt", error.ToString()); Debug.LogException(error); }
        }
        [MenuItem("Tools/Lt. Ahmed/Bundle Shop/Build Imported UI")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode before rebuilding the shop.");
            Directory.CreateDirectory(Output); AssetDatabase.Refresh();
            var catalog = AssetDatabase.LoadAssetAtPath<BundleShopCatalog>(Output + "/BundleShopCatalog.asset");
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<BundleShopCatalog>();
                catalog.characterCatalog = AssetDatabase.LoadAssetAtPath<PlayableCharacterCatalog>("Assets/Resources/PlayableCharacters.asset");
                AssetDatabase.CreateAsset(catalog, Output + "/BundleShopCatalog.asset");
            }
            var offers = JsonUtility.FromJson<Offers>(File.ReadAllText(Root + "/Data/BundleOffers.json"));
            if (catalog.offerVersion < offers.version)
            {
                catalog.bundles = offers.offers.Select(offer => new BundleShopEntry {
                    id = offer.id, title = offer.title, tagline = offer.tagline, coinPrice = offer.coinPrice,
                    bonusCoins = offer.bonusCoins, requiresRealMoney = offer.requiresRealMoney, contentsConfigured = true, characterId = offer.characters[0],
                    additionalCharacterIds = offer.characters.Skip(1).ToArray(), takedownPackId = offer.takedownPackId
                }).ToArray();
                catalog.offerVersion = offers.version;
            }
            IdleController();
            foreach (var bundle in catalog.bundles)
            {
                var characters = new[] { bundle.characterId }.Concat(bundle.additionalCharacterIds ?? Array.Empty<string>())
                    .Select(id => catalog.characterCatalog.characters.First(item => item.id == id)).ToArray();
                bundle.previewPrefab = Model(characters[0]);
                bundle.additionalPreviewPrefabs = characters.Skip(1).Select(Model).ToArray();
                bundle.thumbnail = Portrait(characters[0]); bundle.heroArtwork = bundle.thumbnail;
                var pack = Resources.Load<SixPathStudios.TakedownsUI.TakedownShopCatalog>("TakedownShopCatalog")?.packs
                    .FirstOrDefault(value => value.id == bundle.takedownPackId);
                var items = new System.Collections.Generic.List<BundleShopItem> {
                    new BundleShopItem { title = string.Join(" + ", characters.Select(character => character.displayName)),
                        category = characters.Length == 1 ? "Character" : characters.Length + " Characters", artwork = Portrait(characters[0]) }
                };
                if (pack != null) items.Add(new BundleShopItem {
                    title = pack.title, category = pack.moves.Length + " Takedowns", artwork = pack.moves.FirstOrDefault()?.thumbnail
                });
                if (bundle.bonusCoins > 0) items.Add(new BundleShopItem {
                    title = bundle.bonusCoins.ToString("N0") + " BONUS COINS", category = "One-time coin benefit", artwork = Sprite("coins_stack")
                });
                bundle.items = items.ToArray();
            }
            EditorUtility.SetDirty(catalog);
            var root = new GameObject("LtAhmed Bundle Shop", typeof(RectTransform), typeof(BundleShopView));
            try
            {
                var view = root.GetComponent<BundleShopView>(); view.catalog = catalog;
                NewMenuManager.Stretch((RectTransform)root.transform);
                var bg = Rect("Backdrop", root.transform, new float[] { 0, 0, 1672, 941 }).gameObject.AddComponent<Image>();
                NewMenuManager.Stretch(bg.rectTransform); bg.color = new Color(.045f, .035f, .05f); bg.raycastTarget = false;
                var cover = bg.gameObject.AddComponent<AspectRatioFitter>(); cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; cover.aspectRatio = 1672f / 941;
                var blocker = Rect("Input Blocker", root.transform, new float[] { 0, 0, 1672, 941 }).gameObject.AddComponent<Image>();
                NewMenuManager.Stretch(blocker.rectTransform); blocker.color = Color.clear;
                var safe = Rect("Safe Area", root.transform, new float[] { 0, 0, 1672, 941 }); NewMenuManager.Stretch(safe);
                view.design = Rect("Design", safe, new float[] { 0, 0, 1672, 941 });
                view.design.anchorMin = view.design.anchorMax = view.design.pivot = Vector2.one * .5f; view.design.anchoredPosition = Vector2.zero;
                var fit = safe.gameObject.AddComponent<MainMenuSafeArea>(); fit.designRoot = view.design; fit.referenceSize = new Vector2(1672, 941);
                view.modelOutput = Rect("Scene Backdrop", view.design, new float[] { 0, 0, 1672, 941 }).gameObject.AddComponent<RawImage>();
                view.modelOutput.raycastTarget = false;
                view.preview = root.AddComponent<BundleShopPreview>(); view.preview.output = view.modelOutput;
                const string shared = "Assets/LtAhmedTakedownsUI/Resources/";
                view.preview.environmentPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(shared + "TakedownPreviewOutpost.prefab");
                view.preview.skyMaterial = AssetDatabase.LoadAssetAtPath<Material>(shared + "Outpost Sunset Sky.mat");
                if (view.preview.environmentPrefab == null || view.preview.skyMaterial == null) throw new InvalidOperationException("Missing shared takedown outpost or sunset sky.");
                var shade = Rect("Scene Shade", view.design, new float[] { 0, 0, 1672, 941 }).gameObject.AddComponent<RawImage>();
                shade.raycastTarget = false;
                shade.material = AssetDatabase.LoadAssetAtPath<Material>(shared + "Outpost UI Shade.mat");
                foreach (var element in JsonUtility.FromJson<Layout>(File.ReadAllText(Root + "/Data/LayoutReference.json")).elements)
                {
                    if (element.name == "Backdrop" || element.name == "HeroArtwork") continue;
                    var rect = Rect(element.name, view.design, element.rect);
                    if (string.IsNullOrEmpty(element.sprite))
                    {
                        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
                        label.text = element.text; label.font = Font(element.font); label.fontSize = element.fontSize;
                        label.enableAutoSizing = true; label.fontSizeMin = element.fontSize * .6f; label.fontSizeMax = element.fontSize;
                        ColorUtility.TryParseHtmlString(element.color, out var color); label.color = color;
                        label.raycastTarget = false; label.alignment = TextAlignmentOptions.MidlineLeft;
                    }
                    else
                    {
                        var image = rect.gameObject.AddComponent<Image>(); image.sprite = Sprite(element.sprite);
                        image.type = element.imageType == "Sliced" ? Image.Type.Sliced : Image.Type.Simple;
                        image.preserveAspect = element.imageType == "PreserveAspect"; image.raycastTarget = false;
                        if (element.name.EndsWith("Button") || element.name.StartsWith("Tab") || element.name.StartsWith("BundleCard") || element.name.StartsWith("Carousel"))
                        {
                            image.raycastTarget = true;
                            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
                            button.transition = Selectable.Transition.SpriteSwap;
                            var state = button.spriteState;
                            state.pressedSprite = Sprite(element.name == "BuyButton" ? "button_primary_pressed" : element.name.EndsWith("Button") ? "button_secondary_pressed" : element.sprite);
                            state.disabledSprite = element.name.EndsWith("Button") ? Sprite("button_disabled") : image.sprite;
                            button.spriteState = state;
                        }
                    }
                }
                var status = Rect("BundleStatus", view.design, new float[] { 1178, 895, 453, 32 }).gameObject.AddComponent<TextMeshProUGUI>();
                status.font = Font("SemiBold"); status.fontSize = 24; status.color = new Color(.96f, .94f, .89f); status.raycastTarget = false;
                var benefit = Rect("BundleBenefit", view.design, new float[] { 60, 515, 350, 90 }).gameObject.AddComponent<TextMeshProUGUI>();
                benefit.font = Font("SemiBold"); benefit.fontSize = 24; benefit.color = new Color(1, .82f, .1f); benefit.raycastTarget = false;
                view.backButton = view.design.Find("MainMenuButton").GetComponent<Button>();
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, Output + "/LtAhmedBundleShop.prefab");
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(root); }
        }
        static UnityEditor.Animations.AnimatorController IdleController()
        {
            string clipPath = Output + "/BundleStandingIdle.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                var source = AssetDatabase.LoadAllAssetsAtPath("Assets/Ultimate_Ninja_Anims/Animations/Ninja_Idle_Standing.fbx")
                    .OfType<AnimationClip>().First(item => !item.name.StartsWith("__preview"));
                clip = Object.Instantiate(source); clip.name = "Bundle Standing Idle";
                AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            string path = Output + "/BundlePreviewIdle.controller";
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
            if (controller == null) controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = controller.layers[0].stateMachine;
            if (machine.states.Length == 0) controller.AddMotion(clip);
            else { machine.defaultState.motion = clip; machine.defaultState.name = "Standing Idle"; }
            EditorUtility.SetDirty(controller); return controller;
        }
        static Sprite Portrait(PlayableCharacterCatalog.Entry character)
        {
            string path = Output + "/BundlePortrait_" + character.id + ".asset";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            var texture = character.portrait;
            sprite = UnityEngine.Sprite.Create(texture, new UnityEngine.Rect(0, 0, texture.width, texture.height), Vector2.one * .5f, 100);
            sprite.name = character.displayName + " Bundle Portrait";
            AssetDatabase.CreateAsset(sprite, path); return sprite;
        }
        static GameObject Model(PlayableCharacterCatalog.Entry character)
        {
            string path = Output + "/BundlePreview_" + character.id + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(character.model);
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var script in instance.GetComponentsInChildren<MonoBehaviour>(true)) if (script != null) Object.DestroyImmediate(script);
                foreach (var component in instance.GetComponentsInChildren<Component>(true))
                    if (component != null && !(component is Transform) && !(component is Animator) && !(component is Renderer) && !(component is MeshFilter) && !(component is LODGroup)) Object.DestroyImmediate(component);
                foreach (var group in instance.GetComponentsInChildren<LODGroup>(true)) group.ForceLOD(0);
                foreach (var part in instance.GetComponentsInChildren<Transform>(true)) part.gameObject.tag = "Untagged";
                var animator = instance.GetComponentInChildren<Animator>(true);
                var controller = IdleController();
                animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                instance.name = "Bundle Preview " + character.displayName; instance.SetActive(true);
                return PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { Object.DestroyImmediate(instance); }
        }
        static RectTransform Rect(string name, Transform parent, float[] r)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(r[0], -r[1]); rect.sizeDelta = new Vector2(r[2], r[3]); return rect;
        }
        static Sprite Sprite(string name)
        {
            string dir = name == "outpost_backdrop" ? "Backgrounds" : name.StartsWith("thumb_") ? "ReferenceArt" : name == "operative_covert" || name == "weapon_kunai" || name == "coins_stack" ? "Artwork" : "Sprites";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/" + dir + "/" + name + ".png");
            if (sprite == null) throw new InvalidOperationException("Missing bundle sprite: " + name);
            return sprite;
        }
        static TMP_FontAsset Font(string name)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/LtAhmedTakedownsUI/Resources/BarlowCondensed-" + name + " SDF.asset");
            if (font == null) throw new InvalidOperationException("Missing shared Barlow Condensed font: " + name);
            return font;
        }
    }
}
