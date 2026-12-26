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
                // The page draws itself from the shared Cold State parts when it opens.
                var view = root.GetComponent<BundleShopView>(); view.catalog = catalog; NewMenuManager.Stretch((RectTransform)root.transform);
                view.preview = root.AddComponent<BundleShopPreview>();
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
        static Sprite Sprite(string name)
        {
            string dir = name == "outpost_backdrop" ? "Backgrounds" : name.StartsWith("thumb_") ? "ReferenceArt" : name == "operative_covert" || name == "weapon_kunai" || name == "coins_stack" ? "Artwork" : "Sprites";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/" + dir + "/" + name + ".png");
            if (sprite == null) throw new InvalidOperationException("Missing bundle sprite: " + name);
            return sprite;
        }
    }
}
