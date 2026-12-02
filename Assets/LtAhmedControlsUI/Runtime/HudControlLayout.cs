using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SixPathStudios.ControlsUI
{
    [DefaultExecutionOrder(200)]
    public sealed class HudControlLayout : MonoBehaviour
    {
        sealed class Binding
        {
            public HudControl control;
            public RectTransform rect;
            public Vector3 scale;
            public Vector2 anchorMin, anchorMax, position, size, pivot;
            public PlayerJoystick stick;
            public UltimateJoystick legacyStick;
            public float legacySize;
            public Vector2 legacySpacing;
            public Vector2 parentSize;
            public Vector3 parentScale;
            public bool active;
        }
        readonly List<Binding> bindings = new List<Binding>();
        Rect lastSafe;
        Vector2Int lastScreen;
        bool pending = true;

        public static void Install(GameObject owner)
        {
            if (owner.GetComponent<HudControlLayout>() == null) owner.AddComponent<HudControlLayout>();
        }
        void OnEnable() { HudControlSettings.Changed += Refresh; pending = true; }
        void Start()
        {
            Scene scene = gameObject.scene;
            var roots = scene.GetRootGameObjects();
            foreach (var stick in roots.SelectMany(root => root.GetComponentsInChildren<PlayerJoystick>(true)))
                Bind(HudControl.Joystick, (RectTransform)stick.transform, stick);
            foreach (var stick in roots.SelectMany(root => root.GetComponentsInChildren<UltimateJoystick>(true)))
            {
                Bind(HudControl.Joystick, (RectTransform)stick.transform);
                var binding = bindings.Find(item => item.rect == stick.transform);
                binding.legacyStick = stick; binding.legacySize = stick.joystickSize;
                binding.legacySpacing = new Vector2(stick.customSpacing_X, stick.customSpacing_Y);
            }
            foreach (var button in roots.SelectMany(root => root.GetComponentsInChildren<Button>(true)))
                for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                {
                    var target = button.onClick.GetPersistentTarget(i);
                    string method = button.onClick.GetPersistentMethodName(i);
                    if (target is CameraZoom && method == nameof(CameraZoom.ExecuteZoom))
                        Bind(HudControl.Zoom, (RectTransform)button.transform);

                }
            foreach (var button in roots.SelectMany(root => root.GetComponentsInChildren<Button>(true)))
                if (button.name == "StoneBtn") Bind(HudControl.Stone, (RectTransform)button.transform);
            Refresh();
        }
        void Bind(HudControl control, RectTransform rect, PlayerJoystick stick = null)
        {
            if (bindings.Any(binding => binding.rect == rect)) return;
            bindings.Add(new Binding { control = control, rect = rect, scale = rect.localScale,
                anchorMin = rect.anchorMin, anchorMax = rect.anchorMax, position = rect.anchoredPosition,
                size = rect.sizeDelta, pivot = rect.pivot, stick = stick });
        }
        public void Refresh()
        {
            pending = true;
            foreach (var binding in bindings) if (binding.stick != null) binding.stick.ResetInput();
        }
        void LateUpdate()
        {
            HudControlSettings.Flush();
            var screen = new Vector2Int(Screen.width, Screen.height);
            bool geometryChanged = bindings.Any(binding => binding.rect != null &&
                (binding.active != binding.rect.gameObject.activeInHierarchy ||
                 binding.parentScale != binding.rect.parent.lossyScale ||
                 binding.parentSize != ((RectTransform)binding.rect.parent).rect.size));
            if (!pending && !geometryChanged && lastSafe == Screen.safeArea && lastScreen == screen) return;
            Canvas.ForceUpdateCanvases();
            bool deferred = false;
            foreach (var binding in bindings)
            {
                if (binding.rect == null) continue;
                // Intro-hidden canvases can have a zero scale until their first layout pass.
                // Keep the authored transform intact and apply the saved layout when they wake.
                Vector3 parentScale = binding.rect.parent.lossyScale;
                if (Mathf.Abs(parentScale.x) < .0001f || Mathf.Abs(parentScale.y) < .0001f) { deferred = true; continue; }
                Apply(binding);
                binding.parentScale = parentScale;
                binding.parentSize = ((RectTransform)binding.rect.parent).rect.size;
                binding.active = binding.rect.gameObject.activeInHierarchy;
            }
            lastSafe = Screen.safeArea; lastScreen = screen; pending = deferred;
        }
        void Apply(Binding binding)
        {
            if (binding.rect == null) return;
            var value = HudControlSettings.Get(binding.control);
            if (binding.legacyStick != null) { ApplyLegacyStick(binding, value); return; }
            var rect = binding.rect;
            rect.anchorMin = binding.anchorMin; rect.anchorMax = binding.anchorMax;
            rect.pivot = binding.pivot; rect.sizeDelta = binding.size; rect.anchoredPosition = binding.position;
            rect.localScale = binding.scale;
            Vector2 authoredCenter = ScreenBounds(rect).center;
            rect.localScale = Vector3.Scale(binding.scale, new Vector3(value.scale, value.scale, 1));
            if (value.positioned) Place(rect, value.position);
            else { MoveCenter(rect, authoredCenter); ClampToSafeArea(rect); }
        }
        void ApplyLegacyStick(Binding binding, HudControlSettings.Placement value)
        {
            var stick = binding.legacyStick;
            stick.dynamicPositioning = false;
            stick.extendRadius = false;
            stick.disableVisuals = false;
            stick.joystickSize = binding.legacySize * value.scale;
            stick.customSpacing_X = binding.legacySpacing.x; stick.customSpacing_Y = binding.legacySpacing.y;
            if (value.positioned)
            {
                float diameter = (stick.scalingAxis == UltimateJoystick.ScalingAxis.Height ? Screen.height : Screen.width) * stick.joystickSize / 10f;
                Rect safe = Screen.safeArea;
                Vector2 center = safe.min + Vector2.Scale(safe.size, value.position);
                float half = diameter * .5f;
                center.x = Mathf.Clamp(center.x, safe.xMin + half, safe.xMax - half);
                center.y = Mathf.Clamp(center.y, safe.yMin + half, safe.yMax - half);
                float x = (center.x - half) / Mathf.Max(1, Screen.width - diameter);
                stick.customSpacing_X = (stick.anchor == UltimateJoystick.Anchor.Left ? x : 1 - x) * 100;
                stick.customSpacing_Y = (center.y - half) / Mathf.Max(1, Screen.height - diameter) * 100;
            }
            stick.UpdatePositioning();
        }
        public static Camera EventCamera(RectTransform rect)
        {
            var canvas = rect.GetComponentInParent<Canvas>(true)?.rootCanvas;
            return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        }
        public static Rect ScreenBounds(RectTransform rect)
        {
            var points = new Vector3[4]; rect.GetWorldCorners(points);
            Camera camera = EventCamera(rect);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, points[0]), max = min;
            foreach (var point in points)
            {
                var screen = RectTransformUtility.WorldToScreenPoint(camera, point);
                min = Vector2.Min(min, screen); max = Vector2.Max(max, screen);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
        public static void Place(RectTransform rect, Vector2 normalized)
        {
            Rect safe = Screen.safeArea;
            MoveCenter(rect, safe.min + Vector2.Scale(safe.size, normalized));
            ClampToSafeArea(rect);
        }
        public static void MoveCenter(RectTransform rect, Vector2 screen)
        {
            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(rect, screen, EventCamera(rect), out var point))
                rect.position += point - rect.TransformPoint(rect.rect.center);
        }
        public static void ClampToSafeArea(RectTransform rect)
        {
            Rect bounds = ScreenBounds(rect), safe = Screen.safeArea;
            Vector2 half = Vector2.Min(bounds.size * .5f, safe.size * .5f);
            Vector2 center = new Vector2(Mathf.Clamp(bounds.center.x, safe.xMin + half.x, safe.xMax - half.x),
                Mathf.Clamp(bounds.center.y, safe.yMin + half.y, safe.yMax - half.y));
            MoveCenter(rect, center);
        }
        public static Vector2 PreviewPosition(HudControl control)
        {
            var value = HudControlSettings.Get(control);
            if (value.positioned) return value.position;
            foreach (var layout in FindObjectsByType<HudControlLayout>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var binding in layout.bindings)
                    if (binding.control == control && binding.rect != null)
                    {
                        Rect safe = Screen.safeArea;
                        var target = binding.legacyStick != null ? binding.legacyStick.joystickBase : binding.rect;
                        var bounds = ScreenBounds(target);
                        if (bounds.width < 1 || bounds.height < 1) return HudControlSettings.DefaultPosition(control);
                        Vector2 position = (bounds.center - safe.min) / safe.size;
                        return new Vector2(Mathf.Clamp01(position.x), Mathf.Clamp01(position.y));
                    }
            return HudControlSettings.DefaultPosition(control);
        }
        void OnApplicationPause(bool paused) { if (paused) HudControlSettings.Flush(true); }
        void OnDisable() { HudControlSettings.Changed -= Refresh; HudControlSettings.Flush(true); }
    }
}
