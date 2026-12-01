using System;
using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

/// <summary>Reusable Game view presets; device builds keep their native resolution.</summary>
[InitializeOnLoad]
public static class IPhone14ProPreviewSetup
{
    private const string RequestPath = "Library/IPhone14ProPreview.request";
    private const string ReportPath = "Logs/iphone-14-pro-preview-validation.txt";
    private const string ShadePath = "Assets/LtAhmedTakedownsUI/Resources/Outpost UI Shade.mat";

    static IPhone14ProPreviewSetup()
    {
        if (File.Exists(RequestPath)) EditorApplication.update += ApplyRequestedSetup;
    }

    [MenuItem("Tools/Lt Ahmed/Device Preview/iPhone 14 Pro Landscape - Native")]
    public static void NativeLandscape()
    {
        Configure(2556, 1179, "iPhone 14 Pro Landscape", "Normal");
    }

    [MenuItem("Tools/Lt Ahmed/Device Preview/iPhone 14 Pro Landscape - Lighter Preview")]
    public static void LighterLandscape()
    {
        // Two-thirds native dimensions preserve the exact aspect ratio at 44% of the pixels.
        Configure(1704, 786, "iPhone 14 Pro Landscape - Lighter", "Downsize");
    }

    private static void ApplyRequestedSetup()
    {
        if (!File.Exists(RequestPath) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        EditorApplication.update -= ApplyRequestedSetup;
        File.Delete(RequestPath);
        try
        {
            NativeLandscape();
        }
        catch (Exception exception)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, "FAIL\n" + exception);
            Debug.LogException(exception);
        }
    }

    private static void Configure(uint width, uint height, string label, string remoteResolution)
    {
        // Let the phone rotate between landscape orientations without entering portrait.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        // Retain the user's connected Remote device; JPEG limits transfer bandwidth.
        EditorSettings.unityRemoteCompression = "JPEG";
        EditorSettings.unityRemoteResolution = remoteResolution;
        bool profilerWasRecording = ProfilerDriver.enabled;
        ProfilerDriver.enabled = false;

        EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
        PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView);
        PlayModeWindow.SetCustomRenderingResolution(width, height, label);
        PlayModeWindow.GetRenderingResolution(out uint actualWidth, out uint actualHeight);
        AssetDatabase.SaveAssets();

        var shade = AssetDatabase.LoadAssetAtPath<Material>(ShadePath);
        bool hasTexture = shade != null && shade.HasProperty("_MainTex");
        bool shaderError = shade == null || ShaderUtil.ShaderHasError(shade.shader);
        bool landscape = PlayerSettings.defaultInterfaceOrientation == UIOrientation.AutoRotation &&
            !PlayerSettings.allowedAutorotateToPortrait && !PlayerSettings.allowedAutorotateToPortraitUpsideDown &&
            PlayerSettings.allowedAutorotateToLandscapeLeft && PlayerSettings.allowedAutorotateToLandscapeRight;
        bool passed = actualWidth == width && actualHeight == height && hasTexture && !shaderError && landscape &&
            EditorSettings.unityRemoteCompression == "JPEG" && EditorSettings.unityRemoteResolution == remoteResolution && !ProfilerDriver.enabled;
        string report = "UTC: " + DateTime.UtcNow.ToString("o") + "\n" +
            "Unity: " + Application.unityVersion + "\n" +
            "Game view preset: " + label + "\n" +
            "Requested resolution: " + width + " x " + height + "\n" +
            "Actual Game view resolution: " + actualWidth + " x " + actualHeight + "\n" +
            "Orientation: " + PlayerSettings.defaultInterfaceOrientation + " (landscape only: " + landscape + ")\n" +
            "Remote device: " + EditorSettings.unityRemoteDevice + "\n" +
            "Remote stream: " + EditorSettings.unityRemoteCompression + ", " + EditorSettings.unityRemoteResolution + "\n" +
            "Profiler recording before / after: " + profilerWasRecording + " / " + ProfilerDriver.enabled + "\n" +
            "Outpost UI Shade has _MainTex: " + hasTexture + "\n" +
            "Outpost UI Shade shader errors: " + shaderError + "\n" +
            "Validation: " + (passed ? "PASS" : "FAIL") + "\n";
        Directory.CreateDirectory("Logs");
        File.WriteAllText(ReportPath, report);
        if (passed) Debug.Log("[iPhone 14 Pro Preview] " + report);
        else Debug.LogError("[iPhone 14 Pro Preview] " + report);
    }
}
