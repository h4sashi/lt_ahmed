using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.BundlesUI.Editor
{
    // Uses the real menu without purchasing or changing the user's saved wallet.
    [InitializeOnLoad]
    public static class BundleShopValidation
    {
        static IEnumerator run;
        static double next;
        static readonly StringBuilder report = new StringBuilder();
        static float previousScale;
        static bool previousBackground, wasMaximized;
        static EditorWindow gameView;
        static BundleShopValidation() { EditorApplication.update += Tick; }
        static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists("Library/BundleShopValidate.request"))
            {
                File.Delete("Library/BundleShopValidate.request");
                SessionState.SetString("BundleShop.PreviousStartScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Game_Menu.unity");
                SessionState.SetBool("BundleShop.Validate", true); EditorApplication.isPlaying = true; return;
            }
            if (!EditorApplication.isPlaying || !SessionState.GetBool("BundleShop.Validate", false)) return;
            EditorApplication.QueuePlayerLoopUpdate();
            if (run == null) { report.Clear(); previousScale = Time.timeScale; previousBackground = Application.runInBackground; Application.runInBackground = true; run = Validate(); next = EditorApplication.timeSinceStartup + 3; }
            if (EditorApplication.timeSinceStartup < next) return;
            try { if (run.MoveNext()) next = EditorApplication.timeSinceStartup + (run.Current is float delay ? delay : .1f); else Finish(); }
            catch (Exception error) { report.AppendLine("FAIL: " + error); Finish(); }
        }
        static void Check(bool valid, string message)
        {
            if (!valid) throw new Exception(message);
            report.AppendLine("PASS: " + message); File.WriteAllText("Library/BundleShopValidation.txt", report.ToString());
        }
        static Button Button(BundleShopView view, string name) => view.design.Find(name).GetComponent<Button>();
        static IEnumerator WaitFor(NewMenuManager menu, string page)
        {
            for (int i = 0; i < 100 && (menu.CurrentPage != page || menu.IsTransitioning); i++) yield return .1f;
            Check(menu.CurrentPage == page && !menu.IsTransitioning, "Menu reaches " + page);
        }
        static IEnumerator Validate()
        {
            gameView = EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
            wasMaximized = gameView.maximized; gameView.Show(); gameView.Focus(); gameView.maximized = true;
            yield return 1f;
            var menu = Object.FindFirstObjectByType<NewMenuManager>();
            Check(menu != null && menu.CurrentPage == "Home", "Menu starts at Home");
            menu.ReducedMotion = true;
            menu.OnAction("Shop"); var wait = WaitFor(menu, "Shop"); while (wait.MoveNext()) yield return wait.Current;
            var takedowns = Object.FindFirstObjectByType<SixPathStudios.TakedownsUI.TakedownShopView>();
            takedowns.design.Find("TabBUNDLES").GetComponent<Button>().onClick.Invoke();
            wait = WaitFor(menu, "Bundles"); while (wait.MoveNext()) yield return wait.Current;
            var view = Object.FindFirstObjectByType<BundleShopView>();
            Check(view != null && view.catalog.bundles.Length == 3, "Imported bundle catalog loads all three cards");
            Check(!takedowns.gameObject.activeInHierarchy && takedowns.preview.PreviewCamera == null, "Bundles releases the takedown preview");
            foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
                Check(label.font != null && label.font.name.StartsWith("BarlowCondensed-"), "Barlow Condensed: " + label.name);
            Check(view.design.Find("WalletBalance").GetComponent<TMP_Text>().text == CurrencyManager.Instance.CurrentCurrency.ToString("N0"), "Bundle wallet displays the live balance");
            Directory.CreateDirectory("Library/BundleShopValidation");
            var stage = view.preview.Stage; var picture = view.preview.PreviewCamera.targetTexture;
            Check(stage != null && picture != null && picture.width <= 1688, "The operatives stand in the container lane");
            for (int i = 0; i < 3; i++)
            {
                view.BundleTile(i).onClick.Invoke(); yield return .25f;
                var bundle = view.catalog.bundles[i]; string sku = "bundle:" + bundle.id;
                Check(view.Selected == i, "Tile selects its bundle: " + i);
                var offer = SleepySailor.Economy.GameShop.Product(sku);
                Check(offer != null && offer.priceKobo == new long[] {150000, 200000, 250000}[i], "Bundle price follows the approved range: " + i);
                Check(bundle.requiresRealMoney && bundle.coinPrice < 0, "Bundles use website cash checkout: " + i);
                Check(bundle.bonusCoins == new[] {100, 200, 300}[i], "Existing coin bonuses remain intact: " + i);
                Check(bundle.takedownPackId == new[] {"silent_approach", "close_quarters", "blade_work"}[i], "Matching takedown pack is included: " + i);
                string listed = string.Join("|", Array.ConvertAll(view.design.Find("Contents").GetComponentsInChildren<TMP_Text>(), text => text.text)).ToUpperInvariant();
                Check(listed.Contains(bundle.takedownPackId.Replace("_", " ").ToUpperInvariant()), "Paid pack is listed before the price: " + i);
                Check(listed.Contains(bundle.bonusCoins + " COINS"), "Coins are listed before the price: " + i);
                Check(bundle.characterId == new[] { "lowtide", "switch", "kairo" }[i] &&
                    (i == 0 || bundle.additionalCharacterIds[0] == (i == 1 ? "papyrus" : "rook")), "Bundle uses the requested roster: " + i);
                Check(bundle.previewPrefab != null && view.preview.Actors.Count == (i == 0 ? 1 : 2), "Bundle previews every included character: " + i);
                Check(view.preview.Stage == stage && view.preview.PreviewCamera.targetTexture == picture, "Changing bundle reuses the scene, camera and picture: " + i);
                foreach (var actor in view.preview.Actors)
                {
                    var animator = actor.GetComponentInChildren<Animator>();
                    foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                    {
                        var point = view.preview.PreviewCamera.WorldToViewportPoint(animator.GetBoneTransform(bone).position);
                        Check(point.x > .20f && point.x < .72f && point.y > .1f && point.y < .97f && point.z > 0,
                            "Character stays clear of the contents: " + actor.name + " " + bone + " viewport=" + point.ToString("F3"));
                    }
                    float clearance = BundleShopPreview.LowestVertex(actor) - stage.transform.position.y;
                    Check(clearance >= -.03f && clearance < .06f, "Shoe soles meet the ground: " + actor.name + " clearance=" + clearance.ToString("F4"));
                }
                ScreenCapture.CaptureScreenshot("Library/BundleShopValidation/Bundle-" + i + ".png"); yield return .2f;
                Check(!view.BuyButton.GetComponentInChildren<TMP_Text>().text.Contains("$"), "No sample dollar price is shown: " + i);
            }
            view.SelectBundle(1);
            var camera = view.preview.PreviewCamera; var subject = view.preview.Actor.transform.parent;
            var turn = subject.localRotation; var eye = camera.transform.position;
            view.preview.Rotate(); Check(Quaternion.Angle(turn, subject.localRotation) > 10, "Dragging turns the operatives");
            Check(Vector3.Distance(camera.transform.position, eye) < .001f, "Turning leaves the camera where it is");
            Time.timeScale = 0; var idle = view.preview.Actor.GetComponentInChildren<Animator>(); float phase = idle.GetCurrentAnimatorStateInfo(0).normalizedTime;
            yield return .3f; Check(idle.GetCurrentAnimatorStateInfo(0).normalizedTime > phase, "Idle animation continues while time is paused");
            Time.timeScale = previousScale; Canvas.ForceUpdateCanvases();
            var hits = new List<RaycastResult>(); var corners = new Vector3[4]; ((RectTransform)view.BundleTile(1).transform).GetWorldCorners(corners);
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * .5f) }, hits);
            Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == view.BundleTile(1), "Pointer reaches the bundle tile through its picture");
            Button(view, "TabWEAPONS").onClick.Invoke(); wait = WaitFor(menu, "Weapons"); while (wait.MoveNext()) yield return wait.Current;
            Check(!view.gameObject.activeInHierarchy && view.preview.Stage == null, "Leaving Bundles releases its 3D scene");
            Button2(takedowns, "TabBUNDLES").onClick.Invoke(); wait = WaitFor(menu, "Bundles"); while (wait.MoveNext()) yield return wait.Current;
            Button(view, "TabTAKEDOWNS").onClick.Invoke(); wait = WaitFor(menu, "Shop"); while (wait.MoveNext()) yield return wait.Current;
            Check(takedowns.preview.Playing, "Takedowns tab restores the paired preview");
            menu.OnAction("ShopBundles"); wait = WaitFor(menu, "Bundles"); while (wait.MoveNext()) yield return wait.Current;
            view.backButton.onClick.Invoke(); wait = WaitFor(menu, "Home"); while (wait.MoveNext()) yield return wait.Current;
            Check(!view.gameObject.activeInHierarchy && view.preview.Stage == null, "Back closes Bundles and releases its preview");
            report.AppendLine("COMPLETE: Bundle UI checks passed without purchasing.");
        }
        static Button Button2(SixPathStudios.TakedownsUI.TakedownShopView view, string name) => view.design.Find(name).GetComponent<Button>();
        static void Finish()
        {
            File.WriteAllText("Library/BundleShopValidation.txt", report.ToString());
            SessionState.SetBool("BundleShop.Validate", false); run = null;
            if (gameView != null) gameView.maximized = wasMaximized;
            Application.runInBackground = previousBackground; Time.timeScale = previousScale;
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("BundleShop.PreviousStartScene", ""));
            EditorApplication.isPlaying = false;
        }
    }
}
