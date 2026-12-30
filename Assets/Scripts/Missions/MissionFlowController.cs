using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

namespace LtAhmed.Missions
{
    public enum MissionCondition { Reach, Interact, TargetEliminated, GroupEliminated }
    public enum ObjectiveState { Inactive, Active, Satisfied, Failed, Superseded }
    [Serializable] public sealed class MissionStage
    {
        public string objectiveId;
        public bool required = true;
        public MissionCondition condition;
        public MissionObjective presentation;
        public string[] prerequisites = Array.Empty<string>();
        public Transform destination;
        [Tooltip("Optional equivalent interaction positions. Empty preserves the single authored destination.")]
        public Transform[] alternativeDestinations = Array.Empty<Transform>();
        [Min(.1f)] public float radius = 2.5f;
        public NPCController[] actors = Array.Empty<NPCController>();
        public GameObject marker;
        public string actionLabel = "RECOVER";
        [Tooltip("Seconds the action button must be held. Zero: one press, as in every earlier mission."), Min(0)] public float holdSeconds;
        public TriggerEvent[] interactionCallbacks = Array.Empty<TriggerEvent>();
    }

    // One scene-local objective adapter; GameManager remains the only terminal/persistence owner.
    [DefaultExecutionOrder(-100)]
    public sealed class MissionFlowController : MonoBehaviour
    {
        public GameManager manager;
        public PlayerScript player;
        public MissionStage[] stages = Array.Empty<MissionStage>();
        public MissionObjective extractionBriefing;
        public MissionExtractionGate extraction;
        public MissionClosingSequence closing;
        public MissionClosingSequence[] interludes = Array.Empty<MissionClosingSequence>();
        public MissionComplication[] complications = Array.Empty<MissionComplication>();
        [Tooltip("The map shows no objective, no way out and no route. For a mission in which the player has to find the way.")]
        public bool unmarked;
        readonly Dictionary<string, ObjectiveState> state = new Dictionary<string, ObjectiveState>();
        readonly HashSet<NPCController> subscribed = new HashSet<NPCController>();
        readonly HashSet<TriggerEvent> deliveredInteractions = new HashSet<TriggerEvent>();
        public event Action Changed;
        // Set by MissionCheckpoint before the mission starts: finished stages come back without repeating their events.
        internal IReadOnlyDictionary<string, ObjectiveState> resumeFrom;
        public bool Initialized { get; private set; }
        public bool ExtractionReached { get; private set; }
        public string Error { get; private set; }
        string attemptId;
        bool authorizingPresentation;
        float nextCheck;
        public ObjectiveState State(string id) => state.TryGetValue(id ?? "", out var value) ? value : ObjectiveState.Inactive;
        public bool RequirementsSatisfied => Initialized && stages.Where(s => s.required).All(s =>
            State(s.objectiveId) == ObjectiveState.Satisfied || State(s.objectiveId) == ObjectiveState.Superseded);
        public bool CanAct => isActiveAndEnabled && Initialized && manager != null && manager.Session != null &&
            manager.Session.AttemptId == attemptId && !manager.MissionEnded && !manager.CinematicBlocksGameplay && player != null && player.gameObject.scene == gameObject.scene &&
            player.CanAcceptGameplayInput && Time.timeScale > 0;

        void Awake()
        {
            try {
                ValidatePlan();
                foreach (var stage in stages) {
                    state.Add(stage.objectiveId, ObjectiveState.Inactive);
                    stage.presentation.SetMissionOwner(() => authorizingPresentation);
                    if (stage.marker != null) stage.marker.SetActive(false);
                }
                if (extractionBriefing != null) extractionBriefing.SetMissionOwner(() => authorizingPresentation);
                if (extraction != null) extraction.SetAvailable(false);
            } catch (Exception e) { Error = e.Message; Debug.LogError("Mission plan invalid: " + Error, this); enabled = false; }
        }
        public void ValidatePlan()
        {
            if (manager == null || player == null || manager.gameObject.scene != gameObject.scene || player.gameObject.scene != gameObject.scene ||
                stages.Length == 0 || !stages.Any(s => s != null && s.required)) throw new InvalidOperationException("Missing local manager/player/required stages.");
            var ids = new HashSet<string>(); var presentations = new HashSet<MissionObjective>();
            foreach (var s in stages) {
                if (s == null || string.IsNullOrWhiteSpace(s.objectiveId) || !ids.Add(s.objectiveId) || s.presentation == null ||
                    s.presentation.gameObject.scene != gameObject.scene || !presentations.Add(s.presentation)) throw new InvalidOperationException("Stage IDs/presentations must be unique and local.");
                if (s.interactionCallbacks == null || s.interactionCallbacks.Any(c => c == null || c.gameObject.scene != gameObject.scene))
                    throw new InvalidOperationException("Missing or foreign interaction callback.");
                if ((s.condition == MissionCondition.Reach || s.condition == MissionCondition.Interact) &&
                    (s.destination == null || s.destination.gameObject.scene != gameObject.scene || s.radius <= 0)) throw new InvalidOperationException("Missing local destination/radius: " + s.objectiveId);
                if (s.alternativeDestinations != null && s.alternativeDestinations.Any(t => t == null || t.gameObject.scene != gameObject.scene))
                    throw new InvalidOperationException("Missing or foreign alternative destination: " + s.objectiveId);
                if ((s.condition == MissionCondition.TargetEliminated || s.condition == MissionCondition.GroupEliminated) &&
                    (s.actors.Length == 0 || (s.condition == MissionCondition.TargetEliminated && s.actors.Length != 1) ||
                     s.actors.Any(a => a == null || a.gameObject.scene != gameObject.scene) || s.actors.Distinct().Count() != s.actors.Length))
                    throw new InvalidOperationException("Missing/duplicate required actor identities: " + s.objectiveId);
            }
            var visited = new HashSet<string>();
            for (int i = 0; i < stages.Length; i++)
                foreach (var s in stages) if (s.prerequisites.All(visited.Contains)) visited.Add(s.objectiveId);
            if (visited.Count != stages.Length || stages.Any(s => s.prerequisites.Any(p => !ids.Contains(p))))
                throw new InvalidOperationException("Unknown or cyclic prerequisite.");
            if (extraction == null || extraction.gameObject.scene != gameObject.scene || extraction.GetComponent<Collider>() == null || !extraction.GetComponent<Collider>().isTrigger)
                throw new InvalidOperationException("Missing local trigger extraction gate.");
        }
        void OnEnable()
        {
            foreach (var s in stages) foreach (var actor in s.actors)
                if (actor != null && subscribed.Add(actor)) actor.DeathConfirmed += ActorDied;
        }
        void OnDisable() { foreach (var actor in subscribed) if (actor != null) actor.DeathConfirmed -= ActorDied; subscribed.Clear(); }
        void ActorDied(NPCController actor) { if (CanAct) CheckConditions(); }
        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + .15f;
            if (!Initialized && Error == null && manager != null && manager.Session != null && player != null && player.CanAcceptGameplayInput) {
                attemptId = manager.Session.AttemptId; Initialized = true;
                bool resumed = resumeFrom != null; if (resumed) Resume();
                Advance();
                if (resumed) Changed?.Invoke();
            }
            if (CanAct) CheckConditions();
        }
        void Resume()
        {
            foreach (var s in stages) {
                if (!resumeFrom.TryGetValue(s.objectiveId, out var value)) continue;
                state[s.objectiveId] = value;
                if (value == ObjectiveState.Satisfied) s.presentation.RestoreCompleted();
                foreach (var callback in s.interactionCallbacks) deliveredInteractions.Add(callback);
            }
            resumeFrom = null;
        }
        void CheckConditions()
        {
            foreach (var s in stages) {
                if (State(s.objectiveId) != ObjectiveState.Active) continue;
                if (s.condition == MissionCondition.Reach && InRange(s, player)) Complete(s);
                else if ((s.condition == MissionCondition.TargetEliminated || s.condition == MissionCondition.GroupEliminated) && s.actors.All(a => a != null && a.HasConfirmedDeath)) Complete(s);
            }
        }
        Transform InteractionDestination(MissionStage stage, PlayerScript actor)
        {
            if (stage.destination == null || actor == null) return null;
            if (stage.alternativeDestinations == null || stage.alternativeDestinations.Length == 0) return stage.destination;
            var nearest = stage.destination.gameObject.activeInHierarchy ? stage.destination : null;
            float bestDistance = nearest == null ? float.PositiveInfinity : (actor.transform.position - nearest.position).sqrMagnitude;
            foreach (var target in stage.alternativeDestinations) {
                if (target == null || !target.gameObject.activeInHierarchy) continue;
                float distance = (actor.transform.position - target.position).sqrMagnitude;
                if (distance >= bestDistance) continue;
                nearest = target;
                bestDistance = distance;
            }
            return nearest;
        }
        public bool InRange(MissionStage stage, PlayerScript actor) => actor != null && actor == player &&
            actor.gameObject.scene == gameObject.scene && InteractionDestination(stage, actor) is Transform target && Vector3.Distance(actor.transform.position, target.position) <= stage.radius;
        public bool CanInteract(MissionStage stage) => stage != null && CanAct && !player.IsCarryingBody && State(stage.objectiveId) == ObjectiveState.Active && stage.condition == MissionCondition.Interact &&
            stage.destination != null && InRange(stage, player) && InteractionDestination(stage, player) is Transform target && target.gameObject.activeInHierarchy && ClearAccess(target);
        readonly RaycastHit[] accessHits = new RaycastHit[24];
        bool ClearAccess(Transform destination)
        {
            Vector3 origin = player.transform.position + Vector3.up;
            Vector3 target = destination.position + Vector3.up * .35f;
            Vector3 delta = target - origin;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, accessHits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
            if (count == accessHits.Length) return false;
            for (int i = 0; i < count; i++) {
                var t = accessHits[i].transform;
                if (!t.IsChildOf(player.transform) && !t.IsChildOf(destination)) return false;
            }
            return true;
        }
        public bool TryInteract(string objectiveId, PlayerScript actor)
        {
            var stage = stages.FirstOrDefault(s => s.objectiveId == objectiveId);
            if (actor != player || stage == null || !CanInteract(stage)) return false;
            Complete(stage); return true;
        }
        void Complete(MissionStage stage)
        {
            if (!CanAct || State(stage.objectiveId) != ObjectiveState.Active) return;
            state[stage.objectiveId] = ObjectiveState.Satisfied;
            if (stage.marker != null) stage.marker.SetActive(false);
            authorizingPresentation = true;
            try { stage.presentation.TaskComplete(); } finally { authorizingPresentation = false; }
            foreach (var callback in stage.interactionCallbacks)
                if (callback != null && callback.gameObject.scene == gameObject.scene && deliveredInteractions.Add(callback)) callback.enterTrigger?.Invoke();
            foreach (var complication in complications) if (complication != null) complication.TryApply(this, stage.objectiveId);
            Advance(); Changed?.Invoke();
            if(closing!=null&&closing.PlaysOnRecovery&&closing.playAfterObjectiveId==stage.objectiveId)closing.Begin(player);
            foreach(var sequence in interludes)if(sequence!=null&&sequence.playAfterObjectiveId==stage.objectiveId)sequence.Begin(player);
        }
        void Advance()
        {
            foreach (var s in stages) if (State(s.objectiveId) == ObjectiveState.Inactive && s.prerequisites.All(id => State(id) == ObjectiveState.Satisfied || State(id) == ObjectiveState.Superseded)) {
                state[s.objectiveId] = ObjectiveState.Active;
                s.presentation.ActivateManagedStage();
                if (s.marker != null) s.marker.SetActive(true);
            }
            var primary = stages.FirstOrDefault(s => s.required && State(s.objectiveId) == ObjectiveState.Active);
            if (primary != null) primary.presentation.ShowObjective();
            RefreshExtractionAvailability();
        }
        internal void RefreshExtractionAvailability()
        {
            if (RequirementsSatisfied && extraction != null && (closing==null||!closing.PlaysOnRecovery||closing.ReadyToComplete)) {
                extraction.SetAvailable(true);
                if (extractionBriefing != null) extractionBriefing.ActivateManagedStage();
            }
        }
        internal bool Supersede(MissionComplication source, string objectiveId, string replacementId)
        {
            var old = stages.FirstOrDefault(s => s.objectiveId == objectiveId);
            var replacement = stages.FirstOrDefault(s => s.objectiveId == replacementId);
            if (source == null || !complications.Contains(source) || State(source.afterStageId) != ObjectiveState.Satisfied ||
                !CanAct || old == null || replacement == null || State(objectiveId) == ObjectiveState.Satisfied || State(objectiveId) == ObjectiveState.Superseded ||
                State(replacementId) != ObjectiveState.Inactive || (old.required && !replacement.required)) return false;
            state[objectiveId] = ObjectiveState.Superseded;
            old.presentation.SuspendManagedStage();
            if (old.marker != null) old.marker.SetActive(false);
            return true;
        }
        public bool TryExtract(MissionExtractionGate gate, PlayerScript actor)
        {
            if (!CanAct || !RequirementsSatisfied || gate != extraction || actor != player || !gate.Contains(actor) || !gate.Available) return false;
            if (closing != null && !closing.ReadyToComplete) return !closing.PlaysOnRecovery&&closing.Begin(actor);
            ExtractionReached = true;
            manager.CompleteAuthoredMission(this);
            return manager.MissionSucceeded;
        }
        public string ResultSummary => string.Join(" ", stages.Where(s => State(s.objectiveId) == ObjectiveState.Satisfied).Select(s => s.presentation.Objectives));
    }
}
