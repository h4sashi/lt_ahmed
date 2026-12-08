using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using SixPathStudios.MainMenuUI;
using SixPathStudios.TakedownsUI;
using SixPathStudios.BundlesUI;
using SixPathStudios.SettingsUI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Request-file entry point lets the running Editor exercise real UI frames.
[InitializeOnLoad]
public static class UICanvasScalingValidation
{
    const string Request = "Library/UICanvasScaling-Validate.request";
    const string Key = "UICanvasScalingValidation";
    const string Report = "Logs/ui-canvas-scaling-validation.txt";
    static readonly StringBuilder report = new StringBuilder();
    static IEnumerator routine;
    static ControlLayoutValidationDriver driver;
    static double deadline;
    static int checks;

    static UICanvasScalingValidation()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Key, false)) return;
            EditorSettings.unityRemoteDevice = SessionState.GetString(Key + ".remote", "None");
            PlayModeWindow.SetCustomRenderingResolution((uint)SessionState.GetInt(Key + ".width", 1920),
                (uint)SessionState.GetInt(Key + ".height", 1080), "Restored Game view");
            Application.runInBackground = PlayerSettings.runInBackground;
            SessionState.SetBool(Key, false);
        };
    }

    [MenuItem("Tools/Lt. Ahmed/UI/Validate Canvas Scaling")]
    public static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Exit Play mode first.");
        report.Clear(); checks = 0;
        Directory.CreateDirectory("Logs");
        try { AuditAssets(); }
        catch (Exception error) { File.WriteAllText(Report, "FAIL: " + error); throw; }
        SessionState.SetString(Key + ".audit", report.ToString());
        SessionState.SetInt(Key + ".checks", checks);
        SessionState.SetString(Key + ".remote", EditorSettings.unityRemoteDevice);
        EditorSettings.unityRemoteDevice = "None";
        PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
        SessionState.SetInt(Key + ".width", (int)width); SessionState.SetInt(Key + ".height", (int)height);
        SessionState.SetBool(Key, true);
        SessionState.SetBool(Key + ".finishing", false);
        EditorApplication.isPlaying = true;
    }

    static void AuditAssets()
    {
        Check(TMP_Settings.defaultFontAsset != null && BarlowTypographyFonts.IsCondensed(TMP_Settings.defaultFontAsset.name),
            "New TMP labels default to Barlow Condensed.");
        var scenes = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", "Assets/ZDomain/Scenes" })
            .Select(AssetDatabase.GUIDToAssetPath).ToArray();
        var assets = new HashSet<string>(AssetDatabase.GetDependencies(scenes, true)
            .Where(path => path.EndsWith(".unity") || path.EndsWith(".prefab")));
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/LtAhmedMainMenuUI", "Assets/LtAhmedPauseUI",
            "Assets/LtAhmedControlsUI", "Assets/LtAhmedMissionFailedUI", "Assets/LtAhmedMissionCompleteUI", "Assets/LtAhmedMissionSelectUI" })) assets.Add(AssetDatabase.GUIDToAssetPath(guid));
        foreach (var path in assets.OrderBy(path => path))
        {
            string text = File.ReadAllText(path);
            foreach (Match reference in Regex.Matches(text, @"m_fontAsset: \{fileID: (-?\d+), guid: ([a-f0-9]{32})"))
            {
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(reference.Groups[2].Value));
                Check(font != null && (BarlowTypographyFonts.IsCondensed(font.name) || BarlowTypographyFonts.IsIcon(font.name)),
                    path + " uses Barlow Condensed for text.");
            }
            foreach (Match doc in Regex.Matches(text, @"^--- !u!114 &[^\n]+\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline))
            {
                if (!doc.Value.Contains("  m_UiScaleMode:")) continue;
                string go = Regex.Match(doc.Value, @"m_GameObject: \{fileID: (-?\d+)").Groups[1].Value;
                var canvas = Regex.Matches(text, @"^--- !u!223 &[^\n]+\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline)
                    .Cast<Match>().FirstOrDefault(m => m.Value.Contains("m_GameObject: {fileID: " + go + "}"));
                if (canvas == null || canvas.Value.Contains("  m_RenderMode: 2\n")) continue;
                Check(doc.Value.Contains("  m_UiScaleMode: 1\n") &&
                    doc.Value.Contains("  m_ReferenceResolution: {x: 1280, y: 720}\n") &&
                    doc.Value.Contains("  m_ScreenMatchMode: 0\n") &&
                    doc.Value.Contains("  m_MatchWidthOrHeight: 0.5\n") &&
                    doc.Value.Contains("  m_ReferencePixelsPerUnit: 100\n"), path + " scaler " + doc.Groups[0].Value.Split('\n')[0]);
            }
            foreach (Match modification in Regex.Matches(text,
                @"propertyPath: (m_ReferenceResolution\.[xy]|m_ScreenMatchMode|m_MatchWidthOrHeight|m_UiScaleMode)\n\s+value: ([^\n]+)"))
            {
                string field = modification.Groups[1].Value;
                string expected = field == "m_ReferenceResolution.x" ? "1280" : field == "m_ReferenceResolution.y" ? "720" :
                    field == "m_UiScaleMode" ? "1" : field == "m_MatchWidthOrHeight" ? "0.5" : "0";
                Check(modification.Groups[2].Value == expected, path + " prefab override " + field);
            }
        }
        report.AppendLine("Audited " + scenes.Length + " game scenes and their UI prefab dependencies.");
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (File.Exists(Request) && !EditorApplication.isPlayingOrWillChangePlaymode)
        {
            File.Delete(Request); Begin(); return;
        }
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Key, false) || SessionState.GetBool(Key + ".finishing", false)) return;
        Application.runInBackground = true;
        EditorApplication.isPaused = false;
        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView")).Repaint();
        EditorApplication.QueuePlayerLoopUpdate();
        if (routine != null) return;
        checks = SessionState.GetInt(Key + ".checks", 0);
        report.Clear(); report.Append(SessionState.GetString(Key + ".audit", ""));
        deadline = EditorApplication.timeSinceStartup + 150;
        routine = Run();
        var host = new GameObject("UI scaling validation"); Object.DontDestroyOnLoad(host);
        driver = host.AddComponent<ControlLayoutValidationDriver>(); driver.run = Step;
    }

    static void Step()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("UI scaling validation timed out.");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }
    static void Check(bool success, string message)
    {
        checks++; if (!success) throw new Exception(message);
        report.AppendLine("PASS: " + message);
    }
    static IEnumerable Frames(int count)
    {
        int end = Time.frameCount + count;
        while (Time.frameCount < end) yield return null;
    }
    static void ValidateLiveScalers(bool typography = true)
    {
        foreach (var label in typography ? Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None) : Array.Empty<TMP_Text>())
        {
            Check(label.font != null && (BarlowTypographyFonts.IsCondensed(label.font.name) || BarlowTypographyFonts.IsIcon(label.font.name)),
                "Live Barlow Condensed: " + label.name);
            if (label.fontSharedMaterial != null && label.fontSharedMaterial.HasProperty("_MainTex"))
                Check(label.font.atlasTextures.Contains(label.fontSharedMaterial.GetTexture("_MainTex")),
                    "Glyph atlas matches the font: " + label.name);
        }
        foreach (var label in typography ? Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None) : Array.Empty<Text>())
            Check(label.font != null && (BarlowTypographyFonts.IsCondensed(label.font.name) || BarlowTypographyFonts.IsIcon(label.font.name)),
                "Legacy UI uses Barlow Condensed: " + label.name);
        foreach (var scaler in Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var canvas = scaler.GetComponent<Canvas>();
            if (canvas == null || canvas.renderMode == RenderMode.WorldSpace) continue;
            Check(scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                scaler.referenceResolution == UICanvasScaling.ReferenceResolution &&
                scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight &&
                Mathf.Approximately(scaler.matchWidthOrHeight, .5f), "Live " + scaler.name + " shares the screen UI scaler.");
        }
    }
    static IEnumerator Run()
    {
        foreach (var tick in Frames(3)) yield return null;
        ValidateLiveScalers(false); // The editing scene can still hold its pre-import font references.
        var loading = SceneManager.LoadSceneAsync("Assets/Scenes/Game_Menu.unity");
        while (!loading.isDone) yield return null;
        foreach (var tick in Frames(5)) yield return null;
        var menu = Object.FindFirstObjectByType<NewMenuManager>();
        Check(menu != null, "Game_Menu opens with its existing menu controller.");
        ValidateLiveScalers();
        foreach (var resolution in new[] { new Vector2Int(1920,1080), new Vector2Int(2340,1080), new Vector2Int(1440,1080) })
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)resolution.x, (uint)resolution.y, "UI scaling validation");
            while (Screen.width != resolution.x || Screen.height != resolution.y) yield return null;
            foreach (var tick in Frames(4)) yield return null;
            ValidateDesign(menu.RevampedHome.GetComponentInChildren<MainMenuSafeArea>().designRoot, "Home " + resolution);
            float expectedScale = Mathf.Sqrt((Screen.width / 1280f) * (Screen.height / 720f));
            Check(Mathf.Abs(menu.GetComponent<Canvas>().scaleFactor - expectedScale) < .001f,
                "Menu uses the shared screen scale at " + resolution);
            if (resolution.x == 1920) ScreenCapture.CaptureScreenshot("Logs/ui-scaling-home.png");
            foreach (var tick in Frames(2)) yield return null;
            menu.OnAction("Shop");
            while (menu.IsTransitioning) yield return null;
            foreach (var tick in Frames(2)) yield return null;
            var shop = Object.FindFirstObjectByType<TakedownShopView>();
            Check(shop != null && shop.gameObject.activeInHierarchy, "Shop opens at " + resolution);
            ValidateDesign(shop.design, "Shop " + resolution);
            ValidateShop(shop.design, shop.preview.output, shop.preview.PreviewCamera, "Takedowns " + resolution);
            var original = shop.design.localScale;
            foreach (var tick in Frames(5)) yield return null;
            Check(Vector3.Distance(original, shop.design.localScale) < .0001f, "Shop keeps its opening scale at " + resolution);
            ScreenCapture.CaptureScreenshot("Logs/shop-fullscreen-" + resolution.x + ".png");
            menu.OnAction("ShopBundles");
            while (menu.IsTransitioning) yield return null;
            foreach (var tick in Frames(2)) yield return null;
            var bundles = Object.FindFirstObjectByType<BundleShopView>();
            Check(bundles != null, "Bundles opens at " + resolution);
            ValidateDesign(bundles.design, "Bundles " + resolution);
            ValidateShop(bundles.design, bundles.modelOutput, bundles.preview.PreviewCamera, "Bundles " + resolution);
            ScreenCapture.CaptureScreenshot("Logs/bundles-fullscreen-" + resolution.x + ".png");
            Check(Vector3.Distance(original, bundles.design.localScale) < .0001f, "Shop tabs use the same visual scale at " + resolution);
            menu.OnAction("Back"); while (menu.IsTransitioning) yield return null;
            menu.OnAction("Settings"); while (menu.IsTransitioning) yield return null;
            foreach (var tick in Frames(2)) yield return null;
            var settings = Object.FindFirstObjectByType<SettingsAudioView>();
            Check(settings != null && settings.gameObject.activeInHierarchy, "Settings opens at " + resolution);
            ValidateDesign(settings.GetComponentInParent<SettingsSafeArea>().designRoot, "Settings " + resolution);
            menu.OnAction("Back"); while (menu.IsTransitioning) yield return null;
        }
        var fixture = new GameObject("Fade size fixture", typeof(RectTransform), typeof(Image), typeof(Button));
        fixture.transform.SetParent(menu.transform, false);
        var feedback = fixture.AddComponent<TacticalMenuFeedback>(); feedback.Reveal(0);
        foreach (var tick in Frames(2)) yield return null;
        Check(Vector3.Distance(fixture.transform.localScale, Vector3.one) < .0001f, "Page reveal fades without shrinking controls.");
        Object.Destroy(fixture);
    }
    static void ValidateShop(RectTransform design, RawImage background, Camera preview, string label)
    {
        var bounds = SixPathStudios.ControlsUI.HudControlLayout.ScreenBounds(background.rectTransform);
        Check(Mathf.Abs(bounds.xMin) < 1 && Mathf.Abs(bounds.yMin) < 1 &&
            Mathf.Abs(bounds.xMax - Screen.width) < 1 && Mathf.Abs(bounds.yMax - Screen.height) < 1,
            label + " backdrop covers every screen edge: " + bounds);
        Check(preview != null && Mathf.Abs(preview.aspect - bounds.width / bounds.height) < .005f &&
            Mathf.Abs((float)preview.targetTexture.width / preview.targetTexture.height - preview.aspect) < .005f,
            label + " renders the full viewport without stretching its actors.");
        var panel = SixPathStudios.ControlsUI.HudControlLayout.ScreenBounds((RectTransform)design.Find("PurchasePanel"));
        Check(Mathf.Abs(panel.xMax - Screen.width) < 1 && Mathf.Abs(panel.yMin) < 1,
            label + " purchase panel reaches the right and bottom edges.");
        foreach (var button in design.GetComponentsInChildren<Button>())
        {
            var rect = SixPathStudios.ControlsUI.HudControlLayout.ScreenBounds((RectTransform)button.transform);
            Check(rect.xMin >= -1 && rect.yMin >= -1 && rect.xMax <= Screen.width + 1 && rect.yMax <= Screen.height + 1,
                label + " keeps " + button.name + " on-screen.");
        }
    }
    static void ValidateDesign(RectTransform design, string label)
    {
        Canvas.ForceUpdateCanvases();
        var bounds = SixPathStudios.ControlsUI.HudControlLayout.ScreenBounds(design);
        Check(bounds.width > 0 && bounds.height > 0 && bounds.xMin >= -.5f && bounds.yMin >= -.5f &&
            bounds.xMax <= Screen.width + .5f && bounds.yMax <= Screen.height + .5f, label + " fits the screen: " + bounds);
        Check(Mathf.Abs(bounds.width / bounds.height - design.rect.width / design.rect.height) < .005f,
            label + " preserves its proportions.");
    }
    static void Finish(Exception error)
    {
        File.WriteAllText(Report, (error == null ? "PASS: " : "FAIL: ") + checks + " checks\n" + report + "\n" + error);
        if (driver != null) driver.run = null;
        routine = null;
        SessionState.SetBool(Key + ".finishing", true);
        Time.timeScale = 1f;
        EditorApplication.isPlaying = false;
    }
}

