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

// Real NavMesh movement, uGUI pointer events, rear camera constraints and combat integration.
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
        ValidateEditModeLens();
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 120;
        routines.Push(Tests()); EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    static void ValidateEditModeLens()
    {
        var view = new GameObject("Edit mode output", typeof(Camera), typeof(CinemachineBrain));
        var orbit = view.AddComponent<PlayerCameraOrbit>();
        var settings = new SerializedObject(orbit);
        settings.FindProperty("initialFieldOfView").floatValue = 87f;
        settings.ApplyModifiedPropertiesWithoutUndo();
        var rig = new GameObject("Edit mode intro", typeof(CinemachineVirtualCamera));
        rig.GetComponent<CinemachineVirtualCamera>().m_Lens.FieldOfView = 70f;
        view.GetComponent<CinemachineBrain>().ManualUpdate();
        settings.Update();
        Check(Mathf.Abs(view.GetComponent<Camera>().fieldOfView - 70f) < .01f,
            "Real Cinemachine Brain reproduces Main Camera FOV overwrite outside Play mode");
        Check(Mathf.Abs(settings.FindProperty("initialFieldOfView").floatValue - 87f) < .01f &&
            Mathf.Abs(orbit.InitialFieldOfView - 87f) < .01f,
            "Authored initial gameplay FOV survives Edit mode Cinemachine lens updates");
        Object.DestroyImmediate(rig); Object.DestroyImmediate(view);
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
    static IEnumerator JoystickSpeedCapCases(PlayerJoystick stick, PointerEventData pointer,
        Vector2 centre, NavMeshAgent nav)
    {
        float originalCap = Get<float>(player, "joystickMaxSpeed");
        Set(player, "joystickMaxSpeed", 2.5f);
        foreach (Vector2 drag in new[] { Vector2.up * 10, Vector2.up * 25,
            Vector2.up * 200, Vector2.one * 200 })
        {
            Call(player, "ResetJoystickInput");
            nav.Warp(new Vector3(0, 0, -5));
            nav.speed = 100f;
            pointer.position = centre + drag;
            stick.OnPointerDown(pointer);
            Vector3 start = player.transform.position;
            float began = Time.time;
            float until = Time.time + .3f;
            while (Time.time < until)
            {
                yield return null;
                Check(Get<Vector3>(player, "joystickVelocity").magnitude <= 2.501f,
                    "Joystick speed stays under the cap at strength " + stick.Value.magnitude);
            }
            Check(Vector3.Distance(start, player.transform.position) <= 2.5f * (Time.time - began) + .05f,
                "Real NavMesh movement respects the joystick cap for drag " + drag);
            Check(Mathf.Abs(nav.speed - 2.5f) < .001f,
                "NavMeshAgent Speed cannot override the joystick cap");
            stick.OnPointerUp(pointer);
        }
        nav.Warp(new Vector3(0, 0, -5));
        pointer.position = centre + Vector2.up * 200;
        stick.OnPointerDown(pointer);
        yield return Wait(.2f);
        Check(Get<Vector3>(player, "joystickVelocity").magnitude > 2f,
            "Player reaches the configured cap under a full joystick hold");
        Set(player, "joystickMaxSpeed", .4f);
        yield return Wait(.05f);
        Check(Get<Vector3>(player, "joystickVelocity").magnitude <= .401f,
            "Lowering the cap immediately clamps an existing joystick velocity");
        Set(player, "joystickMaxSpeed", 0f);
        yield return Wait(.05f);
        Vector3 stopped = player.transform.position;
        yield return Wait(.1f);
        Check(Get<Vector3>(player, "joystickVelocity") == Vector3.zero &&
            Vector3.Distance(stopped, player.transform.position) < .01f,
            "A zero speed cap stops movement while the joystick is held");
        stick.OnPointerUp(pointer);
        Set(player, "joystickMaxSpeed", originalCap);
        yield return Wait(.1f);
    }
    static bool IsWithinViewLimits(PlayerCameraOrbit orbit)
    {
        Vector3 focus = player.transform.position + Vector3.up * 2.2f;
        Vector3 offset = orbit.transform.position - focus;
        Vector3 horizontal = Vector3.ProjectOnPlane(offset, Vector3.up);
        Vector3 controlForward = Quaternion.Euler(0f, player.CameraReferenceYaw, 0f) * Vector3.forward;
        float angle = Vector3.Angle(-controlForward, horizontal);
        float pitch = Mathf.Atan2(offset.y, horizontal.magnitude) * Mathf.Rad2Deg;
        return angle <= 45.01f && pitch >= 19.99f && pitch <= 70.01f &&
            Vector3.Dot(orbit.transform.forward, -offset.normalized) > .999f;
    }
    static void SetControlHeading(float yaw)
    {
        player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        Set(player, "joystickViewRotation", player.transform.rotation);
        Set(player, "joystickFacingRotation", player.transform.rotation);
        Set(player, "joystickWasMoving", false);
        Set(player, "joystickViewInitialized", true);
    }
    static IEnumerator CameraMovementCases(PlayerJoystick stick, PointerEventData pointer, Vector2 centre,
        PlayerCameraOrbit orbit, NavMeshAgent nav)
    {
        Vector2[] directions = { Vector2.up, Vector2.right, Vector2.down, Vector2.left,
            new Vector2(1, 1).normalized, new Vector2(1, -1).normalized,
            new Vector2(-1, -1).normalized, new Vector2(-1, 1).normalized };
        foreach (float pan in new[] { -40f, 40f })
        for (int index = 0; index < directions.Length; index++)
        {
            Call(player, "ResetJoystickInput");
            nav.Warp(new Vector3(0, 0, -5)); SetControlHeading(350f);
            Set(orbit, "yaw", 350f); Set(orbit, "yawVelocity", 0f);
            Set(orbit, "targetYaw", 350f + pan);
            orbit.transform.rotation = Quaternion.Euler(50f, 350f, 0f);
            Set(orbit, "targetPitch", index % 2 == 0 ? 20f : 70f);
            orbit.FieldOfView = index % 2 == 0 ? 62f : 73f;
            yield return Wait(.7f);
            Vector2 input = directions[index];
            Vector3 forward = Vector3.ProjectOnPlane(orbit.transform.forward, Vector3.up).normalized;
            Quaternion viewRotation = orbit.transform.rotation;
            Vector3 expected = forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
            pointer.position = centre + input * 200; stick.OnPointerDown(pointer);
            yield return Wait(.2f);
            Vector3 start = player.transform.position;
            bool stable = true;
            float until = Time.time + .7f;
            while (Time.time < until)
            {
                stable &= IsWithinViewLimits(orbit) && Vector3.Dot(player.JoystickMoveDirection.normalized, expected) > .999f &&
                    Quaternion.Angle(viewRotation, orbit.transform.rotation) < .1f;
                yield return null;
            }
            Vector3 displacement = player.transform.position - start;
            Check(stable && displacement.magnitude > .5f && Vector3.Dot(displacement.normalized, expected) > .999f &&
                Vector3.Dot(player.transform.forward, expected) > .995f,
                "Pan " + pan + ", stick " + input + ": moves and faces correctly without turning the camera");
        }
        Call(player, "ResetJoystickInput");
        orbit.FieldOfView = 73f;
        yield return Wait(.2f);
    }
    static IEnumerator BackwardFacingCases(PlayerJoystick stick, PointerEventData pointer, Vector2 centre,
        Vector2 lookStart, PlayerCameraOrbit orbit, NavMeshAgent nav)
    {
        Call(player, "ResetJoystickInput");
        nav.Warp(new Vector3(0, 0, -5)); SetControlHeading(350f);
        Set(orbit, "yaw", 350f); Set(orbit, "targetYaw", 350f); Set(orbit, "yawVelocity", 0f);
        orbit.transform.rotation = Quaternion.Euler(50f, 350f, 0f);
        yield return Wait(.6f);
        Quaternion initialView = orbit.transform.rotation;
        Vector3 forward = Vector3.ProjectOnPlane(orbit.transform.forward, Vector3.up).normalized;
        Vector3 start = player.transform.position;
        pointer.position = centre + Vector2.down * 200; stick.OnPointerDown(pointer);
        yield return Wait(.08f); // A short press must finish turning even after release.
        stick.OnPointerUp(pointer);
        bool steadyView = true;
        float until = Time.time + .9f;
        while (Time.time < until)
        {
            steadyView &= Quaternion.Angle(initialView, orbit.transform.rotation) < .1f;
            yield return null;
        }
        Check(steadyView && Vector3.Dot(player.transform.forward, -forward) > .999f &&
            Vector3.Dot(player.transform.position - start, -forward) > .01f,
            "Tapping down turns the character backward, retains that facing at rest, and never rotates the camera");
        start = player.transform.position;
        yield return Wait(.2f);
        Check(Vector3.Distance(start, player.transform.position) < .01f,
            "Retaining backward facing after release does not continue movement");
        player.enabled = false; yield return null; player.enabled = true;
        yield return Wait(.6f);
        Check(Quaternion.Angle(initialView, orbit.transform.rotation) < .1f &&
            Vector3.Dot(player.transform.forward, -forward) > .999f,
            "Re-enabling a backward-facing player preserves the camera heading");
        Quaternion backwardFacing = player.transform.rotation;
        Check((bool)Call(orbit, "BeginLook", 42, lookStart), "A backward-facing idle player can look around");
        Call(orbit, "DragLook", 42, lookStart - Vector2.right * Screen.width * .1f);
        Call(orbit, "EndLook", 42);
        yield return Wait(.8f);
        Check(Quaternion.Angle(backwardFacing, player.transform.rotation) < .1f &&
            Quaternion.Angle(initialView, orbit.transform.rotation) > 20f,
            "Idle panning also leaves a backward-facing character unchanged");
        Quaternion reverseView = orbit.transform.rotation;
        Vector3 reverseForward = Vector3.ProjectOnPlane(orbit.transform.forward, Vector3.up).normalized;
        pointer.position = centre + Vector2.down * 200; stick.OnPointerDown(pointer);
        Call(player, "UpdateJoystickMovement");
        Check(Vector3.Dot(player.transform.forward, -reverseForward) > .9999f &&
            Quaternion.Angle(reverseView, orbit.transform.rotation) < .01f,
            "Starting backward after an idle pan aligns reverse facing without turning the camera");
        forward = reverseForward;
        Check((bool)Call(orbit, "BeginLook", 42, lookStart), "Manual pan starts while moving backward");
        Call(orbit, "DragLook", 42, lookStart + Vector2.right * Screen.width * .15f);
        Call(orbit, "EndLook", 42);
        yield return Wait(.8f);
        Vector3 pannedForward = Vector3.ProjectOnPlane(orbit.transform.forward, Vector3.up).normalized;
        start = player.transform.position; yield return Wait(.25f);
        Vector3 moved = player.transform.position - start;
        Check(Vector3.Angle(forward, pannedForward) > 30f && moved.magnitude > .3f &&
            Vector3.Dot(moved.normalized, -pannedForward) > .999f &&
            Vector3.Dot(player.transform.forward, -pannedForward) > .999f,
            "Only a manual pan changes the heading while reverse movement and facing follow the new view");
        Quaternion pannedView = orbit.transform.rotation;
        pointer.position = centre + Vector2.up * 200; stick.OnDrag(pointer);
        yield return Wait(.9f);
        Check(Quaternion.Angle(pannedView, orbit.transform.rotation) < .1f &&
            Vector3.Dot(player.transform.forward, pannedForward) > .999f,
            "Changing from down to up turns the character forward without turning the camera");
        pointer.position = centre + Vector2.down * 7f; stick.OnDrag(pointer);
        Check(stick.Value.y < 0f && stick.Value.y > -.1f, "A light backward push remains outside the joystick dead zone");
        yield return Wait(.9f);
        Check(Quaternion.Angle(pannedView, orbit.transform.rotation) < .1f &&
            Vector3.Dot(player.transform.forward, -pannedForward) > .999f,
            "A light backward push turns the character just like a full-strength push");
        pointer.position = centre + Vector2.right * 200; stick.OnDrag(pointer);
        yield return Wait(.9f);
        Check(Quaternion.Angle(pannedView, orbit.transform.rotation) < .1f &&
            Vector3.Dot(player.transform.forward, Vector3.Cross(Vector3.up, pannedForward)) > .999f,
            "Right input after a backward turn faces right without rotating the camera");
        stick.OnPointerUp(pointer); yield return Wait(.3f);
    }
    static IEnumerator AnalogFacingCases(PlayerJoystick stick, PointerEventData pointer, Vector2 centre,
        PlayerCameraOrbit orbit, NavMeshAgent nav)
    {
        Call(player, "ResetJoystickInput");
        nav.Warp(new Vector3(0, 0, -5)); SetControlHeading(350f);
        Set(orbit, "yaw", 350f); Set(orbit, "targetYaw", 350f); Set(orbit, "yawVelocity", 0f);
        orbit.transform.rotation = Quaternion.Euler(50f, 350f, 0f);
        yield return Wait(.6f);
        Quaternion view = orbit.transform.rotation;
        Vector3 forward = Vector3.ProjectOnPlane(orbit.transform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        pointer.position = centre + Vector2.up * 200; stick.OnPointerDown(pointer);
        yield return Wait(.2f);
        foreach (Vector2 input in new[] { Vector2.left, new Vector2(-1f, -.4f).normalized,
            new Vector2(.3f, -1f).normalized, Vector2.right, new Vector2(-.4f, 1f).normalized })
        {
            // Change direction without lifting the stick. Non-45-degree inputs must
            // retain their exact angles rather than selecting a discrete facing.
            Quaternion before = player.transform.rotation;
            Vector3 expected = forward * input.y + right * input.x;
            pointer.position = centre + input * 200; stick.OnDrag(pointer);
            Call(player, "UpdateJoystickMovement");
            float remaining = Quaternion.Angle(player.transform.rotation, Quaternion.LookRotation(expected));
            Check(Quaternion.Angle(before, player.transform.rotation) > .01f && remaining > 1f,
                "Held joystick " + input + ": body begins turning smoothly rather than snapping");
            bool steadyView = true;
            float until = Time.time + .9f;
            while (Time.time < until)
            {
                steadyView &= Quaternion.Angle(view, orbit.transform.rotation) < .1f;
                yield return null;
            }
            Check(steadyView && Vector3.Dot(player.transform.forward, expected) > .999f &&
                Vector3.Dot(player.JoystickMoveDirection.normalized, expected) > .999f,
                "Held joystick " + input + ": facing matches the exact analog direction without camera rotation");
        }
        stick.OnPointerUp(pointer); yield return Wait(.3f);
        Quaternion finalFacing = player.transform.rotation;
        yield return Wait(.3f);
        Check(Quaternion.Angle(finalFacing, player.transform.rotation) < .1f &&
            Quaternion.Angle(view, orbit.transform.rotation) < .1f,
            "Releasing a diagonal keeps that body facing and the camera heading");
    }
    static IEnumerator Tests()
    {
        yield return null;
        var authoredView = new GameObject("Authored gameplay lens");
        authoredView.SetActive(false);
        var authoredOutput = authoredView.AddComponent<Camera>();
        authoredOutput.fieldOfView = 60f;
        var authoredOrbit = authoredView.AddComponent<PlayerCameraOrbit>();
        var authoredSettings = new SerializedObject(authoredOrbit);
        authoredSettings.FindProperty("initialFieldOfView").floatValue = 87f;
        authoredSettings.ApplyModifiedPropertiesWithoutUndo();
        // A Brain may preview an intro lens before the player claims the camera.
        authoredOutput.fieldOfView = 70f;
        authoredView.SetActive(true);
        Check(Mathf.Abs(authoredOrbit.InitialFieldOfView - 87f) < .01f &&
            Mathf.Abs(authoredOrbit.FieldOfView - 87f) < .01f,
            "Serialized initial gameplay FOV above 70 survives a different intro camera lens at startup");
        Object.DestroyImmediate(authoredView);
        Fixture("SetupNavigation"); Fixture("Setup", true, false, false);
        player = (PlayerScript)typeof(TakedownValidation).GetField("player", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        enemy = (NPCController)typeof(TakedownValidation).GetField("enemy", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        var nav = player.GetComponent<NavMeshAgent>();
        var animator = player.CharacterAnimator;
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
        Check(Vector3.Dot(player.transform.forward, Vector3.right) > .9f, "Player turns smoothly toward the viewing direction");
        Vector3 diagonal = (Vector3)Call(player, "CameraRelativeDirection", new Vector2(.7071068f, .7071068f));
        Check(Mathf.Abs(diagonal.magnitude - 1) < .001f, "Diagonal movement does not gain speed");
        stick.OnPointerUp(pointer);
        yield return Wait(.35f);
        start = player.transform.position; yield return Wait(.15f);
        Check(Vector3.Distance(start, player.transform.position) < .01f && !animator.GetBool("Run"),
            "Release settles to idle without drift (distance=" + Vector3.Distance(start, player.transform.position) +
            ", running=" + animator.GetBool("Run") + ", velocity=" + Get<Vector3>(player, "joystickVelocity") + ")");
        Check(knob.anchoredPosition.magnitude < .1f, "Knob animates back to centre");

        yield return JoystickSpeedCapCases(stick, pointer, centre, nav);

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
        // Keep the motion fixture's framing explicit when gameplay defaults are tuned.
        Set(orbit, "distance", 25.2f); Set(orbit, "focusHeight", 2.2f); Set(orbit, "initialFieldOfView", 0f);
        yield return Wait(.6f);
        Check(viewObject.GetComponent<CinemachineBrain>() == null && orbit.IsControlling,
            "Direct orbit works with a plain Camera and no Cinemachine brain or virtual cameras");
        Vector3 focus = player.transform.position + Vector3.up * 2.2f;
        Vector3 offset = viewObject.transform.position - focus;
        Check(Mathf.Abs(offset.magnitude - 25.2f) < .01f &&
            Vector3.Dot(viewObject.transform.forward, -offset.normalized) > .999f,
            "Main Camera follows and aims directly at the player focus");
        float beforeBodyTurn = orbit.transform.eulerAngles.y;
        player.transform.rotation = Quaternion.Euler(0, 230, 0);
        Call(orbit, "UpdateView", 1f / 60f);
        Check(IsWithinViewLimits(orbit) && Mathf.Abs(Mathf.DeltaAngle(beforeBodyTurn, orbit.transform.eulerAngles.y)) < .1f,
            "A sudden character turn cannot rotate the camera");
        yield return Wait(.8f);
        Check(Vector3.Dot(player.transform.forward, Vector3.ProjectOnPlane(viewObject.transform.forward, Vector3.up).normalized) > .999f,
            "After an external turn the player realigns with the constrained view");
        Set(orbit, "targetYaw", 0f);
        SetControlHeading(350f);
        for (int i = 0; i < 120; i++) Call(orbit, "UpdateView", 1f / 60f);
        bool stableWrap = true;
        for (int i = 0; i < 80; i++)
        {
            float beforeYaw = viewObject.transform.eulerAngles.y;
            SetControlHeading(350f + i * .5f);
            Call(orbit, "UpdateView", 1f / 60f);
            stableWrap &= IsWithinViewLimits(orbit) && Mathf.Abs(Mathf.DeltaAngle(beforeYaw, viewObject.transform.eulerAngles.y)) < 1f;
        }
        Check(stableWrap, "Control-heading limits handle wraparound without a camera snap");
        float[] rates = { 30f, 60f, 120f };
        float lowest = float.PositiveInfinity, highest = float.NegativeInfinity;
        foreach (float rate in rates)
        {
            SetControlHeading(0f);
            Set(orbit, "yaw", 0f); Set(orbit, "yawVelocity", 0f); Set(orbit, "targetYaw", 30f);
            for (int frame = 0; frame < (int)(rate * .5f); frame++) Call(orbit, "UpdateView", 1f / rate);
            lowest = Mathf.Min(lowest, viewObject.transform.eulerAngles.y);
            highest = Mathf.Max(highest, viewObject.transform.eulerAngles.y);
        }
        Check(highest - lowest < .1f && lowest > 29f,
            "Camera damping settles consistently at 30, 60 and 120 frames per second");
        Set(orbit, "targetYaw", 0f);
        for (int i = 0; i < 120; i++) Call(orbit, "UpdateView", 1f / 60f);
        Vector2 right = new Vector2(Screen.width * .75f, Screen.height * .5f);
        Check(!(bool)Call(orbit, "BeginLook", 20, new Vector2(Screen.width * .3f, Screen.height * .2f)), "Left half cannot start camera look");
        Check((bool)Call(orbit, "BeginLook", 20, right), "Right half starts camera look");
        float oldYaw = Get<float>(orbit, "targetYaw");
        Call(orbit, "DragLook", 21, right + Vector2.right * 100);
        Check(Get<float>(orbit, "targetYaw") == oldYaw, "Unowned finger cannot rotate the camera");
        Call(orbit, "EndLook", 21);
        Check(!(bool)Call(orbit, "BeginLook", 22, right), "Unowned release cannot steal the camera gesture");
        Call(orbit, "DragLook", 20, right + new Vector2(Screen.width / 4f, -Screen.height * 3f));
        Check(Get<float>(orbit, "targetYaw") == 45f && Get<float>(orbit, "targetPitch") == 70,
            "Camera drag clamps horizontal look to the rear arc and vertical look to the pitch range");
        Vector2 farRight = right + new Vector2(Screen.width * 20f, Screen.height * 20f);
        Call(orbit, "DragLook", 20, farRight);
        Check(Get<float>(orbit, "targetYaw") == 45f && Get<float>(orbit, "targetPitch") == 20f,
            "Repeated full-width swipes cannot wind the camera around the player");
        Call(orbit, "DragLook", 20, farRight - Vector2.right * Screen.width * .01f);
        Check(Mathf.Abs(Get<float>(orbit, "targetYaw") - 42.6f) < .01f,
            "Reversing a swipe responds immediately after reaching the yaw limit");
        Call(orbit, "DragLook", 20, right - new Vector2(Screen.width * 20f, Screen.height * 20f));
        Call(orbit, "UpdateView", .2f);
        Check(Get<float>(orbit, "targetYaw") == -45f && Get<float>(orbit, "targetPitch") == 70f && IsWithinViewLimits(orbit),
            "The opposite yaw limit and a long frame still keep the rendered view behind the player");
        Call(orbit, "EndLook", 20);
        var zoom = player.gameObject.AddComponent<CameraZoom>(); zoom.secondZoom = 73;
        yield return null; zoom.ExecuteZoom(); yield return Wait(.2f);
        Check(zoom.cam == null && Mathf.Abs(output.fieldOfView - 73) < .01f &&
            Vector3.Distance(offset, viewObject.transform.position - (player.transform.position + Vector3.up * 2.2f)) > 1,
            "Zoom button changes Main Camera FOV while orbiting without a virtual camera");
        zoom.ExecuteZoom(); yield return null;
        Check(Mathf.Abs(output.fieldOfView - 62) < .01f, "Zoom restores the Main Camera's initial FOV");
        Set(orbit, "initialFieldOfView", 87f);
        yield return Wait(.2f);
        Check(Mathf.Abs(output.fieldOfView - 87f) < .01f && Mathf.Abs(zoom.initialZoom - 87f) < .01f,
            "Editing Initial Field Of View live updates the 1x lens and zoom preset above 70");
        zoom.ExecuteZoom(); yield return null;
        Set(orbit, "initialFieldOfView", 91f);
        yield return Wait(.2f);
        Check(Mathf.Abs(output.fieldOfView - 73f) < .01f && Mathf.Abs(zoom.initialZoom - 91f) < .01f,
            "Editing the starting lens while 2x is selected keeps the active 2x view");
        zoom.ExecuteZoom(); yield return null;
        Check(Mathf.Abs(output.fieldOfView - 91f) < .01f,
            "Returning to 1x uses the newly authored starting lens");
        Set(orbit, "initialFieldOfView", 0f);
        yield return Wait(.2f);
        Check(Mathf.Abs(output.fieldOfView - 62f) < .01f && Mathf.Abs(zoom.initialZoom - 62f) < .01f,
            "Zero restores the captured starting Camera FOV for existing scenes");
        zoom.ExecuteZoom();
        // A held forward stick must follow the rendered view throughout a pan and its
        // damping tail, without requiring a release or another joystick drag event.
        nav.Warp(new Vector3(0, 0, -5)); SetControlHeading(0f);
        Set(orbit, "yaw", 0f); Set(orbit, "targetYaw", 0f); Set(orbit, "yawVelocity", 0f);
        viewObject.transform.rotation = Quaternion.Euler(50, 0, 0);
        yield return Wait(.8f);
        pointer.position = centre + Vector2.up * 200; stick.OnPointerDown(pointer);
        yield return Wait(.2f);
        foreach (float pan in new[] { -1f, 1f })
        {
            Vector3 beforePan = Vector3.ProjectOnPlane(viewObject.transform.forward, Vector3.up).normalized;
            Check((bool)Call(orbit, "BeginLook", 20, right), "A second finger can pan while forward is held");
            Call(orbit, "DragLook", 20, right + Vector2.right * Screen.width * .15f * pan);
            float requested = Get<float>(orbit, "targetYaw");
            Call(orbit, "DragLook", 20, right + Vector2.right * Screen.width * .15f * pan);
            Check(Mathf.Abs(Mathf.DeltaAngle(requested, Get<float>(orbit, "targetYaw"))) < .001f,
                "A stationary look pointer does not add rotation");
            Call(orbit, "EndLook", 20);
            bool liveAxes = true, rear = true, smooth = true;
            float previousYaw = viewObject.transform.eulerAngles.y;
            float until = Time.time + .8f;
            while (Time.time < until)
            {
                Vector3 currentForward = Vector3.ProjectOnPlane(viewObject.transform.forward, Vector3.up).normalized;
                liveAxes &= Vector3.Dot((Vector3)Call(player, "CameraRelativeDirection", stick.Value), currentForward) > .9999f;
                rear &= IsWithinViewLimits(orbit);
                float step = Mathf.DeltaAngle(previousYaw, viewObject.transform.eulerAngles.y);
                smooth &= step * pan > -.01f && Mathf.Abs(step) < 15f;
                previousYaw = viewObject.transform.eulerAngles.y;
                yield return null;
            }
            Vector3 pannedForward = Vector3.ProjectOnPlane(viewObject.transform.forward, Vector3.up).normalized;
            Check(liveAxes && rear && smooth && Vector3.Angle(beforePan, pannedForward) > 30f &&
                Mathf.Abs(Mathf.DeltaAngle(requested, viewObject.transform.eulerAngles.y)) < .1f,
                "Held up continuously tracks a smooth " + (pan < 0 ? "left" : "right") + " pan, including after look release");
            Vector3 heldStart = player.transform.position;
            yield return Wait(.25f);
            Vector3 displacement = player.transform.position - heldStart;
            Check(displacement.magnitude > .3f && Vector3.Dot(displacement.normalized, pannedForward) > .999f &&
                Vector3.Dot(player.transform.forward, pannedForward) > .999f,
                "Actual forward movement and player facing follow the new view without releasing the stick");
        }
        stick.OnPointerUp(pointer); yield return Wait(.3f);
        Vector3 idleStart = player.transform.position;
        Quaternion idleFacing = player.transform.rotation;
        float idleControlYaw = player.CameraReferenceYaw;
        Check((bool)Call(orbit, "BeginLook", 20, right), "Idle player can start looking");
        Call(orbit, "DragLook", 20, right + Vector2.right * Screen.width * .1f);
        Call(orbit, "EndLook", 20);
        yield return Wait(.8f);
        Vector3 cameraForward = Vector3.ProjectOnPlane(viewObject.transform.forward, Vector3.up).normalized;
        Check(Vector3.Distance(idleStart, player.transform.position) < .01f &&
            Quaternion.Angle(idleFacing, player.transform.rotation) < .1f &&
            Vector3.Angle(player.transform.forward, cameraForward) > 20f &&
            Mathf.Abs(Mathf.DeltaAngle(idleControlYaw, player.CameraReferenceYaw)) < .01f && IsWithinViewLimits(orbit),
            "Idle panning changes the view while character facing and control heading stay fixed");
        Quaternion idleView = orbit.transform.rotation;
        pointer.position = centre + Vector2.up * 200; stick.OnPointerDown(pointer);
        Call(player, "UpdateJoystickMovement");
        Check(Vector3.Dot(player.transform.forward, cameraForward) > .9999f &&
            Quaternion.Angle(idleView, orbit.transform.rotation) < .01f,
            "The first movement frame snaps the character to the panned view without rotating the camera");
        yield return Wait(.3f);
        Check(Quaternion.Angle(idleView, orbit.transform.rotation) < .1f,
            "The camera keeps the chosen heading after movement begins");
        stick.OnPointerUp(pointer); yield return Wait(.3f);
        yield return CameraMovementCases(stick, pointer, centre, orbit, nav);
        yield return BackwardFacingCases(stick, pointer, centre, right, orbit, nav);
        yield return AnalogFacingCases(stick, pointer, centre, orbit, nav);
        // A release/re-press in the same frame must also use the new view.
        pointer.position = centre + Vector2.up * 200; stick.OnPointerDown(pointer);
        Call(player, "CameraRelativeDirection", Vector2.up);
        stick.OnPointerUp(pointer);
        viewObject.transform.rotation = Quaternion.Euler(45, viewObject.transform.eulerAngles.y + 10f, 0);
        stick.OnPointerDown(pointer);
        cameraForward = Vector3.ProjectOnPlane(viewObject.transform.forward, Vector3.up).normalized;
        Check(Vector3.Dot((Vector3)Call(player, "CameraRelativeDirection", Vector2.up), cameraForward) > .999f,
            "A same-frame release and re-press refreshes the camera reference");
        stick.OnPointerUp(pointer);
        pointer.position = centre + Vector2.up * 200;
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
        bool rearReturn = true;
        for (int i = 0; i < 20; i++)
        {
            Call(orbit, "UpdateView", .01f);
            rearReturn &= IsWithinViewLimits(orbit);
        }
        Check(rearReturn, "Every sampled cinematic return pose stays within the rear camera limits");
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
        start = player.transform.position; nav.SetDestination(start + Vector3.right * 3f);
        yield return Wait(.3f); Check(Vector3.Distance(start, player.transform.position) > .3f, "Legacy path navigation works after toggling back");
        player.enableClickToMove = false; yield return null;
        Check(!nav.hasPath && !nav.updateRotation, "Switching back to joystick cancels the legacy path again");

        // Exercise an actual paired takedown after direct movement, with the new orbit rig installed.
        stick.ResetInput(); nav.Warp(new Vector3(0, 0, -1.2f)); SetControlHeading(0f);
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
