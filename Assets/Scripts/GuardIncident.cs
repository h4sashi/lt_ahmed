using UnityEngine;

// Value-only observations survive removal of the subject. No live target access is shared.
public readonly struct GuardIncident
{
    public int SubjectInstanceId { get; }
    public GuardEvidence Evidence { get; }
    public Vector3 ObservedPosition { get; }
    public float ObservedAt { get; }
    public GuardIncident(int subject, GuardEvidence evidence, Vector3 position)
    {
        SubjectInstanceId = subject;
        Evidence = evidence;
        ObservedPosition = position;
        ObservedAt = Time.time;
    }
}
