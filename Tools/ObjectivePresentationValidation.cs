using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class ObjectivePresentationValidation
{
    const string Result = "/private/tmp/lt-ahmed-objective-result.txt";
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static int checks;
    static double deadline;
    static string error;
    static Camera camera;
    static RenderTexture target;
    static ObjectivePresentation hud;
    static RectTransform panel;
    static TextMeshProUGUI heading, body;
    static CanvasGroup visibility;
    static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) =>
        { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack; };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 100;
        routines.Push(Tests());
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Timed out");
            while (routines.Count > 0)
            {
                IEnumerator current = routines.Peek();
                if (!current.MoveNext()) { routines.Pop(); continue; }
                if (current.Current is IEnumerator nested) { routines.Push(nested); continue; }
                return;
            }
            File.WriteAllText(Result, "PASS: " + checks + " checks\n");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Result, "FAIL: " + e + "\n");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(1);
        }
    }

    static void Check(bool value, string message)
    { if (!value) throw new Exception(message); checks++; Debug.Log("PASS: " + message); }
    static IEnumerator Wait(float seconds)
    { float until = Time.time + seconds; while (Time.time < until) yield return null; }
    static T Get<T>(string name) => (T)typeof(ObjectivePresentation).GetField(name, Private).GetValue(hud);
    static MissionObjective Mission(string text, float hold = .1f)
    {
        var go = new GameObject("Mission: " + text);
        go.SetActive(false);
        var mission = go.AddComponent<MissionObjective>();
        mission.Objectives = text;
        mission.timer = hold;
        mission.objectiveText = body;
        mission.presentation = hud;
        mission.onStart = new UnityEvent();
        mission.onComplete = new UnityEvent();
        return mission;
    }

    static void Capture(string name)
    {
        Canvas.ForceUpdateCanvases();
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        image.Apply();
        File.WriteAllBytes("/private/tmp/lt-ahmed-objective-" + name + ".png", image.EncodeToPNG());
        RenderTexture.active = null;
        UnityEngine.Object.Destroy(image);
    }

    static IEnumerator Tests()
    {
        camera = new GameObject("Preview Camera").AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.045f, .055f, .055f);
        camera.orthographic = true;
        target = new RenderTexture(1080, 300, 24);
        camera.targetTexture = target;
        var canvasObject = new GameObject("Objective Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 1f;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(540f, 150f);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fixtures/Objective.prefab");
        var instance = UnityEngine.Object.Instantiate(prefab, canvas.transform);
        panel = instance.GetComponent<RectTransform>();
        panel.anchoredPosition = new Vector2(9f, -18f);
        hud = instance.GetComponent<ObjectivePresentation>();
        heading = Get<TextMeshProUGUI>("heading"); body = Get<TextMeshProUGUI>("body");
        visibility = instance.GetComponent<CanvasGroup>();
        Check(heading != null && body != null && Get<RectTransform>("accentRail") != null && Get<RectTransform>("reticle") != null,
            "All scene component references resolve to the redesigned artwork");
        instance.SetActive(true);
        yield return null;
        Check(visibility.alpha == 0f, "No objective panel appears before an assignment");
        Check(!visibility.blocksRaycasts && !visibility.interactable, "Objective HUD does not intercept gameplay input");
        foreach (Graphic graphic in instance.GetComponentsInChildren<Graphic>()) Check(!graphic.raycastTarget, "Artwork does not intercept input: " + graphic.name);

        var first = Mission("Objective(1/2): Eliminate all enemy operatives.");
        int starts = 0, completions = 0;
        first.onStart.AddListener(() => starts++);
        first.onComplete.AddListener(() => completions++);
        first.gameObject.SetActive(true);
        while (visibility.alpha <= 0f) yield return null;
        Check(visibility.alpha > 0f && visibility.alpha < 1f, "Arrival fades the panel into view");
        Capture("arrival");
        while (body.maxVisibleCharacters == 0) yield return null;
        Check(body.text == "Eliminate all enemy operatives." && heading.text.Contains("01 / 02"), "Legacy objective numbering moves into the heading");
        Check(body.maxVisibleCharacters > 0 && body.maxVisibleCharacters < body.textInfo.characterCount, "Briefing text decodes progressively");
        Capture("decode");
        Time.timeScale = 0f;
        int pausedCharacters = body.maxVisibleCharacters;
        double resumeAt = EditorApplication.timeSinceStartup + .3;
        while (EditorApplication.timeSinceStartup < resumeAt) yield return null;
        Check(body.maxVisibleCharacters == pausedCharacters, "Pause freezes the text reveal");
        Time.timeScale = 1f;
        while (body.maxVisibleCharacters != int.MaxValue) yield return null;
        Capture("briefing");
        while (visibility.alpha >= 1f) yield return null;
        Check(visibility.alpha > 0f && visibility.alpha < 1f, "Briefing fades gradually after its readable hold");
        while (visibility.alpha > 0f) yield return null;
        Check(body.maxVisibleCharacters == int.MaxValue && visibility.alpha == 0f, "The entire objective panel fades away after the emphasis timer");
        Check(!body.isTextOverflowing && !heading.isTextOverflowing, "Actual mission copy and numbered heading fit the panel");
        Check(panel.anchoredPosition == new Vector2(9f, -18f), "Reveal restores the designed panel position");
        Capture("hidden");
        yield return Wait(.3f);
        Check(visibility.alpha == 0f, "The screen stays clear while the same objective remains active");
        instance.SetActive(false);
        instance.SetActive(true);
        yield return Wait(.1f);
        Check(visibility.alpha == 0f, "Reopening the HUD does not revive an already dismissed briefing");

        var second = Mission("Objective(2/2): Go back to exfil", .4f);
        first.onComplete.AddListener(() => { second.gameObject.SetActive(true); first.gameObject.SetActive(false); });
        first.TaskComplete();
        first.TaskComplete();
        Check(completions == 1 && second.gameObject.activeSelf, "Completion events advance gameplay immediately and exactly once");
        yield return Wait(.1f);
        Check(heading.text == "OBJECTIVE SECURED" && body.text.Contains("Eliminate"), "Completed briefing survives mission deactivation while the next mission queues");
        Check(!heading.isTextOverflowing, "Completion heading fits the actual font");
        Capture("complete");
        yield return Wait(2.5f);
        Check(heading.text.Contains("02 / 02") && body.text == "Go back to exfil" && visibility.alpha > 0f, "Queued exfil briefing resurfaces after the receipt");
        while (body.maxVisibleCharacters != int.MaxValue) yield return null;
        Capture("exfil");
        while (visibility.alpha > 0f) yield return null;
        Check(visibility.alpha == 0f, "The next objective also fades away after its own briefing");
        Check(starts == 1, "Mission start event was not replayed by presentation changes");

        instance.SetActive(false);
        second.ShowObjective();
        instance.SetActive(true);
        while (body.maxVisibleCharacters == 0) yield return null;
        Check(body.text == "Go back to exfil" && visibility.alpha > .7f, "Assignments received under an inactive HUD resume when it opens");
        var stale = Mission("Superseded order");
        hud.Complete(stale);
        Check(heading.text.Contains("02 / 02"), "A stale mission cannot complete a newer objective");

        hud.SetReducedMotion(true);
        hud.Present(second, "<b>Reach</b> the extraction point.", 0f);
        yield return Wait(1.5f);
        Check(body.text.StartsWith("<b>") && body.maxVisibleCharacters == int.MaxValue, "Reduced motion displays rich text without a typewriter");
        Check(visibility.alpha == 0f, "Reduced motion briefings also fade out completely");
        Check(panel.anchoredPosition == new Vector2(9f, -18f) && Get<RectTransform>("reticle").localRotation == Quaternion.identity,
            "Reduced motion keeps artwork stationary");
        Check(!body.isTextOverflowing, "Rich text fits the body region");
        second.TaskComplete();
        yield return Wait(1.8f);
        Check(visibility.alpha == 0f, "Final completion dismisses the entire panel");
        // Legacy scenes retain their standalone text behavior without requiring a presenter.
        var legacyObject = new GameObject("Legacy text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        legacyObject.transform.SetParent(canvas.transform, false);
        var legacy = Mission("Legacy briefing", .1f);
        legacy.presentation = null;
        legacy.objectiveText = legacyObject.GetComponent<TextMeshProUGUI>();
        legacy.objectiveText.font = body.font;
        legacy.gameObject.SetActive(true);
        yield return Wait(.8f);
        Check(legacy.objectiveText.text == string.Empty, "Text-only scenes retain their timed fallback");
    }
}
