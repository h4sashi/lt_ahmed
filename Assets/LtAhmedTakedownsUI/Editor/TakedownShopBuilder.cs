using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SixPathStudios.MainMenuUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.TakedownsUI.Editor
{
    [InitializeOnLoad]
    public static class TakedownShopBuilder
    {
        const string Root = "Assets/LtAhmedTakedownsUI";
        const string Output = Root + "/Resources";
        [Serializable] sealed class Layout { public Element[] elements; }
        [Serializable] sealed class Element { public string name, sprite, text, font, color, imageType; public float[] rect; public float fontSize; }
        static TakedownShopBuilder() { EditorApplication.update += Tick; }
        static void Tick()
        {
            const string request = "Library/TakedownShopBuild.request";
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request)) return;
            File.Delete(request);
            try { Build(); File.WriteAllText("Library/TakedownShopBuild.txt", "PASS: Imported takedown shop built and connected through NewMenuManager.\n"); }
            catch (Exception error) { File.WriteAllText("Library/TakedownShopBuild.txt", error.ToString()); Debug.LogException(error); }
        }

        [MenuItem("Tools/Lt. Ahmed/Takedown Shop/Build Imported UI")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode before rebuilding the shop.");
            Directory.CreateDirectory(Output); AssetDatabase.Refresh();
            var catalog = AssetDatabase.LoadAssetAtPath<TakedownShopCatalog>(Output + "/TakedownShopCatalog.asset");
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<TakedownShopCatalog>();
                var moves = Moves();
                catalog.packs = new[] {
                    new TakedownShopPack { id = "silent_approach", title = "SILENT APPROACH", coinPrice = 600, moves = new[] { moves[1], moves[4] } },
                    new TakedownShopPack { id = "close_quarters", title = "CLOSE QUARTERS", moves = new[] { moves[2], moves[5], moves[6] } },
                    new TakedownShopPack { id = "blade_work", title = "BLADE WORK", moves = new[] { moves[0], moves[3], moves[7] } }
                };
                AssetDatabase.CreateAsset(catalog, Output + "/TakedownShopCatalog.asset");
            }
            GameObject attacker = Model("Assets/Prefabs/PlayableCharacters/Ahmed.prefab", "TakedownPreviewAhmed");
            GameObject victim = Model("Assets/Prefabs/Terrorist.prefab", "TakedownPreviewGuard");
            GameObject environment = TakedownShopEnvironmentBuilder.Build();
            var root = new GameObject("LtAhmed Takedown Shop", typeof(RectTransform), typeof(TakedownShopView));
            try
            {
                var view = root.GetComponent<TakedownShopView>(); view.catalog = catalog;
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
                var cinema = Rect("Scene Backdrop", view.design, new float[] { 0, 0, 1672, 941 }).gameObject.AddComponent<RawImage>();
                cinema.raycastTarget = false;
                view.preview = root.AddComponent<TakedownShopPreview>(); view.preview.output = cinema;
                view.preview.attackerPrefab = attacker; view.preview.victimPrefab = victim;
                view.preview.environmentPrefab = environment;
                view.preview.skyMaterial = TakedownShopEnvironmentBuilder.Material("Outpost Sunset Sky", "LtAhmed/Takedown Sunset Sky", Color.white);
                var shade = Rect("Scene Shade", view.design, new float[] { 0, 0, 1672, 941 }).gameObject.AddComponent<RawImage>();
                shade.raycastTarget = false;
                shade.material = TakedownShopEnvironmentBuilder.Material("Outpost UI Shade", "LtAhmed/Takedown UI Shade", Color.white);
                var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Root + "/Data/LayoutReference.json"));
                foreach (var element in layout.elements)
                {
                    if (element.name == "Backdrop" || element.name == "AnimationStage") continue;
                    var rect = Rect(element.name, view.design, element.name == "AnimationStage" ? new float[] { 300, 78, 838, 654 } : element.rect);
                    if (string.IsNullOrEmpty(element.sprite) && element.name != "AnimationStage")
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
                        image.raycastTarget = false;
                        if (IsButton(element.name))
                        {
                            image.raycastTarget = true;
                            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
                            button.transition = Selectable.Transition.SpriteSwap;
                            var state = button.spriteState;
                            state.pressedSprite = Sprite(element.name == "BuyButton" ? "button_primary_pressed" :
                                element.name == "MainMenuButton" || element.name == "PreviewButton" ? "button_secondary_pressed" : element.sprite);
                            state.disabledSprite = element.name.EndsWith("Button") ? Sprite("button_disabled") : image.sprite;
                            button.spriteState = state;
                        }
                    }
                }
                view.backButton = view.design.Find("MainMenuButton").GetComponent<Button>();
                view.selectedTab = Sprite("tab_selected"); view.inactiveTab = Sprite("tab_inactive");
                view.playIcon = Sprite("icon_play"); view.pauseIcon = Sprite("icon_pause");
                // Overlay a native slider on the imported track/handle geometry.
                var sliderRoot = Rect("Playback Slider", view.design, new float[] { 343, 736, 640, 44 });
                view.progress = sliderRoot.gameObject.AddComponent<Slider>();
                var track = (RectTransform)view.design.Find("SliderTrack");
                var fill = (RectTransform)view.design.Find("SliderFill");
                var handle = (RectTransform)view.design.Find("SliderHandle");
                foreach (var item in new[] { track, fill, handle }) item.SetParent(sliderRoot, true);
                NewMenuManager.Stretch(track); track.offsetMin = new Vector2(0, 16); track.offsetMax = new Vector2(0, -16);
                NewMenuManager.Stretch(fill); fill.offsetMin = new Vector2(0, 16); fill.offsetMax = new Vector2(0, -16);
                handle.sizeDelta = new Vector2(32, -12); handle.anchorMin = handle.anchorMax = new Vector2(0, .5f); handle.pivot = Vector2.one * .5f; handle.anchoredPosition = Vector2.zero;
                view.progress.fillRect = fill; view.progress.handleRect = handle; view.progress.targetGraphic = handle.GetComponent<Image>();
                if (track.GetComponent<Image>() == null || handle.GetComponent<Image>() == null)
                    throw new InvalidOperationException("Playback track/handle must be imported as images, not labels.");
                track.GetComponent<Image>().raycastTarget = true; handle.GetComponent<Image>().raycastTarget = true;
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, Output + "/LtAhmedTakedownShop.prefab");
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(root); }
        }

        static bool IsButton(string name) => name.EndsWith("Button") || name.StartsWith("Tab") || name.StartsWith("MoveRow") || name.StartsWith("PackCard") || name.StartsWith("Carousel") || name == "PlaybackPlay" || name == "Replay";
        static RectTransform Rect(string name, Transform parent, float[] r)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(r[0], -r[1]); rect.sizeDelta = new Vector2(r[2], r[3]); return rect;
        }
        static Sprite Sprite(string name)
        {
            string directory = name == "outpost_backdrop" ? "Backgrounds" : name.StartsWith("thumb_") ? "ReferenceArt" : "Sprites";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/" + directory + "/" + name + ".png");
            if (sprite == null) throw new InvalidOperationException("Missing imported sprite: " + name);
            return sprite;
        }
        static TMP_FontAsset Font(string name)
        {
            string path = Output + "/BarlowCondensed-" + name + " SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font != null) return font;
            var source = AssetDatabase.LoadAssetAtPath<UnityEngine.Font>(Root + "/Fonts/BarlowCondensed-" + name + ".ttf");
            font = TMP_FontAsset.CreateFontAsset(source); font.name = "BarlowCondensed-" + name;
            font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,!?&:;'-/()$");
            AssetDatabase.CreateAsset(font, path);
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var texture in font.atlasTextures) AssetDatabase.AddObjectToAsset(texture, font);
            return font;
        }
        static GameObject Model(string source, string name)
        {
            string path = Output + "/" + name + ".prefab";
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(source));
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var behaviour in instance.GetComponentsInChildren<MonoBehaviour>(true))
                    if (behaviour != null) Object.DestroyImmediate(behaviour);
                foreach (var component in instance.GetComponentsInChildren<Component>(true))
                    if (component != null && !(component is Transform) && !(component is Animator) && !(component is Renderer) && !(component is MeshFilter) && !(component is LODGroup)) Object.DestroyImmediate(component);
                foreach (var canvas in instance.GetComponentsInChildren<Canvas>(true)) Object.DestroyImmediate(canvas.gameObject);
                var rig = instance.GetComponentInChildren<Animator>(true);
                var hips = rig.GetBoneTransform(HumanBodyBones.Hips);
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                    if (!(renderer is SkinnedMeshRenderer) && !(name != "TakedownPreviewGuard" && renderer is MeshRenderer && hips != null && renderer.transform.IsChildOf(hips)))
                        Object.DestroyImmediate(renderer);
                foreach (var group in instance.GetComponentsInChildren<LODGroup>(true)) group.ForceLOD(0);
                foreach (var part in instance.GetComponentsInChildren<Transform>(true)) part.gameObject.tag = "Untagged";
                instance.name = name; instance.SetActive(true);
                instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); instance.transform.localScale = Vector3.one;
                var animator = instance.GetComponentInChildren<Animator>(true); animator.enabled = true; animator.runtimeAnimatorController = null;
                return PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { Object.DestroyImmediate(instance); }
        }
        static TakedownShopMove[] Moves()
        {
            string[] names = { "GRAB FLIP STAB", "HEAD STOMP", "REVERSE DDT", "SPIN STAB", "NECK BREAK", "KARATE CHOP KO", "SLEEPER CHOKE", "CLAVICLE STAB" };
            string[] states = { "Knife_Stealth_GrabFlipStab", "H2H_Stealth_GrabFlipHeadStomp", "H2H_Stealth_ReverseDDT", "Knife_Stealth_SpinStab", "H2H_Stealth_NeckBreak", "H2H_Stealth_KarateChopKO", "H2H_Stealth_SleeperChoke", "Knife_Stealth_ClavicleStabDown" };
            var attacker = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
            var victim = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
            return states.Select((state, i) => {
                string a = "Paired_" + state + "_Att", v = "Paired_" + state + "_Vic";
                var ac = attacker.animationClips.FirstOrDefault(c => c.name == a);
                var vc = victim.animationClips.FirstOrDefault(c => c.name == v);
                // Imported clips can retain source names; resolve by the actual Animator state.
                ac = ac != null ? ac : Clip("Assets/Animation/playerAnim.controller", a);
                vc = vc != null ? vc : Clip("Assets/Animation/enemyAnim.controller", v);
                if (ac == null || vc == null) throw new InvalidOperationException("Missing paired animation: " + a);
                return new TakedownShopMove { animatorId = i + 1, title = names[i], attackerState = a, victimState = v, attackerClip = ac, victimClip = vc,
                    thumbnail = Sprite(i == 5 ? "thumb_karate_chop" : i == 6 ? "thumb_sleeper_choke" : i == 0 || i == 3 || i == 7 ? "thumb_blade_work" : "thumb_reverse_ddt") };
            }).ToArray();
        }
        static AnimationClip Clip(string path, string state)
        {
            var controller = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
            return controller.layers[0].stateMachine.states.FirstOrDefault(s => s.state.name == state).state?.motion as AnimationClip;
        }
    }
}
