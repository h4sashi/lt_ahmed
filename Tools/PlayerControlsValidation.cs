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
using Cinemachine;

// Real NavMesh movement, uGUI pointer events, Cinemachine orbit and combat integration.
public static class PlayerControlsValidation
{
    const string Result = "/private/tmp/lt-ahmed-controls-result.txt";
    const string Art = "Assets/Sprites/Ahmed/Radial_HUD/";
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static double deadline;
    static string error;
    static int checks;
    static PlayerScript player;
    static NPCController enemy;
    static GameObject canvasObject, eventObject;
    static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
    static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, Private).GetValue(target);
    static object Fixture(string name, params object[] args) => typeof(TakedownValidation).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    static void Check(bool value, string message) { if (!value) throw new Exception(message); checks++; Debug.Log("PASS: " + message); }
    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack; };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 120;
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
            File.WriteAllText(Result, "PASS: " + checks + " checks\n"); EditorApplication.update -= Tick; EditorApplication.Exit(0);
        }
        catch (Exception e) { File.WriteAllText(Result, "FAIL: " + e + "\n"); EditorApplication.update -= Tick; EditorApplication.Exit(1); }
    }
    static object Call(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, Private).Invoke(target, args);
    static IEnumerator Wait(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }
    static IEnumerator Tests()
    {
        yield return null;
        Fixture("SetupNavigation"); Fixture("Setup", true, false, false);
        player = (PlayerScript)typeof(TakedownValidation).GetField("player", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        enemy = (NPCController)typeof(TakedownValidation).GetField("enemy", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var nav = player.GetComponent<NavMeshAgent>();
        var animator = player.GetComponent<Animator>();
        // The saved Player prefab disables root motion; the raw imported FBX defaults to enabled.
        animator.applyRootMotion = false;
        yield return Wait(.1f);
        Check(player.enableClickToMove, "Existing players default to legacy click movement");
        nav.SetDestination(new Vector3(8, 0, -5));
        yield return Wait(.1f);
        player.enableClickToMove = false;

        canvasObject = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        eventObject = new GameObject("EventSystem", typeof(EventSystem));
        var stickObject = new GameObject("Joystick", typeof(RectTransform), typeof(Image));
        stickObject.SetActive(false);
        var rect = (RectTransform)stickObject.transform; rect.SetParent(canvasObject.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0, .5f); rect.pivot = new Vector2(0, .5f);
        rect.sizeDelta = new Vector2(176, 176); rect.anchoredPosition = new Vector2(52, 0);
        var knobObject = new GameObject("Knob", typeof(RectTransform), typeof(Image));
        var knob = (RectTransform)knobObject.transform; knob.SetParent(rect, false); knob.sizeDelta = new Vector2(100, 100);
        var stick = stickObject.AddComponent<PlayerJoystick>(); Set(stick, "player", player); Set(stick, "knob", knob);
        Set(player, "joystick", stick); stickObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        Vector2 centre = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { pointerId = -1, position = centre, button = PointerEventData.InputButton.Left };
        yield return null;
        Check(!nav.hasPath && !nav.updateRotation, "Switching to joystick cancels navigation and automatic rotation");
        stick.OnPointerDown(pointer);
        Check(stick.Value == Vector2.zero && knob.anchoredPosition == Vector2.zero, "Left-pivot artwork uses its visual centre");
        pointer.position = centre + Vector2.up * 2; stick.OnDrag(pointer);
        Check(stick.Value == Vector2.zero, "Joystick dead zone suppresses accidental movement");
        pointer.position = centre + Vector2.up * 200; stick.OnDrag(pointer);
        Check(Vector2.Distance(stick.Value, Vector2.up) < .001f && Mathf.Abs(knob.anchoredPosition.magnitude - 38f) < .01f,
            "Knob travel and analog input clamp to the circle");
        var second = new PointerEventData(EventSystem.current) { pointerId = 44, position = centre - Vector2.up * 200 };
        stick.OnPointerDown(second); stick.OnDrag(second); stick.OnPointerUp(second);
        Check(stick.Value.y > .99f, "A second finger cannot steal or release the joystick");
        Check(!player.CanStartCameraLook(centre), "Interactive joystick blocks camera look admission");

        var viewObject = new GameObject("View", typeof(Camera)); viewObject.tag = "MainCamera";
        Set(player, "movementCamera", viewObject.transform);
        viewObject.transform.rotation = Quaternion.Euler(45, 90, 0);
        Vector3 start = player.transform.position;
        yield return Wait(.4f);
        Check(player.transform.position.x > start.x + .5f && Mathf.Abs(player.transform.position.z - start.z) < .15f,
            "Holding up actually moves the agent along a camera rotated ninety degrees");
        Check(animator.GetBool("Run"), "Actual joystick movement drives the Run animation");
        Check(Vector3.Dot(player.transform.forward, Vector3.right) > .9f, "Player turns smoothly toward movement");
        Vector3 diagonal = (Vector3)Call(player, "CameraRelativeDirection", new Vector2(.7071068f, .7071068f));
        Check(Mathf.Abs(diagonal.magnitude - 1) < .001f, "Diagonal movement does not gain speed");
        stick.OnPointerUp(pointer);
        yield return Wait(.35f);
        start = player.transform.position; yield return Wait(.15f);
        Check(Vector3.Distance(start, player.transform.position) < .01f && !animator.GetBool("Run"),
            "Release settles to idle without drift (distance=" + Vector3.Distance(start, player.transform.position) +
            ", running=" + animator.GetBool("Run") + ", velocity=" + Get<Vector3>(player, "joystickVelocity") + ")");
        Check(knob.anchoredPosition.magnitude < .1f, "Knob animates back to centre");

        stick.OnPointerDown(pointer); player.SetTakedownSelectionOpen(true);
        Check(stick.Value == Vector2.zero, "Opening the skill wheel immediately clears joystick input");
        start = player.transform.position; yield return Wait(.15f);
        Check(Vector3.Distance(start, player.transform.position) < .01f, "Skill selection blocks locomotion");
        player.SetTakedownSelectionOpen(false);
        yield return Wait(.1f);
        Check(Vector3.Distance(start, player.transform.position) < .01f, "Closing the wheel requires a fresh joystick press");
        stick.OnPointerDown(pointer); player.SetCombatPaused(true);
        Check(stick.Value == Vector2.zero && !player.CanAcceptGameplayInput, "Pause cancels input");
        player.SetCombatPaused(false);
        nav.enabled = false; stick.OnPointerDown(pointer); yield return null;
        Check(stick.Value == Vector2.zero, "Disabled navigation clears input without errors"); nav.enabled = true;
        stick.OnPointerDown(pointer); player.enabled = false;
        Check(stick.Value == Vector2.zero, "Disabling the player releases the joystick"); player.enabled = true;

        nav.Warp(new Vector3(14, 0, -5)); pointer.position = centre + Vector2.up * 200; stick.OnPointerDown(pointer);
        yield return Wait(.5f);
        Check(player.transform.position.x < 15 && nav.isOnNavMesh, "Direct movement cannot leave the baked NavMesh boundary");
        stick.OnPointerUp(pointer);

        var output = viewObject.GetComponent<Camera>(); output.fieldOfView = 62;
        var orbit = viewObject.AddComponent<PlayerCameraOrbit>(); Set(orbit, "player", player);
        yield return Wait(.6f);
        Check(viewObject.GetComponent<CinemachineBrain>() == null && orbit.IsControlling,
            "Direct orbit works with a plain Camera and no Cinemachine brain or virtual cameras");
        Vector3 focus = player.transform.position + Vector3.up * 2.2f;
        Vector3 offset = viewObject.transform.position - focus;
        Check(Mathf.Abs(offset.magnitude - 25.2f) < .01f &&
            Vector3.Dot(viewObject.transform.forward, -offset.normalized) > .999f,
            "Main Camera follows and aims directly at the player focus");
        player.transform.rotation = Quaternion.Euler(0, 230, 0); yield return Wait(.1f);
        Check(Vector3.Distance(offset, viewObject.transform.position - (player.transform.position + Vector3.up * 2.2f)) < .01f,
            "Turning the player does not spin the Main Camera");
        Vector2 right = new Vector2(Screen.width * .75f, Screen.height * .5f);
        Check(!(bool)Call(orbit, "BeginLook", 20, new Vector2(Screen.width * .3f, Screen.height * .2f)), "Left half cannot start camera look");
        Check((bool)Call(orbit, "BeginLook", 20, right), "Right half starts camera look");
        float oldYaw = Get<float>(orbit, "targetYaw");
        Call(orbit, "DragLook", 21, right + Vector2.right * 100);
        Check(Get<float>(orbit, "targetYaw") == oldYaw, "Unowned finger cannot rotate the camera");
        Call(orbit, "EndLook", 21);
        Check(!(bool)Call(orbit, "BeginLook", 22, right), "Unowned release cannot steal the camera gesture");
        Call(orbit, "DragLook", 20, right + new Vector2(Screen.width / 4f, -Screen.height * 3f));
        Check(Mathf.Abs(Get<float>(orbit, "targetYaw") - oldYaw - 60f) < .01f && Get<float>(orbit, "targetPitch") == 70,
            "Camera drag has resolution-independent yaw and clamped pitch");
        Call(orbit, "EndLook", 20);
        var zoom = player.gameObject.AddComponent<CameraZoom>(); zoom.secondZoom = 73;
        yield return null; zoom.ExecuteZoom(); yield return Wait(.2f);
        Check(zoom.cam == null && Mathf.Abs(output.fieldOfView - 73) < .01f &&
            Vector3.Distance(offset, viewObject.transform.position - (player.transform.position + Vector3.up * 2.2f)) > 1,
            "Zoom button changes Main Camera FOV while orbiting without a virtual camera");
        zoom.ExecuteZoom(); yield return null;
        Check(Mathf.Abs(output.fieldOfView - 62) < .01f, "Zoom restores the Main Camera's initial FOV");
        zoom.ExecuteZoom();
        stick.OnPointerDown(pointer);
        Check((bool)Call(orbit, "BeginLook", 30, right) && stick.Value.y > .99f,
            "Joystick and right-side look can be owned simultaneously");
        player.SetTakedownSelectionOpen(true); yield return null;
        Check(!(bool)Call(orbit, "BeginLook", 31, right) && Get<int?>(orbit, "pointer") == null,
            "Skill wheel cancels and blocks camera gestures");
        player.SetTakedownSelectionOpen(false);
        var overlayObject = new GameObject("Right HUD action", typeof(RectTransform), typeof(Image), typeof(Button));
        var overlay = (RectTransform)overlayObject.transform; overlay.SetParent(canvasObject.transform, false);
        overlay.position = right; overlay.sizeDelta = new Vector2(100, 100); Canvas.ForceUpdateCanvases();
        yield return null; // Let uGUI register the newly created graphic with the raycaster.
        Check(!(bool)Call(orbit, "BeginLook", 31, right), "Right-side action buttons do not rotate the camera");
        Object.DestroyImmediate(overlayObject);
        // Optional existing drivers must never compete with direct orbit during gameplay.
        orbit.enabled = false;
        var brain = viewObject.AddComponent<CinemachineBrain>();
        brain.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0);
        var rigObject = new GameObject("Legacy gameplay rig");
        var camera = rigObject.AddComponent<CinemachineVirtualCamera>(); camera.Follow = player.transform; camera.LookAt = player.transform;
        camera.Priority = 11; camera.m_Lens.FieldOfView = 62;
        var body = camera.AddCinemachineComponent<CinemachineTransposer>();
        body.m_BindingMode = CinemachineTransposer.BindingMode.LockToTargetWithWorldUp;
        Vector3 originalOffset = body.m_FollowOffset = new Vector3(0, 21.6f, -16.1f);
        var aim = camera.AddCinemachineComponent<CinemachineComposer>();
        aim.m_TrackedObjectOffset = new Vector3(3.64f, -1.84f, 0); aim.m_LookaheadTime = 1;
        Set(orbit, "cameraDriversToSuspend", new Behaviour[] {brain}); orbit.enabled = true;
        yield return Wait(.5f);
        Check(!brain.enabled && orbit.IsControlling, "Existing Brain is disabled throughout direct gameplay");
        Check(body.m_FollowOffset == originalOffset && body.m_BindingMode == CinemachineTransposer.BindingMode.LockToTargetWithWorldUp &&
            aim.m_LookaheadTime == 1 && camera.LookAt == player.transform && camera.m_Lens.FieldOfView == 62,
            "Direct orbit does not edit virtual camera transforms, binding, aim or zoom");
        var cinematicObject = new GameObject("Cinematic owner");
        Check(orbit.SuspendForCinematic(cinematicObject) && brain.enabled && !orbit.IsControlling,
            "Explicit cinematic ownership restores the other camera driver");
        Check(!(bool)Call(orbit, "BeginLook", 31, right), "Cinematic ownership blocks orbit input");
        orbit.ResumeFromCinematic(cinematicObject, .2f);
        Check(!brain.enabled && orbit.IsControlling, "Cinematic return immediately stops the other driver");
        yield return Wait(.3f);
        Check(Mathf.Abs(output.fieldOfView - 73) < .01f, "Returning from cinematic restores the player's zoom");
        Object.DestroyImmediate(cinematicObject);
        player.SetCombatPaused(true); player.enabled = false; yield return null;
        Check(!(bool)Call(orbit, "BeginLook", 31, right) && brain.enabled, "Pause releases the Main Camera and blocks look");
        player.enabled = true; player.SetCombatPaused(false); yield return Wait(.5f);
        Check(!brain.enabled && orbit.IsControlling, "Resume restores direct Main Camera ownership");
        player.enableClickToMove = true; yield return null;
        Check(brain.enabled && !orbit.IsControlling && nav.updateRotation,
            "Legacy toggle restores the original camera driver and navigation rotation");
        stick.OnPointerDown(pointer); Check(stick.Value == Vector2.zero, "Joystick stays inactive in click-to-move mode");
        nav.SetDestination(new Vector3(0, 0, -5)); start = player.transform.position;
        yield return Wait(.3f); Check(Vector3.Distance(start, player.transform.position) > .3f, "Legacy path navigation works after toggling back");
        player.enableClickToMove = false; yield return null;
        Check(!nav.hasPath && !nav.updateRotation, "Switching back to joystick cancels the legacy path again");

        // Exercise an actual paired takedown after direct movement, with the new orbit rig installed.
        stick.ResetInput(); nav.Warp(new Vector3(0, 0, -1.2f)); player.transform.rotation = Quaternion.identity;
        enemy.GetComponent<NavMeshAgent>().Warp(Vector3.zero); enemy.transform.rotation = Quaternion.identity;
        Check(player.SelectTakedown(1) && player.TryBeginRearAttack(enemy), "Joystick mode can begin an explicit rear takedown");
        Check(!player.CanAcceptGameplayInput && !(bool)Call(orbit, "BeginLook", 31, right), "Paired animation owns both movement and camera input");
        Check(player.GetComponent<TakedownCamera>().IsActive && brain.enabled && !orbit.IsControlling,
            "Existing takedown cinematic receives exclusive camera ownership");
        yield return Wait(.1f);
        var shot = player.GetComponent<TakedownCamera>();
        var exitWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        exitWall.name = "Wall between cinematic and direct gameplay camera";
        exitWall.transform.position = (output.transform.position + orbit.GameplayPosition) * .5f;
        exitWall.transform.localScale = Vector3.one * 2f;
        Physics.SyncTransforms();
        Check(!Get<TakedownCameraPlacement>(shot, "placement").CanMove(output.transform.position, orbit.GameplayPosition),
            "Return-path fixture places a real obstruction between the two camera views");
        shot.End();
        Check(orbit.IsControlling && !brain.enabled && Get<float>(orbit, "blendDuration") == 0f,
            "An obstructed cinematic return cuts to direct gameplay instead of blending through a wall");
        Object.DestroyImmediate(exitWall);
        yield return (IEnumerator)Fixture("UntilComplete");
        Check(!player.IsAttacking && player.CanAcceptGameplayInput, "Controls recover after paired takedown completion");
        yield return Wait(.5f);
        Check(orbit.IsControlling && !brain.enabled && Mathf.Abs(output.fieldOfView - 73) < .01f,
            "Paired takedown returns to the direct Main Camera and preserves zoom");
        orbit.enabled = false; brain.enabled = false; orbit.enabled = true; yield return null;
        orbit.enabled = false;
        Check(!brain.enabled, "A driver originally disabled remains disabled when orbit releases it");
        Object.DestroyImmediate(viewObject); Object.DestroyImmediate(rigObject);
        Object.DestroyImmediate(canvasObject); Object.DestroyImmediate(eventObject); Fixture("Cleanup");
    }
}
