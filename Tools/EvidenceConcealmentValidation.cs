using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Uses the previous real-animation fixture; new perception cases include collider-free corpses.
public static class EvidenceConcealmentValidation
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static readonly List<GameObject> extras = new List<GameObject>();
    static readonly List<string> results = new List<string>();
    static string error;
    static double deadline;
    static NPCController guard;
    static NavMeshAgent agent;
    static PlayerScript player;
    static object Fixture(string name, params object[] args) => typeof(TakedownValidation)
        .GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    static T Field<T>(string name) => (T)typeof(TakedownValidation)
        .GetField(name, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, Private).Invoke(target, args);
    static GameObject Extra(string name)
    {
        var item = new GameObject(name); extras.Add(item); return item;
    }
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message + "; state=" + guard.enemyState + ", pos=" + guard.transform.position);
        results.Add("PASS: " + message); Debug.Log(results.Last());
    }
    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack;
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 180;
        routines.Push(Tests()); EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Suite timed out");
            while (routines.Count > 0)
            {
                var routine = routines.Peek();
                if (!routine.MoveNext()) { routines.Pop(); continue; }
                if (routine.Current is IEnumerator nested) { routines.Push(nested); continue; }
                return;
            }
            Finish(0);
        }
        catch (Exception e) { results.Add("FAIL: " + e); Debug.LogException(e); Finish(1); }
    }
    static void Finish(int status)
    {
        File.WriteAllText("/private/tmp/lt-ahmed-evidence-concealment-result.txt", (status == 0 ? "PASS: " : "FAIL: ") +
            results.Count(item => item.StartsWith("PASS: ")) + " checks\n" + string.Join("\n", results) + "\n");
        EditorApplication.update -= Tick; EditorApplication.Exit(status);
    }
    static IEnumerator Wait(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }
    static IEnumerator Until(Func<bool> condition, float seconds = 20f)
    {
        float until = Time.time + seconds;
        while (!condition())
        {
            if (Time.time > until) throw new Exception("Condition timed out; state=" + guard.enemyState + ", pos=" + guard.transform.position);
            yield return null;
        }
    }
    static IEnumerator Setup(bool perception = true)
    {
        foreach (var coordinator in Object.FindObjectsByType<GuardAlertCoordinator>(FindObjectsSortMode.None))
            Object.DestroyImmediate(coordinator.gameObject);
        foreach (var extra in extras) if (extra != null) Object.DestroyImmediate(extra);
        extras.Clear(); Fixture("Cleanup"); Fixture("Setup", true, true, false);
        guard = Field<NPCController>("enemy"); agent = guard.GetComponent<NavMeshAgent>(); player = Field<PlayerScript>("player");
        yield return null;
        var policy = GuardAlertCoordinator.For(guard);
        Set(policy, "escalation", GuardEscalation.LocalInvestigation);
        Set(policy, "postSearchBehaviour", GuardPostSearchBehaviour.NormalPatrol);
        Set(policy, "searchDuration", 30f);
        player.enabled = false;
        Time.timeScale = 2;
        Set(guard, "reactionDuration", 1.25f);
        Set(guard, "investigationSpeed", 2f);
        Set(guard, "inspectionDuration", 2f);
        Set(guard, "bodyViewDistance", perception ? 9f : 0f);
        agent.stoppingDistance = .2f;
        var eye = Extra("Explicit test eye"); eye.transform.SetParent(guard.transform, false); eye.transform.localPosition = Vector3.up * 1.5f;
        Set(guard, "perceptionOrigin", eye.transform);
    }
    static NPCController Body(Vector3 position)
    {
        var go = Extra("Collider-free body"); go.SetActive(false); go.transform.position = position;
        var body = go.AddComponent<NPCController>(); body.enabled = false; body.isDead = true;
        body.GetComponent<NavMeshAgent>().enabled = false;
        go.SetActive(true); NPCController.DeadBodies.Add(body);
        return body;
    }
    static Transform Point(Vector3 position)
    {
        var go = Extra("Inspection marker"); go.transform.position = position; return go.transform;
    }
    static void Hear(Vector3 position) => guard.RespondToSound(new Sound(position, 18.5f, Sound.SoundType.Interesting));
    static void Scan() { Physics.SyncTransforms(); Call(guard, "ScanBodies"); }
    static GameObject Wall()
    {
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); extras.Add(wall);
        wall.transform.position = new Vector3(0, 1.5f, 2.5f); wall.transform.localScale = new Vector3(4, 3, .3f);
        return wall;
    }
    static BodyCarry carry;
    static NPCController observer;
    static BodyHidingSpot Spot(Vector3 position)
    {
        var spot = Extra("Designated container interaction").AddComponent<BodyHidingSpot>();
        spot.transform.position = position;
        var storage = Extra("Storage anchor").transform;
        storage.SetParent(spot.transform, false); storage.localPosition = Vector3.forward;
        var removal = Extra("Removal anchor").transform;
        removal.SetParent(spot.transform, false); removal.localPosition = Vector3.back * .5f;
        Set(spot, "storageAnchor", storage); Set(spot, "removalAnchor", removal);
        Set(spot, "concealer", Extra("Closed physical container").transform);
        return spot;
    }
    static void Observe(NPCController watcher, NPCController body)
    {
        Vector3 facing = body.transform.position - watcher.transform.position;
        if (facing.sqrMagnitude > .001f) watcher.transform.rotation = Quaternion.LookRotation(facing);
        Set(watcher, "bodyViewDistance", 12f);
        Physics.SyncTransforms(); Call(watcher, "ScanBodies");
        Set(watcher, "bodyViewDistance", 0f);
    }
    static IEnumerator SetupCarry()
    {
        yield return Setup(false);
        player.enabled = true; carry = player.Carry;
        Set(player, "enableTakedownCamera", false); Set(carry, "enableCarryCamera", false);
        var go = Object.Instantiate(guard.gameObject, new Vector3(0, 0, 6), Quaternion.identity); extras.Add(go);
        observer = go.GetComponent<NPCController>(); observer.waypoints = new Waypoint[0];
        Set(observer, "bodyViewDistance", 0f); Set(observer, "nearbyAlertRadius", 0f);
        Set(observer, "nextTimeToFire", Time.time + 1000);
        var eye = Extra("Observer eye").transform; eye.SetParent(observer.transform, false); eye.localPosition = Vector3.up * 1.5f;
        Set(observer, "perceptionOrigin", eye);
        yield return null;
        Check(guard.TryBeginExecution() && guard.CompleteExecution(false), "Real death produces a carryable corpse with disabled AI");
        yield return Wait(.5f);
        Check(carry.TryPickup(guard), "Existing paired pickup accepts the exposed corpse");
        yield return Until(() => carry.Phase == BodyCarry.CarryPhase.Carrying);
        Time.timeScale = 4;
    }
    static void BuildUi()
    {
        var ui = Extra("Evidence HUD"); ui.AddComponent<RectTransform>(); ui.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var zoomObject = Extra("Zoom"); zoomObject.AddComponent<RectTransform>(); zoomObject.AddComponent<Image>();
        var zoomButton = zoomObject.AddComponent<Button>(); zoomObject.transform.SetParent(ui.transform, false);
        ((RectTransform)zoomObject.transform).sizeDelta = Vector2.one * 100;
        var zoom = player.gameObject.AddComponent<CameraZoom>();
        UnityEventTools.AddPersistentListener(zoomButton.onClick, zoom.ExecuteZoom);
        var label = Extra("Zoom label"); label.AddComponent<RectTransform>(); label.transform.SetParent(zoomObject.transform, false);
        var text = label.AddComponent<TextMeshProUGUI>();
        text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Medium SDF.asset");
        zoom.zoomValue = text;
        Call(carry, "BuildButton"); Call(carry, "UpdateButton");
    }
    static IEnumerator Tests()
    {
        yield return null; Fixture("SetupNavigation");
        yield return Setup(false);
        Set(guard, "reactionDuration", 0f); Set(guard, "inspectionDuration", .1f);
        var corpse = Body(new Vector3(0, 0, 5));
        Vector3 soundPosition = corpse.transform.position;
        corpse.transform.position = new Vector3(0, 0, 25); // Moved before any observation.
        var point = Point(new Vector3(2, 0, 5)); Set(guard, "inspectionPoints", new[] { point });
        Hear(soundPosition);
        Check(guard.ConfirmedIncidents.Count == 0 && guard.CurrentInvestigationOutcome == InvestigationOutcome.None,
            "Hearing a death does not record confirmed evidence or follow its moved body");
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(guard.LastInvestigationOutcome == InvestigationOutcome.Unresolved &&
            Get<int>(guard, "visitedInspectionPoints") == 1 && guard.ConfirmedIncidents.Count == 0,
            "No visible evidence produces a bounded local inspection then unresolved route resumption");

        yield return Setup(false);
        Set(guard, "reactionDuration", 0f); Set(guard, "inspectionDuration", .1f);
        Set(guard, "unresolvedSuspicionBehaviour", UnresolvedSuspicionBehaviour.WaitThenReturnToPatrol);
        Set(guard, "unresolvedWaitDuration", 1.5f);
        int completions = 0; guard.InvestigationCompleted += (outcome, position) => completions++;
        Hear(new Vector3(2, 0, 0));
        yield return Until(() => guard.enemyState == EnemyState.UnresolvedSuspicion);
        Check(agent.isStopped && !agent.hasPath && completions == 1, "Configured unresolved wait stops movement and publishes one completion");
        yield return Wait(.3f);
        Check(guard.enemyState == EnemyState.UnresolvedSuspicion, "Unresolved waiting obeys its configured duration");
        yield return Until(() => guard.enemyState == EnemyState.Patrol);
        Check(completions == 1, "Unresolved waiting completes without restarting the inspection route");

        yield return Setup(false);
        Set(guard, "nextTimeToFire", Time.time + 1000);
        guard.DetectedPlayer(true); // The visible sample contains no hostile action.
        Set(player, "<IsAttacking>k__BackingField", true);
        yield return null;
        Check(guard.enemyState == EnemyState.Alert && !guard.ConfirmedIncidents.Any(record => record.Evidence == GuardEvidence.Takedown),
            "An action beginning after a visual sample cannot become evidence until it is actually observed");
        guard.DetectedPlayer(true); yield return null;
        Check(guard.isFiring && guard.ConfirmedIncidents.Any(record => record.Evidence == GuardEvidence.Takedown),
            "A fresh visual sample of the takedown immediately confirms hostile evidence");
        Set(player, "<IsAttacking>k__BackingField", false);

        yield return SetupCarry();
        var spot = Spot(player.transform.position);
        observer.GetComponent<NavMeshAgent>().Warp(player.transform.position + Vector3.forward * .9f);
        observer.transform.rotation = Quaternion.identity;
        Set(player, "<SelectedTakedownId>k__BackingField", 0);
        Check(!player.TryBeginRearAttack(observer) && !observer.IsBeingExecuted && carry.Phase == BodyCarry.CarryPhase.Carrying,
            "Direct and legacy rear-attack entry cannot steal animation ownership while carrying");
        observer.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, 6));
        BuildUi();
        var hideButton = Get<Button>(carry, "hidingButton"); var dropButton = Get<Button>(carry, "button");
        Check(hideButton.gameObject.activeInHierarchy && hideButton.interactable && dropButton.interactable,
            "An available container enables HIDE while preserving the existing DROP action");
        var eventSystem = Extra("Hide input events").AddComponent<EventSystem>();
        var originalVisibility = guard.GetComponentsInChildren<Renderer>(true).ToDictionary(renderer => renderer, renderer => renderer.enabled);
        hideButton.OnPointerClick(new PointerEventData(eventSystem) { button = PointerEventData.InputButton.Left });
        Check(carry.Phase == BodyCarry.CarryPhase.Dropping && !guard.IsBodyHidden,
            "An actual HIDE button pointer click starts the paired drop without granting early concealment");
        Call(carry, "UpdateButton");
        Check(!hideButton.interactable && !dropButton.interactable && !player.CanUseTakedownControls,
            "Hide/drop/takedown actions are unavailable during animation ownership");
        yield return Until(() => !carry.IsActive);
        Check(guard.IsBodyHidden && spot.StoredBody == guard && guard.Carrier == null,
            "Only successful paired-drop completion commits designated concealment");
        Check(originalVisibility.Keys.All(renderer => !renderer.enabled), "Stored corpse renderers cannot clip through the closed container");
        Observe(observer, guard);
        Check(observer.ConfirmedIncidents.Count == 0 && observer.LastDiscoveredBody == null,
            "A body hidden before discovery is excluded even with an otherwise clear view");
        Check(!carry.TryPickup(guard) && carry.FindNearbyBody() == null,
            "Ordinary pickup cannot bypass designated storage");
        Call(carry, "UpdateButton");
        Check(hideButton.interactable && Get<TMP_Text>(carry, "hidingLabel").text == "REMOVE",
            "The existing HUD styling exposes removal after a successful hide");
        Check(carry.TryRemoveHiddenBody(spot) && !guard.IsBodyHidden && spot.StoredBody == null,
            "Removal restores exposed detection and places the body at the authored exit");
        Check(originalVisibility.All(item => item.Key.enabled == item.Value), "Removing the corpse restores each renderer visibility state");
        Set(observer, "inspectionDuration", 20f);
        Observe(observer, guard);
        Check(observer.ConfirmedIncidents.Any(record => record.Evidence == GuardEvidence.Body) &&
            observer.CurrentInvestigationOutcome == InvestigationOutcome.BodyConfirmed,
            "A removed body can be discovered without hearing it fall");
        var known = observer.ConfirmedIncidents.Single(record => record.Evidence == GuardEvidence.Body);
        var shared = GuardAlertCoordinator.For(observer);
        int knownIncidentCount = shared.KnownIncidentCount;
        int acceptedReportCount = shared.AcceptedReportCount;
        Check(carry.TryPickup(guard), "The removed body remains compatible with ordinary pickup restrictions");
        yield return Until(() => carry.Phase == BodyCarry.CarryPhase.Carrying);
        Check(carry.TryHide(spot), "A previously discovered body can still be physically hidden");
        yield return Until(() => !carry.IsActive);
        Observe(observer, guard);
        Check(guard.IsBodyHidden && observer.ConfirmedIncidents.Single(record => record.Evidence == GuardEvidence.Body).ObservedPosition == known.ObservedPosition &&
            observer.CurrentInvestigationOutcome == InvestigationOutcome.BodyConfirmed,
            "Hiding after discovery does not erase the witness's recorded incident or observed location");
        Check(shared.KnownIncidentCount == knownIncidentCount && shared.AcceptedReportCount == acceptedReportCount &&
            shared.ActiveResponderCount > 0,
            "Hiding a discovered body preserves the active shared search and does not delete or restart its incident");
        Set(observer, "inspectionDuration", .1f);
        yield return Until(() => observer.enemyState == EnemyState.Idle);
        Check(observer.LastInvestigationOutcome == InvestigationOutcome.BodyConfirmed,
            "A confirmed incident remains confirmed when no corpse is present at its last observed position");
        Object.DestroyImmediate(guard.gameObject);
        Observe(observer, observer); // Scan safely after the original identity is destroyed.
        Check(observer.ConfirmedIncidents.Any(record => record.SubjectInstanceId == known.SubjectInstanceId) && spot.StoredBody == null,
            "Destroyed bodies leave value-only evidence intact without stale object access");
        Check(shared.KnownIncidentCount == knownIncidentCount,
            "Destroying a known body retains shared incident knowledge after its local search completes");

        yield return SetupCarry(); spot = Spot(player.transform.position);
        Check(carry.TryHide(spot), "Cancellation case begins the real hiding drop");
        yield return Wait(.15f); carry.Cancel();
        Check(!guard.IsBodyHidden && spot.StoredBody == null && guard.Carrier == null && !carry.IsActive,
            "Cancelling hiding releases both actors and never leaves a concealed body or reserved slot");
        Check(carry.TryPickup(guard), "Cancelled hiding leaves an exposed body eligible for pickup");
        yield return Until(() => carry.Phase == BodyCarry.CarryPhase.Carrying);
        Check(carry.TryHide(spot), "The same container can be reserved after cancellation");
        spot.enabled = false;
        yield return Until(() => !carry.IsActive);
        Check(!guard.IsBodyHidden && spot.StoredBody == null, "Disabling a spot mid-hide falls back to an ordinary exposed drop");

        yield return SetupCarry(); spot = Spot(player.transform.position);
        Check(carry.TryHide(spot), "Body-removal interruption starts hiding");
        guard.gameObject.SetActive(false); yield return null; yield return null;
        Check(!carry.IsActive && !guard.IsBodyHidden && spot.StoredBody == null, "Disabling the body mid-hide cancels ownership without concealment");
        guard.gameObject.SetActive(true);
        Check(!guard.IsBodyHidden, "Reactivating an interrupted body does not resurrect concealment");

        yield return SetupCarry(); spot = Spot(player.transform.position);
        Check(carry.TryHide(spot), "Stored-body lifecycle case starts hiding");
        yield return Until(() => !carry.IsActive);
        guard.gameObject.SetActive(false); yield return null;
        guard.gameObject.SetActive(true);
        Check(!guard.IsBodyHidden && spot.StoredBody == null, "Deactivating a stored body clears its container membership");

        yield return SetupCarry(); spot = Spot(player.transform.position);
        Check(carry.TryHide(spot), "Pause case starts the existing paired hiding drop");
        player.SetCombatPaused(true); player.enabled = false;
        float beforePause = guard.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime;
        yield return Wait(.3f);
        Check(carry.IsActive && !guard.IsBodyHidden && Mathf.Abs(guard.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).normalizedTime - beforePause) < .05f,
            "Pausing during hiding retains animation ownership without committing concealment");
        player.enabled = true; player.SetCombatPaused(false);
        yield return Until(() => !carry.IsActive);
        Check(guard.IsBodyHidden, "Resuming a paused hiding interaction can complete normally");
        spot.enabled = false;
        Check(!guard.IsBodyHidden && guard.HidingSpot == null, "Disabling a populated spot exposes its body at the authored removal point");

        yield return SetupCarry(); spot = Spot(player.transform.position);
        Check(carry.TryHide(spot), "External relocation case stores a body");
        yield return Until(() => !carry.IsActive);
        guard.transform.position += Vector3.right * 3;
        yield return null;
        Check(!guard.IsBodyHidden && spot.StoredBody == null && guard.HidingSpot == null,
            "Externally removing a stored body clears concealment without following its new location");

        yield return SetupCarry(); spot = Spot(player.transform.position + Vector3.forward * 1.5f);
        Check(carry.TryHide(spot), "Dynamic obstruction case starts an accessible hiding interaction");
        var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube); extras.Add(blocker);
        blocker.transform.position = player.transform.position + Vector3.forward * .75f + Vector3.up;
        blocker.transform.localScale = new Vector3(3, 3, .25f); Physics.SyncTransforms();
        yield return Until(() => !carry.IsActive);
        Check(!guard.IsBodyHidden && spot.StoredBody == null,
            "A newly blocked interaction cannot commit concealment when its drop completes");

        yield return SetupCarry(); spot = Spot(player.transform.position);
        Check(carry.TryHide(spot), "Single-slot capacity case stores the first body");
        yield return Until(() => !carry.IsActive);
        observer.GetComponent<NavMeshAgent>().Warp(player.transform.position + Vector3.forward * .7f);
        Check(observer.TryBeginExecution() && observer.CompleteExecution(false), "A second real corpse is available for the capacity check");
        yield return Wait(.5f);
        Check(carry.TryPickup(observer), "The existing pickup can carry a second exposed corpse beside a populated spot");
        yield return Until(() => carry.Phase == BodyCarry.CarryPhase.Carrying);
        BuildUi();
        var fullButton = Get<Button>(carry, "hidingButton");
        Check(!carry.TryHide(spot) && !fullButton.interactable && Get<TMP_Text>(carry, "hidingLabel").text == "FULL" &&
            Get<Button>(carry, "button").interactable && spot.StoredBody == guard,
            "An occupied spot shows FULL unavailable, preserves its occupant, and leaves ordinary DROP available");
        carry.Cancel();

        yield return SetupCarry();
        spot = Extra("BodyHide without anchor assignments").AddComponent<BodyHidingSpot>();
        spot.transform.position = player.transform.position;
        BuildUi();
        var setupButton = Get<Button>(carry, "hidingButton");
        Check(setupButton.gameObject.activeInHierarchy && !setupButton.interactable &&
            Get<TMP_Text>(carry, "hidingLabel").text == "UNAVAILABLE",
            "Attaching only BodyHidingSpot clearly shows UNAVAILABLE instead of an inert HIDE action");
        var setupEvents = Extra("Setup interaction events").AddComponent<EventSystem>();
        setupButton.OnPointerClick(new PointerEventData(setupEvents) {button = PointerEventData.InputButton.Left});
        Check(carry.Phase == BodyCarry.CarryPhase.Carrying,
            "An unavailable hiding interaction cannot consume or drop the carried body");
        BodyHidingSpotEditor.CreateMissingAnchors(spot);
        var generatedStorage = Get<Transform>(spot, "storageAnchor");
        var generatedRemoval = Get<Transform>(spot, "removalAnchor");
        Check(spot.HasPlacement && generatedStorage.IsChildOf(spot.transform) &&
            generatedRemoval.IsChildOf(spot.transform) && generatedStorage != generatedRemoval,
            "The Inspector setup action creates and assigns separate valid placement anchors");
        BodyHidingSpotEditor.CreateMissingAnchors(spot);
        Check(Get<Transform>(spot, "storageAnchor") == generatedStorage && Get<Transform>(spot, "removalAnchor") == generatedRemoval,
            "Repeating anchor setup preserves existing designer references");
        Set(carry, "nextHidingUiRefresh", 0f); Call(carry, "UpdateButton");
        Check(setupButton.interactable && Get<TMP_Text>(carry, "hidingLabel").text == "HIDE",
            "Valid reachable anchors turn the unavailable action into an enabled HIDE action");
        setupButton.OnPointerClick(new PointerEventData(setupEvents) {button = PointerEventData.InputButton.Left});
        Check(carry.Phase == BodyCarry.CarryPhase.Dropping,
            "The configured BodyHide object responds to a real UI pointer click");
        yield return Until(() => !carry.IsActive);
        Check(guard.IsBodyHidden, "Completing the configured UI hide stores the body successfully");

        yield return SetupCarry(); spot = Spot(player.transform.position + Vector3.forward * 1.25f);
        Get<Transform>(spot, "storageAnchor").localPosition = Vector3.zero;
        Get<Transform>(spot, "removalAnchor").position = player.transform.position + Vector3.forward * .2f;
        var container = GameObject.CreatePrimitive(PrimitiveType.Cube); extras.Add(container);
        container.transform.position = spot.transform.position + Vector3.up * .8f;
        container.transform.localScale = new Vector3(1, 1.6f, 1); Physics.SyncTransforms();
        BuildUi();
        var containerButton = Get<Button>(carry, "hidingButton");
        Check(containerButton.interactable && carry.CanHideAt(spot),
            "A solid container's root may be inside its collider while its outside interaction anchor remains usable");
        var containerEvents = Extra("Container input events").AddComponent<EventSystem>();
        containerButton.OnPointerClick(new PointerEventData(containerEvents) {button = PointerEventData.InputButton.Left});
        Check(carry.Phase == BodyCarry.CarryPhase.Dropping, "The container's outside anchor allows a real HIDE button press");
        yield return Until(() => !carry.IsActive);
        Check(guard.IsBodyHidden && spot.StoredBody == guard,
            "The solid container stores the body after the existing drop completes");

        yield return SetupCarry(); spot = Spot(player.transform.position);
        Set(spot, "storageAnchor", null);
        Check(!carry.CanHideAt(spot) && !carry.TryHide(spot) && carry.Phase == BodyCarry.CarryPhase.Carrying,
            "Missing required placement references disable hiding without consuming or dropping the body");
        var validAnchor = Get<Transform>(spot, "removalAnchor");
        Vector3 validRemoval = validAnchor.position;
        validAnchor.position += Vector3.up * 20;
        var restoredStorage = Extra("Restored storage").transform;
        restoredStorage.SetParent(spot.transform, false);
        Set(spot, "storageAnchor", restoredStorage);
        Check(!carry.TryHide(spot), "An unreachable removal point disables hiding before the body is consumed");
        validAnchor.position = validRemoval;
        Set(spot, "storageAnchor", Point(player.transform.position));
        Check(!carry.TryHide(spot), "A storage anchor outside the container hierarchy is rejected");
        carry.Cancel();

        yield return SetupCarry();
        Vector3 sighting = player.transform.position;
        var playerCollider = player.gameObject.AddComponent<SphereCollider>();
        player.gameObject.layer = LayerMask.NameToLayer("Player");
        observer.transform.rotation = Quaternion.LookRotation(player.transform.position - observer.transform.position);
        var fov = observer.gameObject.AddComponent<FieldOfView>(); fov.enabled = false;
        fov.fovMesh = observer.gameObject.AddComponent<MeshFilter>();
        fov.targetMask = 1 << player.gameObject.layer; fov.obstacleMask = 1 << 0;
        fov.viewRadius = 12f; fov.viewAngle = 110f;
        Physics.SyncTransforms(); Call(fov, "FindPlayer"); yield return null;
        Check(observer.isFiring && observer.CurrentInvestigationOutcome == InvestigationOutcome.HostileActivityConfirmed &&
            observer.ConfirmedIncidents.Any(record => record.Evidence == GuardEvidence.BodyCarrying),
            "A guard seeing Ahmed carry a body immediately confirms hostile activity and enters existing combat");
        observer.DetectedPlayer(false);
        player.GetComponent<NavMeshAgent>().Warp(new Vector3(-10, 0, -10));
        yield return null; yield return null;
        Check(observer.IsRespondingToPlayerAlert && Get<Vector3>(observer, "investigationPosition") == sighting &&
            Vector3.Distance(observer.GetComponent<NavMeshAgent>().destination, sighting) < .1f,
            "Losing sight searches the observed carrier position rather than tracking unseen Ahmed");
        Check(carry.TryDrop(), "A visible carrier can still use the original ordinary drop action");
        yield return Until(() => !carry.IsActive);
        var wall = Wall();
        player.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, 4));
        guard.transform.position = new Vector3(0, 0, 0);
        observer.GetComponent<NavMeshAgent>().Warp(new Vector3(0, 0, 5));
        Observe(observer, guard);
        Check(!observer.ConfirmedIncidents.Any(record => record.Evidence == GuardEvidence.Body),
            "An exposed dropped body behind solid ordinary cover is not discovered");
        Object.DestroyImmediate(wall); Observe(observer, guard);
        Check(observer.ConfirmedIncidents.Any(record => record.Evidence == GuardEvidence.Body),
            "Ordinary cover grants no concealment flag: revealing the dropped body permits visual confirmation");

        var authoredPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BodyHidingSpot.prefab");
        Check(authoredPrefab != null, "Campaign hiding prefab is present in the integration fixture");
        yield return SetupCarry();
        var authored = Object.Instantiate(authoredPrefab, player.transform.position, Quaternion.identity); extras.Add(authored);
        var authoredSpot = authored.GetComponent<BodyHidingSpot>();
        var authoredAura = authored.transform.Find("BodyHideAura").gameObject;
        yield return null;
        Check(authoredSpot.HasPlacement && authored.GetComponentsInChildren<ParticleSystem>(true).Length > 0 && authoredAura.activeSelf,
            "Authored campaign anchors and child aura are available while carrying a real corpse");
        BuildUi();
        var authoredButton = Get<Button>(carry, "hidingButton");
        Check(authoredButton.interactable && Get<TMP_Text>(carry, "hidingLabel").text == "HIDE", "The campaign prefab enables the real HIDE button");
        var authoredEvents = Extra("Campaign hide pointer events").AddComponent<EventSystem>();
        authoredButton.OnPointerClick(new PointerEventData(authoredEvents) {button = PointerEventData.InputButton.Left});
        Check(carry.Phase == BodyCarry.CarryPhase.Dropping && !guard.IsBodyHidden, "Campaign hiding plays the full paired drop before concealment");
        yield return Until(() => !carry.IsActive); yield return null;
        Check(authoredSpot.StoredBody == guard && guard.IsBodyHidden && guard.gameObject.activeInHierarchy && !authoredAura.activeSelf,
            "Campaign hiding stores the dead body and extinguishes the carry-only particle marker");
        Check(carry.TryRemoveHiddenBody(authoredSpot) && !guard.IsBodyHidden && authoredSpot.StoredBody == null,
            "Campaign body removal clears concealment and releases the single-body hiding spot");

        foreach (var extra in extras) if (extra != null) Object.DestroyImmediate(extra);
        extras.Clear(); Fixture("Cleanup");
    }
}
