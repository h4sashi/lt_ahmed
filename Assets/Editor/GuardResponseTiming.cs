using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// Read-only encounter tuning. The runtime never performs this scene-wide measurement.
public static class GuardResponseTiming
{
    public static float PathLength(NavMeshPath path)
    {
        float distance = 0f;
        Vector3[] corners = path.corners;
        for (int index = 1; index < corners.Length; index++)
            distance += Vector3.Distance(corners[index - 1], corners[index]);
        return distance;
    }

    public static float PickupSeconds(BodyCarry carry, out float clipLength, out float playbackSpeed)
    {
        var controller = Resources.Load<RuntimeAnimatorController>("CarryBodyPlayer");
        AnimationClip clip = controller != null ? controller.animationClips.FirstOrDefault(item =>
            item.name == "Paired_Stealth_CarryBody_Start_Att") : null;
        clipLength = clip != null ? clip.length : 0f;
        playbackSpeed = carry != null ? new SerializedObject(carry).FindProperty("pickupAnimationSpeed").floatValue : 0f;
        return playbackSpeed > 0f ? clipLength / playbackSpeed : 0f;
    }

    [MenuItem("Tools/Stealth/Measure Selected Incident Response")]
    public static void MeasureSelectedIncident()
    {
        GameObject selected = Selection.activeGameObject;
        TriggerSound emitter = selected != null ? selected.GetComponentInParent<TriggerSound>() : null;
        BodyCarry carry = Object.FindFirstObjectByType<BodyCarry>();
        if (!Application.isPlaying || emitter == null || carry == null)
        {
            Debug.Log("Enter Play mode with baked navigation available, then select the enemy's TriggerSound object. " +
                "The measurement reads the current BodyCarry pickup rate and guard settings.");
            return;
        }
        float pickup = PickupSeconds(carry, out float length, out float playback);
        if (pickup <= 0f)
        {
            Debug.LogWarning("Cannot measure pickup: the existing carry Start_Att clip or playback rate is missing.");
            return;
        }
        Vector3 incident = emitter.transform.position;
        var report = new StringBuilder();
        report.AppendLine($"Pickup: imported {length:F3}s / {playback:F2}x = {pickup:F3}s. Incident: {incident}.");
        var path = new NavMeshPath();
        int measured = 0;
        foreach (NPCController guard in Object.FindObjectsByType<NPCController>(FindObjectsSortMode.None))
        {
            if (!guard.isActiveAndEnabled || guard.isDead || guard.transform == emitter.transform)
                continue;
            Collider hearingCollider = guard.GetComponent<Collider>();
            if (hearingCollider == null || !hearingCollider.enabled ||
                (hearingCollider.ClosestPoint(incident) - incident).sqrMagnitude > emitter.soundRange * emitter.soundRange)
                continue;
            var agent = guard.GetComponent<NavMeshAgent>();
            if (agent == null || !agent.enabled || !agent.isOnNavMesh)
                continue;
            var settings = new SerializedObject(guard);
            var filter = new NavMeshQueryFilter {agentTypeID = agent.agentTypeID, areaMask = agent.areaMask};
            if (!NavMesh.SamplePosition(incident, out NavMeshHit hit,
                    settings.FindProperty("destinationSampleRadius").floatValue, filter) ||
                !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
            {
                report.AppendLine(guard.name + ": hears incident; no complete approach path.");
                continue;
            }
            float reaction = settings.FindProperty("reactionDuration").floatValue;
            float speed = Mathf.Max(.1f, settings.FindProperty("investigationSpeed").floatValue);
            float distance = PathLength(path);
            float arrival = reaction + distance / speed;
            float timeout = settings.FindProperty("investigationTravelTimeout").floatValue;
            report.AppendLine($"{guard.name}: path {distance:F2}m; {reaction:F2}s reaction + {distance / speed:F2}s travel " +
                $"= {arrival:F2}s estimated arrival; {arrival - pickup:F2}s after pickup." +
                (distance / speed > timeout ? " Travel exceeds this guard's timeout." : ""));
            measured++;
        }
        report.AppendLine($"Measured {measured} hearing-range approach(es). Playtest estimate: assumes pickup starts at the sound event. " +
            "Subtract interaction delay and account for acceleration, carrying, cover distance and drop time. " +
            "Visual discovery or witnessing the killing/carrying can pre-empt arrival and the sound delay.");
        Debug.Log(report.ToString(), emitter);
    }
}
