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
            var sceneLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            var originalMasks = new int[sceneLights.Length];
            for (int i = 0; i < sceneLights.Length; i++) originalMasks[i] = sceneLights[i].cullingMask;
            menu.ReducedMotion = true;
            menu.OnAction("Shop"); var wait = WaitFor(menu, "Shop"); while (wait.MoveNext()) yield return wait.Current;
            var takedowns = Object.FindFirstObjectByType<SixPathStudios.TakedownsUI.TakedownShopView>();
            takedowns.design.Find("TabBUNDLES").GetComponent<Button>().onClick.Invoke();
            wait = WaitFor(menu, "Bundles"); while (wait.MoveNext()) yield return wait.Current;
            var view = Object.FindFirstObjectByType<BundleShopView>();
            Check(view != null && view.catalog.bundles.Length == 3, "Imported bundle catalog loads all three cards");
            Check(!takedowns.gameObject.activeInHierarchy && takedowns.preview.output.texture == null, "Bundles releases the takedown preview");
            Check(!Object.FindFirstObjectByType<WeaponSelector>().enabled && !Object.FindFirstObjectByType<CharacterSelector>().enabled, "Bundle controls own input without legacy selector swipes");
            foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
                Check(label.font != null && label.font.name.StartsWith("BarlowCondensed-"), "Barlow Condensed: " + label.name);
            Check(view.design.Find("WalletBalance").GetComponent<TMP_Text>().text == CurrencyManager.Instance.CurrentCurrency.ToString("N0"), "Bundle wallet displays the live balance");
            Check(view.transform.Find("Backdrop").GetComponent<Image>().sprite == null && view.design.Find("HeroArtwork") == null,
                "Bundle backdrop contains no static background or character overlay");
            Check(view.preview.Stage.transform.Find(view.preview.environmentPrefab.name + "(Clone)") != null,
                "The actual takedown outpost renders behind the character");
            Check(!view.preview.PreviewCamera.orthographic && view.modelOutput.texture.width == 1920,
                "Character and environment share a 1920-pixel perspective render");
            Directory.CreateDirectory("Library/BundleShopValidation");
            var retainedStage = view.preview.Stage; var retainedTexture = view.modelOutput.texture;
            for (int i = 0; i < 3; i++)
            {
                Button(view, "BundleCard" + i).onClick.Invoke(); yield return .25f;
                Check(view.design.Find("RightTitle").GetComponent<TMP_Text>().text == view.catalog.bundles[i].title, "Card updates the title: " + i);
                Check(((RectTransform)view.design.Find("BundleSelection")).anchoredPosition == ((RectTransform)view.design.Find("BundleCard" + i)).anchoredPosition, "Selection outline follows card: " + i);
                if (i == 0)
                {
                    Check(view.catalog.CanPurchase(i) && view.catalog.bundles[i].coinPrice == 800, "Scout retains its 800-coin purchase");
                    Check(view.catalog.bundles[i].bonusCoins == 100 && view.design.Find("InclusionName1").GetComponent<TMP_Text>().text == "100 BONUS COINS", "Scout includes 100 bonus coins");
                    Check(view.design.Find("BundleBenefit").GetComponent<TMP_Text>().text.Contains("100 BONUS COINS"), "Scout summary displays the coin bonus");
                }
                else
                {
                    Check(view.catalog.bundles[i].requiresRealMoney && view.catalog.bundles[i].coinPrice < 0 && !view.catalog.CanPurchase(i), "Premium bundle requires real money and has no coin price: " + i);
                    Check(view.design.Find("Price").GetComponent<TMP_Text>().text == "UNAVAILABLE" && view.design.Find("BuyLabel").GetComponent<TMP_Text>().text == "UNAVAILABLE" && !Button(view, "BuyButton").interactable, "Premium price and buy control remain unavailable: " + i);
                    Check(view.design.Find("BundlePrice" + i).GetComponent<TMP_Text>().text == "UNAVAILABLE", "Premium carousel card remains unavailable: " + i);
                    Check(view.catalog.bundles[i].bonusCoins == (i == 1 ? 500 : 1000), "Premium package retains bonus coins: " + i);
                    Check(view.design.Find("InclusionName2").GetComponent<TMP_Text>().text.Contains("BONUS COINS"), "Bonus coins are displayed as package contents: " + i);
                }
                Check(view.catalog.bundles[i].characterId == new[] { "lowtide", "switch", "kairo" }[i] &&
                    (i == 0 || view.catalog.bundles[i].additionalCharacterIds[0] == (i == 1 ? "papyrus" : "rook")), "Bundle uses the requested roster: " + i);
                Check(view.preview.Actors.Count == (i == 0 ? 1 : 2), "Bundle previews every included character: " + i);
                Check(view.modelOutput.texture != null && view.catalog.bundles[i].previewPrefab != null, "Real character preview loads: " + view.catalog.bundles[i].characterId);
                Check(view.preview.Stage == retainedStage && view.modelOutput.texture == retainedTexture,
                    "Changing bundle reuses the outpost, camera and render target: " + i);
                ScreenCapture.CaptureScreenshot("Library/BundleShopValidation/Inspect-" + i + ".png"); yield return .2f;
                foreach (var actor in view.preview.Actors)
                {
                    var animator = actor.GetComponentInChildren<Animator>();
                    report.AppendLine("GROUND " + actor.name + " root=" + actor.transform.localPosition + " head=" + animator.GetBoneTransform(HumanBodyBones.Head).position + " foot=" + animator.GetBoneTransform(HumanBodyBones.LeftFoot).position + " mesh=" + BundleShopPreview.LowestVertex(actor));
                    foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                    {
                        var point = view.preview.PreviewCamera.WorldToViewportPoint(animator.GetBoneTransform(bone).position);
                        Check(point.x > .20f && point.x < .70f && point.y > .14f && point.y < .94f && point.z > 0,
                            "Character stays inside the display area: " + actor.name + " " + bone + " viewport=" + point.ToString("F3"));
                    }
                    float clearance = BundleShopPreview.LowestVertex(actor) - view.preview.Stage.transform.position.y;
                    Check(clearance >= -.01f && clearance < .06f, "Actual shoe soles meet the apron: " + actor.name + " clearance=" + clearance.ToString("F4"));
                }
                for (int turn = 0; turn < 8; turn++)
                {
                    view.preview.Rotate(); yield return .12f;
                    foreach (var actor in view.preview.Actors)
                        Check(BundleShopPreview.LowestVertex(actor) >= view.preview.Stage.transform.position.y - .01f,
                            "Shoes stay above ground during idle and rotation: " + actor.name + " turn=" + turn);
                }
                ScreenCapture.CaptureScreenshot("Library/BundleShopValidation/Bundle-" + i + ".png"); yield return .2f;
                Check(!view.design.Find("Price").GetComponent<TMP_Text>().text.Contains("$") && !view.design.Find("BundlePrice" + i).GetComponent<TMP_Text>().text.Contains("$"), "Sample dollar prices are replaced: " + i);
            }
            Button(view, "CarouselNext").onClick.Invoke();
            Check(view.design.Find("RightTitle").GetComponent<TMP_Text>().text == view.catalog.bundles[0].title, "Next wraps to Scout Kit");
            Button(view, "CarouselPrevious").onClick.Invoke();
            Check(view.design.Find("RightTitle").GetComponent<TMP_Text>().text == view.catalog.bundles[2].title, "Previous wraps to Operator Pack");
            view.SelectBundle(1);
            var previewCamera = view.preview.PreviewCamera;
            Quaternion initialRotation = view.preview.Actor.transform.localRotation;
            Vector3 cameraPosition = previewCamera.transform.position;
            Quaternion cameraRotation = previewCamera.transform.rotation;
            Button(view, "PreviewButton").onClick.Invoke(); yield return .25f;
            Check(Quaternion.Angle(initialRotation, view.preview.Actor.transform.localRotation) > 10, "Preview button rotates the character in the outpost");
            Check(previewCamera.transform.position == cameraPosition && previewCamera.transform.rotation == cameraRotation,
                "Character rotation preserves the 3D background composition");
            for (int i = 0; i < 7; i++) Button(view, "PreviewButton").onClick.Invoke(); yield return .25f;
            Check(Quaternion.Angle(initialRotation, view.preview.Actor.transform.localRotation) < 1, "Full rotation returns to the original view");
            Time.timeScale = 0;
            var idle = view.preview.Actor.GetComponentInChildren<Animator>();
            float phase = idle.GetCurrentAnimatorStateInfo(0).normalizedTime;
            yield return .3f;
            Check(idle.GetCurrentAnimatorStateInfo(0).normalizedTime > phase, "Idle animation continues on the 3D stage while time is paused");
            Time.timeScale = previousScale;
            Canvas.ForceUpdateCanvases();
            var hits = new List<RaycastResult>(); var corners = new Vector3[4];
            ((RectTransform)Button(view, "BundleCard1").transform).GetWorldCorners(corners);
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * .5f) }, hits);
            report.AppendLine("RAYCAST: " + string.Join(", ", hits.ConvertAll(hit => hit.gameObject.name)));
            Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == Button(view, "BundleCard1"), "Pointer reaches bundle card through artwork and selection outline");
            Directory.CreateDirectory("Library/BundleShopValidation");
            ScreenCapture.CaptureScreenshot("Library/BundleShopValidation/Bundles.png"); yield return .5f;
            Button(view, "TabWEAPONS").onClick.Invoke(); wait = WaitFor(menu, "Weapons"); while (wait.MoveNext()) yield return wait.Current;
            Check(!view.gameObject.activeInHierarchy && Object.FindFirstObjectByType<WeaponSelector>().enabled, "Weapons tab restores existing weapon selector");
            Check(view.preview.Stage == null && view.modelOutput.texture == null, "Leaving Bundles releases its 3D environment and render target");
            bool restored = true;
            for (int i = 0; i < sceneLights.Length; i++) if (sceneLights[i] != null) restored &= sceneLights[i].cullingMask == originalMasks[i];
            Check(restored, "Leaving the outpost restores menu light masks");
            takedowns.design.Find("TabBUNDLES").GetComponent<Button>().onClick.Invoke(); wait = WaitFor(menu, "Bundles"); while (wait.MoveNext()) yield return wait.Current;
            Button(view, "TabTAKEDOWNS").onClick.Invoke(); wait = WaitFor(menu, "Shop"); while (wait.MoveNext()) yield return wait.Current;
            Check(takedowns.preview.output.texture != null, "Takedowns tab restores paired preview");
            Check(GameObject.Find("Bundle Shop Preview Stage") == null, "Switching to Takedowns removes the Bundles stage");
            menu.OnAction("ShopBundles"); wait = WaitFor(menu, "Bundles"); while (wait.MoveNext()) yield return wait.Current;
            view.backButton.onClick.Invoke(); wait = WaitFor(menu, "Home"); while (wait.MoveNext()) yield return wait.Current;
            Check(!view.gameObject.activeInHierarchy && view.modelOutput.texture == null, "Main Menu closes Bundles and releases previews");
            menu.OnAction("ShopBundles"); wait = WaitFor(menu, "Bundles"); while (wait.MoveNext()) yield return wait.Current;
            menu.OnAction("Back"); wait = WaitFor(menu, "Home"); while (wait.MoveNext()) yield return wait.Current;
            Check(!view.gameObject.activeInHierarchy, "Shared Back/Escape action returns Home");
            report.AppendLine("COMPLETE: Bundle UI checks passed without purchasing.");
        }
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
