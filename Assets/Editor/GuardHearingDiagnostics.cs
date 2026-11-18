using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// Explicit, read-only scene diagnosis. No runtime scene scans or console spam.
public static class GuardHearingDiagnostics
{
    [MenuItem("Tools/Stealth/Report Hearing State (Play Mode)")]
    public static void Report()
    {
        if (!Application.isPlaying)
        {
            Debug.Log("Enter Play mode, reproduce the missing sound response, then run Report Hearing State.");
            return;
        }
        var report = new StringBuilder("Guard hearing state (positions are event snapshots)\n");
        var emitters = Object.FindObjectsByType<TriggerSound>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var emitter in emitters)
        {
            var source = new SerializedObject(emitter).FindProperty("source").objectReferenceValue as AudioSource;
            report.AppendLine($"EMITTER {emitter.name} [{emitter.GetInstanceID()}]: events={emitter.EmittedSoundCount}, " +
                $"range={emitter.soundRange:F2}m, last={emitter.LastEmittedPosition}, " +
                $"audio={(source == null ? "unassigned" : source.isPlaying ? "playing" : "stopped")}");
        }
        foreach (var guard in Object.FindObjectsByType<NPCController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (guard.isDead) continue;
            var agent = guard.GetComponent<NavMeshAgent>();
            bool navigation = agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
            int colliders = 0;
            foreach (var collider in guard.GetComponentsInChildren<Collider>()) if (collider.enabled) colliders++;
            report.AppendLine($"GUARD {guard.name} [{guard.GetInstanceID()}]: state={guard.enemyState}, " +
                $"active={guard.isActiveAndEnabled}, navmesh={navigation}, hearingColliders={colliders}, " +
                $"received={guard.HearingEventsReceived}, last={guard.LastReceivedSoundPosition}, " +
                $"decision={guard.LastHearingResponse}");
            foreach (var emitter in emitters)
            {
                if (emitter.EmittedSoundCount == 0 || emitter.gameObject.scene != guard.gameObject.scene) continue;
                float distance = float.PositiveInfinity;
                foreach (var collider in guard.GetComponentsInChildren<Collider>())
                    if (collider.enabled)
                        distance = Mathf.Min(distance, Vector3.Distance(collider.ClosestPoint(emitter.LastEmittedPosition), emitter.LastEmittedPosition));
                report.AppendLine($"  To {emitter.name}'s last sound: current collider distance={distance:F2}m / " +
                    $"range={emitter.soundRange:F2}m (guards may have moved since emission)");
            }
        }
        Debug.Log(report.ToString());
    }
}
