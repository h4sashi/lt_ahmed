using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(GuardAlertCoordinator))]
public sealed class GuardAlertCoordinatorEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        if (!Application.isPlaying) return;
        var coordinator = (GuardAlertCoordinator)target;
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Runtime observations", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Known incidents", coordinator.KnownIncidentCount.ToString());
        EditorGUILayout.LabelField("Accepted new/changed reports", coordinator.AcceptedReportCount.ToString());
        EditorGUILayout.LabelField("Reserved responders", coordinator.ActiveResponderCount.ToString());
        EditorGUILayout.LabelField("Later patrol visits", coordinator.ActivePatrolRevisitCount.ToString());
        foreach (var guard in NPCController.allNPCs)
        {
            if (guard == null || guard.gameObject.scene != coordinator.gameObject.scene || !guard.ActiveSearchJob.HasValue) continue;
            var job = guard.ActiveSearchJob.Value;
            EditorGUILayout.ObjectField(guard, typeof(NPCController), true);
            EditorGUILayout.LabelField($"Incident {job.IncidentId}, revision {job.Revision}: {job.Kind}" +
                (job.IsPatrolRevisit ? " (later patrol visit)" : ""));
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.Vector3Field("Reserved position", job.Destination);
        }
    }
    public override bool RequiresConstantRepaint() => Application.isPlaying;
}
