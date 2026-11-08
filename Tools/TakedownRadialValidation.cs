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

// Runs against the actual PlayerScript, paired controllers/animations and HUD sprites.
public static class TakedownRadialValidation
{
    const string Result = "/private/tmp/lt-ahmed-radial-result.txt";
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
    static void Setup()
    {
        Fixture("Setup", true, false, false);
        player = (PlayerScript)typeof(TakedownValidation).GetField("player", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        enemy = (NPCController)typeof(TakedownValidation).GetField("enemy", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        foreach (var option in player.takedowns) option.enabled = true;
    }
    static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + path + ".png");
    static TakedownRadialWheel MakeWheel()
    {
        canvasObject = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var go = new GameObject("TakedownBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        go.SetActive(false); var rect = (RectTransform)go.transform; rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(1, 0); rect.pivot = new Vector2(0,.5f);
        rect.anchoredPosition = new Vector2(-217, 105); rect.sizeDelta = new Vector2(150, 146);
        go.GetComponent<Image>().sprite = Sprite("Takedown/Takedown_Button");
        var icon = new GameObject("_ico", typeof(RectTransform), typeof(Image));
        var iconRect = (RectTransform)icon.transform; iconRect.SetParent(rect, false); iconRect.sizeDelta = new Vector2(69, 69); iconRect.anchoredPosition = new Vector2(0, 23);
        icon.GetComponent<Image>().sprite = Sprite("Takedown/Takedown_Silhouette"); icon.GetComponent<Image>().preserveAspect = true;
        var title = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        var titleRect = (RectTransform)title.transform; titleRect.SetParent(rect, false); titleRect.sizeDelta = new Vector2(135, 42); titleRect.anchoredPosition = new Vector2(0, -25);
        var titleText = title.GetComponent<TextMeshProUGUI>(); titleText.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Medium SDF.asset");
        titleText.text = "TAKEDOWN"; titleText.fontSize = 27; titleText.alignment = TextAlignmentOptions.Center;
        var wheel = go.AddComponent<TakedownRadialWheel>();
        Set(wheel, "player", player);
        var stone = new GameObject("StoneBtn"); stone.transform.SetParent(canvas.transform);
        var cameraButton = new GameObject("switchCameraButton"); cameraButton.transform.SetParent(canvas.transform);
        Set(wheel, "buttonsToHide", new[] { stone, cameraButton });
        Set(wheel, "skills", new[] {
            new TakedownRadialWheel.Skill { animatorId = 2, plate = Sprite("Skills/Leg_Sweep_Plate"), icon = Sprite("Skills/Leg_Sweep_Icon") },
            new TakedownRadialWheel.Skill { animatorId = 3, plate = Sprite("Skills/Shoulder_Throw_Plate"), icon = Sprite("Skills/Shoulder_Throw_Icon") },
            new TakedownRadialWheel.Skill { animatorId = 7, plate = Sprite("Skills/Shoulder_Throw_Plate"), icon = Sprite("Skills/Rear_Choke_Icon") },
            new TakedownRadialWheel.Skill { animatorId = 5, plate = Sprite("Skills/Arm_Lock_Plate"), icon = Sprite("Skills/Arm_Lock_Icon") }
        });
        Set(wheel, "selectedRim", Sprite("Selection/Selected_Rim")); Set(wheel, "selectedPointer", Sprite("Selection/Selected_Pointer"));
        Set(wheel, "fanArc", Sprite("Guides/Fan_Arc")); Set(wheel, "fanSpoke", Sprite("Guides/Fan_Arm_Lock_Spoke"));
        Set(wheel, "font", AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Medium SDF.asset"));
        go.SetActive(true); return wheel;
    }
    static PointerEventData Pointer(TakedownRadialWheel wheel, int id = -1)
    {
        var rect = (RectTransform)wheel.transform;
        return new PointerEventData(EventSystem.current) { pointerId = id, button = PointerEventData.InputButton.Left,
            position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center)) };
    }
    static IEnumerator Wait(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }
    static void CapturePreview(TakedownRadialWheel wheel)
    {
        var canvas = canvasObject.GetComponent<Canvas>();
        foreach (Transform child in canvasObject.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 5;
        var cameraObject = new GameObject("UI Preview Camera"); var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.025f, .03f, .035f);
        camera.cullingMask = 1 << 5; camera.orthographic = true;
        var target = new RenderTexture(1280, 720, 24); camera.targetTexture = target;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
        Canvas.ForceUpdateCanvases();
        typeof(TakedownRadialWheel).GetMethod("PlaceWheel", Private).Invoke(wheel, null);
        foreach (var text in canvasObject.GetComponentsInChildren<TMP_Text>()) text.ForceMeshUpdate();
        Canvas.ForceUpdateCanvases(); camera.Render();
        RenderTexture previous = RenderTexture.active; RenderTexture.active = target;
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0,0,1280,720),0,0); image.Apply();
        File.WriteAllBytes("/private/tmp/lt-ahmed-radial-preview.png", image.EncodeToPNG());
        RenderTexture.active = previous; canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
        camera.targetTexture = null; Object.DestroyImmediate(image); Object.DestroyImmediate(target); Object.DestroyImmediate(cameraObject);
        Canvas.ForceUpdateCanvases();
        Check(File.Exists("/private/tmp/lt-ahmed-radial-preview.png"), "rendered radial HUD preview saved");
    }
    static IEnumerator Tests()
    {
        yield return null; Fixture("SetupNavigation"); Setup(); yield return null; yield return null;
        var wheel = MakeWheel(); yield return null; Canvas.ForceUpdateCanvases();
        yield return ReadinessTests(wheel);
        var triggerRect = (RectTransform)wheel.transform;
        var ring = Get<Image>(wheel, "holdRing").rectTransform;
        Check(Vector3.Distance(triggerRect.TransformPoint(triggerRect.rect.center), ring.TransformPoint(ring.rect.center)) < .01f,
            "hold ring is centered on the scene's left-pivot takedown button");
        triggerRect.localEulerAngles = new Vector3(0, 0, 25);
        triggerRect.localScale = Vector3.one * .9f; triggerRect.sizeDelta = new Vector2(180, 170);
        Check(Vector3.Distance(triggerRect.TransformPoint(triggerRect.rect.center), ring.TransformPoint(ring.rect.center)) < .01f &&
            Quaternion.Angle(triggerRect.rotation, ring.rotation) < .01f && (ring.rect.size - triggerRect.rect.size - Vector2.one * 5).sqrMagnitude < .01f,
            "ring follows button resizing, scaling and rotation");
        triggerRect.localEulerAngles = Vector3.zero; triggerRect.localScale = Vector3.one; triggerRect.sizeDelta = new Vector2(150, 146);
        Check(Get<TMP_Text>(wheel, "hint").text == "", "idle hold-to-choose prompt is removed");
        var hiddenControls = Get<GameObject[]>(wheel, "buttonsToHide");
        Check(player.SelectedTakedownId == 2, "wheel selects Head Stomp initially from enabled player entries");
        var decoration = new GameObject("Transparent HUD decoration", typeof(RectTransform), typeof(Image));
        var decorationRect = (RectTransform)decoration.transform; decorationRect.SetParent(canvasObject.transform, false);
        decorationRect.anchorMin = Vector2.zero; decorationRect.anchorMax = Vector2.one; decorationRect.offsetMin = decorationRect.offsetMax = Vector2.zero;
        decoration.GetComponent<Image>().color = Color.clear; Canvas.ForceUpdateCanvases();
        Check(!(bool)typeof(PlayerScript).GetMethod("PointerIsOverUI", Private).Invoke(player, new object[] { new Vector2(50,50) }), "non-interactive HUD decoration does not block movement");
        Object.DestroyImmediate(decoration);
        var pointer = Pointer(wheel);
        Check((bool)typeof(PlayerScript).GetMethod("PointerIsOverUI", Private).Invoke(player, new object[] { pointer.position }), "closed takedown button blocks gameplay input");
        wheel.OnPointerDown(pointer);
        Check(player.IsTakedownSelectionOpen && player.GetComponent<NavMeshAgent>().isStopped, "press captures player input and suspends navigation");
        Check(!player.TryBeginRearAttack(enemy), "auto takedown cannot start while choosing");
        Check(!wheel.IsOpen, "quick press does not immediately open the wheel");
        Check(hiddenControls.All(control => control.activeSelf), "quick press keeps stone and camera buttons visible");
        yield return Wait(.4f);
        Check(wheel.IsOpen, "0.35 second hold opens wheel");
        Check(hiddenControls.All(control => !control.activeSelf), "opening wheel deactivates stone and camera buttons");
        var heldOverlay = Get<RectTransform>(wheel, "overlay");
        heldOverlay.Find("Skill Fan/Skill 5").GetComponent<Button>().onClick.Invoke();
        heldOverlay.GetComponent<Button>().onClick.Invoke();
        Check(wheel.IsOpen && player.SelectedTakedownId == 2, "a second finger cannot select or dismiss while the first owns the hold");
        wheel.OnPointerUp(pointer); yield return Wait(.3f);
        Check(wheel.IsOpen, "release on center leaves wheel open for tap selection");
        var overlay = Get<RectTransform>(wheel, "overlay");
        Check(overlay.GetComponentsInChildren<Button>().Length == 5, "four skill buttons plus outside dismissal are present");
        Check(overlay.GetComponentsInChildren<TMP_Text>().Select(t => t.text).Contains("SLEEPER\nCHOKE"), "labels identify actual enabled animation names");
        Check((bool)typeof(PlayerScript).GetMethod("PointerIsOverUI", Private).Invoke(player, new object[] { pointer.position }), "modal wheel raycast blocks world click-through");
        CapturePreview(wheel);
        Check(overlay.GetComponentsInChildren<TMP_Text>().All(t => t.font != null && t.textInfo.characterCount > 0), "skill labels have real font assets and generated glyphs");
        var neck = overlay.Find("Skill Fan/Skill 5").GetComponent<Button>(); neck.onClick.Invoke();
        Check(!wheel.IsOpen && player.SelectedTakedownId == 5 && !player.IsTakedownSelectionOpen, "tap choice commits Neck Break and releases input lock");
        Check(hiddenControls.All(control => control.activeSelf), "selecting a skill restores both buttons");
        yield return Wait(.3f);
        Check(!overlay.gameObject.activeSelf, "close animation removes overlay after fading");
        wheel.OnPointerDown(pointer); yield return Wait(.4f); yield return Wait(.25f);
        var radial = Get<RectTransform>(wheel, "wheel");
        pointer.position = RectTransformUtility.WorldToScreenPoint(null, radial.TransformPoint(new Vector3(-122.5f, 212.176f)));
        wheel.OnDrag(pointer); wheel.OnPointerUp(pointer);
        Check(player.SelectedTakedownId == 7 && !wheel.IsOpen, "hold-drag-release commits Sleeper Choke without attacking");
        Check(!player.IsAttacking, "choosing a skill does not execute it");
        pointer = Pointer(wheel); wheel.OnPointerDown(pointer);
        wheel.OnPointerUp(Pointer(wheel, 99)); Check(player.IsTakedownSelectionOpen, "another finger cannot release the owning gesture");
        wheel.Cancel(); Check(!player.IsTakedownSelectionOpen, "cancel releases gesture ownership");
        hiddenControls[0].SetActive(false);
        wheel.OnPointerDown(pointer); yield return Wait(.4f); wheel.Cancel();
        Check(!hiddenControls[0].activeSelf && hiddenControls[1].activeSelf, "cancel restores original states without enabling a previously hidden button");
        hiddenControls[0].SetActive(true);
        player.takedowns.Single(t => t.animatorId == 7).enabled = false;
        Check(!player.SelectTakedown(7), "disabled skills cannot be selected");
        wheel.OnPointerDown(pointer); yield return Wait(.4f);
        Check(!overlay.Find("Skill Fan/Skill 7").GetComponent<Button>().interactable, "disabled player entry is unavailable in wheel");
        wheel.Cancel();
        wheel.OnPointerDown(pointer); yield return Wait(.4f); Time.timeScale = 0; yield return null; yield return Wait(.3f);
        Check(!wheel.IsOpen && !player.IsTakedownSelectionOpen && !overlay.gameObject.activeSelf, "pause cancels wheel and finishes close using unscaled time");
        Check(hiddenControls.All(control => control.activeSelf), "pause restores stone and camera buttons");
        Time.timeScale = 1;
        wheel.OnPointerDown(pointer); yield return Wait(.4f); wheel.gameObject.SetActive(false);
        Check(!player.IsTakedownSelectionOpen && !overlay.gameObject.activeSelf, "HUD disable cleans up overlay and navigation lock");
        Check(hiddenControls.All(control => control.activeSelf), "HUD disable restores stone and camera buttons");
        Object.DestroyImmediate(canvasObject); Object.DestroyImmediate(eventObject); Fixture("Cleanup");
        foreach (int id in new[] { 2, 3, 5, 7 })
        {
            Setup(); yield return null; yield return null;
            player.enableClickToMove = false;
            // Start beyond both the old 60-degree half-cone and the old 1.55m reach.
            player.GetComponent<NavMeshAgent>().Warp(Quaternion.Euler(0, id % 2 == 0 ? 70 : -70, 0) * Vector3.back * 2.1f);
            player.transform.rotation = Quaternion.Euler(0, 130, 0);
            Physics.SyncTransforms();
            Check(player.SelectTakedown(id), "select enabled pair " + id);
            Check(player.TryGetSelectedTakedownTarget(out var readyTarget) && readyTarget == enemy,
                "Wide manual entry is available for selected pair " + id);
            string expected = player.GetAvailableTakedown(id).AttackerStatePath;
            if (id == 2)
            {
                var tapWheel = MakeWheel(); yield return null; Canvas.ForceUpdateCanvases();
                var tap = Pointer(tapWheel); tapWheel.OnPointerDown(tap); tapWheel.OnPointerUp(tap);
                Check(player.IsAttacking && !tapWheel.IsOpen, "quick UI tap executes selected skill without opening wheel");
                Object.DestroyImmediate(canvasObject); Object.DestroyImmediate(eventObject);
            }
            else Check(player.TryExecuteSelectedTakedown(), "tap starts selected rear takedown " + id);
            Check(player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0).IsName(expected), "actual animation matches selected skill " + id);
            Check(Vector3.Distance(player.transform.position, enemy.transform.position + enemy.transform.rotation * new Vector3(0, 0, -.7f)) < .05f &&
                Quaternion.Angle(player.transform.rotation, enemy.transform.rotation) < .01f,
                "Wide entry preserves the authored contact offset and facing for pair " + id);
            var attackerState = player.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0);
            var victimState = enemy.GetComponent<Animator>().GetCurrentAnimatorStateInfo(0);
            Check(victimState.IsName(player.GetAvailableTakedown(id).VictimStatePath) &&
                Mathf.Abs(attackerState.normalizedTime - victimState.normalizedTime) < .001f,
                "Both actors start the selected animation in sync after wide entry " + id);
            Check(!player.TryExecuteSelectedTakedown(), "repeat tap cannot restart active takedown " + id);
            yield return Fixture("UntilComplete");
            Check(enemy.isDead, "selected pair completes and kills once " + id);
            Fixture("Cleanup");
        }
        Setup(); yield return null; yield return null;
        player.SelectTakedown(7); player.takedowns.Single(t => t.animatorId == 7).victimState = "MissingVictimState";
        Check(!player.TryExecuteSelectedTakedown() && !player.IsAttacking && !enemy.IsBeingExecuted, "unsupported explicit choice does not fall back to stabbing or another pair");
        Fixture("Cleanup"); NavMesh.RemoveAllNavMeshData();
    }

    static IEnumerator ReadinessTests(TakedownRadialWheel wheel)
    {
        player.enableClickToMove = false;
        var agent = player.GetComponent<NavMeshAgent>();
        var enemyAgent = enemy.GetComponent<NavMeshAgent>();
        enemyAgent.isStopped = true;
        enemy.transform.rotation = Quaternion.identity;
        agent.Warp(new Vector3(0, 0, -1.2f)); Physics.SyncTransforms();
        yield return Wait(.2f);
        Check(player.TryGetSelectedTakedownTarget(out var target) && target == enemy && wheel.IsTakedownReady,
            "Joystick player behind a reachable enemy has a ready manual takedown");
        var rim = Get<Image>(wheel, "readyRim"); var halo = Get<Image>(wheel, "readyHalo");
        Check(rim.color.a > .5f && halo.color.a > .1f && !rim.raycastTarget && !halo.raycastTarget,
            "Eligible target lights the pulsing gold rim without blocking input");
        var rect = (RectTransform)wheel.transform;
        Check(Vector3.Distance(rect.TransformPoint(rect.rect.center), rim.rectTransform.TransformPoint(rim.rectTransform.rect.center)) < .01f,
            "Readiness glow is centred on the left-pivot button");
        var randomState = UnityEngine.Random.state;
        for (int i = 0; i < 20; i++) player.TryGetSelectedTakedownTarget(out _);
        Check(randomState.Equals(UnityEngine.Random.state) && !player.IsAttacking && !enemy.IsBeingExecuted,
            "Readiness polling neither executes an attack nor consumes animation-selection randomness");
        yield return Wait(.3f);
        Check(!player.IsAttacking && !enemy.isDead, "Walking into the rear zone alone does not auto-attack in manual mode");

        foreach (float angle in new[] { 0f, 59f, -59f, 61f, -61f, 79f, -79f, 81f, -81f, 90f, 180f })
        {
            agent.Warp(Quaternion.Euler(0, angle, 0) * Vector3.back * 1.2f); Physics.SyncTransforms();
            Check(player.TryGetSelectedTakedownTarget(out _) == (Mathf.Abs(angle) < 80f),
                "Rear cone eligibility at " + angle + " degrees from directly behind");
        }
        agent.Warp(new Vector3(0, 0, -2.4f)); Physics.SyncTransforms(); yield return Wait(.2f);
        Check(wheel.IsTakedownReady && rim.color.a > .5f, "Expanded rear reach lights the existing takedown button glow");
        agent.Warp(Quaternion.Euler(0, 75, 0) * Vector3.back * 2.2f); Physics.SyncTransforms();
        Check(player.TryGetSelectedTakedownTarget(out _), "Near the rear-cone edge, a closer manual approach remains eligible");
        agent.Warp(Quaternion.Euler(0, 75, 0) * Vector3.back * 2.4f); Physics.SyncTransforms();
        Check(!player.TryGetSelectedTakedownTarget(out _), "The same distance allowed directly behind is rejected near the side");
        agent.Warp(new Vector3(0, 0, -2.79f)); Physics.SyncTransforms();
        Check(player.TryGetSelectedTakedownTarget(out _), "Just inside assisted straight-behind range is eligible");
        agent.Warp(new Vector3(0, 0, -2.81f)); Physics.SyncTransforms();
        Check(!player.TryGetSelectedTakedownTarget(out _), "Just outside assisted range is ineligible despite being behind");
        yield return Wait(.2f);
        Check(!wheel.IsTakedownReady && rim.color.a == 0f, "Leaving range fades the readiness glow out");
        agent.Warp(new Vector3(0, 0, -1.2f)); Physics.SyncTransforms();
        enemy.transform.rotation = Quaternion.Euler(0, 180, 0);
        yield return Wait(.2f);
        Check(!wheel.IsTakedownReady && !player.TryExecuteSelectedTakedown(), "Enemy turning toward the player removes readiness and rejects the tap");
        enemy.transform.rotation = Quaternion.identity;
        Physics.SyncTransforms(); yield return Wait(.2f);
        Check(wheel.IsTakedownReady, "Turning away restores readiness");
        // The enemy can turn between the HUD frame and the actual UI tap.
        enemy.transform.rotation = Quaternion.Euler(0, 180, 0);
        var tap = Pointer(wheel); wheel.OnPointerDown(tap); wheel.OnPointerUp(tap);
        Check(!player.IsAttacking && !enemy.IsBeingExecuted, "UI tap revalidates a previously glowing target");
        enemy.transform.rotation = Quaternion.identity;
        enemy.transform.position += Vector3.up * 2f; Physics.SyncTransforms();
        Check(!player.TryGetSelectedTakedownTarget(out _), "Enemy on a different height is not eligible");
        enemyAgent.Warp(Vector3.zero); Physics.SyncTransforms();

        var option = player.GetAvailableTakedown(2);
        string victimState = option.victimState;
        option.victimState = "MissingVictimState";
        Check(!player.TryGetSelectedTakedownTarget(out _), "Unsupported victim animation cannot light the ready button");
        option.victimState = victimState;
        option.enabled = false;
        Check(!player.TryGetSelectedTakedownTarget(out _), "Disabled selected skill cannot light the ready button");
        option.enabled = true;
        player.SetCombatPaused(true);
        Check(!player.TryGetSelectedTakedownTarget(out _), "Paused combat is never ready");
        player.SetCombatPaused(false);
        player.SetTakedownSelectionOpen(true); yield return null;
        Check(!player.TryGetSelectedTakedownTarget(out _) && rim.color.a == 0f, "Selection menu hides availability glow immediately");
        player.SetTakedownSelectionOpen(false);
        enemy.enabled = false;
        Check(!player.TryGetSelectedTakedownTarget(out _), "Inactive enemy is not a target"); enemy.enabled = true;
        enemy.isDead = true;
        Check(!player.TryGetSelectedTakedownTarget(out _), "Dead enemy is not a target"); enemy.isDead = false;

        var secondObject = Object.Instantiate(enemy.gameObject);
        var second = secondObject.GetComponent<NPCController>();
        var secondAgent = second.GetComponent<NavMeshAgent>();
        secondAgent.Warp(new Vector3(0, 0, -1.6f)); second.transform.rotation = Quaternion.identity;
        Physics.SyncTransforms();
        Check(player.TryGetSelectedTakedownTarget(out target) && target == enemy,
            "A closer enemy facing the player does not hide an eligible rear target");
        secondAgent.Warp(new Vector3(0, 0, -.4f)); Physics.SyncTransforms();
        Check(player.TryGetSelectedTakedownTarget(out target) && target == second, "Manual targeting picks the closest eligible enemy");
        Object.DestroyImmediate(secondObject);

        var barrier = new GameObject("Carved takedown obstruction");
        barrier.transform.position = new Vector3(0, 0, -.5f);
        var obstacle = barrier.AddComponent<NavMeshObstacle>(); obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.size = new Vector3(3, 4, .15f); obstacle.carving = true; obstacle.carveOnlyStationary = false;
        yield return Wait(.5f);
        Check(agent.Raycast(enemy.transform.position, out _), "Obstruction fixture actually blocks the NavMesh contact ray");
        Check(!player.TryGetSelectedTakedownTarget(out _) && !wheel.IsTakedownReady,
            "Blocked contact cannot glow or offer a takedown through an obstacle");
        Object.DestroyImmediate(barrier); yield return Wait(.5f);
        agent.Warp(new Vector3(0, 0, -1.2f)); enemyAgent.Warp(Vector3.zero);
        enemy.transform.rotation = Quaternion.identity; Physics.SyncTransforms(); yield return Wait(.2f);
        Check(wheel.IsTakedownReady, "Readiness recovers when the contact path clears");
        wheel.gameObject.SetActive(false);
        Check(!wheel.IsTakedownReady && rim.color.a == 0f && halo.color.a == 0f, "HUD disable clears readiness effects");
        wheel.gameObject.SetActive(true); yield return Wait(.2f);
        // Clear the deliberate failed-tap feedback before the existing idle-hint assertion.
        Set(wheel, "feedbackUntil", 0f);
        player.enableClickToMove = true;
        yield return null;
        agent.Warp(new Vector3(0, 0, -1.56f)); Physics.SyncTransforms();
        Check(!player.TryGetSelectedTakedownTarget(out _), "Legacy click-to-move keeps its original contact range");
        agent.Warp(Quaternion.Euler(0, 65, 0) * Vector3.back * 1.2f); Physics.SyncTransforms();
        Check(!player.TryGetSelectedTakedownTarget(out _), "Legacy click-to-move keeps its original rear cone");
        agent.Warp(new Vector3(0, 0, -1.2f)); Physics.SyncTransforms();
    }
}
