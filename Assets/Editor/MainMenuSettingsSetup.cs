using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Text;
using SixPathStudios.ControlsUI;
using SixPathStudios.PauseUI;
using SixPathStudios.SettingsUI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using Object = UnityEngine.Object;

// Reuses the authored pause settings, including its assets and persistent tab bindings.
[InitializeOnLoad]
public static class MainMenuSettingsSetup
{
    const string Folder = "Library/MainMenuSettings";
    const string Prefab = "Assets/LtAhmedPauseUI/Resources/LtAhmedPauseMenu.prefab";
    static IEnumerator validation;
    static double waitUntil;
    static bool previousRunInBackground;
    static readonly StringBuilder report = new StringBuilder();
    static MainMenuSettingsSetup() { EditorApplication.update += Tick; }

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
            SessionState.SetBool("MainMenuSettings.Validate", true);
            EditorApplication.isPlaying = true;
            return;
        }
        if (!EditorApplication.isPlaying || !SessionState.GetBool("MainMenuSettings.Validate", false)) return;
        EditorApplication.QueuePlayerLoopUpdate();
        if (validation == null)
        {
            previousRunInBackground = Application.runInBackground;
            Application.runInBackground = true;
            report.Clear(); validation = Validate(); waitUntil = EditorApplication.timeSinceStartup + 3;
        }
        if (EditorApplication.timeSinceStartup < waitUntil) return;
        try
        {
            if (validation.MoveNext()) waitUntil = EditorApplication.timeSinceStartup + (validation.Current is float delay ? delay : .1f);
            else Finish();
        }
        catch (Exception e) { report.AppendLine("FAIL: " + e); Finish(); }
    }

    [MenuItem("Tools/Lt. Ahmed/Main Menu/Use Pause Settings")]
    public static void Install()
    {
        Directory.CreateDirectory(Folder);
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != "Assets/Scenes/Game_Menu.unity")
            throw new InvalidOperationException("Open Game_Menu outside Play mode before installing.");
        var menu = Object.FindFirstObjectByType<NewMenuManager>();
        if (menu == null) throw new InvalidOperationException("The main menu controller is missing.");
        var data = new SerializedObject(menu);
        if (data.FindProperty("settingsView").objectReferenceValue != null)
        {
            var existing = (SettingsAudioView)data.FindProperty("settingsView").objectReferenceValue;
            existing.gameObject.SetActive(true);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            File.WriteAllText(Folder + "/Install.txt", "PASS: Shared settings already installed.\n");
            return;
        }
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var sourceView = source.GetComponent<PauseMenuView>().settingsView;
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Replace main menu settings with pause settings");
        var page = new GameObject("Main Menu Settings", typeof(RectTransform), typeof(SettingsSafeArea));
        Undo.RegisterCreatedObjectUndo(page, "Create shared settings page");
        page.transform.SetParent(menu.transform, false);
        NewMenuManager.Stretch((RectTransform)page.transform);
        var panel = Object.Instantiate(sourceView.gameObject, page.transform, false);
        panel.name = "Settings Panels";
        var view = panel.GetComponent<SettingsAudioView>();
        panel.SetActive(true);
        var design = (RectTransform)panel.transform;
        design.anchorMin = design.anchorMax = design.pivot = Vector2.one * .5f;
        design.anchoredPosition = Vector2.zero;
        var fit = page.GetComponent<SettingsSafeArea>();
        fit.designRoot = design;
        fit.useScreenSafeArea = false; // NewMenuManager supplies the outer safe frame.
        var preferences = Undo.AddComponent<SettingsPreferences>(menu.gameObject);
        EditorUtility.CopySerialized(source.GetComponent<SettingsPreferences>(), preferences);
        preferences.view = view;
        view.preferences = preferences;
        var controls = Undo.AddComponent<ControlsPreferences>(menu.gameObject);
        EditorUtility.CopySerialized(source.GetComponent<ControlsPreferences>(), controls);
        controls.view = view.controlsView;
        view.controlsPreferences = controls;
        view.backRequested = new UnityEvent();
        UnityEventTools.AddPersistentListener(view.backRequested, menu.BackToOperations);
        view.backButton.name = "Back to Main Menu";
        view.backButton.GetComponentInChildren<TMP_Text>().text = "MAIN MENU";
        page.SetActive(false);
        Undo.RecordObject(menu, "Assign shared settings");
        data.Update();
        data.FindProperty("settingsPage").objectReferenceValue = page;
        data.FindProperty("settingsView").objectReferenceValue = view;
        data.ApplyModifiedProperties();
        // Retired controllers must not overwrite the shared graphics or mixer preferences.
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var old in root.GetComponentsInChildren<Hanzo.Gfx.GfxSettings>(true)) { Undo.RecordObject(old, "Retire old graphics settings"); old.enabled = false; }
            foreach (var old in root.GetComponentsInChildren<SoundManager>(true)) { Undo.RecordObject(old, "Retire old sound settings"); old.enabled = false; }
            foreach (var old in root.GetComponentsInChildren<ApplySavedVolume>(true)) { Undo.RecordObject(old, "Retire old master volume"); old.enabled = false; }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        File.WriteAllText(Folder + "/Install.txt", "PASS: Game_Menu uses the pause Audio, Controls and Graphics panels with shared preferences and Main Menu return.\n");
        Debug.Log("Main menu now uses the shared pause settings panels.");
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        report.AppendLine("PASS: " + message);
    }

    static IEnumerator Validate()
    {
        var menu = Object.FindFirstObjectByType<NewMenuManager>();
        var prefs = Object.FindFirstObjectByType<SettingsPreferences>();
        var view = prefs.view;
        var controls = view.controlsPreferences;
        string[] floatKeys = { SettingsPreferences.MusicKey, SettingsPreferences.EffectsKey, SettingsPreferences.QualityKey };
        string[] intKeys = { SettingsPreferences.FrameRateKey, ControlsPreferences.MovementKey };
        var hadFloat = floatKeys.Select(PlayerPrefs.HasKey).ToArray();
        var oldFloat = floatKeys.Select(k => PlayerPrefs.GetFloat(k)).ToArray();
        var hadInt = intKeys.Select(PlayerPrefs.HasKey).ToArray();
        var oldInt = intKeys.Select(k => PlayerPrefs.GetInt(k)).ToArray();
        float music = prefs.MusicVolume, effects = prefs.EffectsVolume;
        int quality = prefs.Quality, fps = prefs.FrameRate, movement = (int)controls.Movement;
        bool hadLayout = PlayerPrefs.HasKey(HudControlSettings.SaveKey);
        string oldLayout = PlayerPrefs.GetString(HudControlSettings.SaveKey);
        try
        {
            Check(menu.CurrentPage == "Home" && !view.gameObject.activeInHierarchy, "Settings are hidden on Home and preferences are active");
            menu.OnAction("Settings");
            for (int i = 0; menu.IsTransitioning && i < 200; i++) yield return .1f;
            Check(menu.CurrentPage == "Settings" && view.IsVisible && view.audioContent.activeInHierarchy,
                $"Settings opens the shared Audio page (page={menu.CurrentPage}, visible={view.IsVisible}, active={view.gameObject.activeInHierarchy}, audio={view.audioContent.activeInHierarchy}, transition={menu.IsTransitioning}, paused={EditorApplication.isPaused}, playing={Application.isPlaying}, focus={Application.isFocused})");
            Check(view.backButton.GetComponentInChildren<TMP_Text>().text == "MAIN MENU", "Back control is labeled for the main menu");
            Check(view.backRequested.GetPersistentTarget(0) == menu, "Back is bound to the main menu controller");
            Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == view.backButton.gameObject, "Keyboard focus starts on the visible Back control");
            view.musicSlider.value = .32f; view.soundEffectsSlider.value = .68f;
            Check(Mathf.Approximately(PlayerPrefs.GetFloat(SettingsPreferences.MusicKey), .32f) && Mathf.Approximately(PlayerPrefs.GetFloat(SettingsPreferences.EffectsKey), .68f), "Audio sliders persist through the shared preferences");
            yield return .3f;
            ScreenCapture.CaptureScreenshot(Folder + "/Audio.png"); yield return .3f;
            view.tabs[1].button.onClick.Invoke();
            Check(view.CurrentSection == SettingsAudioView.Section.Controls && view.controlsView.IsVisible &&
                view.controlsView.LayoutPanel != null, "Controls tab shows the HUD layout editor");
            var layout = view.controlsView.LayoutPanel;
            layout.Select(HudControl.Zoom); layout.SizeSlider.value = 1.2f; layout.HorizontalSlider.value = .85f;
            Check(Mathf.Approximately(HudControlSettings.Get(HudControl.Zoom).scale, 1.2f) &&
                HudControlSettings.Get(HudControl.Zoom).positioned, "Camera zoom size and position are saved");
            view.controlsView.resetButton.onClick.Invoke();
            Check(!HudControlSettings.Get(HudControl.Zoom).positioned && HudControlSettings.Get(HudControl.Zoom).scale == 1,
                "Reset Controls restores the original HUD layout");
            yield return .3f;
            ScreenCapture.CaptureScreenshot(Folder + "/Controls.png"); yield return .3f;
            view.tabs[2].button.onClick.Invoke();
            view.qualityOptions[0].button.onClick.Invoke();
            view.frameRateOptions[0].button.onClick.Invoke();
            Check(prefs.Quality == 0 && QualitySettings.GetQualityLevel() == 0 && Application.targetFrameRate == 30, "Graphics and frame rate choices apply immediately");
            view.resetButton.onClick.Invoke();
            Check(prefs.Quality == 1 && prefs.FrameRate == 60, "Reset Graphics restores Medium and 60 FPS");
            yield return .3f;
            ScreenCapture.CaptureScreenshot(Folder + "/Graphics.png"); yield return .3f;
            view.backButton.onClick.Invoke();
            for (int i = 0; menu.IsTransitioning && i < 200; i++) yield return .1f;
            Check(menu.CurrentPage == "Home" && !view.gameObject.activeInHierarchy && !view.IsVisible, "Back returns Home and hides settings");
            menu.OnAction("Settings");
            for (int i = 0; menu.IsTransitioning && i < 200; i++) yield return .1f;
            Check(view.CurrentSection == SettingsAudioView.Section.Audio && Mathf.Approximately(view.MusicVolume, .32f), "Reopening starts on Audio with saved values");
            view.resetButton.onClick.Invoke();
            Check(Mathf.Approximately(prefs.MusicVolume, view.defaultMusic) && Mathf.Approximately(prefs.EffectsVolume, view.defaultSoundEffects), "Reset Audio uses the pause menu defaults");
            menu.OnAction("Back");
            for (int i = 0; menu.IsTransitioning && i < 200; i++) yield return .1f;
            Check(PlayerPrefs.GetFloat(SettingsPreferences.QualityKey) == 1, "Leaving settings does not overwrite graphics with the old slider");
            Check(!Object.FindObjectsByType<Hanzo.Gfx.GfxSettings>(FindObjectsSortMode.None).Any(x => x.enabled), "Old graphics controller is retired");
        }
        finally
        {
            prefs.SetMusic(music); prefs.SetEffects(effects); prefs.SetQuality(quality); prefs.SetFrameRate(fps); controls.SetMovement(movement);
            for (int i = 0; i < floatKeys.Length; i++) { if (hadFloat[i]) PlayerPrefs.SetFloat(floatKeys[i], oldFloat[i]); else PlayerPrefs.DeleteKey(floatKeys[i]); }
            for (int i = 0; i < intKeys.Length; i++) { if (hadInt[i]) PlayerPrefs.SetInt(intKeys[i], oldInt[i]); else PlayerPrefs.DeleteKey(intKeys[i]); }
            if (hadLayout) PlayerPrefs.SetString(HudControlSettings.SaveKey, oldLayout); else PlayerPrefs.DeleteKey(HudControlSettings.SaveKey);
            PlayerPrefs.Save();
        }
    }

    static void Finish()
    {
        SessionState.SetBool("MainMenuSettings.Validate", false);
        (validation as IDisposable)?.Dispose();
        validation = null;
        Application.runInBackground = previousRunInBackground;
        File.WriteAllText(Folder + "/Validation.txt", report.ToString());
        EditorApplication.isPlaying = false;
    }
}
