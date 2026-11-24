using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using SixPathStudios.MainMenuUI;
using SixPathStudios.MainMenuUI.Editor;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class MainMenuRevampSetup
{
    const string Folder = "Library/MainMenuRevamp";
    static IEnumerator validation;
    static double nextStep;
    static readonly StringBuilder report = new StringBuilder();
    static bool runInBackground;
    static EditorWindow gameView, previousWindow;
    static bool wasMaximized;
    static MainMenuRevampSetup() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(Folder + "/Install.request"))
        {
            File.Delete(Folder + "/Install.request");
            try { Install(); }
            catch (Exception e) { File.WriteAllText(Folder + "/Install.txt", e.ToString()); Debug.LogException(e); }
        }
        if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(Folder + "/Validate.request"))
        {
            File.Delete(Folder + "/Validate.request");
            SessionState.SetBool("MainMenuRevamp.Validate", true);
            EditorApplication.isPlaying = true;
            return;
        }
        if (!EditorApplication.isPlaying || !SessionState.GetBool("MainMenuRevamp.Validate", false)) return;
        EditorApplication.QueuePlayerLoopUpdate();
        if (gameView != null) gameView.Repaint();
        if (validation == null)
        {
            runInBackground = Application.runInBackground; Application.runInBackground = true;
            report.Clear(); validation = Validate(); nextStep = EditorApplication.timeSinceStartup + 3;
        }
        if (EditorApplication.timeSinceStartup < nextStep) return;
        try
        {
            if (validation.MoveNext()) nextStep = EditorApplication.timeSinceStartup + (validation.Current is float delay ? delay : .15f);
            else Finish();
        }
        catch (Exception e) { report.AppendLine("FAIL: " + e); Finish(); }
    }

    [MenuItem("Tools/Lt. Ahmed/Main Menu UI/Install Revamped Home")]
    public static void Install()
    {
        Directory.CreateDirectory(Folder);
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/Game_Menu.unity")
            throw new InvalidOperationException("Open Game_Menu outside Play mode before installing.");
        var controller = Object.FindFirstObjectByType<NewMenuManager>();
        if (controller == null) throw new InvalidOperationException("Missing main menu controller.");
        var data = new SerializedObject(controller);
        if (data.FindProperty("revampedHome").objectReferenceValue != null)
        {
            var existing = (MainMenuView)data.FindProperty("revampedHome").objectReferenceValue;
            UseSceneCanvas(existing);
            Undo.RecordObject(existing.transform, "Normalize nested menu canvas");
            existing.transform.localScale = Vector3.one;
            NewMenuManager.Stretch((RectTransform)existing.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(existing.transform);
            PrepareLabels(existing);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Folder + "/Install.txt", "PASS: Revamped home already installed.\n");
            return;
        }
        var prefab = MainMenuBuilder.BuildPrefab();
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Integrate revamped main menu");
        var home = (GameObject)PrefabUtility.InstantiatePrefab(prefab, controller.transform);
        Undo.RegisterCreatedObjectUndo(home, "Create revamped home");
        var view = home.GetComponent<MainMenuView>();
        PrepareLabels(view);
        UseSceneCanvas(view);
        home.transform.localScale = Vector3.one;
        NewMenuManager.Stretch((RectTransform)home.transform);
        view.SetStaticBackground(false);
        view.playerRank.text = "Rank 1 • Recruit";
        view.xpFill.fillAmount = 0f;
        view.currencyBalance.gameObject.name = "currencyText";
        Bind(view.newGameRequested, controller, "NewGame");
        Bind(view.continueRequested, controller, "Continue");
        Bind(view.missionsRequested, controller, "Missions");
        Bind(view.characterRequested, controller, "Character");
        Bind(view.shopRequested, controller, "Shop");
        Bind(view.challengesRequested, controller, "Challenges");
        Bind(view.settingsRequested, controller, "Settings");
        Bind(view.friendsRequested, controller, "Friends");
        Bind(view.featuredRequested, controller, "FeaturedMission");
        // Only one mission has authored feature artwork. Do not expose empty carousel pages.
        var design = home.transform.Find("Safe Area/Design");
        for (int i = 0; i < 4; i++) design.Find("Page " + i).gameObject.SetActive(false);
        var bridge = Undo.AddComponent<MainMenuGameBridge>(home);
        bridge.view = view; bridge.controller = controller;
        bridge.accountName = ((RectTransform)data.FindProperty("header").objectReferenceValue)
            .GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "usernameText");
        bridge.rewardHint = design.Find("Reward/Reward Hint").GetComponent<TMP_Text>();
        bridge.rewarder = Object.FindFirstObjectByType<Rewarder>();
        UnityEventTools.AddPersistentListener(view.rewardRequested, bridge.ClaimReward);
        data.Update(); data.FindProperty("revampedHome").objectReferenceValue = view;
        foreach (string field in new[] { "leftMenu", "bottomCards", "featuredMission", "header" })
        {
            var old = (RectTransform)data.FindProperty(field).objectReferenceValue;
            Undo.RecordObject(old.gameObject, "Retire old home presentation"); old.gameObject.SetActive(false);
        }
        data.ApplyModifiedProperties();
        foreach (var component in home.GetComponentsInChildren<Component>(true))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            PrefabUtility.RecordPrefabInstancePropertyModifications(component.gameObject);
        }
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Folder + "/Install.txt", "PASS: Revamped home installed with existing menu navigation, live wallet/account, reward timer and animated 3D background.\n");
        Debug.Log("Revamped menu installed. Background cameras, scenery and animations were retained.");
    }

    static void Bind(UnityEvent entry, NewMenuManager controller, string action)
    {
        UnityEventTools.AddStringPersistentListener(entry, controller.OnAction, action);
    }

    static void PrepareLabels(MainMenuView view)
    {
        foreach (var label in view.GetComponentsInChildren<TMP_Text>(true))
        {
            Undo.RecordObject(label, "Fit imported menu labels");
            float size = label.fontSizeMax > 0 && label.enableAutoSizing ? label.fontSizeMax : label.fontSize;
            label.enableAutoSizing = true; label.fontSizeMin = size * .65f; label.fontSizeMax = size;
            label.text = label.text.Replace("\\n", "\n");
            PrefabUtility.RecordPrefabInstancePropertyModifications(label);
        }
    }

    static void UseSceneCanvas(MainMenuView view)
    {
        // The imported prefab also supports standalone previews. Inside Game_Menu its
        // graphics belong to the existing Canvas and GraphicRaycaster, like the submenus.
        foreach (Type type in new[] { typeof(GraphicRaycaster), typeof(CanvasScaler), typeof(Canvas) })
        {
            var component = view.GetComponent(type);
            if (component != null) Undo.DestroyObjectImmediate(component);
        }
    }

    static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        report.AppendLine("PASS: " + message);
    }

    static IEnumerator Validate()
    {
        previousWindow = EditorWindow.focusedWindow;
        gameView = EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView"));
        wasMaximized = gameView.maximized;
        gameView.Show(); gameView.Focus(); gameView.maximized = true;
        yield return 1f;
        Check(Screen.width > 300 && Screen.height > 300, "Game View has a stable visible viewport for pointer checks");
        var controller = Object.FindFirstObjectByType<NewMenuManager>();
        var view = controller.RevampedHome;
        controller.ReducedMotion = true;
        Check(view != null && view.IsVisible && controller.CurrentPage == "Home", "Imported menu is the active home");
        Check(!view.optionalBackground.enabled, "Static artwork is disabled; the original 3D background is visible");
        Check(view.GetComponent<Canvas>() == null && view.GetComponentInParent<Canvas>() == controller.GetComponent<Canvas>(),
            "Imported home uses the existing scene Canvas and draw order");
        Check(!view.GetComponentInChildren<MainMenuSafeArea>().useScreenSafeArea, "Device cutout padding is applied once");
        Check(view.currencyBalance.text == CurrencyManager.Instance.CurrentCurrency.ToString("N0"), "Imported wallet displays the actual balance");
        Check(!view.playerName.text.Contains("UNKNOWN") && view.xpFill.fillAmount == 0f, "Profile uses live data without sample XP");
        Check(view.firstButton.onClick.GetPersistentTarget(0) == view, "Imported New Game button targets the view");
        Check(view.newGameRequested.GetPersistentTarget(0) == controller && view.continueRequested.GetPersistentTarget(0) == controller
            && view.featuredRequested.GetPersistentTarget(0) == controller, "Deployment actions target the existing campaign controller");
        yield return .8f;
        Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(Folder + "/Home.png"); yield return .5f;
        var corners = new Vector3[4];
        ((RectTransform)view.firstButton.transform).GetWorldCorners(corners);
        Check(Vector3.Distance(corners[0], corners[2]) > Screen.height * .3f,
            "New Game has visible screen geometry after nesting the imported canvas");
        var homeHits = new System.Collections.Generic.List<RaycastResult>();
        var homePointer = new PointerEventData(EventSystem.current)
            { position = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * .5f) };
        EventSystem.current.RaycastAll(homePointer, homeHits);
        report.AppendLine("New Game center: " + homePointer.position + "; hits: " + string.Join(", ", homeHits.Select(hit => hit.gameObject.name)));
        Check(homeHits.Count > 0 && homeHits[0].gameObject.GetComponentInParent<Button>() == view.firstButton,
            "Pointer input reaches the rendered New Game button");
        foreach (var entry in new[] { new { action = 2, page = "Missions" }, new { action = 3, page = "Character" },
            new { action = 4, page = "Shop" }, new { action = 7, page = "Settings" } })
        {
            view.InvokeAction(entry.action);
            for (int i = 0; controller.IsTransitioning && i < 100; i++) yield return .1f;
            Check(controller.CurrentPage == entry.page && !view.IsVisible, entry.page + " opens and hides the imported home");
            controller.BackToOperations();
            for (int i = 0; controller.IsTransitioning && i < 100; i++) yield return .1f;
            Check(controller.CurrentPage == "Home" && view.IsVisible && view.visibility.interactable, entry.page + " returns to the revamped home");
            Check(!view.optionalBackground.enabled, "Returning from " + entry.page + " preserves the 3D background");
        }
        view.InvokeAction(6); yield return .6f;
        Check(controller.CurrentPage == "Information" && !view.visibility.interactable, "Challenges brief blocks underlying controls");
        gameView.Focus(); gameView.Repaint(); Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(Folder + "/Challenges.png"); yield return .6f;
        Canvas.ForceUpdateCanvases();
        var results = new System.Collections.Generic.List<RaycastResult>();
        var brief = (RectTransform)controller.transform.Find("Menu Safe Area/Operations Brief/Brief Panel");
        brief.GetWorldCorners(corners);
        var pointer = new PointerEventData(EventSystem.current)
            { position = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * .5f) };
        EventSystem.current.RaycastAll(pointer, results);
        report.AppendLine("Brief center: " + pointer.position + "; viewport: " + Screen.width + "x" + Screen.height
            + "; hits: " + string.Join(", ", results.Select(hit => hit.gameObject.name)));
        Check(results.Count > 0 && !results[0].gameObject.transform.IsChildOf(view.transform), "Modal receives pointer input above the imported canvas");
        view.InvokeAction(2); yield return .1f;
        Check(controller.CurrentPage == "Information", "Underlying home actions are ignored while a modal is open");
        controller.BackToOperations(); yield return .2f;
        view.InvokeAction(8); yield return .1f;
        Check(controller.CurrentPage == "Information", "Friends shortcut opens an availability notice");
        controller.BackToOperations(); yield return .3f;
        Check(view.IsVisible && view.visibility.blocksRaycasts, "Home remains interactive after all returns");
    }

    static void Finish()
    {
        File.WriteAllText(Folder + "/Validation.txt", report.ToString());
        SessionState.SetBool("MainMenuRevamp.Validate", false); validation = null;
        if (gameView != null) gameView.maximized = wasMaximized;
        if (previousWindow != null) previousWindow.Focus();
        gameView = previousWindow = null;
        Application.runInBackground = runInBackground; EditorApplication.isPlaying = false;
        Debug.Log(report.ToString());
    }
}
