using System;
using System.Collections;
using System.Linq;
using LtAhmed.Progression;
using UnityEngine;

// Controlled callback injection for native presentation regression tests.
// These helpers do not constitute enemy/objective gameplay playthroughs.
public static class CampaignProgressionTestSupport
{
    public static void UnlockThrough(string scene)
    {
        var service = CampaignProgressionManager.Current;
        foreach (var mission in service.PlayableMissions)
        {
            if (mission.SceneName == scene) return;
            if (!service.CanLaunch(mission.missionId)) throw new Exception("Unable to seed test prerequisite: " + mission.missionId);
            var attempt = service.BeginAttempt(mission.missionId);
            if (service.TryCommitSuccess(attempt, new MissionResult { attemptId = attempt.AttemptId, missionId = attempt.MissionId, objective = "Test fixture prerequisite" }) != CommitResult.Committed)
                throw new Exception("Unable to save test prerequisite.");
        }
    }
    public static IEnumerable Complete(GameManager manager)
    {
        // Start each authored stage before injecting its completion, as real gameplay does.
        foreach (var objective in manager.requiredObjectives)
            for (var tr = objective.transform; tr != null; tr = tr.parent) tr.gameObject.SetActive(true);
        for (int i = 0; i < 2; i++) yield return null;
        foreach (var objective in manager.requiredObjectives) objective.TaskComplete();
        for (int i = 0; i < 3; i++) yield return null;
        // A spawn already inside the now-enabled exfil can complete via physics first.
        if (manager.MissionSucceeded) yield break;
        if (manager.MissionFailed) throw new Exception("Mission failed during test objective injection.");
        var office = UnityEngine.Object.FindObjectsByType<OfficeMissionFlow>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(o => o.gameObject.scene == manager.gameObject.scene);
        if (office != null)
        {
            foreach (var guard in office.guards) if (guard != null) guard.isDead = true;
            office.EnableExtraction();
            office.player.transform.position = office.extractionPoint.position;
            office.CompleteExtraction();
        }
        else
        {
            var arrow = UnityEngine.Object.FindObjectsByType<ArrowTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(a =>
                a.gameObject.scene == manager.gameObject.scene && Enumerable.Range(0, a.onTrigger.GetPersistentEventCount()).Any(i =>
                    a.onTrigger.GetPersistentTarget(i) == manager && a.onTrigger.GetPersistentMethodName(i) == "MissionComplete"));
            // Test only: skip the intro to exercise the saved terminal callback binding.
            for (var tr = arrow.transform; tr != null; tr = tr.parent) tr.gameObject.SetActive(true);
            if (!manager.AuthorizeCompletionTrigger(arrow)) throw new Exception("Authored terminal gate refused completion in " + manager.gameObject.scene.name +
                "; ended=" + manager.MissionEnded + "; objectives=" + string.Join(",", manager.requiredObjectives.Select(o => o.name + ":" + o.IsCompleted)) +
                "; arrowActive=" + arrow.isActiveAndEnabled + "; canProgress=" + GameManager.CanProgressInScene(manager.gameObject.scene));
            arrow.onTrigger.Invoke();
        }
        if (!manager.MissionSucceeded) throw new Exception("Authored callback did not complete mission.");
    }
}
