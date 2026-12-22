using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static partial class CampaignReadabilityAuthoring
{
    static readonly Stack<IEnumerator> cueStack = new Stack<IEnumerator>();
    static readonly StringBuilder cueReport = new StringBuilder();
    static readonly List<string> cueErrors = new List<string>();
    static bool cueFinished, cueOldOptionsEnabled, cueOldBackground;
    static EnterPlayModeOptions cueOldOptions;
    static double cueDeadline;
    static int cueChecks;
    static void CueCheck(bool condition, string text)
    {
        cueChecks++; cueReport.AppendLine((condition ? "PASS: " : "FAIL: ") + text);
        File.WriteAllText(Evidence + "/cue-runtime-progress.txt", cueReport.ToString());
        if (!condition) throw new Exception(text);
    }
    static void BeginCuePlaytest()
    {
        cueReport.Clear(); cueErrors.Clear(); cueChecks = 0; cueFinished = false;
        File.Delete(Evidence + "/cue-playtest.result");
        CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(), "area-cues-" + Guid.NewGuid().ToString("N")), "AreaCues");
        cueOldOptionsEnabled = EditorSettings.enterPlayModeOptionsEnabled; cueOldOptions = EditorSettings.enterPlayModeOptions;
        EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        cueStack.Clear(); cueStack.Push(CueScenario()); cueDeadline = EditorApplication.timeSinceStartup + 420;
        EditorApplication.playModeStateChanged += CuePlayChanged; EditorApplication.update += CueTick; Application.logMessageReceived += CueLog;
        EditorApplication.isPlaying = true;
    }
    static void CuePlayChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            cueOldBackground = Application.runInBackground; Application.runInBackground = true;
            var go = new GameObject("Area cue isolated validation"); Object.DontDestroyOnLoad(go); go.AddComponent<ControlLayoutValidationDriver>().run = CueStep;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.playModeStateChanged -= CuePlayChanged; EditorApplication.update -= CueTick; Application.logMessageReceived -= CueLog;
            EditorSettings.enterPlayModeOptionsEnabled = cueOldOptionsEnabled; EditorSettings.enterPlayModeOptions = cueOldOptions;
            Application.runInBackground = cueOldBackground; CampaignProgressionManager.ClearValidationProfile();
            EditorApplication.delayCall += () => EditorSceneManager.OpenScene(Scenes[2]);
        }
    }
    static void CueLog(string message, string trace, LogType type)
    {
        if (Application.isPlaying && trace.Contains("Assets/") && !trace.Contains("Assets/Editor/") && (type == LogType.Error || type == LogType.Exception)) cueErrors.Add(message + "\n" + trace);
    }
    static void CueTick() { if (cueFinished) return; if (EditorApplication.timeSinceStartup > cueDeadline) CueFinish(new Exception("Cue validation timed out")); else if (EditorApplication.isPlaying) EditorApplication.QueuePlayerLoopUpdate(); }
    static void CueStep()
    {
        if (cueFinished) return;
        try { while (cueStack.Count > 0) { var next = cueStack.Peek(); if (!next.MoveNext()) { cueStack.Pop(); continue; } if (next.Current is IEnumerator child) { cueStack.Push(child); continue; } return; } CueFinish(null); }
        catch (Exception error) { CueFinish(error); }
    }
    static void CueFinish(Exception error)
    {
        if (cueFinished) return; cueFinished = true; Time.timeScale = 1;
        if (cueErrors.Count > 0) error = new Exception(string.Join("\n", cueErrors) + "\n" + error);
        cueReport.AppendLine(error == null ? "PASS: " + cueChecks + " native three-mission cue lifecycle checks; isolated temporary saves." : "FAIL: " + error);
        File.WriteAllText(Evidence + "/cue-runtime-validation.txt", cueReport.ToString()); File.WriteAllText(Evidence + "/cue-playtest.result", error == null ? "PASS" : "FAIL");
        EditorApplication.isPlaying = false;
    }
    static IEnumerator CueWait(float seconds) { float until = Time.time + seconds; while (Time.time < until) yield return null; }
    static IEnumerator CueLoad(string scene)
    {
        EditorSceneManager.LoadSceneInPlayMode(scene, new LoadSceneParameters(LoadSceneMode.Single)); yield return null; yield return null; yield return CueWait(.4f);
    }
    static void PauseCueGuards()
    {
        foreach (var g in All<NPCController>()) { g.SetInvestigationPaused(true); g.enabled = false; var a = g.GetComponent<NavMeshAgent>(); if (a.enabled && a.isOnNavMesh) a.isStopped = true; foreach (var behaviour in g.GetComponentsInChildren<Behaviour>(true)) if (behaviour is FieldOfView || behaviour is Weapon || behaviour is TriggerSound) behaviour.enabled = false; g.GetComponent<Weapon>()?.StopShooting(); }
    }
    static IEnumerator CueInteract(MissionFlowController flow, MissionStage stage, string captureName = null)
    {
        var a = flow.player.GetComponent<NavMeshAgent>(); flow.player.SetClickToMove(false);
        for (int i = 0; i < 17; i++)
        {
            float angle = (i - 1) * Mathf.PI / 4, distance = i == 0 ? 0 : i <= 8 ? 1.4f : 2.2f;
            var p = stage.destination.position + new Vector3(Mathf.Sin(angle) * distance, 0, Mathf.Cos(angle) * distance);
            if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) continue;
            a.Warp(hit.position); Physics.SyncTransforms(); yield return CueWait(.1f);
            if (i == 0 && captureName != null)
            {
                // Native click-camera follow lerps by deltaTime; give it a real settling interval after the fixture warp.
                yield return CueWait(3f);
                yield return CueWait(.8f);
                var cue = All<MissionAreaCue>().Where(c => c.objectiveIds.Contains(stage.objectiveId) && c.Visible).OrderBy(c=>(c.anchor.position-flow.player.transform.position).sqrMagnitude).First();
                var camera = Camera.main; var screen = camera.WorldToViewportPoint(cue.overheadBeacon.position);
                var delta = cue.overheadBeacon.position-camera.transform.position;
                var hits = Physics.RaycastAll(camera.transform.position,delta.normalized,delta.magnitude,1,QueryTriggerInteraction.Ignore);
                File.WriteAllText(Evidence+"/beacon-visibility-"+stage.objectiveId+".txt","Camera "+camera.transform.position+" anchor "+cue.anchor.position+" beacon "+cue.overheadBeacon.position+" viewport "+screen+" mask "+camera.cullingMask+"\n"+string.Join("\n",hits.Select(h=>PathOf(h.transform)+" / "+h.point+" / renderer "+h.transform.GetComponent<Renderer>()+" / enabled "+(h.transform.GetComponent<Renderer>()?.enabled.ToString()??"none"))));
                WindpipeReconstruction.CaptureAccessGameplay(captureName);
                CueCheck(screen.z > 0 && screen.x > 0 && screen.x < 1 && screen.y > 0 && screen.y < 1 && !Physics.Linecast(camera.transform.position, cue.overheadBeacon.position, 1, QueryTriggerInteraction.Ignore), "Active objective beacon clears foreground cover in gameplay / " + stage.objectiveId);
            }
            if (stage.condition == MissionCondition.Reach ? flow.State(stage.objectiveId) == ObjectiveState.Satisfied : flow.TryInteract(stage.objectiveId, flow.player)) yield break;
        }
        throw new Exception("No legal native interaction position for " + stage.objectiveId);
    }
    static IEnumerator CueScenario()
    {
        foreach (string path in Scenes)
        {
            yield return CueLoad(path); var flow = All<MissionFlowController>().Single(); var manager = flow.manager; var cine = manager.missionCinematic; var cues = All<MissionAreaCue>();
            CueCheck(cues.All(c => !c.Visible), path + ": cues hidden during opening");
            cine.Skip(); cine.Skip(); yield return CueWait(.5f); PauseCueGuards();
            CueCheck(flow.CanAct && cues.Any(c => c.Visible && !c.extractionCue), path + ": available objectives glow after skip");
            CueCheck(cues.Where(c => c.extractionCue).All(c => !c.Visible), path + ": locked extraction does not glow");
            foreach (var stage in flow.stages.Where(s => s.prerequisites.Length > 0))
                CueCheck(cues.Where(c => c.objectiveIds.Contains(stage.objectiveId) && c.objectiveIds.Length == 1).All(c => !c.Visible), path + ": gated clue hidden / " + stage.objectiveId);
            var first = flow.stages.First(s => s.required && flow.State(s.objectiveId) == ObjectiveState.Active);
            yield return CueInteract(flow, first, Path.GetFileNameWithoutExtension(path).Replace(' ', '-') + "-active-clues"); yield return CueWait(.25f);
            foreach(var sequence in flow.interludes)if(sequence.IsPlaying)sequence.Skip(); yield return CueWait(.4f);
            CueCheck(flow.State(first.objectiveId) == ObjectiveState.Satisfied, path + ": real first interaction advances objective");
            CueCheck(cues.Where(c => c.objectiveIds.Contains(first.objectiveId) && c.objectiveIds.All(id => flow.State(id) != ObjectiveState.Active)).All(c => !c.Visible), path + ": completed area stops glowing");
            for (int guard = 0; guard < 8 && !flow.RequirementsSatisfied; guard++)
            {
                var next = flow.stages.FirstOrDefault(s => s.required && flow.State(s.objectiveId) == ObjectiveState.Active);
                CueCheck(next != null, path + ": required objective remains available");
                yield return CueInteract(flow, next, Path.GetFileNameWithoutExtension(path).Replace(' ', '-') + "-" + next.objectiveId); yield return CueWait(.2f);
                foreach(var sequence in flow.interludes)if(sequence.IsPlaying)sequence.Skip(); yield return CueWait(.4f);
                if (flow.closing != null && flow.closing.IsPlaying) { CueCheck(cues.All(c => !c.Visible), path + ": recovery cutscene hides all cues"); flow.closing.Skip(); yield return CueWait(.4f); }
            }
            CueCheck(flow.RequirementsSatisfied && flow.extraction.Available && cues.Single(c => c.extractionCue).Visible, path + ": extraction glows after required evidence without optional evidence");
            CueCheck(flow.stages.Where(s => !s.required).Any(s => flow.State(s.objectiveId) != ObjectiveState.Satisfied), path + ": optional evidence was not required");
            CueCheck(manager.TryFailMission("Isolated cue lifecycle test"), path + ": existing failure authority accepts fixture"); yield return CueWait(.2f);
            CueCheck(cues.All(c => !c.Visible), path + ": failure hides all cues");
            yield return CueLoad(path); flow = All<MissionFlowController>().Single(); flow.manager.missionCinematic.Skip(); yield return CueWait(.5f); PauseCueGuards();
            CueCheck(flow.stages.Where(s => s.required).All(s => flow.State(s.objectiveId) != ObjectiveState.Satisfied) && All<MissionAreaCue>().Any(c => c.Visible && !c.extractionCue) && All<MissionAreaCue>().Where(c => c.extractionCue).All(c => !c.Visible), path + ": fresh attempt resets clue and extraction cues");
        }
        CueCheck(cueErrors.Count == 0, "No game-script errors in the exercised cue lifecycle");
    }
}
