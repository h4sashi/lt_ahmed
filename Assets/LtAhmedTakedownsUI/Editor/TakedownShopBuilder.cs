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
                    new TakedownShopPack { id = "silent_approach", title = "SILENT APPROACH", coinPrice = 3000, moves = new[] { moves[1], moves[4] } },
                    new TakedownShopPack { id = "close_quarters", title = "CLOSE QUARTERS", moves = new[] { moves[2], moves[5] } },
                    new TakedownShopPack { id = "blade_work", title = "BLADE WORK", moves = new[] { moves[0], moves[3], moves[7] } }
                };
                AssetDatabase.CreateAsset(catalog, Output + "/TakedownShopCatalog.asset");
            }
            GameObject attacker = Model("Assets/Prefabs/PlayableCharacters/Ahmed.prefab", "TakedownPreviewAhmed");
            GameObject victim = Model("Assets/Prefabs/Terrorist.prefab", "TakedownPreviewGuard");
            // The page draws itself from the shared Cold State parts when it opens.
            var root = new GameObject("LtAhmed Takedown Shop", typeof(RectTransform), typeof(TakedownShopView));
            try
            {
                var view = root.GetComponent<TakedownShopView>(); view.catalog = catalog; NewMenuManager.Stretch((RectTransform)root.transform);
                view.preview = root.AddComponent<TakedownShopPreview>(); view.preview.attackerPrefab = attacker; view.preview.victimPrefab = victim;
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, Output + "/LtAhmedTakedownShop.prefab");
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Sprite Sprite(string name)
        {
            string directory = name == "outpost_backdrop" ? "Backgrounds" : name.StartsWith("thumb_") ? "ReferenceArt" : "Sprites";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/" + directory + "/" + name + ".png");
            if (sprite == null) throw new InvalidOperationException("Missing imported sprite: " + name);
            return sprite;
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
