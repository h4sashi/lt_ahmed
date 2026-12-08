using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.MissionCompleteUI;
using LtAhmed.MissionSelectUI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class CampaignPresentationValidation
{
    const string Key = "CampaignPresentationValidation.Running";
    static IEnumerator routine; static double deadline; static int checks;
    static readonly StringBuilder report = new StringBuilder();
    static CampaignPresentationValidation()
    {
        EditorApplication.playModeStateChanged += state => {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false)) Start();
        };
    }
    public static void Run() { SessionState.SetBool(Key, true); EditorApplication.isPlaying = true; }
    static void Start()
    {
        routine = Tests(); deadline = EditorApplication.timeSinceStartup + 150; checks = 0; report.Clear();
        new GameObject("Validation driver").AddComponent<CampaignPresentationDriver>().tick = Step;
    }
    static void Step()
    {
        try { if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Presentation test timed out"); if (!routine.MoveNext()) Finish(null); }
        catch (Exception error) { Finish(error); }
    }
    static void Finish(Exception error)
    {
        report.AppendLine((error == null ? "PASS: " : "FAIL: ") + checks + " checks\n" + error);
        File.WriteAllText("presentation-results.txt", report.ToString());
        SessionState.SetBool(Key, false); EditorApplication.Exit(error == null ? 0 : 1);
    }
    static void Check(bool condition, string message)
    { checks++; report.AppendLine((condition ? "PASS: " : "FAIL: ") + message); if (!condition) throw new Exception(message); }
    static IEnumerable Frames(int count) { int end = Time.frameCount + count; while (Time.frameCount < end) yield return null; }
    static Rect Bounds(RectTransform rect)
    {
        var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners.Min(v => v.x), corners.Min(v => v.y), corners.Max(v => v.x), corners.Max(v => v.y));
    }
    static IEnumerator Tests()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var complete = Object.Instantiate(Resources.Load<GameObject>("LtAhmedMissionComplete")).GetComponent<MissionCompleteController>();
        complete.reducedMotion = true;
        foreach (var tick in Frames(2)) yield return tick;
        int notices = 0, retries = 0, nextRequests = 0;
        complete.onCompleted.AddListener(() => notices++); complete.onRetrySaveRequested.AddListener(() => retries++);
        complete.onNextRequested.AddListener(() => nextRequests++);
        var result = new MissionCompleteController.Result { attemptId = "view-attempt-1", missionName = "PAPER TRAIL PROTOCOL", objective = "Eliminate enemy operatives and return to exfil.", hasNextMission = true, rewardState = MissionCompleteController.RewardState.NotApplicable };
        complete.ShowSaveError(result, "RESULT NOT SAVED — Injected disk failure");
        Check(notices == 0 && complete.next.interactable && !complete.missionSelect.interactable && complete.status.text.Contains("NOT SAVED"), "Pending save offers Retry without a committed result event");
        complete.Next(); complete.Next();
        Check(retries == 1 && nextRequests == 0, "Retry save is one submission and cannot navigate Next");
        complete.ShowSaveError(result, "RESULT NOT SAVED"); Check(complete.next.interactable, "Failed retry restores save action");
        complete.ConfirmSaved(result); complete.ConfirmSaved(result);
        Check(notices == 1 && complete.missionSelect.interactable && complete.next.interactable, "Confirmed receipt unlocks navigation exactly once");
        Check(complete.eliminations.text == "—" && complete.detections.text == "—" && complete.elapsed.text == "—" && complete.coins.text == "—" && complete.xp.text == "—", "Unknown statistics and rewards remain unavailable");
        Check(!complete.thumbnail.enabled, "Missing thumbnail uses hidden-art fallback");
        complete.Next(); complete.Next(); Check(nextRequests == 1 && !complete.next.interactable, "Navigation suppresses duplicate submission");
        complete.NavigationFailed("Try again"); Check(complete.next.interactable, "Failed load restores navigation buttons");
        foreach (var resolution in new[] { new Vector2Int(1920,1080), new Vector2Int(2340,1080), new Vector2Int(1440,1080) })
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)resolution.x, (uint)resolution.y, "Campaign UI fixture");
            while (Screen.width != resolution.x || Screen.height != resolution.y) yield return null;
            foreach (var tick in Frames(4)) yield return tick; Canvas.ForceUpdateCanvases();
            foreach (var button in new[] { complete.next, complete.missionSelect, complete.mainMenu })
            {
                var bounds = Bounds((RectTransform)button.transform);
                Check(bounds.xMin >= -1 && bounds.yMin >= -1 && bounds.xMax <= Screen.width + 1 && bounds.yMax <= Screen.height + 1, button.name + " fits " + resolution);
            }
            foreach (var label in complete.GetComponentsInChildren<TMP_Text>()) { label.ForceMeshUpdate(); Check(!label.isTextOverflowing, label.name + " readable " + resolution); }
            ScreenCapture.CaptureScreenshot("completion-" + resolution.x + ".png"); foreach (var tick in Frames(2)) yield return tick;
        }
        complete.ResetOverlay(); result.attemptId = "final-view-attempt"; result.hasNextMission = false;
        complete.Show(result); Check(!complete.next.gameObject.activeSelf && EventSystem.current.currentSelectedGameObject == complete.missionSelect.gameObject, "Final mission hides Next and focuses Missions");
        complete.gameObject.SetActive(false);
        var select = Object.Instantiate(Resources.Load<GameObject>("LtAhmedMissionSelect")).GetComponent<MissionSelectController>();
        select.reducedMotion = true; select.SetOnline(true);
        select.SetMissions(new[] {
            new MissionSelectData { id="LTA_001", levelNumber=1, title="PAPER TRAIL PROTOCOL", objective="Extract", access=MissionAccess.Completed },
            new MissionSelectData { id="LTA_002", levelNumber=2, title="GENESIS OF BREATH", objective="Extract", access=MissionAccess.Available },
            new MissionSelectData { id="LTA_012", levelNumber=12, title="ALVEOLI ABYSS", objective="Extract", access=MissionAccess.Locked }
        }, "LTA_002");
        foreach (var tick in Frames(3)) yield return tick;
        var cards = select.content.GetComponentsInChildren<MissionCardView>();
        Check(select.SelectedId == "LTA_002" && cards.Length == 3 && cards[0].state.text == "COMPLETED" && cards[1].state.text == "AVAILABLE" && cards[2].state.text == "LOCKED", "Stable IDs and three real access states render correctly");
        Check(cards[2].number.text == "12" && !cards[2].deploy.gameObject.activeSelf, "Catalog ordinal is retained; locked card cannot deploy");
        int deploys = 0; select.DeployRequested += id => { if (id == "LTA_002") deploys++; };
        cards[1].deploy.onClick.Invoke(); cards[1].deploy.onClick.Invoke();
        Check(deploys == 1 && !select.back.interactable && !select.scroll.horizontal, "Carousel locks navigation during deploy");
        select.NavigationFailed("Injected load error"); Check(select.back.interactable && select.scroll.horizontal, "Carousel recovers from failed navigation");
        Time.timeScale = 0; select.reducedMotion = false; select.Select(0);
        foreach (var tick in Frames(30)) yield return tick;
        Check(Mathf.Abs(select.content.anchoredPosition.x) < 1, "Horizontal snap uses unscaled time");
        foreach (var resolution in new[] { new Vector2Int(1920,1080), new Vector2Int(2340,1080), new Vector2Int(1440,1080) })
        {
            PlayModeWindow.SetCustomRenderingResolution((uint)resolution.x, (uint)resolution.y, "Campaign cards fixture");
            while (Screen.width != resolution.x || Screen.height != resolution.y) yield return null;
            foreach (var tick in Frames(4)) yield return tick; Canvas.ForceUpdateCanvases();
            foreach (var rect in new[] { (RectTransform)select.back.transform, (RectTransform)cards[0].transform, select.balance.rectTransform })
            { var bounds = Bounds(rect); Check(bounds.xMin >= -1 && bounds.yMin >= -1 && bounds.xMax <= Screen.width+1 && bounds.yMax <= Screen.height+1, rect.name + " fits " + resolution); }
            ScreenCapture.CaptureScreenshot("missions-" + resolution.x + ".png"); foreach (var tick in Frames(2)) yield return tick;
        }
        select.ResetNavigation(); select.SetMissions(Array.Empty<MissionSelectData>());
        Check(select.SelectedId == null && select.message.text == "NO MISSIONS AVAILABLE", "Empty catalog is safe");
        Time.timeScale = 1;
    }
}
