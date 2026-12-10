using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Cinemachine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Exercises the actual imported humanoid clips, NavMesh, joystick and HUD events.
public static class BodyCarryValidation
{
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static int checks;
    static string error;
    static double deadline;
    static PlayerScript player;
    static NPCController enemy;
    static BodyCarry carry;
    static bool previewOnly;
    static string resultPath = "/private/tmp/lt-ahmed-carry-result.txt";
    static readonly BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    static void Set(object target, string field, object value) => target.GetType().GetField(field, Private).SetValue(target, value);
    static object Fixture(string name, params object[] args) => typeof(TakedownValidation)
        .GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    static T Field<T>(string name) => (T)typeof(TakedownValidation).GetField(name, BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
        Debug.Log("PASS: " + message);
    }
    public static void Run()
    {
        Application.logMessageReceived += (message, stack, type) =>
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack;
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 100;
        routines.Push(Tests());
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }
    public static void RunRoster()
    {
        Run();
        deadline = EditorApplication.timeSinceStartup + 180;
        routines.Clear();
        routines.Push(RosterCases());
    }
    public static void RebuildAndRun()
    {
        BodyCarrySetup.Build();
        Run();
    }
    public static void RunPreview()
    {
        previewOnly = true;
        RunRoster();
    }
    public static void RunAll()
    {
        Run();
        deadline = EditorApplication.timeSinceStartup + 180;
        routines.Clear();
        routines.Push(AllCases());
    }
    public static void RunCamera()
    {
        Run();
        resultPath = "/private/tmp/lt-ahmed-carry-camera-result.txt";
        deadline = EditorApplication.timeSinceStartup + 120;
        routines.Clear();
        routines.Push(CameraCases());
    }

    public static void RunCollision()
    {
        Run();
        resultPath = "/private/tmp/lt-ahmed-body-collision-result.txt";
        deadline = EditorApplication.timeSinceStartup + 160;
        routines.Clear();
        routines.Push(CollisionCases());
    }

    static IEnumerator CollisionCases()
    {
        yield return null;
        // A flat, real NavMesh keeps these wall/floor cases independent of the
        // office's furniture. The imported humanoid clips and runtime are real.
        NavMesh.RemoveAllNavMeshData();
        var settings = NavMesh.GetSettingsByID(0);
        var data = NavMeshBuilder.BuildNavMeshData(settings, new List<NavMeshBuildSource> {
            new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box,
                transform = Matrix4x4.TRS(Vector3.down * .1f, Quaternion.identity, Vector3.one),
                size = new Vector3(40, .2f, 40), area = 0 }
        }, new Bounds(Vector3.zero, Vector3.one * 50), Vector3.zero, Quaternion.identity);
        var instance = NavMesh.AddNavMeshData(data);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Body collision floor";
        floor.transform.position = Vector3.down * .1f;
        floor.transform.localScale = new Vector3(40, .2f, 40);

        Fixture("Setup", true, false, true);
        player = Field<PlayerScript>("player"); enemy = Field<NPCController>("enemy"); carry = player.Carry;
        player.enableClickToMove = false;
        Set(player, "enableTakedownCamera", false); Set(carry, "enableCarryCamera", false);
        foreach (var option in player.takedowns) option.enabled = option.animatorId == 3;
        yield return null;
        Check(player.TryBeginRearAttack(enemy), "The real Reverse DDT starts");
        var victim = enemy.GetComponent<Animator>();
        int state = Animator.StringToHash("Base Layer.Paired_H2H_Stealth_ReverseDDT_Vic");
        Vector3 beginning = enemy.BodyPosition;
        victim.Play(state, 0, 1); victim.Update(0);
        Vector3 ending = enemy.BodyPosition;
        victim.Play(state, 0, 0); victim.Update(0);
        Vector3 travel = Vector3.ProjectOnPlane(ending - beginning, Vector3.up);
        Check(travel.magnitude > .5f, "Reverse DDT visibly displaces the skeleton away from its root: " + travel);
        Vector3 normal = travel.normalized;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "Thin DDT wall";
        Vector3 plane = beginning + travel * .7f;
        wall.transform.position = new Vector3(plane.x, 2, plane.z);
        wall.transform.rotation = Quaternion.LookRotation(normal);
        wall.transform.localScale = new Vector3(15, 8, .08f);
        Physics.SyncTransforms();
        Time.timeScale = 3;
        while (player.IsAttacking)
        {
            yield return null;
            if (Vector3.Dot(enemy.BodyPosition - plane, normal) >= .03f)
                Check(false, "The animated Reverse DDT torso crossed the thin wall");
        }
        Check(true, "The animated Reverse DDT torso stays on the original side of the thin wall throughout the attack");
        Check(enemy.isDead && !enemy.enabled, "Wall contact still completes one death with AI disabled");
        yield return null; yield return null;
        var proxy = enemy.transform.Find("Body collision");
        Check(proxy != null && proxy.GetComponent<Rigidbody>().isKinematic &&
            proxy.GetComponentsInChildren<SphereCollider>().All(c => c.enabled),
            "A dead body retains solid collision proxies without a drifting dynamic ragdoll");
        Check(!enemy.GetComponent<SphereCollider>().enabled, "The old combat hitbox remains disabled");
        foreach (var c in proxy.GetComponentsInChildren<SphereCollider>())
        {
            float radius = c.radius * Mathf.Max(Mathf.Abs(c.transform.lossyScale.x),
                Mathf.Abs(c.transform.lossyScale.y), Mathf.Abs(c.transform.lossyScale.z));
            Check(c.transform.position.y >= radius - .015f, "The fallen " + c.name + " collider remains above the floor");
        }
        Time.timeScale = 1;
        Vector3 resting = enemy.transform.position;
        yield return Wait(.4f);
        Check(Vector3.Distance(resting, enemy.transform.position) < .01f, "The settled body stays in place");
        // A whole-frame movement across thin scenery must be swept, not merely
        // checked for overlap at the endpoint on the far side. Begin already
        // touching the wall to exercise casts whose initial hit distance is zero.
        plane = enemy.BodyPosition + normal * .05f;
        wall.transform.position = new Vector3(plane.x, 2, plane.z);
        Physics.SyncTransforms();
        enemy.transform.position += normal * (travel.magnitude + 4);
        yield return null; yield return null;
        Check(Vector3.Dot(enemy.BodyPosition - plane, normal) < .03f,
            "A fast corpse displacement cannot tunnel through a thin wall, including from initial contact");
        Object.DestroyImmediate(wall);
        Fixture("Cleanup");
        yield return null;

        foreach (float angle in new[] { 0f, 90f, 180f, 270f })
        {
            Fixture("Setup", true, false, true);
            player = Field<PlayerScript>("player"); enemy = Field<NPCController>("enemy"); carry = player.Carry;
            player.enableClickToMove = false;
            Set(player, "enableTakedownCamera", false); Set(carry, "enableCarryCamera", false);
            foreach (var option in player.takedowns) option.enabled = option.animatorId == 3;
            yield return null;
            Time.timeScale = 6;
            Check(player.TryBeginRearAttack(enemy), "Pickup case " + angle + " starts a real DDT");
            yield return Until(() => !player.IsAttacking);
            yield return null;
            Time.timeScale = 1;
            Vector3 visibleBody = enemy.BodyPosition;
            Vector3 approach = visibleBody + Quaternion.Euler(0, angle, 0) * Vector3.forward * .65f;
            approach.y = 0;
            var navigation = player.GetComponent<NavMeshAgent>();
            Check(navigation.Warp(approach), "Can approach the visible corpse from " + angle + " degrees");
            yield return null;
            Set(carry, "pickupRange", 1.2f);
            Check(Vector3.Distance(player.transform.position, enemy.transform.position) > 1.2f,
                "The old kill root is outside pickup range while the visible body is beside Ahmed");
            Vector3 playerStart = player.transform.position;
            Vector3 bodyStart = enemy.BodyPosition;
            Check(carry.FindNearbyBody() == enemy && carry.TryPickup(enemy), "Pickup starts immediately beside the fallen body from " + angle + " degrees");
            Check(Vector3.Distance(playerStart, player.transform.position) < .001f,
                "Pickup never warps Ahmed back to the kill position");
            Check(Vector3.Distance(bodyStart, enemy.BodyPosition) < .01f, "Pickup preserves the body's opening hip position");
            yield return null;
            Check(enemy.transform.Find("Body collision").GetComponentsInChildren<Collider>().All(c => !c.enabled),
                "Carrying suspends world collision while the animation owns the body");
            Time.timeScale = 6;
            yield return Until(() => carry.Phase == BodyCarry.CarryPhase.Carrying);
            CheckSupport("The completed lift reaches shoulder support from " + angle + " degrees");
            Check(carry.TryDrop(), "The carried corpse can be dropped");
            yield return Until(() => !carry.IsActive);
            yield return null; yield return null;
            Check(enemy.transform.Find("Body collision").GetComponentsInChildren<Collider>().All(c => c.enabled),
                "Dropping restores physical corpse colliders");
            Fixture("Cleanup");
            yield return null;
        }
        Object.DestroyImmediate(floor);
        instance.Remove(); Object.DestroyImmediate(data);
    }

    static bool CarryActorsFramed(Camera view)
    {
        foreach (var animator in new[] { player.CharacterAnimator, enemy.GetComponent<Animator>() })
            foreach (var bone in new[] { HumanBodyBones.Head, HumanBodyBones.Hips, HumanBodyBones.LeftHand,
                HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot })
            {
                Vector3 point = view.WorldToViewportPoint(animator.GetBoneTransform(bone).position);
                if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1) return false;
            }
        return true;
    }

    static IEnumerator CameraCases()
    {
        yield return null;
        Fixture("SetupNavigation");
        foreach (bool direct in new[] { false, true })
        {
            Fixture("Setup", true, false, true);
            player = Field<PlayerScript>("player"); enemy = Field<NPCController>("enemy");
            player.enableClickToMove = false;
            carry = player.GetComponent<BodyCarry>();
            PlayableCharacterCatalog catalog = null;
            if (direct)
            {
                var capsule = player.gameObject.AddComponent<CapsuleCollider>();
                capsule.height = 2.28f; capsule.center = Vector3.up * 1.14f;
                catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
                catalog.characters = new[] { new PlayableCharacterCatalog.Entry { displayName = "Ahmed",
                    model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/Ahmed.prefab") } };
                var activator = player.GetComponent<CharacterActivator>(); activator.catalog = catalog; activator.ApplyCatalogCharacter(0);
            }
            yield return null;
            Time.timeScale = 8;
            Check(player.TryBeginRearAttack(enemy), "Camera fixture completes a real takedown");
            yield return Until(() => !player.IsAttacking);
            Time.timeScale = 1;
            Fixture("SetupCameras", false);
            Camera output = Field<Camera>("outputCamera");
            var brain = Field<CinemachineBrain>("cameraBrain");
            var gameplay = Field<CinemachineVirtualCamera>("gameplayCamera");
            var pause = Field<CinemachineVirtualCamera>("pauseCamera");
            var nav = player.GetComponent<NavMeshAgent>();
            PlayerCameraOrbit orbit = null;
            if (direct)
            {
                orbit = output.gameObject.AddComponent<PlayerCameraOrbit>();
                Set(orbit, "player", player); Set(orbit, "cameraDriversToSuspend", new Behaviour[] { brain });
                Set(orbit, "distance", 15f); Set(orbit, "initialFieldOfView", 74f);
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Carry camera floor"; floor.transform.position = Vector3.down * .15f;
            floor.transform.localScale = new Vector3(40, .3f, 40);
            Physics.SyncTransforms();
            yield return Wait(.25f);
            Check(!direct || (orbit.IsControlling && !brain.enabled), "Direct gameplay owns the camera before carrying");
            Check(carry.TryPickup(enemy), "Pickup starts with a cinematic camera available");
            var shot = player.GetComponent<TakedownCamera>();
            brain.ManualUpdate();
            Check(shot.IsActive && shot.IsCarryView && ReferenceEquals(brain.ActiveVirtualCamera, shot.VirtualCamera),
                "Pickup selects the shared takedown camera in carry mode");
            Check(!direct || (!orbit.IsControlling && brain.enabled), "Carry takes exclusive ownership from the direct orbit");
            player.SetCombatPaused(true); player.enabled = false; nav.enabled = false;
            gameplay.gameObject.SetActive(false); pause.gameObject.SetActive(true); brain.ManualUpdate();
            Check(!shot.IsActive && shot.IsCarryView && ReferenceEquals(brain.ActiveVirtualCamera, pause),
                "Pausing pickup temporarily releases the cinematic to the menu camera");
            player.enabled = true; nav.enabled = true;
            pause.gameObject.SetActive(false); gameplay.gameObject.SetActive(true); player.SetCombatPaused(false);
            brain.ManualUpdate();
            Check(shot.IsActive && ReferenceEquals(brain.ActiveVirtualCamera, shot.VirtualCamera),
                "Resuming pickup restores its cinematic until lifting finishes");
            Time.timeScale = 8;
            yield return Until(() => carry.Phase == BodyCarry.CarryPhase.Carrying);
            Time.timeScale = 1;
            yield return Wait(.4f);
            if (!direct) brain.ManualUpdate();
            Check(!shot.IsActive && !shot.IsCarryView &&
                (direct ? orbit.IsControlling && !brain.enabled : ReferenceEquals(brain.ActiveVirtualCamera, gameplay)),
                "Finishing pickup restores the normal gameplay camera during carry idle");
            Check(Mathf.Abs(output.fieldOfView - (direct ? 74 : 65)) < .05f, "Pickup returns the saved gameplay zoom");
            var ui = new GameObject("Carry camera controls", typeof(RectTransform), typeof(Canvas));
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var events = new GameObject("Carry camera events", typeof(EventSystem));
            var stickObject = new GameObject("Stick", typeof(RectTransform)); stickObject.transform.SetParent(ui.transform, false);
            var stickRect = (RectTransform)stickObject.transform; stickRect.sizeDelta = Vector2.one * 180;
            var knob = new GameObject("Knob", typeof(RectTransform)); knob.transform.SetParent(stickRect, false);
            ((RectTransform)knob.transform).sizeDelta = Vector2.one * 50;
            var stick = stickObject.AddComponent<PlayerJoystick>(); Set(stick, "player", player); Set(player, "joystick", stick);
            Vector2 centre = RectTransformUtility.WorldToScreenPoint(null, stickRect.TransformPoint(stickRect.rect.center));
            var pointer = new PointerEventData(events.GetComponent<EventSystem>()) { pointerId = -1,
                button = PointerEventData.InputButton.Left, position = centre + Vector2.up * 100 };
            Vector3 began = player.transform.position, cameraBegan = output.transform.position;
            stick.OnPointerDown(pointer);
            yield return Wait(.8f);
            stick.OnPointerUp(pointer);
            yield return Wait(.3f);
            Vector3 travel = player.transform.position - began;
            Check(travel.magnitude > .8f && !shot.IsActive && player.CanAcceptGameplayInput,
                "The joystick moves the carried body with the normal gameplay camera");
            Check(!direct || (orbit.IsControlling &&
                Vector3.Distance(output.transform.position - cameraBegan, travel) < .15f),
                "The normal orbit follows carry movement");
            if (direct)
            {
                Vector2 lookPoint = new Vector2(Screen.width * .8f, Screen.height * .6f);
                float yawBefore = output.transform.eulerAngles.y;
                bool accepted = (bool)typeof(PlayerCameraOrbit).GetMethod("BeginLook", Private)
                    .Invoke(orbit, new object[] { 29, lookPoint });
                typeof(PlayerCameraOrbit).GetMethod("DragLook", Private)
                    .Invoke(orbit, new object[] { 29, lookPoint + Vector2.right * Screen.width * .1f });
                typeof(PlayerCameraOrbit).GetMethod("EndLook", Private).Invoke(orbit, new object[] { 29 });
                yield return Wait(.5f);
                Check(accepted && Mathf.Abs(Mathf.DeltaAngle(yawBefore, output.transform.eulerAngles.y)) > 5,
                    "Manual camera look works while holding a body");
            }
            nav.Warp(player.transform.position + Vector3.right * 7);
            yield return Wait(.3f);
            Check(!shot.IsActive && (!direct || orbit.IsControlling), "Relocation cannot reactivate the pickup camera");
            Time.timeScale = 8;
            yield return Wait(11);
            Check(!shot.IsActive && !shot.IsCarryView, "Repeated carry idle loops use the normal camera");
            player.SetCombatPaused(true); player.enabled = false; nav.enabled = false;
            yield return null;
            gameplay.gameObject.SetActive(false); pause.gameObject.SetActive(true); brain.ManualUpdate();
            Check(!shot.IsActive && !shot.IsCarryView && ReferenceEquals(brain.ActiveVirtualCamera, pause),
                "Pause during carry idle gives the view to the menu camera");
            player.enabled = true; nav.enabled = true;
            pause.gameObject.SetActive(false); gameplay.gameObject.SetActive(true); player.SetCombatPaused(false);
            yield return null;
            if (!direct) brain.ManualUpdate();
            Check(!shot.IsActive && (direct ? orbit.IsControlling : ReferenceEquals(brain.ActiveVirtualCamera, gameplay)),
                "Resume during carry idle keeps the normal gameplay camera");
            if (direct) orbit.FieldOfView = 82;
            Check(carry.TryDrop() && shot.IsActive, "Pressing drop starts a new cinematic for the drop animation");
            brain.ManualUpdate();
            Check(ReferenceEquals(brain.ActiveVirtualCamera, shot.VirtualCamera) && CarryActorsFramed(output),
                "Drop frames both actors after they have moved away from the pickup location");
            yield return Until(() => !carry.IsActive);
            Time.timeScale = 1;
            yield return Wait(.6f);
            if (!direct) brain.ManualUpdate();
            Check(!shot.IsActive && !shot.IsCarryView && (direct ? orbit.IsControlling : ReferenceEquals(brain.ActiveVirtualCamera, gameplay)),
                "Dropping restores the previous gameplay camera owner");
            Check(Mathf.Abs(output.fieldOfView - (direct ? 82 : 65)) < .05f, "Gameplay zoom survives the carry cinematic");
            Check(carry.TryPickup(enemy) && shot.IsActive, "A later pickup can reuse the same cinematic camera");
            player.enabled = false;
            Check(!shot.IsActive && !carry.IsActive, "Player disable releases both carry and camera ownership");
            player.enabled = true;
            yield return Wait(.2f);
            Check(!direct || orbit.IsControlling, "Gameplay camera control recovers after cancellation");
            Check(carry.TryPickup(enemy) && shot.IsActive, "Carry can restart after camera cancellation");
            var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacle.transform.position = shot.VirtualCamera.transform.position;
            obstacle.transform.localScale = Vector3.one * .8f; Physics.SyncTransforms();
            yield return null; yield return null;
            brain.ManualUpdate();
            Check(!shot.IsActive || !obstacle.GetComponent<Collider>().bounds.Contains(shot.VirtualCamera.transform.position),
                "An obstructed pickup shot relocates outside geometry or safely returns to gameplay");
            Object.DestroyImmediate(obstacle);
            enemy.gameObject.SetActive(false);
            yield return null; yield return null;
            Check(!shot.IsActive && !carry.IsActive, "Removing the body releases the carry camera");
            Object.DestroyImmediate(ui); Object.DestroyImmediate(events); Object.DestroyImmediate(floor);
            Fixture("Cleanup"); if (catalog != null) Object.DestroyImmediate(catalog);
            yield return null;
        }
    }
    static IEnumerator AllCases()
    {
        yield return Tests();
        NavMesh.RemoveAllNavMeshData();
        yield return RosterCases();
        yield return CollisionCases();
    }

    static IEnumerator RosterCases()
    {
        yield return null;
        Fixture("SetupNavigation");
        foreach (string model in new[] { "Kairo", "Ahmed", "Dial", "Lowtide", "Rook", "Switch", "Yaaz", "Kenji", "Papyrus", "Octane", "Taji" })
        {
            if (previewOnly && model != "Kairo") continue;
            Fixture("Setup", true, false, true);
            player = Field<PlayerScript>("player"); enemy = Field<NPCController>("enemy");
            player.enableClickToMove = false;
            Set(player, "enableTakedownCamera", false);
            carry = player.GetComponent<BodyCarry>();
            player.transform.localScale = enemy.transform.localScale = Vector3.one * 1.8f;
            player.GetComponent<NavMeshAgent>().baseOffset = -.13f;
            var capsule = player.gameObject.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true; capsule.height = 2.2811103f; capsule.center = Vector3.up * 1.1449516f;
            var catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
            catalog.characters = new[] { new PlayableCharacterCatalog.Entry { displayName = model,
                model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + model + ".prefab") } };
            var activator = player.GetComponent<CharacterActivator>(); activator.catalog = catalog; activator.ApplyCatalogCharacter(0);
            var insurgent = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ArtStore3D/Insurgent (Urban)/Model/InsurgentUrban.fbx"));
            var originalAnimator = insurgent.GetComponent<Animator>();
            enemy.GetComponent<Animator>().avatar = originalAnimator.avatar;
            Object.DestroyImmediate(originalAnimator);
            while (enemy.transform.childCount > 0) Object.DestroyImmediate(enemy.transform.GetChild(0).gameObject);
            while (insurgent.transform.childCount > 0) insurgent.transform.GetChild(0).SetParent(enemy.transform, false);
            Object.DestroyImmediate(insurgent);
            enemy.GetComponent<Animator>().Rebind(); enemy.GetComponent<Animator>().Update(0);
            Camera liveView = null;
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                // Keep the rigs visible before sampling; otherwise the first
                // render can still contain an offscreen skinning cache.
                liveView = new GameObject("Live preview camera").AddComponent<Camera>();
                liveView.transform.position = new Vector3(7, 4.3f, 8);
                liveView.transform.LookAt(Vector3.up * 2.3f);
            }
            yield return null;
            Time.timeScale = 10;
            Check(player.TryBeginRearAttack(enemy), model + ": can kill current insurgent rig");
            yield return Until(() => !player.IsAttacking);
            Check(carry.TryPickup(enemy), model + ": nested playable Animator starts the carry");
            yield return Until(() => carry.Phase == BodyCarry.CarryPhase.Carrying);
            yield return Wait(.3f);
            CheckPair("IdleLoop");
            CheckSupport(model + ": carried torso rests on the animated shoulders");
            var nav = player.GetComponent<NavMeshAgent>();
            Time.timeScale = 1;
            Vector3 carryStart = player.transform.position;
            for (int frame = 0; frame < 30; frame++)
            {
                player.transform.rotation = Quaternion.Euler(0, frame * 6, 0);
                nav.Warp(carryStart + Vector3.right * frame * .03f);
                yield return null;
                CheckSupport(model + ": body stays attached while walking and turning, frame " + frame);
            }
            yield return Wait(.3f);
            CheckSupport(model + ": attachment survives the walk-to-idle blend");
            Time.timeScale = 10;
            if (model == "Kairo" || model == "Ahmed") Capture(model);
            Check(carry.TryDrop(), model + ": can drop");
            yield return Until(() => !carry.IsActive);
            if (model == "Kairo") Capture(model + "-dropped");
            Check(enemy.isDead && !enemy.enabled && !player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).IsName("Death"), model + ": death and control preserved");
            Fixture("Cleanup"); Object.DestroyImmediate(catalog);
            if (liveView != null) Object.DestroyImmediate(liveView.gameObject);
            yield return null;
        }
    }

    static void Capture(string model)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var pipeline = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
        var qualityPipeline = QualitySettings.renderPipeline;
        UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = null;
        QualitySettings.renderPipeline = null;
        foreach (var renderer in player.GetComponentsInChildren<Renderer>().Concat(enemy.GetComponentsInChildren<Renderer>()))
        {
            if (renderer is ParticleSystemRenderer) continue;
            renderer.sharedMaterials = renderer.sharedMaterials.Select(original => {
                var material = new Material(Shader.Find("Standard"));
                material.mainTexture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.mainTexture;
                material.color = renderer.transform.IsChildOf(enemy.transform) ? new Color(1, .7f, .5f) : new Color(.6f, .8f, 1);
                return material;
            }).ToArray();
        }
        RenderSettings.ambientLight = Color.white * .7f;
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.localScale = new Vector3(30, .05f, 30);
        floor.transform.position = new Vector3(0, -.025f, 0);
        floor.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(.22f, .25f, .27f) };
        var light = new GameObject("Preview Light").AddComponent<Light>(); light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(45, -30, 0);
        var camera = new GameObject("Preview Camera").AddComponent<Camera>();
        Vector3 centre = player.transform.position + Vector3.up * 2.3f;
        camera.transform.position = centre + new Vector3(7, 2, 8); camera.transform.LookAt(centre);
        camera.orthographic = true; camera.orthographicSize = 3;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.1f, .12f, .14f);
        var target = new RenderTexture(1000, 900, 24); camera.targetTexture = target;
        var texture = new Texture2D(1000, 900, TextureFormat.RGB24, false);
        foreach (string angle in new[] { "", "-side", "-front" })
        {
            Vector3 direction = angle == "-side" ? new Vector3(9, 1, 0) :
                angle == "-front" ? new Vector3(0, 1, 9) : new Vector3(7, 2, 8);
            camera.transform.position = centre + player.transform.rotation * direction;
            camera.transform.LookAt(centre);
            camera.Render(); RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, 1000, 900), 0, 0); texture.Apply();
            File.WriteAllBytes("/private/tmp/lt-ahmed-carry-" + model.ToLowerInvariant() + angle + ".png", texture.EncodeToPNG());
        }
        RenderTexture.active = null; camera.targetTexture = null;
        Object.DestroyImmediate(texture); Object.DestroyImmediate(target); Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(light.gameObject); Object.DestroyImmediate(floor);
        UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = qualityPipeline;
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
                var routine = routines.Peek();
                if (!routine.MoveNext()) { routines.Pop(); continue; }
                if (routine.Current is IEnumerator nested) { routines.Push(nested); continue; }
                return;
            }
            File.WriteAllText(resultPath, "PASS: " + checks + " checks\n");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        catch (Exception exception)
        {
            File.WriteAllText(resultPath, "FAIL: " + exception + "\n");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(1);
        }
    }
    static IEnumerator Wait(float seconds)
    {
        float end = Time.time + seconds;
        while (Time.time < end) yield return null;
    }
    static IEnumerator Until(Func<bool> done)
    {
        double end = EditorApplication.timeSinceStartup + 10;
        while (!done())
        {
            if (EditorApplication.timeSinceStartup > end) throw new Exception("Phase did not complete: " + carry.Phase);
            yield return null;
        }
    }
    static void CheckPair(string phase)
    {
        Animator a = player.CharacterAnimator, v = enemy.GetComponent<Animator>();
        Check(a.GetCurrentAnimatorStateInfo(0).IsName("Paired_Stealth_CarryBody_" + phase + "_Att") &&
            v.GetCurrentAnimatorStateInfo(0).IsName("Paired_Stealth_CarryBody_" + phase + "_Vic"), "Both actors play " + phase +
            "; actual clips: " + string.Join(",", a.GetCurrentAnimatorClipInfo(0).Select(item => item.clip.name)) + " / " +
            string.Join(",", v.GetCurrentAnimatorClipInfo(0).Select(item => item.clip.name)));
        Check(Mathf.Abs(a.GetCurrentAnimatorStateInfo(0).normalizedTime - v.GetCurrentAnimatorStateInfo(0).normalizedTime) < .03f,
            "Matching animation phase: " + phase);
    }
    static void CheckSupport(string message)
    {
        var a = player.CharacterAnimator; var v = enemy.GetComponent<Animator>();
        Vector3 shoulders = (a.GetBoneTransform(HumanBodyBones.LeftUpperArm).position +
            a.GetBoneTransform(HumanBodyBones.RightUpperArm).position) * .5f;
        float torsoWidth = Vector3.Distance(v.GetBoneTransform(HumanBodyBones.LeftUpperArm).position,
            v.GetBoneTransform(HumanBodyBones.RightUpperArm).position);
        Vector3 contact = v.GetBoneTransform(HumanBodyBones.Spine).position;
        Vector3 separation = contact - shoulders;
        float horizontalGap = Vector3.ProjectOnPlane(separation, player.transform.up).magnitude;
        float height = Vector3.Dot(separation, player.transform.up);
        Check(horizontalGap < .04f && height > 0 && height < torsoWidth * .6f,
            message + "; horizontal gap=" + horizontalGap.ToString("F3") + "; height=" + height.ToString("F3"));
    }
    static T WithSilhouettePipeline<T>(Func<T> action)
    {
        var previous = GraphicsSettings.defaultRenderPipeline;
        try
        {
            GraphicsSettings.defaultRenderPipeline = Field<UniversalRenderPipelineAsset>("silhouettePipeline");
            return action();
        }
        finally { GraphicsSettings.defaultRenderPipeline = previous; }
    }
    static void CheckCarrySilhouettes(bool suppressed, string message)
    {
        Check(Field<RenderObjects>("playerHidden").isActive != suppressed &&
            Field<RenderObjects>("enemyHidden").isActive != suppressed &&
            Field<RenderObjects>("playerVisible").isActive && Field<RenderObjects>("enemyVisible").isActive &&
            Field<RenderObjects>("hostageHidden").isActive, message);
    }
    static IEnumerator Tests()
    {
        yield return null;
        Fixture("SetupNavigation");
        Fixture("Setup", true, false, true);
        player = Field<PlayerScript>("player"); enemy = Field<NPCController>("enemy");
        player.enableClickToMove = false;
        Set(player, "enableTakedownCamera", false);
        carry = player.GetComponent<BodyCarry>();
        Check(carry != null, "Existing Player automatically gets the carry system");
        Fixture("ValidateSilhouetteScopes");
        foreach (string role in new[] { "Player", "Enemy" })
        {
            var controller = Resources.Load<RuntimeAnimatorController>("CarryBody" + role);
            Check(controller.animationClips.Length == 4, role + " controller contains the four matching carry clips");
            Check(controller.animationClips.Where(clip => clip.name.Contains("_Start_") || clip.name.Contains("_End_"))
                .All(clip => !clip.isLooping), role + " pickup and drop clips cannot loop");
            Check(controller.animationClips.Where(clip => clip.name.Contains("_IdleLoop_") || clip.name.Contains("_WalkForward_"))
                .All(clip => clip.isLooping), role + " idle and walk clips loop continuously");
        }
        var navigation = player.GetComponent<NavMeshAgent>();
        var original = player.CharacterAnimator.runtimeAnimatorController;
        var hand = player.CharacterAnimator.GetBoneTransform(HumanBodyBones.RightHand);
        var selectedWeapon = new GameObject("Selected blade"); selectedWeapon.transform.SetParent(hand, false);
        var unequippedWeapon = new GameObject("KarambitKnife"); unequippedWeapon.transform.SetParent(hand, false);
        unequippedWeapon.SetActive(false);
        var legacyKunai = new GameObject("menato kunai"); legacyKunai.transform.SetParent(hand, false);
        var equipment = player.gameObject.AddComponent<WeaponActivator>(); equipment.enabled = false;
        equipment.weapons = new[] { new WeaponDetails { weapon = selectedWeapon }, new WeaponDetails { weapon = unequippedWeapon } };
        var canvasObject = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var events = new GameObject("Events", typeof(EventSystem), typeof(StandaloneInputModule));
        var zoomObject = new GameObject("Zoom", typeof(RectTransform), typeof(Image), typeof(Button));
        var zoomRect = (RectTransform)zoomObject.transform; zoomRect.SetParent(canvasObject.transform, false);
        zoomRect.anchorMin = zoomRect.anchorMax = Vector2.one; zoomRect.pivot = Vector2.one;
        zoomRect.sizeDelta = Vector2.one * 100; zoomRect.anchoredPosition = new Vector2(-20, -20);
        var zoom = player.gameObject.AddComponent<CameraZoom>();
        UnityEventTools.AddPersistentListener(zoomObject.GetComponent<Button>().onClick, zoom.ExecuteZoom);
        var zoomText = new GameObject("Zoom Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        zoomText.transform.SetParent(zoomRect, false);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Medium SDF.asset");
        zoomText.GetComponent<TextMeshProUGUI>().font = font;
        zoom.zoomValue = zoomText.GetComponent<TextMeshProUGUI>();
        var stickObject = new GameObject("Stick", typeof(RectTransform), typeof(Image));
        var stickRect = (RectTransform)stickObject.transform; stickRect.SetParent(canvasObject.transform, false);
        stickRect.sizeDelta = Vector2.one * 180; stickRect.anchoredPosition = new Vector2(-250, -150);
        var knobObject = new GameObject("Knob", typeof(RectTransform));
        knobObject.transform.SetParent(stickRect, false); ((RectTransform)knobObject.transform).sizeDelta = Vector2.one * 50;
        var stick = stickObject.AddComponent<PlayerJoystick>(); Set(stick, "player", player); Set(player, "joystick", stick);
        yield return null;
        var button = canvasObject.GetComponentsInChildren<Button>(true).Single(item => item.name == "Carry Body Button");
        Check(!button.gameObject.activeInHierarchy && !button.interactable, "Carry button is hidden around living enemies");
        Time.timeScale = 8;
        Check(!carry.TryPickup(enemy), "A living enemy cannot be carried");
        Check(player.TryBeginRearAttack(enemy), "Real paired takedown starts");
        yield return Until(() => !player.IsAttacking);
        Check(enemy.isDead && !enemy.enabled && enemy.gameObject.activeInHierarchy, "Death keeps the visible corpse active with AI off");
        Check(!enemy.GetComponent<NavMeshAgent>().enabled && !enemy.GetComponent<SphereCollider>().enabled,
            "A persistent corpse has no navigation or combat hitbox");
        yield return Wait(8);
        Check(enemy.gameObject.activeInHierarchy && NPCController.DeadBodies.Contains(enemy), "Corpse remains carryable after the former seven-second despawn");
        yield return Wait(1.1f);
        Check(button.gameObject.activeInHierarchy && button.interactable && carry.FindNearbyBody() == enemy,
            "Carry button appears near an accessible dead enemy with disabled hitboxes");
        Vector3 nearBody = player.transform.position;
        navigation.Warp(nearBody + Vector3.back * 7);
        yield return null; yield return null;
        Check(!button.gameObject.activeInHierarchy && !button.interactable && carry.FindNearbyBody() == null,
            "Walking away hides the carry button instead of leaving a disabled action on screen");
        navigation.Warp(nearBody);
        yield return null; yield return null;
        Check(button.gameObject.activeInHierarchy && button.interactable, "Returning to the body reveals the carry button");
        zoomObject.SetActive(false);
        yield return null; yield return null;
        Check(!button.gameObject.activeInHierarchy, "Hiding the zoom HUD also hides the nearby carry action");
        zoomObject.SetActive(true);
        yield return null; yield return null;
        Check(button.gameObject.activeInHierarchy, "Reopening the HUD reveals an available carry action");
        var buttonRect = (RectTransform)button.transform;
        Check(buttonRect.anchoredPosition.x < zoomRect.anchoredPosition.x &&
            Mathf.Abs(buttonRect.anchoredPosition.y - zoomRect.anchoredPosition.y) < .01f, "Carry button appears beside zoom");
        var score = Field<ScoreSystem>("score"); string killScore = score.textScore.text;
        WithSilhouettePipeline(() => { button.onClick.Invoke(); return true; });
        CheckCarrySilhouettes(true, "Pickup suppresses both character see-through passes while preserving visible rendering");
        Check(carry.Phase == BodyCarry.CarryPhase.PickingUp && enemy.Carrier == carry, "HUD tap reserves the corpse and starts pickup");
        CheckPair("Start");
        Check(!selectedWeapon.activeSelf && !legacyKunai.activeSelf && !unequippedWeapon.activeSelf,
            "Pickup hides the equipped weapon and legacy kunai while leaving unused knives disabled");
        Check(!player.CanAcceptGameplayInput && !player.CanUseTakedownControls && !carry.TryPickup(enemy) && !carry.TryDrop(),
            "Pickup blocks movement, combat, repeated pickup and early drop");
        Vector3 locked = player.transform.position;
        yield return Wait(.3f);
        Check(Vector3.Distance(locked, player.transform.position) < .01f, "Navigation cannot separate the pickup pair");
        player.SetCombatPaused(true); player.enabled = false; navigation.enabled = false;
        float paused = player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        yield return Wait(.4f);
        Check(carry.Phase == BodyCarry.CarryPhase.PickingUp &&
            Mathf.Abs(player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime - paused) < .001f &&
            enemy.GetComponent<Animator>().speed == 0, "Pause freezes both pickup clips without dropping the corpse");
        CheckCarrySilhouettes(true, "Pausing the carry retains transparency suppression");
        Check(!button.gameObject.activeInHierarchy, "Pause hides the carry action");
        Check(!selectedWeapon.activeSelf && !legacyKunai.activeSelf, "Pausing pickup keeps the knife hidden");
        player.enabled = true; navigation.enabled = true; player.SetCombatPaused(false);
        yield return Until(() => carry.Phase == BodyCarry.CarryPhase.Carrying);
        yield return Wait(.25f);
        CheckPair("IdleLoop");
        Check(selectedWeapon.activeSelf && legacyKunai.activeSelf && !unequippedWeapon.activeSelf,
            "Finishing pickup restores only the weapons that were previously visible");
        Check(player.CanAcceptGameplayInput && !player.CanUseTakedownControls, "Carrying allows joystick/camera input while blocking takedowns");
        Check(button.gameObject.activeInHierarchy && button.interactable && button.GetComponentInChildren<TMP_Text>().text == "DROP",
            "A lifted body changes the visible contextual action to DROP");
        enemy.GetComponent<Animator>().Play("Paired_Stealth_CarryBody_IdleLoop_Vic", 0, .6f);
        yield return null; yield return null;
        CheckPair("IdleLoop");
        Time.timeScale = 1;
        Vector2 centre = RectTransformUtility.WorldToScreenPoint(null, stickRect.TransformPoint(stickRect.rect.center));
        var pointer = new PointerEventData(EventSystem.current) { pointerId = -1, button = PointerEventData.InputButton.Left, position = centre + Vector2.up * 100 };
        Vector3 before = player.transform.position;
        stick.OnPointerDown(pointer);
        yield return Wait(.6f);
        Check(Vector3.Distance(before, player.transform.position) > .2f && Vector3.Distance(before, player.transform.position) < 1.35f,
            "Real joystick moves the carrying player at the carry speed cap");
        CheckPair("WalkForward");
        CheckCarrySilhouettes(true, "Moving with the normal camera keeps both characters opaque");
        CheckSupport("Carried body follows the shoulder contact through movement and turning");
        Check(Quaternion.Angle(enemy.transform.rotation, player.transform.rotation) < .01f,
            "Carried body shares the player's facing without navigation drift");
        pointer.position = centre + Vector2.up * 25;
        stick.OnDrag(pointer);
        yield return Wait(.65f);
        CheckPair("WalkForward");
        Check(player.CharacterAnimator.speed < .95f && player.CharacterAnimator.speed >= .6f,
            "A gentle stick hold slows both carry animations without losing phase synchronization");
        stick.OnPointerUp(pointer);
        yield return Wait(.025f);
        stick.OnPointerDown(pointer);
        yield return Wait(.08f);
        Check(player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).IsName("Paired_Stealth_CarryBody_WalkForward_Att"),
            "A brief stick interruption does not restart the carry gait");
        stick.OnPointerUp(pointer);
        yield return Wait(.75f);
        CheckPair("IdleLoop");
        navigation.Warp(player.transform.position + Vector3.right * 6);
        yield return null; yield return null;
        Check(button.gameObject.activeInHierarchy && button.interactable && button.GetComponentInChildren<TMP_Text>().text == "DROP",
            "DROP remains visible after leaving the original pickup location");
        Check(carry.TryDrop() && !carry.TryDrop() && !player.CanAcceptGameplayInput, "Drop starts once and locks movement");
        Check(!selectedWeapon.activeSelf && !legacyKunai.activeSelf && !unequippedWeapon.activeSelf,
            "Drop immediately hides the player's weapons again");
        Time.timeScale = 8;
        yield return Wait(.3f); CheckPair("End");
        Check(!selectedWeapon.activeSelf && !legacyKunai.activeSelf, "Weapons stay hidden during the drop animation");
        CheckCarrySilhouettes(true, "Dropping retains transparency suppression until the animation finishes");
        yield return Until(() => !carry.IsActive);
        Check(player.CharacterAnimator.runtimeAnimatorController == original && player.CanUseTakedownControls,
            "Drop restores the original player controller and combat");
        Check(enemy.Carrier == null && enemy.isDead && enemy.gameObject.activeInHierarchy && !enemy.enabled && enemy.GetComponent<Animator>().speed == 0,
            "Dropped enemy stays dead and holds the final fallen pose");
        CheckCarrySilhouettes(false, "A completed drop restores the original see-through effects");
        Check(selectedWeapon.activeSelf && legacyKunai.activeSelf && !unequippedWeapon.activeSelf,
            "Finishing drop restores the selected weapon without equipping unused knives");
        Check(score.textScore.text == killScore, "Carrying and dropping do not award a second kill");
        Check(WithSilhouettePipeline(() => carry.TryPickup(enemy)), "Dropped bodies can be picked up again");
        yield return Until(() => carry.Phase == BodyCarry.CarryPhase.Carrying);
        selectedWeapon.SetActive(false);
        Check(carry.TryDrop(), "A carry with an already hidden weapon can start dropping");
        player.enabled = false;
        Check(!selectedWeapon.activeSelf && legacyKunai.activeSelf && !unequippedWeapon.activeSelf,
            "Interrupting drop restores the previous weapon states without revealing a hidden selection");
        selectedWeapon.SetActive(true);
        Check(!carry.IsActive && enemy.Carrier == null && player.CharacterAnimator.runtimeAnimatorController == original,
            "Disabling the player safely releases the corpse and restores animation");
        CheckCarrySilhouettes(false, "Cancelling restores the transparency effects");
        player.enabled = true;
        yield return null;
        Check(WithSilhouettePipeline(() => carry.TryPickup(enemy)), "Carry remains usable after cancellation");
        enemy.gameObject.SetActive(false);
        yield return null; yield return null;
        Check(!carry.IsActive && player.CharacterAnimator.runtimeAnimatorController == original,
            "Removing the carried body restores player control");
        CheckCarrySilhouettes(false, "Removing a carried body restores the transparency effects");
        Check(selectedWeapon.activeSelf && legacyKunai.activeSelf && !unequippedWeapon.activeSelf,
            "Interrupting pickup restores the knife visibility");
        enemy.gameObject.SetActive(true);
        navigation.Warp(new Vector3(0, 0, -2)); enemy.transform.position = Vector3.zero;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.transform.position = new Vector3(0, 1, -1);
        wall.transform.localScale = new Vector3(4, 3, .2f); Physics.SyncTransforms();
        Check(carry.FindNearbyBody() == null && !carry.TryPickup(enemy), "A wall prevents picking up a body through it");
        yield return null; yield return null;
        Check(!button.gameObject.activeInHierarchy, "An inaccessible dead body does not expose the carry action");
        Object.DestroyImmediate(wall);
        yield return null; yield return null;
        Check(button.gameObject.activeInHierarchy, "Removing the obstruction reveals the nearby carry action");
        enemy.gameObject.SetActive(false);
        yield return null; yield return null;
        Check(!button.gameObject.activeInHierarchy, "Removing the nearby corpse hides the carry button");
        Object.DestroyImmediate(canvasObject); Object.DestroyImmediate(events);
        Fixture("Cleanup");
        yield return null;
    }
}
