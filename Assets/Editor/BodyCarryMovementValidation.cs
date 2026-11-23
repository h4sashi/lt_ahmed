using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

// Exercises the real player, paired carry animations and pointer handlers on an isolated NavMesh.
[InitializeOnLoad]
public static class BodyCarryMovementValidation
{
    const string StageKey = "LtAhmed.CarryMovementValidation";
    const string Folder = "Library/BodyCarryMovement";
    static int lastStage;
    static double since;
    static PlayerScript player;
    static NPCController body;
    static NavMeshAgent agent;
    static PlayerJoystick joystick;
    static Camera clickCamera;
    static Vector3 start;
    static NavMeshData navData;
    static NavMeshDataInstance navInstance;

    static BodyCarryMovementValidation() { EditorApplication.update += Tick; }

    [MenuItem("Tools/Combat/Validate Carry Movement")]
    public static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "/Results.txt", "Starting body carry movement validation.\n");
        SessionState.SetInt(StageKey, 1);
        EditorApplication.isPlaying = true;
    }

    static void Next(int stage) { SessionState.SetInt(StageKey, stage); }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(Folder + "/Play.request"))
        {
            File.Delete(Folder + "/Play.request"); Begin();
        }
        int stage = SessionState.GetInt(StageKey, 0);
        if (stage == 0 || !EditorApplication.isPlaying) return;
        if (lastStage != stage) { lastStage = stage; since = EditorApplication.timeSinceStartup; }
        double elapsed = EditorApplication.timeSinceStartup - since;
        try
        {
            if (stage == 1 && elapsed > 3) { Setup(); Next(7); }
            else if (stage == 7 && elapsed > .3) { Pickup(); Next(2); }
            else if (stage == 2 && player.Carry.Phase == BodyCarry.CarryPhase.Carrying)
            {
                Check(player.CanAcceptGameplayInput, "Click movement unlocks when pickup finishes");
                start = player.transform.position;
                Click(start + Vector3.right * 5);
                Next(3);
            }
            else if (stage == 3 && elapsed > 1.5)
            {
                Check(Vector3.Distance(start, player.transform.position) > .5f,
                    "A ground click moves the player while carrying the body");
                Check(agent.speed <= player.Carry.MoveSpeed + .01f, "Click movement uses the carry speed limit");
                CheckPair();
                player.SetClickToMove(false);
                var rect = (RectTransform)joystick.transform;
                Vector3 point = rect.TransformPoint(rect.rect.center + Vector2.up * rect.rect.height * .45f);
                var canvas = joystick.GetComponentInParent<Canvas>();
                joystick.OnPointerDown(new PointerEventData(EventSystem.current) {
                    pointerId = -1, button = PointerEventData.InputButton.Left,
                    position = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, point)
                });
                Check(joystick.Value.sqrMagnitude > .1f, "The gameplay joystick accepts movement while carrying");
                start = player.transform.position;
                Next(4);
            }
            else if (stage == 4 && elapsed > 1)
            {
                Check(Vector3.Distance(start, player.transform.position) > .5f && agent.speed <= player.Carry.MoveSpeed + .01f,
                    "Joystick carry movement still works at the carry speed limit");
                CheckPair();
                joystick.ResetInput();
                player.SetClickToMove(true);
                Check(player.Carry.TryDrop(), "Drop remains available after changing movement modes");
                Check(!player.CanAcceptGameplayInput && agent.isStopped, "Dropping locks movement");
                Click(player.transform.position + Vector3.right * 3);
                Check(!agent.hasPath && agent.isStopped, "Ground clicks cannot interrupt dropping");
                Next(5);
            }
            else if (stage == 5 && player.Carry.Phase == BodyCarry.CarryPhase.None)
            {
                Check(body.Carrier == null && player.CanAcceptGameplayInput, "Drop releases the body and restores movement");
                start = player.transform.position;
                Click(start + Vector3.right * 4);
                Next(6);
            }
            else if (stage == 6 && elapsed > 1)
            {
                Check(Vector3.Distance(start, player.transform.position) > .5f,
                    "Ordinary click movement works after dropping the body");
                Finish(null);
            }
            else if (elapsed > 15) throw new Exception("Timed out in carry movement stage " + stage + ".");
        }
        catch (Exception error) { Finish(error.ToString()); }
    }

    static void Setup()
    {
        EditorApplication.isPaused = false;
        Time.timeScale = 1;
        player = Object.FindFirstObjectByType<PlayerScript>();
        Check(player != null, "Current scene has a playable character");
        // Some mission scenes save this component disabled until gameplay starts.
        player.enabled = true;
        player.SetCombatPaused(false);
        agent = player.GetComponent<NavMeshAgent>();
        joystick = new SerializedObject(player).FindProperty("joystick").objectReferenceValue as PlayerJoystick;
        Check(joystick != null, "Current scene has its gameplay joystick");
        for (Transform parent = joystick.transform.parent; parent != null; parent = parent.parent)
            parent.gameObject.SetActive(true);
        var enemies = Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None);
        body = enemies.First(npc => !npc.isDead && npc.isActiveAndEnabled && npc.GetComponent<Animator>().isHuman);
        GuardAlertCoordinator.SetScenePaused(player.gameObject.scene, true);
        foreach (var npc in enemies)
        {
            if (npc != body) npc.enabled = false;
            var navigation = npc.GetComponent<NavMeshAgent>();
            if (navigation.enabled && navigation.isOnNavMesh) navigation.isStopped = true;
            if (npc.TryGetComponent(out Weapon weapon)) { weapon.StopShooting(); weapon.enabled = false; }
        }
        // The test arena is runtime-only and cannot alter the authored scene or its baked NavMesh.
        Vector3 center = new Vector3(10000, 0, 10000);
        var sources = new List<NavMeshBuildSource> { new NavMeshBuildSource {
            shape = NavMeshBuildSourceShape.Box, size = new Vector3(20, .1f, 20),
            transform = Matrix4x4.TRS(center + Vector3.down * .05f, Quaternion.identity, Vector3.one)
        } };
        navData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(agent.agentTypeID), sources,
            new Bounds(center, new Vector3(24, 5, 24)), Vector3.zero, Quaternion.identity);
        Check(navData != null, "Isolated test NavMesh builds");
        navInstance = NavMesh.AddNavMeshData(navData);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Carry Movement Test Floor"; floor.tag = "Clickable"; floor.layer = 6;
        floor.transform.position = center + Vector3.down * .05f; floor.transform.localScale = new Vector3(20, .1f, 20);
        Check(agent.Warp(center), "Player enters the test NavMesh");
        player.transform.rotation = Quaternion.identity;
        var otherAgent = body.GetComponent<NavMeshAgent>();
        Check(otherAgent.Warp(center + Vector3.forward * .7f +
            Vector3.up * otherAgent.baseOffset * Mathf.Abs(body.transform.lossyScale.y)), "Victim enters pickup range");
        body.transform.rotation = Quaternion.identity;
        if (body.TryGetComponent(out Die death)) death.collectible_Option = Die.Collectible_Option.Hide_Collectible;
        Check(body.TryBeginExecution() && body.CompleteExecution(false), "Victim becomes a real carryable corpse");
        if (Camera.main != null) Camera.main.tag = "Untagged";
        clickCamera = new GameObject("Carry Movement Test Camera", typeof(Camera)).GetComponent<Camera>();
        clickCamera.tag = "MainCamera"; clickCamera.orthographic = true; clickCamera.orthographicSize = 10;
        clickCamera.transform.SetPositionAndRotation(center + Vector3.up * 20, Quaternion.Euler(90, 0, 0));
        var carrySettings = new SerializedObject(player.Carry);
        carrySettings.FindProperty("enableCarryCamera").boolValue = false;
        carrySettings.ApplyModifiedPropertiesWithoutUndo();
        player.SetClickToMove(true);
        Physics.SyncTransforms();
    }

    static void Pickup()
    {
        Check(player.CanAcceptGameplayInput, "Player can accept input before pickup");
        Check(player.CharacterAnimator.isHuman, "Player has a humanoid carry animator");
        Check(player.Carry.FindNearbyBody() == body, "Test corpse is reachable and available for pickup");
        Check(player.Carry.TryPickup(body), "Click mode can pick up a body");
        Check(!player.CanAcceptGameplayInput && player.Carry.BlocksMovement, "Pickup locks movement");
        player.SetClickToMove(false); player.SetClickToMove(true);
        Check(agent.isStopped, "Changing movement modes retains the pickup lock");
        Click(player.transform.position + Vector3.right * 4);
        Check(!agent.hasPath && agent.isStopped, "Ground clicks cannot interrupt pickup");
    }

    static void Click(Vector3 point)
    {
        player.SendMessage("ClickToMove", (Vector2)clickCamera.WorldToScreenPoint(point), SendMessageOptions.RequireReceiver);
    }
    static void CheckPair()
    {
        Check(player.Carry.Phase == BodyCarry.CarryPhase.Carrying && body.Carrier == player.Carry,
            "The body remains attached during movement");
        Check(player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_Stealth_CarryBody_WalkForward_Att") &&
            body.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Paired_Stealth_CarryBody_WalkForward_Vic"),
            "Player and victim keep their paired carrying walk animations");
    }
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        File.AppendAllText(Folder + "/Results.txt", "PASS: " + message + "\n");
    }
    static void Finish(string error)
    {
        SessionState.SetInt(StageKey, 0);
        if (player != null && player.Carry != null) player.Carry.Cancel();
        if (navInstance.valid) navInstance.Remove();
        if (navData != null) Object.Destroy(navData);
        File.AppendAllText(Folder + "/Results.txt", error == null ? "PASS: Body carry movement integration.\n" : "FAIL: " + error + "\n");
        Time.timeScale = 1;
        EditorApplication.isPlaying = false;
    }
}
