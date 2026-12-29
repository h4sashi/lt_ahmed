using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class TacticalMapRendering
{
    public const int Layer = 16;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        Camera.onPreCull -= Configure;
        Camera.onPreCull += Configure;
        RenderPipelineManager.beginCameraRendering -= BeforeRender;
        RenderPipelineManager.beginCameraRendering += BeforeRender;
        RenderPipelineManager.endCameraRendering -= AfterRender;
        RenderPipelineManager.endCameraRendering += AfterRender;
        fogHeld = false;
    }
    static bool fogHeld;
    static void BeforeRender(ScriptableRenderContext context, Camera camera)
    {
        Configure(camera);
        // The map is drawn from high above: a level's fog would wash its colours out.
        if (!RenderSettings.fog || !Application.isPlaying || camera.GetComponent<MinimapFollow>() == null) return;
        fogHeld = true;
        RenderSettings.fog = false;
    }
    static void AfterRender(ScriptableRenderContext context, Camera camera)
    {
        if (!fogHeld) return;
        fogHeld = false;
        RenderSettings.fog = true;
    }
    public static void Configure(Camera camera)
    {
        if (camera == null || !Application.isPlaying) return;
        if (camera.GetComponent<MinimapFollow>() != null) camera.cullingMask |= 1 << Layer;
        else camera.cullingMask &= ~(1 << Layer);
    }
    public static void Assign(GameObject root)
    {
        foreach (var child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = Layer;
    }
}
