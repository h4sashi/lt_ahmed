using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using SixPathStudios.MainMenuUI;
using SixPathStudios.MainMenuUI.Editor;
using SleepySailor.ColdStateUI;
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
        var prefab = MainMenuBuilder.BuildPrefab();
        Undo.IncrementCurrentGroup(); Undo.SetCurrentGroupName("Integrate revamped main menu");
        // Re-running replaces the home page, so the menu picks up every change made to the design.
        var oldHome = data.FindProperty("revampedHome").objectReferenceValue as MainMenuView;
        int order = oldHome != null ? oldHome.transform.GetSiblingIndex() : controller.transform.childCount;
        if (oldHome != null) Undo.DestroyObjectImmediate(oldHome.gameObject);
        var home = (GameObject)PrefabUtility.InstantiatePrefab(prefab, controller.transform);
        Undo.RegisterCreatedObjectUndo(home, "Create revamped home");
        var view = home.GetComponent<MainMenuView>();
        home.transform.SetSiblingIndex(order);
        UseSceneCanvas(view);
        home.transform.localScale = Vector3.one;
        NewMenuManager.Stretch((RectTransform)home.transform);
        view.SetStaticBackground(false);
        Bind(view.newGameRequested, controller, "NewGame");
        Bind(view.continueRequested, controller, "Continue");
        Bind(view.missionsRequested, controller, "Missions");
        Bind(view.characterRequested, controller, "Character");
        Bind(view.shopRequested, controller, "Shop");
        Bind(view.challengesRequested, controller, "Challenges");
        Bind(view.settingsRequested, controller, "Settings");
        Bind(view.friendsRequested, controller, "Friends");
        Bind(view.featuredRequested, controller, "FeaturedMission");
        var bridge = Undo.AddComponent<MainMenuGameBridge>(home);
        bridge.view = view; bridge.controller = controller;
        bridge.accountName = ((RectTransform)data.FindProperty("header").objectReferenceValue)
            .GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "usernameText");
        bridge.rewarder = Object.FindFirstObjectByType<Rewarder>();
        UnityEventTools.AddPersistentListener(view.rewardRequested, bridge.ClaimReward);
        var oldBackdrop = data.FindProperty("backdrop").objectReferenceValue as ColdBackdrop;
        if (oldBackdrop != null) Undo.DestroyObjectImmediate(oldBackdrop.gameObject);
        var backdrop = ColdBackdrop.Build(controller.transform, ColdKit.Get.campfire, ColdStage.Campfire);
        Undo.RegisterCreatedObjectUndo(backdrop.gameObject, "Create menu backdrop"); backdrop.transform.SetAsFirstSibling();
        data.Update(); data.FindProperty("revampedHome").objectReferenceValue = view; data.FindProperty("backdrop").objectReferenceValue = backdrop;
        // The campfire scene replaces the old scenery. Its objects stay in the scene, switched off.
        foreach (var scenery in new[] { controller.environmentModel, controller.NPCModel })
            if (scenery != null) { Undo.RecordObject(scenery, "Retire old menu scenery"); scenery.SetActive(false); }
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
        File.WriteAllText(Folder + "/Install.txt", "PASS: Revamped home installed with existing menu navigation, live wallet/account, reward timer and the campfire background.\n");
        Debug.Log("Cold State home page installed in Game_Menu.");
    }

    static void Bind(UnityEvent entry, NewMenuManager controller, string action)
    {
        UnityEventTools.AddStringPersistentListener(entry, controller.OnAction, action);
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
        var backdrop = Object.FindFirstObjectByType<ColdBackdrop>();
        Check(backdrop != null && (backdrop.still.enabled || backdrop.live.enabled), "The campfire is visible behind the home page");
        Check(view.GetComponent<Canvas>() == null && view.GetComponentInParent<Canvas>() == controller.GetComponent<Canvas>(),
            "Imported home uses the existing scene Canvas and draw order");
        Check(!view.GetComponentInChildren<ColdFrame>().useScreenSafeArea, "Device cutout padding is applied once");
        Check(view.currencyBalance.text == CurrencyManager.Instance.CurrentCurrency.ToString("N0"), "Imported wallet displays the actual balance");
        Check(!view.playerName.text.Contains("UNKNOWN") && view.playerName.text != "shadow_7", "Profile uses live data without the sample name");
        Check(view.firstButton.onClick.GetPersistentTarget(0) == view, "Continue button targets the view");
        Check(view.newGameRequested.GetPersistentTarget(0) == controller && view.continueRequested.GetPersistentTarget(0) == controller
            && view.featuredRequested.GetPersistentTarget(0) == controller, "Deployment actions target the existing campaign controller");
        yield return .8f;
        Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(Folder + "/Home.png"); yield return .5f;
        var corners = new Vector3[4];
        ((RectTransform)view.firstButton.transform).GetWorldCorners(corners);
        Check(Vector3.Distance(corners[0], corners[2]) > Screen.height * .25f,
            "Continue has visible screen geometry after nesting the imported canvas");
        var homeHits = new System.Collections.Generic.List<RaycastResult>();
        var homePointer = new PointerEventData(EventSystem.current)
            { position = RectTransformUtility.WorldToScreenPoint(null, (corners[0] + corners[2]) * .5f) };
        EventSystem.current.RaycastAll(homePointer, homeHits);
        report.AppendLine("Continue center: " + homePointer.position + "; hits: " + string.Join(", ", homeHits.Select(hit => hit.gameObject.name)));
        Check(homeHits.Count > 0 && homeHits[0].gameObject.GetComponentInParent<Button>() == view.firstButton,
            "Pointer input reaches the rendered Continue button");
        foreach (var entry in new[] { new { action = 2, page = "Missions" }, new { action = 3, page = "Character" },
            new { action = 4, page = "Shop" }, new { action = 7, page = "Settings" } })
        {
            view.InvokeAction(entry.action);
            for (int i = 0; controller.IsTransitioning && i < 100; i++) yield return .1f;
            Check(controller.CurrentPage == entry.page && !view.IsVisible, entry.page + " opens and hides the imported home");
            controller.BackToOperations();
            for (int i = 0; controller.IsTransitioning && i < 100; i++) yield return .1f;
            Check(controller.CurrentPage == "Home" && view.IsVisible && view.visibility.interactable, entry.page + " returns to the revamped home");
            Check(backdrop.gameObject.activeSelf, "Returning from " + entry.page + " brings the campfire back");
        }
        controller.OnAction("Challenges"); yield return .6f;
        Check(controller.CurrentPage == "Information" && !view.visibility.interactable, "Challenges brief blocks underlying controls");
        gameView.Focus(); gameView.Repaint(); Canvas.ForceUpdateCanvases();
        ScreenCapture.CaptureScreenshot(Folder + "/Challenges.png"); yield return .6f;
        Canvas.ForceUpdateCanvases();
        var results = new System.Collections.Generic.List<RaycastResult>();
        var brief = (RectTransform)controller.transform.Find("Menu Safe Area/Operations Brief/Frame/Brief Panel");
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
        controller.OnAction("Friends"); yield return .1f;
        Check(controller.CurrentPage == "Information", "Friends, still hidden, only opens an availability notice");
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
