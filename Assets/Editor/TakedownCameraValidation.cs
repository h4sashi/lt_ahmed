using System;
using System.IO;
using System.Linq;
using Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Native camera ownership, animated framing and obstacle regression checks.
[InitializeOnLoad]
public static class TakedownCameraValidation
{
    const string Folder = "Library/TakedownCamera";
    const string StageKey = "LtAhmed.TakedownCameraValidation";
    static int lastStage;
    static double since;
    static PlayerScript player;
    static NPCController victim;
    static Animator actorAnimator, victimAnimator;
    static PairedTakedown pair;
    static TakedownCamera shot;
    static Camera output;
    static CinemachineBrain brain;
    static PlayerCameraOrbit orbit;
    static Vector3 gameplayPosition, openingDirection, pausedPosition;
    static Quaternion pausedRotation;
    static readonly Vector3 center = new Vector3(10000, 0, 10000);
    static GameObject[] walls;
    static Pose[] missionLocations;
    static RuntimeAnimatorController actorController, victimController;
    static Vector3 actorVisualPosition;
    static PairedTakedown[] pairs;
    static int matrixCase, matrixStep, matrixOverhead, matrixInactive, matrixFailures;
    static float matrixMaxPitch;
    static bool previousBackground;


    static TakedownCameraValidation() { EditorApplication.update += Tick; }

    [MenuItem("Tools/Combat/Validate Takedown Camera")]
    public static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Folder + "/Results.txt", "Starting native takedown camera validation.\n");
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
        if (stage != lastStage) { lastStage = stage; since = EditorApplication.timeSinceStartup; }
        double elapsed = EditorApplication.timeSinceStartup - since;
        try
        {
            if (stage == 1 && elapsed > 3) { Setup(); Next(2); }
            else if (stage == 2 && elapsed > .5)
            {
                player.SetClickToMove(false); orbit.SendMessage("LateUpdate");
                Check(orbit.IsControlling, "Joystick gameplay owns the output camera before the takedown");
                gameplayPosition = output.transform.position;
                Sample(0);
                float deltaOverride = CinemachineCore.UniformDeltaTimeOverride;
                CinemachineCore.UniformDeltaTimeOverride = 1f / 60f;
                try
                {
                shot.Begin(actorAnimator, victimAnimator, TakedownCameraAngle.Standard);
                Check(shot.IsActive && !orbit.IsControlling && brain.enabled, "The takedown takes camera ownership from direct gameplay");
                Check(Vector3.Distance(output.transform.position, gameplayPosition) < .05f,
                    "Entry starts at the actual gameplay pose instead of a stale virtual-camera pose");
                openingDirection = shot.VirtualCamera.transform.forward;
                brain.ManualUpdate();
                Check(brain.IsBlending, "A clear joystick entry uses the cinematic blend rather than a forced cut");
                }
                finally { CinemachineCore.UniformDeltaTimeOverride = deltaOverride; }
                Next(3);
            }
            else if (stage == 3 && elapsed > .45)
            {
                CheckLive();
                Check(Vector3.Distance(output.transform.position, gameplayPosition) > 3,
                    "The cinematic view moves visibly away from the distant gameplay camera");
                Check(!shot.IsOverheadFallback, "Open space keeps a grounded cinematic angle");
                Capture("Open-Start"); Sample(.55f); Next(4);
            }
            else if (stage == 4 && elapsed > .3)
            {
                CheckLive();
                Check(Vector3.Angle(openingDirection, shot.VirtualCamera.transform.forward) > 2,
                    "The camera orbits as the takedown progresses");
                Capture("Open-Action");
                shot.SetPaused(true); Time.timeScale = 0;
                pausedPosition = output.transform.position; pausedRotation = output.transform.rotation;
                Next(5);
            }
            else if (stage == 5 && elapsed > .25)
            {
                Check(Vector3.Distance(output.transform.position, pausedPosition) < .02f &&
                    Quaternion.Angle(output.transform.rotation, pausedRotation) < .2f,
                    "Pause retains the cinematic pose and ownership");
                Time.timeScale = 1; shot.SetPaused(false); Sample(.8f); Next(6);
            }
            else if (stage == 6 && elapsed > .3)
            {
                CheckLive(); Capture("Open-Finish"); shot.End(); Next(7);
            }
            else if (stage == 7 && elapsed > .7)
            {
                Check(orbit.IsControlling && !brain.enabled &&
                    Vector3.Distance(output.transform.position, orbit.GameplayPosition) < .1f,
                    "Ending the shot returns smoothly to direct gameplay ownership");
                player.SetClickToMove(true); Next(8);
            }
            else if (stage == 8 && elapsed > .3)
            {
                Sample(0); shot.Begin(actorAnimator, victimAnimator, TakedownCameraAngle.Standard); Next(9);
            }
            else if (stage == 9 && elapsed > .5)
            {
                CheckLive(); Check(brain.enabled, "Click-to-move gameplay also enters the cinematic camera");
                shot.End(); player.SetClickToMove(false);
                walls = new[] {
                    Box("Left Wall", center + new Vector3(-2.5f,2.5f,0), new Vector3(.2f,5,12)),
                    Box("Right Wall", center + new Vector3(2.5f,2.5f,0), new Vector3(.2f,5,12))
                };
                Physics.SyncTransforms(); Next(10);
            }
            else if (stage == 10 && elapsed > .6)
            {
                Sample(0);
                shot.Begin(actorAnimator, victimAnimator, TakedownCameraAngle.Standard);
                Check(shot.IsActive && !shot.IsOverheadFallback,
                    "Blocked side views choose another clear grounded angle before overhead");
                Next(11);
            }
            else if (stage == 11 && elapsed > .4)
            {
                CheckLive(); Capture("Between-Walls"); Sample(.6f); Next(12);
            }
            else if (stage == 12 && elapsed > .3)
            {
                CheckLive(); Check(!shot.IsOverheadFallback, "The moving action retains a grounded view between walls");
                shot.End(); foreach (var wall in walls) Object.Destroy(wall); Next(13);
            }
            else if (stage == 13 && elapsed > .6)
            {
                var elevated = player.takedowns.FirstOrDefault(option => option.UseElevatedCamera && Supported(option));
                if (elevated != null) pair = elevated;
                Sample(0); shot.Begin(actorAnimator, victimAnimator, TakedownCameraAngle.Elevated); Next(14);
            }
            else if (stage == 14 && elapsed > .4)
            {
                CheckLive(); Check(shot.ActiveAngle == TakedownCameraAngle.Elevated,
                    "Elevated takedowns preserve their authored shot type");
                Capture("Elevated"); shot.End(); Next(15);
            }
            else if (stage == 15 && elapsed > .5)
            {
                actorAnimator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("CarryBodyPlayer");
                victimAnimator.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("CarryBodyEnemy");
                actorAnimator.Play("Base Layer.Paired_Stealth_CarryBody_Start_Att",0,0); actorAnimator.Update(0);
                victimAnimator.Play("Base Layer.Paired_Stealth_CarryBody_Start_Vic",0,0); victimAnimator.Update(0);
                shot.BeginCarry(actorAnimator, victimAnimator); Next(16);
            }
            else if (stage == 16 && elapsed > .4)
            {
                CheckLive(); Check(shot.IsCarryView, "Pickup and drop cinematics still use the shared camera correctly");
                shot.End();
                actorAnimator.runtimeAnimatorController = actorController;
                victimAnimator.runtimeAnimatorController = victimController;
                pairs = player.takedowns.Where(Supported).ToArray();
                matrixCase = matrixStep = matrixFailures = 0;
                Time.captureDeltaTime = 1f / 60f;
                Next(17);
            }
            else if (stage == 17)
            {
                for (int step = 0; step < 8; step++)
                    if (MatrixSample()) break;
            }
            else if (elapsed > 12) throw new Exception("Timed out in camera validation stage " + stage);
        }
        catch (Exception error) { Finish(error.ToString()); }
    }

    // Sample every supported pair across its entire timeline in actual mission
    // positions, plus an open fixture. This catches mid-animation camera exits
    // and top-view switches that start/end screenshots cannot reveal.
    static bool MatrixSample()
    {
        int locationIndex = matrixCase / pairs.Length;
        if (locationIndex > missionLocations.Length)
        {
            Check(matrixFailures == 0, "All full-animation camera cases retain their cinematic shot (" + matrixFailures + " failures)");
            Finish(null); return true;
        }
        pair = pairs[matrixCase % pairs.Length];
        Pose location = locationIndex == 0 ? new Pose(center, Quaternion.identity) : missionLocations[locationIndex - 1];
        if (matrixStep == 0)
        {
            shot.End();
            actorAnimator.transform.localPosition = actorVisualPosition;
            victim.transform.SetPositionAndRotation(location.position, location.rotation);
            player.transform.SetPositionAndRotation(location.position, location.rotation);
            Vector3 offset = pair.overrideAlignment ? pair.attackerOffset : new Vector3(0,0,-.7f);
            if (PairedTakedownAlignment.TryGetOffset(actorAnimator, victimAnimator, pair,
                player.transform, victim.transform, out Vector3 contact)) offset = contact;
            player.transform.position += location.rotation * offset;
            Sample(0);
            // Match the runtime's planted-foot correction for the nested model.
            float foot = Mathf.Min(actorAnimator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,
                actorAnimator.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
            actorAnimator.transform.position += Vector3.up * (location.position.y + .1f - foot);
            Sample(0); Physics.SyncTransforms();
            player.SetClickToMove(locationIndex % 2 == 1);
            orbit.SendMessage("LateUpdate");
            shot.Begin(actorAnimator, victimAnimator, pair.ResolvedCameraAngle);
            matrixOverhead = matrixInactive = 0; matrixMaxPitch = 0;
        }
        Sample(matrixStep / 120f); Physics.SyncTransforms();
        shot.SendMessage("LateUpdate"); brain.ManualUpdate();
        if (!shot.IsActive) matrixInactive++;
        if (shot.IsOverheadFallback) matrixOverhead++;
        if (shot.IsActive) matrixMaxPitch = Mathf.Max(matrixMaxPitch,
            Mathf.Asin(Mathf.Clamp(-shot.VirtualCamera.transform.forward.y,-1,1)) * Mathf.Rad2Deg);
        if (matrixStep == 60 && (matrixCase == 0 || locationIndex == 1))
            Capture("Matrix-" + matrixCase);
        if (++matrixStep > 120)
        {
            bool passed = matrixInactive == 0 && matrixOverhead == 0;
            if (!passed) matrixFailures++;
            File.AppendAllText(Folder + "/Results.txt", (passed ? "PASS" : "FAIL") + ": Full animation " +
                pair.displayName + " at " + location.position + ": inactive=" + matrixInactive +
                ", overhead=" + matrixOverhead + ", maxPitch=" + matrixMaxPitch.ToString("F1") + "\n");
            shot.End(); matrixStep = 0; matrixCase++;
        }
        return false;
    }

    static bool Supported(PairedTakedown option) => option != null &&
        actorAnimator.HasState(0, Animator.StringToHash(option.AttackerStatePath)) &&
        victimAnimator.HasState(0, Animator.StringToHash(option.VictimStatePath));

    static void Setup()
    {
        EditorApplication.isPaused = false; Time.timeScale = 1;
        previousBackground = Application.runInBackground; Application.runInBackground = true;
        player = Object.FindFirstObjectByType<PlayerScript>();
        Check(player != null, "Current scene contains its real player");
        player.enabled = true; player.SetCombatPaused(false); player.SetClickToMove(false);
        var npcs = Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None);
        victim = npcs.First(npc => !npc.isDead && npc.GetComponent<Animator>().isHuman);
        missionLocations = npcs.Where(npc => !npc.isDead).OrderBy(npc =>
            Vector3.Distance(npc.transform.position, player.transform.position)).Take(6)
            .Select(npc => new Pose(npc.transform.position, npc.transform.rotation)).ToArray();
        GuardAlertCoordinator.SetScenePaused(player.gameObject.scene, true);
        foreach (var npc in npcs)
        {
            npc.enabled = false;
            if (npc.TryGetComponent(out Weapon weapon)) { weapon.StopShooting(); weapon.enabled = false; }
            npc.GetComponent<NavMeshAgent>().enabled = false;
        }
        player.GetComponent<NavMeshAgent>().enabled = false;
        player.transform.SetPositionAndRotation(center + Vector3.back * .7f, Quaternion.identity);
        victim.transform.SetPositionAndRotation(center, Quaternion.identity);
        actorAnimator = player.CharacterAnimator; victimAnimator = victim.GetComponent<Animator>();
        actorController = actorAnimator.runtimeAnimatorController;
        victimController = victimAnimator.runtimeAnimatorController;
        actorVisualPosition = actorAnimator.transform.localPosition;
        actorAnimator.applyRootMotion = victimAnimator.applyRootMotion = false;
        actorAnimator.cullingMode = victimAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        actorAnimator.speed = victimAnimator.speed = 0;
        pair = player.takedowns.First(Supported);
        shot = player.GetComponent<TakedownCamera>();
        output = Camera.main; brain = output.GetComponent<CinemachineBrain>(); orbit = output.GetComponent<PlayerCameraOrbit>();
        Check(shot != null && brain != null && orbit != null, "The authored takedown and gameplay camera systems are present");
        output.aspect = 16f/9f;
        output.clearFlags = CameraClearFlags.SolidColor; output.backgroundColor = new Color(.09f,.1f,.12f);
        Box("Camera Test Floor", center + Vector3.down * .2f, new Vector3(40,.2f,40));
        var light = new GameObject("Camera Test Light", typeof(Light)).GetComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.3f; light.transform.rotation = Quaternion.Euler(50,-30,0);
        Sample(0); Physics.SyncTransforms();
    }

    static void Sample(float progress)
    {
        PairedTakedown.SetAnimatorSelection(actorAnimator, true, pair.animatorId);
        PairedTakedown.SetAnimatorSelection(victimAnimator, true, pair.animatorId);
        actorAnimator.Play(pair.AttackerStatePath,0,progress); actorAnimator.Update(0);
        victimAnimator.Play(pair.VictimStatePath,0,progress); victimAnimator.Update(0);
    }
    static GameObject Box(string name, Vector3 position, Vector3 size)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube); box.name = name;
        box.transform.position = position; box.transform.localScale = size; return box;
    }
    static void CheckLive()
    {
        Check(shot.IsActive && brain.ActiveVirtualCamera == shot.VirtualCamera &&
            Vector3.Distance(output.transform.position, shot.VirtualCamera.transform.position) < .15f,
            "The output camera follows the active takedown shot");
        var subjects = new[] { actorAnimator, victimAnimator }.SelectMany(animator => new[] {
            HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
            HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }.Select(animator.GetBoneTransform)).Where(t => t != null).ToArray();
        var placement = new TakedownCameraPlacement(player.transform, victim.transform, subjects, ~0, .18f, .05f);
        Check(placement.ViewClear(output.transform.position), "The cinematic lens and view remain clear of the environment");
        foreach (var subject in subjects)
        {
            Vector3 point = output.WorldToViewportPoint(subject.position);
            Check(point.z > output.nearClipPlane && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1,
                subject.name + " stays in frame");
        }
    }
    static void Capture(string name)
    {
        var previous = RenderTexture.active; var target = new RenderTexture(1280,720,24);
        var old = output.targetTexture; var pixels = new Texture2D(1280,720,TextureFormat.RGB24,false);
        try
        {
            output.targetTexture = target; output.Render(); RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0,0,1280,720),0,0); pixels.Apply();
            File.WriteAllBytes(Folder + "/" + name + ".png", pixels.EncodeToPNG());
        }
        finally
        {
            output.targetTexture = old; RenderTexture.active = previous; target.Release();
            Object.Destroy(target); Object.Destroy(pixels);
        }
    }
    static void Check(bool passed, string message)
    {
        if (!passed) throw new Exception(message);
        File.AppendAllText(Folder + "/Results.txt", "PASS: " + message + "\n");
    }
    static void Finish(string error)
    {
        SessionState.SetInt(StageKey,0); if (shot != null) shot.End(); Time.timeScale = 1;
        Time.captureDeltaTime = 0; Application.runInBackground = previousBackground;
        File.AppendAllText(Folder + "/Results.txt", error == null ? "PASS: Native takedown camera integration.\n" : "FAIL: " + error + "\n");
        EditorApplication.isPlaying = false;
    }
}
