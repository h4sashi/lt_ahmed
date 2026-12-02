using UnityEngine;
using UnityEngine.UI;

// Shared screen UI coordinates for gameplay, menus, and generated UI prefabs.
public static class UICanvasScaling
{
    public static readonly Vector2 ReferenceResolution = new Vector2(1280f, 720f);

    public static void Configure(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = .5f;
        scaler.referencePixelsPerUnit = 100f;
    }
}
