using System;
using System.Collections;
using System.IO;
using System.Text;
using SixPathStudios.TakedownsUI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Request-based verification in the open Game_Menu scene. Never spends the user's coins.
[InitializeOnLoad]
public static class TakedownShopValidation
{
    static IEnumerator run;
    static double next;
    static readonly StringBuilder report = new StringBuilder();
    static EditorWindow gameView, previousWindow;
    static bool wasMaximized, previousRunInBackground;
    static float previousTimeScale;
    static TakedownShopValidation() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists("Library/TakedownShopValidate.request"))
        {
            File.Delete("Library/TakedownShopValidate.request");
            SessionState.SetString("TakedownShop.PreviousStartScene", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Game_Menu.unity");
            SessionState.SetBool("TakedownShop.Validate", true); EditorApplication.isPlaying = true; return;
        }
        if (!EditorApplication.isPlaying || !SessionState.GetBool("TakedownShop.Validate", false)) return;
        EditorApplication.QueuePlayerLoopUpdate();
        if (run == null) { report.Clear(); run = Validate(); next = EditorApplication.timeSinceStartup + 3; }
        if (EditorApplication.timeSinceStartup < next) return;
        try
        {
            if (run.MoveNext()) next = EditorApplication.timeSinceStartup + (run.Current is float delay ? delay : .1f);
            else Finish();
        }
        catch (Exception error) { report.AppendLine("FAIL: " + error); Finish(); }
    }
    static void Check(bool valid, string message) { if (!valid) throw new Exception(message); report.AppendLine("PASS: " + message); File.WriteAllText("Library/TakedownShopValidation.txt", report.ToString()); }
    static Button Button(TakedownShopView view, string name) => view.design.Find(name).GetComponent<Button>();
    static IEnumerator Validate()
    {
        Directory.CreateDirectory("Library/TakedownShopValidation");
        previousTimeScale = Time.timeScale;
        previousRunInBackground = Application.runInBackground;
        Application.runInBackground = true;
        previousWindow = EditorWindow.focusedWindow;
        gameView = EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
        wasMaximized = gameView.maximized; gameView.Show(); gameView.Focus(); gameView.maximized = true;
        yield return 1f;
        var sceneLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        var lightMasks = new int[sceneLights.Length];
        for (int light = 0; light < sceneLights.Length; light++) lightMasks[light] = sceneLights[light].cullingMask;
        var menu = Object.FindFirstObjectByType<NewMenuManager>();
        Check(menu != null && menu.CurrentPage == "Home", "Existing menu starts at Home");
        menu.ReducedMotion = true; menu.OnAction("Shop");
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Shop" || menu.IsTransitioning); wait++) yield return .1f;
        var view = Object.FindFirstObjectByType<TakedownShopView>();
        Check(menu.CurrentPage == "Shop" && view != null && view.gameObject.activeInHierarchy, "Shop opens the imported takedown screen (page=" + menu.CurrentPage + ", transition=" + menu.IsTransitioning + ", view=" + (view != null) + ")");
        yield return .3f;
        ScreenCapture.CaptureScreenshot("Library/TakedownShopValidation/CinemaOpening.png"); yield return .2f;
        Check(view.catalog.packs.Length == 3 && view.catalog.packs[0].coinPrice == 600 && view.catalog.packs[1].coinPrice < 0 && view.catalog.packs[2].coinPrice < 0,
            "Coin catalog preserves 600 coins and leaves both unconfigured prices unavailable");
        Check(!Button(view, "BuyButton").interactable && !view.design.Find("Price").GetComponent<TMP_Text>().text.Contains("$"), "Unconfigured pack cannot charge sample dollar price");
        Check(view.design.Find("WalletBalance").GetComponent<TMP_Text>().text == CurrencyManager.Instance.CurrentCurrency.ToString("N0"), "Wallet matches the existing shop balance");
        Check(!Object.FindFirstObjectByType<WeaponSelector>().enabled, "Weapon swipes are disabled while takedown controls are active");
        Time.timeScale = 0;
        for (int i = 0; i < 3; i++)
        {
            var previousStage = GameObject.Find("Takedown Shop Preview Stage");
            view.SelectPack(i); yield return .2f;
            Check(previousStage == GameObject.Find("Takedown Shop Preview Stage"), "Switching packs reuses actors and the outpost");
            for (int j = 0; j < view.catalog.packs[i].moves.Length; j++)
            {
                view.SelectMove(j); yield return .1f;
                Check(view.preview.output.texture != null && view.preview.Playing, "Real paired preview loads: " + view.catalog.packs[i].moves[j].title);
                Check(!view.preview.PreviewCamera.orthographic && view.preview.output.texture.width == 1920,
                    "Full-scene perspective preview uses a 1920-pixel render target");
                Check(GameObject.Find("Takedown Shop Preview Stage").transform.Find(view.preview.environmentPrefab.name + "(Clone)") != null,
                    "Characters share the real 3D outpost and its lighting");
                var actors = GameObject.Find("Takedown Shop Preview Stage").GetComponentsInChildren<Animator>();
                float Leg(Animator actor) => Vector3.Distance(actor.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position, actor.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position)
                    + Vector3.Distance(actor.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position, actor.GetBoneTransform(HumanBodyBones.LeftFoot).position);
                Check(Leg(actors[0]) / Leg(actors[1]) > .8f && Leg(actors[0]) / Leg(actors[1]) < 1.25f, "Retargeted actors retain comparable human proportions");
                Vector2 contactWindow = PairedTakedownAlignmentSetup.ContactWindow(view.catalog.packs[i].moves[j].animatorId - 1);
                view.preview.Seek((contactWindow.x + contactWindow.y) * .5f);
                Vector3 contactA = PairedTakedownAlignmentSetup.Contact(actors[0], view.catalog.packs[i].moves[j].animatorId - 1, true);
                Vector3 contactV = PairedTakedownAlignmentSetup.Contact(actors[1], view.catalog.packs[i].moves[j].animatorId - 1, false);
                report.AppendLine("CONTACT " + view.catalog.packs[i].moves[j].title + " distance=" + Vector3.Distance(contactA, contactV).ToString("F3"));
                Check(Vector3.Distance(contactA, contactV) < .65f, "The paired action keeps its anatomical contact");
                view.preview.Seek(0);
                var heads = new Vector3[actors.Length];
                for (int actor = 0; actor < actors.Length; actor++) heads[actor] = actors[actor].GetBoneTransform(HumanBodyBones.Head).position;
                var retainedStage = GameObject.Find("Takedown Shop Preview Stage");
                var retainedTexture = view.preview.output.texture;
                view.preview.Seek(.4f); Check(Mathf.Abs(view.preview.Progress - .4f) < .01f, "Timeline seeks both animations");
                bool clean = true;
                foreach (var renderer in GameObject.Find("Takedown Shop Preview Stage").GetComponentsInChildren<Renderer>())
                    clean &= !(renderer is ParticleSystemRenderer) && !renderer.name.ToLowerInvariant().Contains("minimap");
                Check(clean, "Outpost stage excludes gameplay markers and particles");
                for (int actor = 0; actor < actors.Length; actor++)
                    Check(Vector3.Distance(heads[actor], actors[actor].GetBoneTransform(HumanBodyBones.Head).position) > .001f, "Preview samples moving actor bones");
                view.preview.Toggle(); Check(!view.preview.Playing, "Pause stops the preview");
                ScreenCapture.CaptureScreenshot("Library/TakedownShopValidation/Move-" + view.catalog.packs[i].moves[j].animatorId + ".png");
                Vector3 pausedHead = actors[0].GetBoneTransform(HumanBodyBones.Head).position;
                Vector3 pausedCamera = view.preview.PreviewCamera.transform.position;
                yield return .15f;
                Check(Vector3.Distance(pausedHead, actors[0].GetBoneTransform(HumanBodyBones.Head).position) < .0001f &&
                    Vector3.Distance(pausedCamera, view.preview.PreviewCamera.transform.position) < .0001f, "Pause freezes animation and cinematic camera");
                view.preview.Seek(.6f); view.preview.Seek(.4f);
                Check(Vector3.Distance(pausedHead, actors[0].GetBoneTransform(HumanBodyBones.Head).position) < .002f &&
                    Vector3.Distance(pausedCamera, view.preview.PreviewCamera.transform.position) < .002f, "Seeking returns to the same pose and camera without drift");
                view.preview.Replay(); Check(view.preview.Playing && view.preview.Progress < .01f, "Replay restarts the pair");
                yield return .25f;
                Check(view.preview.Progress > .01f && Vector3.Distance(pausedCamera, view.preview.PreviewCamera.transform.position) > .001f,
                    "Continuous animation advances with cinematic camera movement");
                view.preview.Toggle();
                bool framed = true;
                for (int phase = 0; phase <= 4; phase++)
                {
                    view.preview.Seek(phase / 4f);
                    foreach (var actor in actors)
                        foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                        {
                            Vector3 point = view.preview.PreviewCamera.WorldToViewportPoint(actor.GetBoneTransform(bone).position);
                            framed &= point.x > .16f && point.x < .70f && point.y > .17f && point.y < .96f && point.z > 0;
                        }
                }
                Check(framed, "Entire action stays above playback controls and clear of the purchase panel");
                Check(retainedStage == GameObject.Find("Takedown Shop Preview Stage") && retainedTexture == view.preview.output.texture,
                    "Playback and seeking retain the stage and render target");
            }
        }
        Check(Object.FindObjectsByType<TakedownShopPreview>(FindObjectsSortMode.None).Length == 1, "One preview owns the product stage");
        view.SelectPack(1); yield return .1f;
        view.preview.Replay(); view.preview.Seek(.99f); yield return .15f;
        Check(!view.preview.Playing && view.preview.Progress >= .999f, "Automatic playback holds the finished action");
        yield return .95f;
        Check(view.preview.Playing && view.preview.Progress < .7f, "Automatic playback repeats after its finishing hold");
        view.preview.Toggle(); view.preview.Seek(.35f);
        yield return 1f;
        Check(!view.preview.Playing && Mathf.Abs(view.preview.Progress - .35f) < .001f, "Manual pause and scrub suppress automatic looping");
        yield return .2f;
        Canvas.ForceUpdateCanvases();
        var hits = new System.Collections.Generic.List<RaycastResult>();
        var corners = new Vector3[4]; ((RectTransform)Button(view, "MoveRow0").transform).GetWorldCorners(corners);
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * .5f) }, hits);
        Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == Button(view, "MoveRow0"), "Pointer reaches the move row through decorative artwork");
        Directory.CreateDirectory("Library/TakedownShopValidation");
        ScreenCapture.CaptureScreenshot("Library/TakedownShopValidation/Takedowns.png"); yield return .5f;
        for (int phase = 0; phase <= 4; phase++)
        {
            view.preview.Seek(phase / 4f);
            var camera = view.preview.PreviewCamera;
            var positions = new StringBuilder();
            foreach (var actor in GameObject.Find("Takedown Shop Preview Stage").GetComponentsInChildren<Animator>())
                positions.Append(actor.name + " head=" + camera.WorldToViewportPoint(actor.GetBoneTransform(HumanBodyBones.Head).position).ToString("F3")
                    + " foot=" + camera.WorldToViewportPoint(actor.GetBoneTransform(HumanBodyBones.LeftFoot).position).ToString("F3") + " ");
            report.AppendLine("POSE " + phase / 4f + ": " + positions);
            yield return .1f;
            ScreenCapture.CaptureScreenshot("Library/TakedownShopValidation/Pose" + phase + ".png"); yield return .2f;
        }
        Time.timeScale = previousTimeScale;
        Button(view, "TabWEAPONS").onClick.Invoke();
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Weapons" || menu.IsTransitioning); wait++) yield return .1f;
        Check(menu.CurrentPage == "Weapons" && Object.FindFirstObjectByType<WeaponSelector>().enabled, "Weapons tab reuses the existing shop selector");
        Check(view.preview.output.texture == null && !view.design.Find("PurchasePanel").gameObject.activeSelf, "Leaving takedowns releases preview resources and reveals the weapon shop");
        bool restored = true;
        for (int light = 0; light < sceneLights.Length; light++)
            if (sceneLights[light] != null) restored &= sceneLights[light].cullingMask == lightMasks[light];
        Check(restored, "Leaving the stage restores every menu light mask");
        ScreenCapture.CaptureScreenshot("Library/TakedownShopValidation/Weapons.png"); yield return .5f;
        Button(view, "TabTAKEDOWNS").onClick.Invoke();
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Shop" || menu.IsTransitioning); wait++) yield return .1f;
        Check(menu.CurrentPage == "Shop" && view.preview.output.texture != null, "Takedowns tab restores its preview");
        Button(view, "TabBUNDLES").onClick.Invoke();
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Bundles" || menu.IsTransitioning); wait++) yield return .1f;
        var bundles = Object.FindFirstObjectByType<SixPathStudios.BundlesUI.BundleShopView>();
        Check(menu.CurrentPage == "Bundles" && bundles != null && bundles.gameObject.activeInHierarchy, "Bundles tab opens the imported Bundles screen");
        Check(view.preview.output.texture == null, "Bundles releases the takedown stage");
        bundles.backButton.onClick.Invoke();
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Home" || menu.IsTransitioning); wait++) yield return .1f;
        menu.OnAction("Shop");
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Shop" || menu.IsTransitioning); wait++) yield return .1f;
        view.backButton.onClick.Invoke();
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Home" || menu.IsTransitioning); wait++) yield return .1f;
        Check(menu.CurrentPage == "Home" && !view.gameObject.activeInHierarchy && view.preview.output.texture == null, "Main Menu returns home and releases previews");
    }
    static void Finish()
    {
        File.WriteAllText("Library/TakedownShopValidation.txt", report.ToString());
        SessionState.SetBool("TakedownShop.Validate", false); run = null;
        if (gameView != null) gameView.maximized = wasMaximized;
        if (previousWindow != null) previousWindow.Focus();
        gameView = previousWindow = null;
        Application.runInBackground = previousRunInBackground;
        Time.timeScale = previousTimeScale;
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString("TakedownShop.PreviousStartScene", ""));
        EditorApplication.isPlaying = false;
        Debug.Log(report.ToString());
    }
}
