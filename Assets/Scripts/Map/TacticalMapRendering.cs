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
    }
    static void BeforeRender(ScriptableRenderContext context, Camera camera) => Configure(camera);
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
