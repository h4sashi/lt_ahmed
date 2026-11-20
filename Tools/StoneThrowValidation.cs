using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Runs in the disposable project; real animator, NavMesh, UI events, and hearing delivery.
public static class StoneThrowValidation
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static readonly List<string> results = new List<string>();
    static string error;
    static double deadline;
    static PlayerScript player;
    static NPCController enemy;
    static StoneThrow stones;
    static object Fixture(string name, params object[] args) => typeof(TakedownValidation).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    static T Field<T>(string name) => (T)typeof(TakedownValidation).GetField(name, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, Private).SetValue(target, value);
    static T Get<T>(object target, string name) => (T)target.GetType().GetField(name, Private).GetValue(target);
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        results.Add("PASS: " + message); Debug.Log(results.Last());
    }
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
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Suite timed out");
            while (routines.Count > 0)
            {
                var current = routines.Peek();
                if (!current.MoveNext()) { routines.Pop(); continue; }
                if (current.Current is IEnumerator nested) { routines.Push(nested); continue; }
                return;
            }
            Finish(0);
        }
        catch (Exception e) { results.Add("FAIL: " + e); Debug.LogException(e); Finish(1); }
    }
    static void Finish(int code)
    {
        File.WriteAllText("/private/tmp/lt-ahmed-stone-result.txt", (code == 0 ? "PASS" : "FAIL") + ": " + results.Count + " checks\n" + string.Join("\n", results));
        EditorApplication.update -= Tick; EditorApplication.Exit(code);
    }
    static IEnumerator Wait(float time) { float end = Time.time + time; while (Time.time < end) yield return null; }
    static IEnumerator Until(Func<bool> condition, float timeout = 14f)
    {
        float end = Time.time + timeout;
        while (!condition()) { if (Time.time > end) throw new Exception("Condition timed out"); yield return null; }
    }
    static IEnumerator VerifyNoiseWait(float duration)
    {
        yield return Until(() => enemy.enemyState == EnemyState.Inspecting);
        var nav = enemy.GetComponent<NavMeshAgent>();
        float arrived = Time.time - Get<float>(enemy, "behaviourTimer");
        Vector3 position = enemy.transform.position;
        while (enemy.enemyState == EnemyState.Inspecting)
        {
            if (!nav.isStopped || Vector3.Distance(position, enemy.transform.position) > .05f)
                throw new Exception("Enemy moved away while waiting at the stone noise");
            if (Time.time - arrived > duration + .3f)
                throw new Exception("Enemy exceeded configured noise wait");
            yield return null;
        }
        Check(Time.time - arrived >= duration && Time.time - arrived < duration + .3f,
            "Enemy waits " + duration + " seconds starting on arrival at the noise");
        Check(enemy.enemyState == EnemyState.ReturningToPatrol || enemy.enemyState == EnemyState.Patrol || enemy.enemyState == EnemyState.Idle,
            "Enemy returns directly to patrol after the configured wait");
    }
    static IEnumerator Tests()
    {
        Fixture("SetupNavigation"); Fixture("Setup", true, false, false);
        player = Field<PlayerScript>("player"); enemy = Field<NPCController>("enemy"); stones = player.Stones;
        player.enableClickToMove = false;
        Set(enemy, "bodyViewDistance", 0f); Set(enemy, "reactionDuration", .05f);
        Set(enemy, "inspectionDuration", .1f); // Stone setting must override the enemy's own timing.
        Set(enemy, "unresolvedSuspicionBehaviour", UnresolvedSuspicionBehaviour.WaitThenReturnToPatrol);
        Set(enemy, "unresolvedWaitDuration", 5f);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.name = "Stone floor";
        ground.transform.position = new Vector3(0, -.1f, 0); ground.transform.localScale = new Vector3(50, .2f, 50);
        var light = new GameObject("Sun", typeof(Light));
        light.GetComponent<Light>().type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
        RenderSettings.ambientLight = new Color(.55f, .55f, .55f);
        var camera = new GameObject("MainCamera", typeof(Camera)); camera.tag = "MainCamera";
        camera.transform.position = new Vector3(0, 14, -16); camera.transform.rotation = Quaternion.Euler(40, 0, 0);
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster)); canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var control = new GameObject("StoneBtn", typeof(RectTransform), typeof(Image), typeof(Button)); control.transform.SetParent(canvas.transform, false);
        var knob = new GameObject("_ico", typeof(RectTransform), typeof(Image)); knob.transform.SetParent(control.transform, false);
        var nav = enemy.GetComponent<NavMeshAgent>(); nav.Warp(new Vector3(6, 0, 5));
        enemy.waypoints[0].transform.position = new Vector3(6, 0, 5);
        yield return null; yield return null;
        Physics.SyncTransforms();
        var distant = Object.Instantiate(enemy.gameObject).GetComponent<NPCController>();
        distant.name = "Out of hearing range";
        distant.GetComponent<NavMeshAgent>().Warp(new Vector3(-13, 0, -13));
        Set(distant, "bodyViewDistance", 0f);
        yield return null;
        var graph = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animation/playerAnim.controller");
        var state = graph.layers[0].stateMachine.states.Single(child => child.state.name == "Stone Throw").state;
        Check(state.motion is AnimationClip clip && !clip.isLooping, "Saved Stone Throw state references the non-looping imported clip");
        var throwClip = (AnimationClip)state.motion;
        Check(AssetDatabase.GetAssetPath(throwClip) == "Assets/Model/Ahmed New Models/grenade.fbx" &&
            throwClip.name == "Armature|grenade_throw_far" && throwClip.humanMotion && Mathf.Abs(throwClip.length - 1.5f) < .02f,
            "Stone Throw uses the 1.5-second humanoid grenade far throw, excluding preparation and holding takes");
        var throwAvatar = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(throwClip)).OfType<Avatar>().Single();
        Check(throwAvatar.isValid && throwAvatar.isHuman, "Grenade source avatar supports humanoid retargeting");
        Debug.Log("Stone clip length: " + ((AnimationClip)state.motion).length);
        var ui = control.GetComponent<StoneThrowButton>();
        Check(ui != null && control.GetComponent<Button>().IsInteractable(), "Existing StoneBtn is automatically wired and enabled");
        var pointer = new PointerEventData(EventSystem.current) { pointerId = -1, position = new Vector2(100, 100) };
        ui.OnPointerDown(pointer);
        Check(stones.IsAiming && !player.CanAcceptGameplayInput && !player.CanUseTakedownControls, "Aim owns movement and takedown input");
        pointer.position += new Vector2(0, 50); ui.OnDrag(pointer);
        Check(stones.HasLanding && stones.LandingPosition.z > player.transform.position.z + 5, "Drag projects a visible grounded trajectory forward");
        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            var view = camera.GetComponent<Camera>();
            var image = new RenderTexture(1280, 720, 24);
            var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            view.targetTexture = image; view.Render();
            RenderTexture previous = RenderTexture.active; RenderTexture.active = image;
            pixels.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); pixels.Apply();
            File.WriteAllBytes("/private/tmp/lt-ahmed-stone-preview.png", pixels.EncodeToPNG());
            Check(pixels.GetPixels().Count(pixel => pixel.r > .75f && pixel.g > .5f && pixel.b < .4f) > 50,
                "Rendered aiming arc and landing ring are visibly gold in the camera output");
            view.targetTexture = null; RenderTexture.active = previous;
            Object.DestroyImmediate(pixels); Object.DestroyImmediate(image);
        }
        Vector3 shortLanding = stones.LandingPosition;
        pointer.position += new Vector2(0, 200); ui.OnDrag(pointer);
        Check(stones.LandingPosition.z > shortLanding.z + 3, "Drag strength increases throwing distance and clamps at maximum range");
        var other = new PointerEventData(EventSystem.current) { pointerId = -2, position = Vector2.zero };
        ui.OnPointerUp(other);
        Check(stones.IsAiming, "A second pointer cannot release the aiming finger");
        pointer.position = new Vector2(100, 100); ui.OnDrag(pointer); ui.OnPointerUp(pointer);
        Check(!stones.BlocksMovement && !stones.IsThrowing, "Returning to centre cancels without throwing");
        ui.OnPointerDown(pointer); pointer.position += new Vector2(50, 0); ui.OnDrag(pointer);
        Check(stones.LandingPosition.x > player.transform.position.x + 5, "Right drag aims to camera right");
        camera.transform.rotation = Quaternion.Euler(40, 90, 0);
        stones.SetAim(Vector2.up * .5f);
        Check(stones.LandingPosition.x > player.transform.position.x + 5, "Aim follows the camera's horizontal axes");
        ui.OnCancel(new BaseEventData(EventSystem.current));
        Check(!stones.BlocksMovement, "Cancel restores player controls and hides the arc");
        camera.transform.rotation = Quaternion.Euler(40, 0, 0);
        Check(stones.BeginAim(), "Aim can restart after cancellation"); stones.SetAim(Vector2.up * .5f);
        Vector3 expected = stones.LandingPosition;
        var extraInspection = new GameObject("Optional local inspection point");
        extraInspection.transform.position = expected + Vector3.right * 2f;
        Set(enemy, "inspectionPoints", new[] { extraInspection.transform });
        int events = enemy.HearingEventsReceived;
        Check(stones.Release() && stones.IsThrowing, "Release starts the imported throwing animation");
        Vector3 throwPosition = player.transform.position;
        Quaternion throwRotation = player.transform.rotation;
        Check(enemy.HearingEventsReceived == events && Object.FindObjectsByType<StoneFlight>(FindObjectsSortMode.None).Length == 0, "Press and animation windup emit no distraction sound");
        yield return Wait(.2f);
        Check(player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Stone Throw"), "The selected character actually plays Stone Throw");
        Check(Object.FindObjectsByType<StoneFlight>(FindObjectsSortMode.None).Length == 0,
            "The stone remains held during the grenade animation windup");
        yield return Until(() => Object.FindObjectsByType<StoneFlight>(FindObjectsSortMode.None).Length > 0);
        float releasedAt = player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        Check(releasedAt >= .27f && releasedAt < .37f,
            "The stone launches during the forward arm swing around frame 12 of 45");
        Check(Object.FindObjectsByType<StoneFlight>(FindObjectsSortMode.None).Length == 1,
            "The grenade throw launches exactly one stone");
        Check(Vector3.Distance(player.transform.position, throwPosition) < .02f &&
            Quaternion.Angle(player.transform.rotation, throwRotation) < .1f,
            "The grenade throw preserves the player's aimed position and facing");
        yield return Until(() => enemy.HearingEventsReceived > events);
        Check(Vector3.Distance(enemy.LastReceivedSoundPosition, expected) < .15f, "Stone impact matches the preview landing position");
        Check(enemy.HearingEventsReceived == events + 1, "One landing delivers exactly one hearing event despite child hitboxes");
        Check(distant.HearingEventsReceived == 0, "Enemies outside the impact hearing radius keep their patrol");
        yield return Wait(.15f);
        Check(enemy.heardSomething && !nav.isStopped && Vector3.Distance(nav.destination, expected) < .3f, "Nearby enemy walks toward the landing sound rather than the player");
        Check(enemy.ConfirmedIncidents.Count == 0, "A stone distraction does not fabricate confirmed player or body evidence");
        Set(enemy, "detectPlayer", true);
        Vector3 previousDestination = nav.destination;
        enemy.RespondToSound(new Sound(Vector3.left * 10, 14, Sound.SoundType.Interesting));
        Check(enemy.LastHearingResponse == "Keeping direct player/combat response" && nav.destination == previousDestination,
            "Confirmed player detection takes priority over a stone distraction");
        Set(enemy, "detectPlayer", false);
        yield return VerifyNoiseWait(2.5f);
        yield return Until(() => !stones.IsThrowing);
        Check(player.CanAcceptGameplayInput, "Throw completion restores gameplay movement");
        Check(player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle") || player.CharacterAnimator.IsInTransition(0), "Throw completion returns to locomotion");
        yield return Wait(.2f);
        events = enemy.HearingEventsReceived;
        Check(stones.BeginAim(), "Aim is available after cooldown"); stones.SetAim(Vector2.up);
        player.SetCombatPaused(true);
        Check(!stones.BlocksMovement && !stones.CanBeginAim, "Pause cancels a held aim and blocks new throws");
        player.SetCombatPaused(false);
        Check(stones.BeginAim(), "Resume permits a fresh gesture"); stones.SetAim(Vector2.up); stones.Release();
        player.SetCombatPaused(true); player.SetCombatPaused(false);
        yield return Wait(.3f);
        Check(player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Idle"), "Interrupted animation blend returns to Idle");
        Check(!stones.IsThrowing && enemy.HearingEventsReceived == events, "Pausing before release cancels windup without a phantom sound");
        yield return Wait(1f);
        Check(stones.BeginAim(), "Aim can start for an obstruction check"); stones.SetAim(Vector2.up);
        var closeBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        closeBlocker.transform.position = Get<Vector3>(stones, "origin"); closeBlocker.transform.localScale = Vector3.one * .4f;
        Physics.SyncTransforms(); stones.SetAim(Vector2.up);
        Check(!stones.HasLanding && !stones.Release(), "A blocked release origin cannot throw through nearby geometry");
        Object.DestroyImmediate(closeBlocker);
        ui.OnPointerDown(pointer); control.SetActive(false);
        Check(!stones.BlocksMovement, "Hiding the HUD control cancels a held aim"); control.SetActive(true);
        Check(stones.BeginAim(), "A fresh gesture can start after HUD cancellation"); stones.SetAim(Vector2.up);
        Time.timeScale = 0f; yield return null;
        Check(!stones.BlocksMovement && !stones.CanBeginAim, "Time-scale pause cancels aiming independently of the pause menu"); Time.timeScale = 1f;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Stone obstruction";
        wall.transform.position = new Vector3(0, 2.5f, 1.5f); wall.transform.localScale = new Vector3(12, 5, .3f);
        Physics.SyncTransforms();
        Check(stones.BeginAim(), "Aim restarts after interrupted windup"); stones.SetAim(Vector2.up * .7f);
        expected = stones.LandingPosition;
        Check(expected.z < 1.5f && expected.y > .5f, "Preview stops at a wall before the requested distant landing");
        events = enemy.HearingEventsReceived;
        stones.Release();
        yield return Until(() => enemy.HearingEventsReceived > events);
        Check(Vector3.Distance(enemy.LastReceivedSoundPosition, expected) < .15f, "Thrown stone strikes the same wall contact shown in the preview");
        yield return Until(() => !stones.IsThrowing);
        Object.DestroyImmediate(wall);
        yield return Wait(.2f);
        Set(stones, "enemyWaitDuration", .65f);
        Check(stones.BeginAim(), "Aim starts with a custom enemy wait duration"); stones.SetAim(Vector2.up * .3f);
        events = enemy.HearingEventsReceived;
        stones.Release();
        yield return Until(() => enemy.HearingEventsReceived > events);
        yield return VerifyNoiseWait(.65f);
        yield return Until(() => !stones.IsThrowing);
        yield return Wait(.2f);
        Check(stones.BeginAim(), "Fresh aim available after obstruction throw"); stones.SetAim(Vector2.up);
        player.enabled = false;
        Check(!stones.BlocksMovement, "Disabling the player cancels aim immediately"); player.enabled = true;
        Check(stones.BeginAim(), "Aim restarts after re-enabling the player"); stones.SetAim(Vector2.up);
        stones.Release();
        closeBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        closeBlocker.transform.position = Get<Vector3>(stones, "origin"); closeBlocker.transform.localScale = Vector3.one * .4f;
        Physics.SyncTransforms(); events = enemy.HearingEventsReceived;
        yield return Until(() => !stones.IsThrowing);
        Check(enemy.HearingEventsReceived == events && Object.FindObjectsByType<StoneFlight>(FindObjectsSortMode.None).All(stone => Get<bool>(stone, "landed")),
            "Geometry entering the release point during windup prevents a phantom projectile and sound");
        Object.DestroyImmediate(closeBlocker);
        Set(enemy, "inspectionPoints", new Transform[0]);
        Set(enemy, "unresolvedSuspicionBehaviour", UnresolvedSuspicionBehaviour.ReturnToPatrol);
        Set(enemy, "inspectionDuration", .5f);
        enemy.RespondToSound(new Sound(new Vector3(3, 0, 3), 14, Sound.SoundType.Interesting));
        yield return VerifyNoiseWait(.5f);
        Check(enemy.LastInvestigationOutcome == InvestigationOutcome.Unresolved,
            "Ordinary noises restore the enemy's own inspection duration after a stone");
        enemy.RespondToSound(new Sound(new Vector3(2, 0, 3), 14, Sound.SoundType.Interesting, inspectionDuration: 0f));
        yield return VerifyNoiseWait(0f);
        Object.DestroyImmediate(extraInspection);
        foreach (var stone in Object.FindObjectsByType<StoneFlight>(FindObjectsSortMode.None)) Object.DestroyImmediate(stone.gameObject);
        Object.DestroyImmediate(distant.gameObject);
        Object.DestroyImmediate(ground); Object.DestroyImmediate(light); Object.DestroyImmediate(camera); Object.DestroyImmediate(canvas); Object.DestroyImmediate(eventSystem);
        Fixture("Cleanup"); NavMesh.RemoveAllNavMeshData();
    }
}
