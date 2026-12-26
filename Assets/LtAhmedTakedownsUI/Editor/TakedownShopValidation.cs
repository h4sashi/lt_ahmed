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
        // An open campfire has taken its own layer out of these lights, so put that back into what is expected.
        int stageLayer = SleepySailor.ColdStateUI.ColdStage.Mask, borrowed = StageOpen() ? stageLayer : 0;
        for (int light = 0; light < sceneLights.Length; light++) lightMasks[light] = sceneLights[light].cullingMask | borrowed;
        var menu = Object.FindFirstObjectByType<NewMenuManager>();
        Check(menu != null && menu.CurrentPage == "Home", "Existing menu starts at Home");
        menu.ReducedMotion = true; menu.OnAction("Shop");
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Shop" || menu.IsTransitioning); wait++) yield return .1f;
        var view = Object.FindFirstObjectByType<TakedownShopView>();
        Check(menu.CurrentPage == "Shop" && view != null && view.gameObject.activeInHierarchy, "Shop opens the imported takedown screen (page=" + menu.CurrentPage + ", transition=" + menu.IsTransitioning + ", view=" + (view != null) + ")");
        yield return .3f;
        Check(view.catalog.packs.Length == 3 && view.catalog.packs[0].coinPrice == 3000 && view.catalog.packs[1].coinPrice < 0 && view.catalog.packs[2].coinPrice < 0,
            "Coin catalog keeps 3,000 coins and leaves both unconfigured prices unavailable");
        Check(!view.BuyButton.GetComponentInChildren<TMP_Text>().text.Contains("$"), "No sample dollar price is shown");
        Check(view.design.Find("WalletBalance").GetComponent<TMP_Text>().text == CurrencyManager.Instance.CurrentCurrency.ToString("N0"), "Wallet shows the real balance");
        Time.timeScale = 0;
        for (int i = 0; i < 3; i++)
        {
            var stage = view.preview.PreviewCamera.transform.parent;
            view.SelectPack(i); yield return .2f;
            Check(stage == view.preview.PreviewCamera.transform.parent, "Switching packs reuses the container lane");
            for (int j = 0; j < view.catalog.packs[i].moves.Length; j++)
            {
                view.SelectMove(j); yield return .1f;
                var move = view.catalog.packs[i].moves[j]; var camera = view.preview.PreviewCamera; var picture = camera.targetTexture;
                Check(picture != null && view.preview.Playing, "Real paired preview loads: " + move.title);
                Check(picture.width <= 1688 && !camera.orthographic, "The picture is never drawn larger than the design");
                var actors = stage.GetComponentsInChildren<Animator>();
                Check(actors.Length == 2, "Two people stand in the lane");
                float Leg(Animator actor) => Vector3.Distance(actor.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position, actor.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position)
                    + Vector3.Distance(actor.GetBoneTransform(HumanBodyBones.LeftLowerLeg).position, actor.GetBoneTransform(HumanBodyBones.LeftFoot).position);
                Check(Leg(actors[0]) / Leg(actors[1]) > .8f && Leg(actors[0]) / Leg(actors[1]) < 1.25f, "Retargeted actors retain comparable human proportions");
                Vector2 contactWindow = PairedTakedownAlignmentSetup.ContactWindow(move.animatorId - 1);
                view.preview.Seek((contactWindow.x + contactWindow.y) * .5f);
                float contact = Vector3.Distance(PairedTakedownAlignmentSetup.Contact(actors[0], move.animatorId - 1, true), PairedTakedownAlignmentSetup.Contact(actors[1], move.animatorId - 1, false));
                report.AppendLine("CONTACT " + move.title + " distance=" + contact.ToString("F3"));
                Check(contact < .65f, "The paired action keeps its anatomical contact");
                view.preview.Seek(0); var heads = Array.ConvertAll(actors, actor => actor.GetBoneTransform(HumanBodyBones.Head).position);
                view.preview.Seek(.4f); Check(Mathf.Abs(view.preview.Progress - .4f) < .01f && !view.preview.Playing, "Dragging the bar seeks both animations and waits there");
                for (int actor = 0; actor < actors.Length; actor++)
                    Check(Vector3.Distance(heads[actor], actors[actor].GetBoneTransform(HumanBodyBones.Head).position) > .001f, "Preview samples moving actor bones");
                yield return .1f;
                ScreenCapture.CaptureScreenshot("Library/TakedownShopValidation/Move-" + move.animatorId + ".png");
                Vector3 held = actors[0].GetBoneTransform(HumanBodyBones.Head).position; yield return .15f;
                Check(Vector3.Distance(held, actors[0].GetBoneTransform(HumanBodyBones.Head).position) < .0001f, "Pause freezes the animation");
                view.preview.Seek(.6f); view.preview.Seek(.4f);
                Check(Vector3.Distance(held, actors[0].GetBoneTransform(HumanBodyBones.Head).position) < .002f, "Seeking returns to the same pose without drift");
                view.preview.Replay(); Check(view.preview.Playing && view.preview.Progress < .01f, "Replay restarts the pair");
                yield return .25f; Check(view.preview.Progress > .01f, "Playback advances while the game is paused");
                view.preview.Toggle();
                // Between the left edge and the move cards, above the pack tiles.
                bool framed = true;
                for (int phase = 0; phase <= 4; phase++)
                {
                    view.preview.Seek(phase / 4f);
                    foreach (var actor in actors)
                        foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
                        {
                            Vector3 point = camera.WorldToViewportPoint(actor.GetBoneTransform(bone).position); bool inside = point.x > .1f && point.x < .74f && point.y > .1f && point.y < .97f && point.z > 0;
                            if (!inside) report.AppendLine("OUTSIDE " + move.title + " " + actor.name + " " + bone + " at " + phase / 4f + ": " + point.ToString("F3")); framed &= inside;
                        }
                }
                Check(framed, "The whole action stays clear of the move cards: " + move.title);
                Check(stage == camera.transform.parent && picture == camera.targetTexture, "Playback keeps the same scene and picture");
            }
        }
        view.SelectPack(1); yield return .1f;
        view.preview.Speed = .3f; view.preview.Replay(); yield return .4f; float slow = view.preview.Progress;
        view.preview.Speed = 1; view.preview.Replay(); yield return .4f;
        Check(slow < view.preview.Progress * .6f, "Slow plays the move more slowly");
        // Wait for the natural end: the last pose is held, then the move repeats.
        for (int wait = 0; wait < 150 && view.preview.Playing; wait++) yield return .05f;
        Check(!view.preview.Playing && view.preview.Progress >= .999f, "Automatic playback holds the finished action");
        yield return 1.2f; Check(view.preview.Playing && view.preview.Progress < .9f, "Automatic playback repeats after its finishing hold");
        view.preview.Seek(.35f); yield return 1.2f;
        Check(!view.preview.Playing && Mathf.Abs(view.preview.Progress - .35f) < .001f, "Dragging the bar suppresses automatic looping");
        Canvas.ForceUpdateCanvases();
        var row = Array.Find(view.design.GetComponentsInChildren<Button>(), item => item.name == "MoveRow0");
        var hits = new System.Collections.Generic.List<RaycastResult>(); var corners = new Vector3[4]; ((RectTransform)row.transform).GetWorldCorners(corners);
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * .5f) }, hits);
        Check(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == row, "Pointer reaches the move row through its picture");
        ScreenCapture.CaptureScreenshot("Library/TakedownShopValidation/Takedowns.png"); yield return .5f;
        Time.timeScale = previousTimeScale;
        Button(view, "TabWEAPONS").onClick.Invoke();
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Weapons" || menu.IsTransitioning); wait++) yield return .1f;
        Check(menu.CurrentPage == "Weapons" && !string.IsNullOrEmpty(view.WeaponId) && !view.preview.Playing, "Weapons tab lists the weapons and stops the takedown");
        ScreenCapture.CaptureScreenshot("Library/TakedownShopValidation/Weapons.png"); yield return .5f;
        Button(view, "TabTAKEDOWNS").onClick.Invoke();
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Shop" || menu.IsTransitioning); wait++) yield return .1f;
        Check(menu.CurrentPage == "Shop" && view.preview.Playing, "Takedowns tab restores its preview");
        Button(view, "TabBUNDLES").onClick.Invoke();
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Bundles" || menu.IsTransitioning); wait++) yield return .1f;
        var bundles = Object.FindFirstObjectByType<SixPathStudios.BundlesUI.BundleShopView>();
        Check(menu.CurrentPage == "Bundles" && bundles != null && bundles.gameObject.activeInHierarchy, "Bundles tab opens the bundles");
        Check(view.preview.PreviewCamera == null, "Bundles releases the takedown stage");
        bundles.backButton.onClick.Invoke();
        for (int wait = 0; wait < 100 && (menu.CurrentPage != "Home" || menu.IsTransitioning); wait++) yield return .1f;
        Check(menu.CurrentPage == "Home" && view.preview.PreviewCamera == null, "Back returns home and releases previews");
        bool restored = true; int away = StageOpen() ? stageLayer : 0;
        for (int light = 0; light < sceneLights.Length; light++) if (sceneLights[light] != null) restored &= (sceneLights[light].cullingMask | away) == (lightMasks[light] | away);
        Check(restored, "Leaving the shop restores every menu light");
    }
    // The campfire behind the home page keeps the menu lights off its own layer.
    static bool StageOpen() => Object.FindFirstObjectByType<SleepySailor.ColdStateUI.ColdStage>() != null;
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
