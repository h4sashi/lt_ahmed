using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GuardEscalation { LocalInvestigation, NearbyResponse, WiderSearch }
public enum GuardSearchJobKind { InspectIncident, InspectPoint, WatchExit, RevisitSoundOrigin, RevisitBody }
public enum GuardPostSearchBehaviour { NormalPatrol, HeightenedPatrol }

public readonly struct GuardSearchJob
{
    public int IncidentId { get; }
    public int Revision { get; }
    public GuardSearchJobKind Kind { get; }
    public Vector3 Destination { get; }
    public Vector3 FacingDirection { get; }
    public bool IsPatrolRevisit { get; }
    public GuardSearchJob(int id, int revision, GuardSearchJobKind kind, Vector3 destination, Vector3 facing = default, bool patrolRevisit = false)
    { IncidentId = id; Revision = revision; Kind = kind; Destination = destination; FacingDirection = facing; IsPatrolRevisit = patrolRevisit; }
}

// Scene-local knowledge and reservations. Only NPCController commands its NavMeshAgent.
[DefaultExecutionOrder(-100), DisallowMultipleComponent]
public sealed class GuardAlertCoordinator : MonoBehaviour
{
    [SerializeField] GuardEscalation escalation = GuardEscalation.WiderSearch;
    [SerializeField, Min(0f)] float widerSearchRadius = 60f;
    [Tooltip("Total concurrent responders across every incident in this scene.")]
    [SerializeField, Range(1, 12)] int maxResponders = 4;
    [SerializeField, Range(1, 12)] int maxRespondersPerIncident = 3;
    [SerializeField, Min(.1f)] float searchDuration = 30f;
    [Tooltip("Time between the lead body inspector's circulation legs. Exit watchers keep their posts.")]
    [SerializeField, Min(1f)] float bodyRevisitInterval = 8f;
    [Header("Later patrol visits")]
    [SerializeField] bool allowPatrolBodyRevisits = true;
    [Tooltip("Delay after a confirmed search or completed visit before an original responder may check again.")]
    [SerializeField, Min(1f)] float patrolBodyRevisitInterval = 20f;
    [SerializeField, Min(.1f)] float patrolBodyRevisitInspectionDuration = 3f;
    [SerializeField] GuardPostSearchBehaviour postSearchBehaviour = GuardPostSearchBehaviour.HeightenedPatrol;
    [SerializeField, Min(0f)] float heightenedPatrolDuration = 30f;
    [SerializeField, Min(.5f)] float assignmentRadius = 8f;
    [SerializeField, Min(.5f)] float responderSpacing = 2f;
    [SerializeField, Min(.1f)] float observationDisplacement = 2f;
    [Tooltip("How long an incident may wait for a free responder. Knowledge survives queue expiry.")]
    [SerializeField, Min(.1f)] float pendingIncidentDuration = 30f;
    [SerializeField] Transform[] inspectionPoints = new Transform[0];
    [SerializeField] Transform[] watchedExits = new Transform[0];
    [Tooltip("Maximum complete-path queries per coordinator tick/report, regardless of guard count.")]
    [SerializeField, Range(4, 128)] int pathQueryBudget = 32;
    const float TickInterval = .5f;
    static readonly Dictionary<int, GuardAlertCoordinator> scenes = new Dictionary<int, GuardAlertCoordinator>();
    sealed class Incident
    {
        public int Id, Subject, Facts, Revision = 1, CompletedSlots, CandidateCursor;
        public Vector3 Position, ReportOrigin, SearchOrigin;
        public float Remaining, PendingRemaining, Radius, NextRecruit;
        public bool Active = true, Hostile, Started;
        public bool RevisitInProgress, RevisitSoundNext;
        public bool CirculationStarted;
        public float RevisitCooldown;
        public int LastRevisitor;
        public NPCController Witness;
        public readonly List<NPCController> Participants = new List<NPCController>();
        public readonly HashSet<int> FailedGuards = new HashSet<int>();
    }
    sealed class Reservation
    {
        public NPCController Guard;
        public Incident Incident;
        public GuardSearchJob Job;
        public float Clearance;
        public bool Circulates, ReturnToOriginNext;
        public float NextCirculation;
        public float RevisitInspectionRemaining;
    }
    readonly Dictionary<int, Incident> incidents = new Dictionary<int, Incident>();
    readonly List<Incident> incidentOrder = new List<Incident>();
    readonly List<Reservation> jobs = new List<Reservation>();
    readonly List<NPCController> candidates = new List<NPCController>();
    readonly Dictionary<int, Vector3> heardBodyOrigins = new Dictionary<int, Vector3>();
    float tickRemaining;
    bool paused;
    int nextIncidentId, queries;
    public int KnownIncidentCount => incidents.Count;
    public int ActiveResponderCount => jobs.Count;
    public int AcceptedReportCount { get; private set; }
    public GuardEscalation Escalation => escalation;
    // For scenes whose guards can lose and regain their radio. Searches already running keep their guards.
    public void SetEscalation(GuardEscalation value) => escalation = value;
    public int ActivePatrolRevisitCount
    {
        get { int count = 0; foreach (var job in jobs) if (job.Job.IsPatrolRevisit) count++; return count; }
    }
    public int AcceptedBodyReportCount { get; private set; }
    public float BodyHeightenedRemaining { get; private set; }
    public float LastBodyReportAt { get; private set; }
    public bool IsPaused => paused;

    public static bool TryForScene(Scene scene, out GuardAlertCoordinator coordinator) =>
        scenes.TryGetValue(scene.handle, out coordinator) && coordinator != null;

    // Called only by an actual hearer. Hearing alone never confirms or recruits.
    internal void RememberBodySound(int subject, Vector3 position)
    {
        if (subject == 0 || heardBodyOrigins.ContainsKey(subject)) return;
        heardBodyOrigins.Add(subject, position);
        if (incidents.TryGetValue(subject, out var incident)) incident.SearchOrigin = position;
    }

    public bool TryGetBodySearchStatus(out float remaining, out bool queued)
    {
        remaining = 0f; queued = false;
        bool active = false;
        foreach (var incident in incidentOrder)
        {
            if (!incident.Active || (incident.Facts & (1 << (int)GuardEvidence.Body)) == 0 ||
                incident.Remaining <= 0f || incident.PendingRemaining <= 0f) continue;
            active = true;
            if (incident.Started) remaining = Mathf.Max(remaining, incident.Remaining);
            else queued = true;
        }
        return active;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => scenes.Clear();

    public static GuardAlertCoordinator For(NPCController guard)
    {
        if (guard == null || !guard.gameObject.scene.IsValid() || !Application.isPlaying) return null;
        int handle = guard.gameObject.scene.handle;
        if (scenes.TryGetValue(handle, out var existing) && existing != null) return existing;
        var root = new GameObject("Guard Alert Coordinator (runtime)");
        SceneManager.MoveGameObjectToScene(root, guard.gameObject.scene);
        return root.AddComponent<GuardAlertCoordinator>();
    }

    void Awake()
    {
        int handle = gameObject.scene.handle;
        if (scenes.TryGetValue(handle, out var existing) && existing != null && existing != this)
        {
            Debug.LogWarning("Only one GuardAlertCoordinator is supported per scene; disabling duplicate.", this);
            enabled = false;
            return;
        }
        scenes[handle] = this;
    }

    public void SetPaused(bool value) => paused = value;
    public static void SetScenePaused(Scene scene, bool value)
    {
        if (scenes.TryGetValue(scene.handle, out var coordinator) && coordinator != null)
            coordinator.SetPaused(value);
    }

    public bool Report(NPCController witness, GuardIncident report)
    {
        if (!isActiveAndEnabled || paused || witness == null || witness.isDead || witness.IsBeingExecuted ||
            !witness.isActiveAndEnabled || witness.gameObject.scene != gameObject.scene) return false;
        bool hostile = report.Evidence != GuardEvidence.Body;
        int fact = 1 << (int)report.Evidence;
        if (!incidents.TryGetValue(report.SubjectInstanceId, out Incident incident))
        {
            incident = new Incident { Id = ++nextIncidentId, Subject = report.SubjectInstanceId,
                Facts = fact, Position = report.ObservedPosition, ReportOrigin = witness.transform.position,
                Remaining = Mathf.Max(.1f, searchDuration), PendingRemaining = pendingIncidentDuration, Hostile = hostile, Witness = witness };
            incidents.Add(report.SubjectInstanceId, incident);
            incidentOrder.Add(incident);
            incident.SearchOrigin = heardBodyOrigins.TryGetValue(report.SubjectInstanceId, out var origin) ? origin : report.ObservedPosition;
            AcceptedReportCount++;
        }
        else
        {
            bool newFact = (incident.Facts & fact) == 0;
            bool relocated = (incident.Position - report.ObservedPosition).sqrMagnitude >= observationDisplacement * observationDisplacement;
            if (!newFact && !relocated) return true;
            incident.Facts |= fact;
            incident.Position = report.ObservedPosition;
            incident.ReportOrigin = witness.transform.position;
            incident.Revision++;
            incident.Hostile |= hostile;
            incident.Witness = witness;
            incident.FailedGuards.Clear();
            // Current jobs keep their observed snapshots; a new episode may follow completion.
            if (!incident.Active || incident.Remaining <= 0f || incident.PendingRemaining <= 0f)
            {
                incident.Active = true; incident.Started = false; incident.CompletedSlots = 0;
                incident.CirculationStarted = false;
                incident.Remaining = Mathf.Max(.1f, searchDuration); incident.PendingRemaining = pendingIncidentDuration;
            }
            AcceptedReportCount++;
        }
        if (report.Evidence == GuardEvidence.Body)
        {
            AcceptedBodyReportCount++;
            LastBodyReportAt = Time.time;
        }
        incident.Radius = escalation == GuardEscalation.WiderSearch ? widerSearchRadius : witness.NearbyResponseRadius;
        if (hostile && witness.NearbyResponseRadius <= 0f) incident.Radius = 0f;
        queries = 0;
        // Fresh confirmed incidents outrank routine patrol detours, while active searches keep their jobs.
        for (int i = jobs.Count - 1; i >= 0; i--)
            if (jobs[i].Job.IsPatrolRevisit && (jobs[i].Guard == witness || jobs.Count >= maxResponders))
            {
                var released = RemoveJob(i);
                if (released.Guard != null) released.Guard.EndSearchJob(this, GuardPostSearchBehaviour.NormalPatrol, 0f, false);
            }
        Recruit(incident);
        return true;
    }

    void Update()
    {
        if (paused) return;
        BodyHeightenedRemaining = Mathf.Max(0f, BodyHeightenedRemaining - Time.deltaTime);
        for (int i = 0; i < incidentOrder.Count; i++)
            if (incidentOrder[i].Active)
            {
                if (incidentOrder[i].Started) incidentOrder[i].Remaining -= Time.deltaTime;
                else incidentOrder[i].PendingRemaining -= Time.deltaTime;
            }
            else if (!incidentOrder[i].RevisitInProgress)
                incidentOrder[i].RevisitCooldown = Mathf.Max(0f, incidentOrder[i].RevisitCooldown - Time.deltaTime);
        foreach (var job in jobs)
            if (job.Job.IsPatrolRevisit && job.Guard != null && !job.Guard.InvestigationPaused &&
                job.Guard.enemyState == EnemyState.Inspecting)
                job.RevisitInspectionRemaining -= Time.deltaTime;
        tickRemaining -= Time.deltaTime;
        if (tickRemaining > 0f) return;
        tickRemaining = TickInterval;
        queries = 0;
        for (int i = jobs.Count - 1; i >= 0; i--)
        {
            if (i >= jobs.Count) continue; // Completion subscribers may release another responder.
            var reservation = jobs[i];
            var guard = reservation.Guard;
            if (guard != null && guard.InvestigationPaused) continue;
            if (guard == null || guard.isDead || guard.IsBeingExecuted || !guard.isActiveAndEnabled ||
                !guard.IsCoordinatedResponder)
            { RemoveJob(i); continue; }
            if (!guard.SearchNavigationAvailable)
            {
                if (!reservation.Job.IsPatrolRevisit) reservation.Incident.FailedGuards.Add(guard.GetInstanceID());
                RemoveJob(i);
                guard.EndSearchJob(this, GuardPostSearchBehaviour.NormalPatrol, 0f, false);
                continue;
            }
            if (reservation.Job.IsPatrolRevisit)
            {
                if (!allowPatrolBodyRevisits || reservation.RevisitInspectionRemaining <= 0f)
                {
                    RemoveJob(i);
                    guard.EndSearchJob(this, GuardPostSearchBehaviour.NormalPatrol, 0f, false);
                }
                continue;
            }
            if (reservation.Incident.Remaining <= 0f)
            {
                RemoveJob(i);
                if ((reservation.Incident.Facts & (1 << (int)GuardEvidence.Body)) != 0 &&
                    postSearchBehaviour == GuardPostSearchBehaviour.HeightenedPatrol)
                    BodyHeightenedRemaining = Mathf.Max(BodyHeightenedRemaining, heightenedPatrolDuration);
                guard.EndSearchJob(this, postSearchBehaviour, heightenedPatrolDuration, true);
            }
        }
        int incidentCount = incidentOrder.Count;
        for (int index = 0; index < incidentCount; index++)
        {
            var incident = incidentOrder[index];
            if (!incident.Active) continue;
            if (incident.Remaining <= 0f || incident.PendingRemaining <= 0f) { FinishEpisode(incident); continue; }
            if (queries >= pathQueryBudget) continue; // Still expire later incidents; preserve their pending retry.
            if (Time.time < incident.NextRecruit) continue;
            incident.NextRecruit = Time.time + 2f;
            Recruit(incident);
        }
        // Active incident recruitment runs first. At most one routine visit runs scene-wide.
        if (!allowPatrolBodyRevisits || jobs.Count >= maxResponders || ActivePatrolRevisitCount > 0) return;
        for (int index = 0; index < incidentCount && queries < pathQueryBudget; index++)
        {
            var incident = incidentOrder[index];
            if (incident.Active || incident.RevisitInProgress || incident.RevisitCooldown > 0f ||
                (incident.Facts & (1 << (int)GuardEvidence.Body)) == 0) continue;
            if (TryStartPatrolRevisit(incident)) break;
        }
    }

    void Recruit(Incident incident)
    {
        int count = incident.CompletedSlots;
        foreach (var job in jobs) if (job.Incident == incident) count++;
        int limit = escalation == GuardEscalation.LocalInvestigation ? 1 : Mathf.Max(1, maxRespondersPerIncident);
        if (count >= limit || jobs.Count >= maxResponders) return;
        candidates.Clear();
        foreach (var guard in NPCController.allNPCs)
        {
            if (guard == null || guard.gameObject.scene != gameObject.scene || !guard.CanAcceptSearchJob ||
                incident.FailedGuards.Contains(guard.GetInstanceID())) continue;
            bool witness = guard == incident.Witness;
            if (escalation == GuardEscalation.LocalInvestigation && !witness) continue;
            if (!witness && (incident.Radius <= 0f ||
                (guard.transform.position - incident.ReportOrigin).sqrMagnitude > incident.Radius * incident.Radius)) continue;
            candidates.Add(guard);
        }
        candidates.Sort((a,b) => {
            if (a == incident.Witness) return b == a ? 0 : -1;
            if (b == incident.Witness) return 1;
            return (a.transform.position - incident.Position).sqrMagnitude.CompareTo((b.transform.position - incident.Position).sqrMagnitude);
        });
        int start = candidates.Count == 0 ? 0 : incident.CandidateCursor % candidates.Count;
        for (int step = 0; step < candidates.Count; step++)
        {
            if (count >= limit || jobs.Count >= maxResponders || queries >= pathQueryBudget) break;
            int index = (start + step) % candidates.Count;
            var guard = candidates[index];
            // An unreachable nearest set must not consume every future bounded retry.
            incident.CandidateCursor = (index + 1) % candidates.Count;
            if (!TryChooseJob(guard, incident, out var job)) continue;
            jobs.Add(new Reservation { Guard = guard, Incident = incident, Job = job, Clearance = guard.SearchClearance,
                Circulates = job.Kind == GuardSearchJobKind.InspectIncident && !incident.Hostile,
                ReturnToOriginNext = (job.Destination - incident.SearchOrigin).sqrMagnitude > 1f,
                NextCirculation = Time.time + Mathf.Max(1f, bodyRevisitInterval) });
            incident.Started = true;
            if (!incident.Participants.Contains(guard)) incident.Participants.Add(guard);
            count++;
            guard.AcceptSearchJob(this, job, incident.Position, incident.Hostile);
        }
    }

    bool TryChooseJob(NPCController guard, Incident incident, out GuardSearchJob job)
    {
        if (TryJob(guard, incident, incident.Position, GuardSearchJobKind.InspectIncident, out job)) return true;
        if (TryPoints(guard, incident, watchedExits, GuardSearchJobKind.WatchExit, out job) ||
            TryPoints(guard, incident, inspectionPoints, GuardSearchJobKind.InspectPoint, out job) ||
            TryPoints(guard, incident, guard.SearchInspectionPoints, GuardSearchJobKind.InspectPoint, out job)) return true;
        // Bounded local lookouts provide separation in levels with no authored markers.
        for (int i = 0; i < 8 && queries < pathQueryBudget; i++)
        {
            float angle = i * Mathf.PI / 4;
            float radius = Mathf.Min(assignmentRadius, Mathf.Max(responderSpacing * 1.5f, 3f));
            var point = incident.Position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            if (TryJob(guard, incident, point, GuardSearchJobKind.InspectPoint, out job)) return true;
        }
        job = default;
        return false;
    }

    bool TryPoints(NPCController guard, Incident incident, Transform[] points, GuardSearchJobKind kind, out GuardSearchJob job)
    {
        if (points != null)
            foreach (var point in points)
            {
                if (queries >= pathQueryBudget) break;
                if (point != null && point.gameObject.activeInHierarchy &&
                    (point.position - incident.Position).sqrMagnitude <= assignmentRadius * assignmentRadius &&
                    TryJob(guard, incident, point.position, kind, out job))
                {
                    if (kind == GuardSearchJobKind.WatchExit)
                        job = new GuardSearchJob(job.IncidentId, job.Revision, kind, job.Destination, point.forward);
                    return true;
                }
            }
        job = default;
        return false;
    }

    bool TryJob(NPCController guard, Incident incident, Vector3 point, GuardSearchJobKind kind, out GuardSearchJob job)
    {
        job = default;
        if (queries >= pathQueryBudget || !Separated(point, guard.SearchClearance, guard)) return false;
        queries++;
        if (!guard.TrySampleSearchDestination(point, out Vector3 destination) ||
            (destination - point).sqrMagnitude > 4f || !Separated(destination, guard.SearchClearance, guard)) return false;
        job = new GuardSearchJob(incident.Id, incident.Revision, kind, destination);
        return true;
    }

    bool Separated(Vector3 position, float clearance, NPCController excluded = null)
    {
        foreach (var reservation in jobs)
        {
            if (reservation.Guard == excluded) continue;
            float distance = Mathf.Max(responderSpacing, clearance + reservation.Clearance + .2f);
            if ((position - reservation.Job.Destination).sqrMagnitude < distance * distance) return false;
        }
        return true;
    }

    internal void Release(NPCController guard, bool failed, bool completed = false)
    {
        for (int i = jobs.Count - 1; i >= 0; i--)
            if (jobs[i].Guard == guard)
            {
                if (!jobs[i].Job.IsPatrolRevisit)
                {
                    if (failed) jobs[i].Incident.FailedGuards.Add(guard.GetInstanceID());
                    if (completed) jobs[i].Incident.CompletedSlots++;
                }
                RemoveJob(i);
            }
    }

    Reservation RemoveJob(int index)
    {
        var reservation = jobs[index];
        jobs.RemoveAt(index);
        if (reservation.Job.IsPatrolRevisit)
        {
            reservation.Incident.RevisitInProgress = false;
            reservation.Incident.RevisitCooldown = Mathf.Max(1f, patrolBodyRevisitInterval);
        }
        return reservation;
    }

    void FinishEpisode(Incident incident)
    {
        incident.Active = false;
        incident.RevisitCooldown = Mathf.Max(1f, patrolBodyRevisitInterval);
    }

    bool TryStartPatrolRevisit(Incident incident)
    {
        incident.RevisitCooldown = Mathf.Min(5f, Mathf.Max(1f, patrolBodyRevisitInterval));
        candidates.Clear();
        foreach (var guard in incident.Participants)
            if (guard != null && guard.gameObject.scene == gameObject.scene && guard.CanAcceptPatrolRevisit)
                candidates.Add(guard);
        Vector3 target = incident.RevisitSoundNext ? incident.SearchOrigin : incident.Position;
        candidates.Sort((a,b) => {
            bool aLast = a.GetInstanceID() == incident.LastRevisitor, bLast = b.GetInstanceID() == incident.LastRevisitor;
            if (aLast != bLast) return aLast ? 1 : -1;
            return (a.transform.position - target).sqrMagnitude.CompareTo((b.transform.position - target).sqrMagnitude);
        });
        foreach (var guard in candidates)
        {
            var kind = incident.RevisitSoundNext ? GuardSearchJobKind.RevisitSoundOrigin : GuardSearchJobKind.RevisitBody;
            if (!TryJob(guard, incident, target, kind, out var sampled)) continue;
            var job = new GuardSearchJob(sampled.IncidentId, sampled.Revision, kind, sampled.Destination, patrolRevisit: true);
            jobs.Add(new Reservation { Guard = guard, Incident = incident, Job = job, Clearance = guard.SearchClearance,
                RevisitInspectionRemaining = Mathf.Max(.1f, patrolBodyRevisitInspectionDuration) });
            incident.RevisitInProgress = true;
            incident.LastRevisitor = guard.GetInstanceID();
            incident.RevisitSoundNext = !incident.RevisitSoundNext;
            guard.AcceptSearchJob(this, job, target, false);
            return true;
        }
        return false;
    }

    internal void CompleteLocalSearch(NPCController guard)
    {
        foreach (var reservation in jobs)
            if (reservation.Guard == guard)
            {
                FinishEpisode(reservation.Incident);
                if ((reservation.Incident.Facts & (1 << (int)GuardEvidence.Body)) != 0 &&
                    postSearchBehaviour == GuardPostSearchBehaviour.HeightenedPatrol)
                    BodyHeightenedRemaining = Mathf.Max(BodyHeightenedRemaining, heightenedPatrolDuration);
                break;
            }
        Release(guard, false, true);
        guard.EndSearchJob(this, postSearchBehaviour, heightenedPatrolDuration, true);
    }

    internal void RefreshInspection(NPCController guard)
    {
        for (int i = 0; i < jobs.Count; i++)
        {
            var current = jobs[i];
            if (current.Guard != guard || current.Job.IsPatrolRevisit || current.Incident.Remaining <= 0f) continue;
            queries = 0;
            GuardSearchJob job;
            bool updated = (current.Circulates || current.Job.Kind == GuardSearchJobKind.InspectIncident) &&
                current.Job.Revision != current.Incident.Revision;
            if (updated)
            {
                if (!TryJob(guard, current.Incident, current.Incident.Position, GuardSearchJobKind.InspectIncident, out job)) return;
            }
            else
            {
                if (!current.Circulates || current.Incident.Hostile || escalation == GuardEscalation.LocalInvestigation) return;
                // Start the cadence after the lead has actually reached and inspected its first stop.
                // A slow approach must not consume most of the finite search before circulation begins.
                if (!current.Incident.CirculationStarted)
                {
                    current.Incident.CirculationStarted = true;
                    current.NextCirculation = Time.time + Mathf.Max(1f, bodyRevisitInterval);
                    return;
                }
                bool justCheckedSoundOrigin = current.Job.Kind == GuardSearchJobKind.RevisitSoundOrigin;
                // After checking the heard position, make the short local circuit immediately.
                // Then wait one interval before the next return to that position.
                if (!justCheckedSoundOrigin && Time.time < current.NextCirculation) return;
                current.NextCirculation = Time.time + Mathf.Max(1f, bodyRevisitInterval);
                if (current.ReturnToOriginNext)
                {
                    if (!TryJob(guard, current.Incident, current.Incident.SearchOrigin, GuardSearchJobKind.RevisitSoundOrigin, out job)) return;
                }
                else if (!TryCirculationPoint(guard, current.Incident, out job)) return;
                current.ReturnToOriginNext = !current.ReturnToOriginNext;
            }
            current.Job = job;
            guard.AcceptSearchJob(this, job, current.Incident.Position, current.Incident.Hostile);
            return;
        }
    }

    bool TryCirculationPoint(NPCController guard, Incident incident, out GuardSearchJob job)
    {
        // Move away before returning when the body was found at the sound origin.
        for (int i = 0; i < 8 && queries < pathQueryBudget; i++)
        {
            float angle = i * Mathf.PI / 4;
            float radius = Mathf.Min(assignmentRadius, Mathf.Max(3f, responderSpacing * 1.5f));
            Vector3 point = incident.SearchOrigin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            if ((point - guard.transform.position).sqrMagnitude > 2f &&
                TryJob(guard, incident, point, GuardSearchJobKind.InspectPoint, out job)) return true;
        }
        job = default; return false;
    }

    void OnDisable()
    {
        // Detach before callbacks so returning to patrol cannot mutate this iteration.
        var released = jobs.ToArray();
        jobs.Clear();
        foreach (var job in released)
        {
            if (job.Job.IsPatrolRevisit)
            {
                job.Incident.RevisitInProgress = false;
                job.Incident.RevisitCooldown = Mathf.Max(1f, patrolBodyRevisitInterval);
            }
            if (job.Guard != null) job.Guard.EndSearchJob(this, GuardPostSearchBehaviour.NormalPatrol, 0f, false, true);
        }
    }

    void OnDestroy()
    {
        int handle = gameObject.scene.handle;
        if (scenes.TryGetValue(handle, out var current) && current == this) scenes.Remove(handle);
    }
}
