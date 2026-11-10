using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Imports every actual migrated HUD, then binds it to the real actor/control fixture.
public static class GameplayUiRolloutValidation
{
    [Serializable] public class Level { public string name, prefab; public string[] objectives; }
    [Serializable] public class Manifest { public Level[] scenes; }
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    const string Result = "/private/tmp/lt-ahmed-ui-rollout-unity-result.txt";
    static string error;
    static double deadline;
    static int checks, levels;
    static PlayerScript player;
    static Camera view;
    static PlayerCameraOrbit orbit;
    static CameraZoom zoom;
    static PauseScript pause;
    static GameObject events;
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    static object Fixture(string name, params object[] args) => typeof(TakedownValidation).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
    static void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; Debug.Log("PASS: " + message); }
    static IEnumerator Wait(float seconds) { float end = Time.time + seconds; while (Time.time < end) yield return null; }
    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack; };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 180;
        routines.Push(Tests()); EditorApplication.update += Tick; EditorApplication.isPlaying = true;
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
            File.WriteAllText(Result, "PASS: " + checks + " checks across " + levels + " scene HUDs\n");
            EditorApplication.update -= Tick; EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Result, "FAIL: " + e + "\n");
            EditorApplication.update -= Tick; EditorApplication.Exit(1);
        }
    }
    static Transform Named(GameObject root, string name) => root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
    static bool OnScreen(RectTransform rect)
    {
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        return Vector3.Distance(corners[0], corners[2]) > 20f &&
            corners.All(c => { Vector2 p = RectTransformUtility.WorldToScreenPoint(null, c); return p.x >= -1 && p.x <= Screen.width + 1 && p.y >= -1 && p.y <= Screen.height + 1; });
    }
    static void Capture(GameObject root, string name)
    {
        var cameraObject = new GameObject("UI Render Camera");
        var camera = cameraObject.AddComponent<Camera>(); camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.045f, .055f, .055f); camera.cullingMask = 1 << 5;
        var target = new RenderTexture(1280, 720, 24); camera.targetTexture = target;
        var canvases = root.GetComponentsInChildren<Canvas>(true);
        foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1f; }
        Canvas.ForceUpdateCanvases(); camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
        File.WriteAllBytes("/private/tmp/lt-ahmed-hud-" + name + ".png", image.EncodeToPNG());
        RenderTexture.active = null;
        foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
        Object.DestroyImmediate(image); Object.DestroyImmediate(cameraObject); Object.DestroyImmediate(target);
    }
    static IEnumerator Tests()
    {
        yield return null;
        Fixture("SetupNavigation"); Fixture("Setup", true, false, false);
        player = (PlayerScript)typeof(TakedownValidation).GetField("player", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        var enemy = (NPCController)typeof(TakedownValidation).GetField("enemy", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        enemy.enabled = false; enemy.GetComponent<NavMeshAgent>().isStopped = true;
        foreach (var option in player.takedowns) option.enabled = true;
        player.enableClickToMove = false;
        player.GetComponent<Animator>().applyRootMotion = false;
        var cameraObject = new GameObject("Main Camera", typeof(Camera)); cameraObject.tag = "MainCamera";
        view = cameraObject.GetComponent<Camera>(); view.fieldOfView = 74.18f;
        orbit = cameraObject.AddComponent<PlayerCameraOrbit>(); Set(orbit, "player", player); Set(orbit, "distance", 15f);
        Set(player, "movementCamera", view.transform);
        zoom = player.gameObject.AddComponent<CameraZoom>(); Set(zoom, "directOrbit", orbit); zoom.secondZoom = 73f;
        pause = new GameObject("Pause binding").AddComponent<PauseScript>(); pause.enabled = false;
        events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/Fixtures/GameplayUI/manifest.json"));
        foreach (Level level in manifest.scenes)
        {
            string label = level.name + ": ";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(level.prefab);
            Check(prefab != null, label + "actual scene HUD imports");
            var root = Object.Instantiate(prefab);
            Check(root.GetComponentsInChildren<Transform>(true).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), label + "all serialized UI script GUIDs resolve");
            var stick = root.GetComponentInChildren<PlayerJoystick>(true);
            var wheel = root.GetComponentInChildren<TakedownRadialWheel>(true);
            var objective = root.GetComponentInChildren<ObjectivePresentation>(true);
            Check(stick != null && wheel != null && objective != null, label + "joystick, skill wheel and objective presenter exist");
            Set(stick, "player", player); Set(wheel, "player", player); Set(player, "joystick", stick);
            Named(root, "TopContainer").gameObject.SetActive(true);
            Named(root, "BottomContainer").gameObject.SetActive(true);
            var zoomButton = Named(root, "switchCameraButton").GetComponent<Button>(); zoomButton.gameObject.SetActive(true);
            var markers = zoomButton.GetComponentsInChildren<Transform>(true).Where(t => t.name.EndsWith("_Activator")).ToArray();
            Set(zoom, "zoom1xActivator", markers.Single(t => t.parent.GetComponent<TMP_Text>().text == "1x").gameObject);
            Set(zoom, "zoom2xActivator", markers.Single(t => t.parent.GetComponent<TMP_Text>().text == "2x").gameObject);
            zoom.zoomValue = zoomButton.GetComponentsInChildren<TextMeshProUGUI>(true).Single(t => t.text == "1x");
            Set(zoom, "initialized", false); Set(zoom, "isSecondZoom", false);
            root.SetActive(true); yield return Wait(.06f); Canvas.ForceUpdateCanvases();
            Check(Get<RectTransform>(stick, "knob") != null && Get<TMP_FontAsset>(wheel, "font") != null && Get<Sprite>(wheel, "selectedRim") != null,
                label + "knob and skill-wheel visual references resolve");
            Check(OnScreen((RectTransform)stick.transform) && OnScreen((RectTransform)wheel.transform) && OnScreen((RectTransform)zoomButton.transform) && OnScreen((RectTransform)Named(root, "PauseButton")),
                label + "joystick, action, zoom and pause bounds fit 1280x720");
            var pointer = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left };
            var stickRect = (RectTransform)stick.transform;
            Vector2 centre = RectTransformUtility.WorldToScreenPoint(null, stickRect.TransformPoint(stickRect.rect.center));
            pointer.position = centre; stick.OnPointerDown(pointer);
            pointer.position = centre + Vector2.up * 200f; stick.OnDrag(pointer);
            Check(stick.Value.y > .99f, label + "authored joystick geometry produces movement input");
            stick.OnPointerUp(pointer);
            var pauseButton = Named(root, "PauseButton").GetComponent<Button>();
            pause.isPaused = false; pauseButton.onClick.AddListener(pause.Pause); pauseButton.onClick.Invoke();
            Check(pause.isPaused, label + "pause button invokes the real pause entry point");
            zoomButton.onClick.AddListener(zoom.ExecuteZoom); zoomButton.onClick.Invoke();
            Check(Mathf.Abs(orbit.FieldOfView - 73f) < .01f && Get<GameObject>(zoom, "zoom2xActivator").activeSelf && !Get<GameObject>(zoom, "zoom1xActivator").activeSelf,
                label + "zoom toggles the camera and both selection markers");
            zoomButton.onClick.Invoke();
            pointer.position = RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)wheel.transform).TransformPoint(((RectTransform)wheel.transform).rect.center));
            wheel.OnPointerDown(pointer); yield return Wait(.4f);
            Check(wheel.IsOpen && !Named(root, "StoneBtn").gameObject.activeSelf && !zoomButton.gameObject.activeSelf,
                label + "holding TAKEDOWN opens the wheel and hides adjacent buttons");
            wheel.OnCancel(new BaseEventData(EventSystem.current));
            Check(!wheel.IsOpen && Named(root, "StoneBtn").gameObject.activeSelf && zoomButton.gameObject.activeSelf,
                label + "cancelling restores the action controls");
            objective.SetReducedMotion(true);
            var body = Get<TextMeshProUGUI>(objective, "body");
            var heading = Get<TextMeshProUGUI>(objective, "heading");
            foreach (string order in level.objectives)
            {
                objective.Present(null, order, 3f); body.ForceMeshUpdate(); heading.ForceMeshUpdate();
                Check(!body.isTextOverflowing && !heading.isTextOverflowing, label + "mission text fits: " + order);
            }
            if (new[] { "KEYBOARD KAMIKAZE 1", "AORTIC ARSENAL", "MEMO MELTDOWN", "GHOSTS & GEARS", "GENESIS OF BREATH" }.Contains(level.name))
            {
                objective.Present(null, level.objectives[0], 3f); yield return Wait(.2f);
                Capture(root, level.name.Replace(' ', '-').Replace('&', '-'));
            }
            Object.DestroyImmediate(root); levels++;
            yield return null;
        }
        Check(levels == 28, "All 28 uppercase gameplay scenes were imported and exercised");
        Fixture("Cleanup"); Object.DestroyImmediate(events); Object.DestroyImmediate(cameraObject); Object.DestroyImmediate(pause.gameObject);
    }
}
