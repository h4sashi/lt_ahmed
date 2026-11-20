using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Uses the real execution animations, perception, coordination and HUD presenters.
public static class StealthFeedbackValidation
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Static;
    static object Fixture(string name, params object[] args) => typeof(TakedownValidation).GetMethod(name, Private).Invoke(null, args);
    static T Field<T>(string name) => (T)typeof(TakedownValidation).GetField(name, Private).GetValue(null);
    static void Set(object target, string name, object value) => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
    static void Check(bool condition, string message) => Fixture("Check", condition, message);
    static IEnumerator Wait(float seconds) { float until = Time.time + seconds; while (Time.time < until) yield return null; }
    static Canvas ActorCanvas(Transform parent, string name)
    {
        var canvas = new GameObject(name, typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        canvas.transform.SetParent(parent, false); canvas.renderMode = RenderMode.WorldSpace;
        return canvas;
    }
    public static void Run()
    {
        TakedownValidation.Run();
        typeof(TakedownValidation).GetField("routine", Private).SetValue(null, Tests());
    }
    static IEnumerator Tests()
    {
        yield return null; Fixture("ValidateSilhouetteScopes"); Fixture("SetupNavigation"); Fixture("Setup", true, false, false);
        var player = Field<PlayerScript>("player"); var guard = Field<NPCController>("enemy");
        var health = ActorCanvas(player.transform, "Player world health");
        var disabledHealth = ActorCanvas(player.transform, "Previously disabled health UI"); disabledHealth.enabled = false;
        var reactions = ActorCanvas(guard.transform, "Guard reactions");
        guard.alertIcon.transform.SetParent(reactions.transform, false);
        var label = new GameObject("Reaction text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(guard.alertIcon.transform, false); label.text = "WHO'S THERE?!";
        var unrelated = new GameObject("Mission and controls", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        yield return null; yield return null;
        Set(guard, "bodyViewDistance", 0f);
        Fixture("StartAttack");
        Check(!health.enabled && !reactions.enabled && unrelated.enabled, "Execution immediately hides actor health and reaction UI while leaving mission/controls visible");
        Check(!disabledHealth.enabled && health.gameObject.activeInHierarchy && guard.enabled, "Hiding UI preserves disabled visibility, health objects and guard logic");
        guard.alertIcon.SetActive(true);
        player.SetCombatPaused(true); Time.timeScale = 0f; yield return null; yield return null;
        Check(!health.enabled && !reactions.enabled && player.IsAttacking, "Pause keeps health and newly activated dialogue hidden throughout the execution");
        Time.timeScale = 1f; player.SetCombatPaused(false);
        var newcomer = Object.Instantiate(guard.gameObject, new Vector3(8, 0, 0), Quaternion.identity);
        var newcomerGuard = newcomer.GetComponent<NPCController>(); newcomerGuard.waypoints = new Waypoint[0];
        var newcomerCanvas = newcomer.GetComponentInChildren<Canvas>(true); newcomerCanvas.enabled = true;
        yield return null; yield return null;
        Check(!newcomerCanvas.enabled, "A guard spawned during the takedown also has its reaction UI hidden");
        Object.DestroyImmediate(newcomer);
        Time.timeScale = 8f;
        var finish = (IEnumerator)Fixture("UntilComplete"); while (finish.MoveNext()) yield return null;
        Check(guard.isDead && health.enabled && reactions.enabled && !disabledHealth.enabled, "Completed animation restores the player's health UI and prior canvas states");
        Check(!guard.alertIcon.activeSelf, "Restoring UI does not reactivate the killed guard's dialogue");
        player.GetComponent<PlayerHealth>().TakeDamage(10f);
        Check(player.GetComponent<PlayerHealth>().health == 90f, "Normal health damage resumes after completion");
        Object.DestroyImmediate(unrelated.gameObject); Fixture("Cleanup");

        Fixture("Setup", true, false, false); player = Field<PlayerScript>("player"); guard = Field<NPCController>("enemy");
        health = ActorCanvas(player.transform, "Cancellation health"); reactions = ActorCanvas(guard.transform, "Cancellation reactions");
        yield return null; yield return null; Fixture("StartAttack"); player.enabled = false;
        Check(health.enabled && reactions.enabled && !guard.isDead && !guard.IsBeingExecuted, "Cancelling the execution restores UI and releases the living victim");
        Fixture("Cleanup");
        foreach (var existing in Object.FindObjectsByType<GuardAlertCoordinator>(FindObjectsSortMode.None)) Object.DestroyImmediate(existing.gameObject);

        Fixture("Setup", true, false, false); player = Field<PlayerScript>("player"); guard = Field<NPCController>("enemy");
        reactions = ActorCanvas(guard.transform, "Discovery reactions"); guard.alertIcon.transform.SetParent(reactions.transform, false);
        label = new GameObject("Discovery text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(guard.alertIcon.transform, false); label.text = "WHO'S THERE?!";
        var hud = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fixtures/PaperTrailHud.prefab"));
        var savedScaler = hud.GetComponent<CanvasScaler>();
        Check(savedScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize && savedScaler.referenceResolution == new Vector2(1280, 720), "The saved PAPER TRAIL PROTOCOL 1 canvas has corrected scaling");
        // Simulate an older level or an open scene that has not reloaded the asset.
        savedScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        savedScaler.referenceResolution = new Vector2(800, 600);
        hud.SetActive(true);
        yield return null; yield return null; player.enabled = false;
        var coordinator = GuardAlertCoordinator.For(guard);
        var notice = hud.GetComponentInChildren<GuardAlertPresentation>(true);
        var canvas = hud.GetComponent<Canvas>(); var scaler = hud.GetComponent<CanvasScaler>();
        Check(scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize && scaler.referenceResolution == new Vector2(1280, 720) && Mathf.Approximately(scaler.matchWidthOrHeight, .5f), "Runtime initialization repairs older canvas scaling to match the main HUD");
        guard.RespondToSound(new Sound(new Vector3(0, 0, 4), 20, Sound.SoundType.Interesting));
        Check(notice.GetComponent<CanvasGroup>().alpha == 0f, "Hearing an unconfirmed noise keeps the existing body-found notice hidden");
        var corpseObject = new GameObject("Exposed corpse"); corpseObject.SetActive(false);
        var corpse = corpseObject.AddComponent<NPCController>(); corpse.enabled = false; corpse.isDead = true;
        corpse.GetComponent<NavMeshAgent>().enabled = false; corpseObject.transform.position = new Vector3(0, 0, 4);
        corpseObject.SetActive(true); NPCController.DeadBodies.Add(corpse);
        Set(guard, "bodyViewDistance", 9f); Physics.SyncTransforms();
        typeof(NPCController).GetMethod("ScanBodies", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(guard, null);
        var wait = Wait(.3f); while (wait.MoveNext()) yield return null;
        Check(guard.LastDiscoveredBody == corpse && label.text == "WHO'S THERE?!", "Visual body confirmation leaves the enemy's world-space dialogue unchanged");
        Check(notice.Heading == "BODY FOUND" && notice.GetComponent<CanvasGroup>().alpha == 1f, "Actual visual discovery activates the existing Lt. Ahmed screen HUD notice");
        Check(hud.GetComponentsInChildren<GuardAlertPresentation>(true).Length == 1 && coordinator.GetComponentsInChildren<Canvas>(true).Length == 0, "Discovery reuses one imported HUD notice without a replacement overlay");
        Check(notice.GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget), "Body-found HUD art and text leave gameplay controls usable");
        int reports = coordinator.AcceptedBodyReportCount;
        for (int i = 0; i < 5; i++) coordinator.Report(guard, new GuardIncident(corpse.GetInstanceID(), GuardEvidence.Body, corpse.transform.position));
        Check(coordinator.AcceptedBodyReportCount == reports, "Repeated observations do not replay the body-found report");
        foreach (var text in notice.GetComponentsInChildren<TextMeshProUGUI>())
        { text.ForceMeshUpdate(); Check(!text.isTextOverflowing, "Imported body-found text fits: " + text.name); }
        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
        {
            var previewObject = new GameObject("Actual HUD preview camera"); var camera = previewObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.045f, .055f, .055f);
            camera.cullingMask = 1 << hud.layer; canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1f;
            foreach (var size in new[] { new Vector2Int(640, 360), new Vector2Int(1280, 720), new Vector2Int(2340, 1080) })
            {
                var target = new RenderTexture(size.x, size.y, 24); camera.targetTexture = target;
                typeof(CanvasScaler).GetMethod("Handle", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(scaler, null);
                Canvas.ForceUpdateCanvases(); camera.Render();
                var corners = new Vector3[4]; ((RectTransform)notice.transform).GetWorldCorners(corners);
                bool fits = corners.All(c => { var v = camera.WorldToViewportPoint(c); return v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1; });
                Check(fits, "The actual scene body-found notice stays on screen at " + size.x + "x" + size.y);
                if (size.x == 640)
                {
                    var image = new Texture2D(size.x, size.y, TextureFormat.RGB24, false); RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0); image.Apply();
                    System.IO.File.WriteAllBytes("/private/tmp/lt-ahmed-paper-trail-body-found.png", image.EncodeToPNG());
                    Object.DestroyImmediate(image); RenderTexture.active = null;
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor = 1f;
                    typeof(CanvasScaler).GetMethod("Handle", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(scaler, null);
                    Canvas.ForceUpdateCanvases(); camera.Render(); ((RectTransform)notice.transform).GetWorldCorners(corners);
                    Check(corners.All(c => camera.WorldToViewportPoint(c).y < 0f), "The original fixed-pixel canvas reproduces the completely off-screen notice at 640x360");
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                }
                camera.targetTexture = null; Object.DestroyImmediate(target);
            }
            Object.DestroyImmediate(previewObject);
        }
        Object.DestroyImmediate(hud); Object.DestroyImmediate(corpseObject); Fixture("Cleanup"); Object.DestroyImmediate(coordinator.gameObject);
    }
}
