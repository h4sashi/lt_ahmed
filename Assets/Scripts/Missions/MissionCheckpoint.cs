using System.Collections.Generic;
using LtAhmed.MissionFailedUI;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // One checkpoint for a mission from 06 onward. Opt-in: a scene without this component restarts exactly as before.
    // The save is held in memory only. It is dropped when the mission is restarted, left or completed, and when the app closes.
    [DefaultExecutionOrder(-110)]
    public sealed class MissionCheckpoint : MonoBehaviour
    {
        sealed class GuardState { public Vector3 position; public Quaternion rotation; public bool dead; public int detections, hiddenIn = -1; }
        sealed class Snapshot
        {
            public string scene; public Vector3 position; public Quaternion rotation; public float elapsed;
            public Dictionary<string, ObjectiveState> objectives = new Dictionary<string, ObjectiveState>();
            public bool[] complications, objects; public GuardState[] guards;
        }
        static Snapshot saved;
        static bool resume;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { saved = null; resume = false; }
        public static bool HasSave => saved != null;

        public MissionFlowController flow;
        [Tooltip("Saved once, when control returns after this objective and its cutscene.")]
        public string saveAfterObjectiveId;
        public MissionClosingSequence saveAfterSequence;
        [System.Serializable] public sealed class LaterSave { public string objectiveId; public MissionClosingSequence sequence; }
        [Tooltip("Optional further saves, in order. The newest one replaces the one before it. Empty keeps the single save.")]
        public LaterSave[] laterSaves = System.Array.Empty<LaterSave>();
        // 0 is the first save, 1 the first later save.
        public int SavesTaken { get; private set; }
        public bool IsSaved(string objectiveId)
        {
            if (objectiveId == saveAfterObjectiveId) return SavesTaken > 0;
            for (int i = 0; i < laterSaves.Length; i++) if (laterSaves[i].objectiveId == objectiveId) return SavesTaken > i + 1;
            return false;
        }
        public NPCController[] guards = System.Array.Empty<NPCController>();
        public BodyHidingSpot[] hidingSpots = System.Array.Empty<BodyHidingSpot>();
        [Tooltip("Doors, pickups and other objects whose on/off state belongs to the save.")]
        public GameObject[] objects = System.Array.Empty<GameObject>();
        public string continueLabel = "CONTINUE FROM CHECKPOINT", restartLabel = "RESTART MISSION";
        public bool Saved { get; private set; }
        public bool Resumed { get; private set; }
        public bool Restoring { get; private set; }
        public Button ContinueButton { get; private set; }
        bool leaving;

        void Awake()
        {
            if (saved != null && (!resume || saved.scene != gameObject.scene.path)) saved = null;
            resume = false;
            Resumed = saved != null;
            if (!Resumed) return;
            flow.resumeFrom = saved.objectives;
        }

        // The guards have started by now, and nothing has been drawn yet.
        bool placed;
        void LateUpdate()
        {
            if (!Resumed || placed) return;
            placed = true; Restoring = true;
            // First, because leaving the opening switches every guard back on.
            if (flow.manager.missionCinematic != null) flow.manager.missionCinematic.SkipAll();
            var agent = flow.player.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled) agent.Warp(saved.position); else flow.player.transform.position = saved.position;
            flow.player.transform.rotation = saved.rotation;
            for (int i = 0; i < guards.Length && i < saved.guards.Length; i++)
            {
                var g = guards[i]; var s = saved.guards[i]; if (g == null) continue;
                g.RestoreDetections(s.detections);
                if (s.dead)
                {
                    g.RestoreDefeated(s.position, s.rotation);
                    if (s.hiddenIn >= 0 && s.hiddenIn < hidingSpots.Length) hidingSpots[s.hiddenIn].RestoreHidden(g);
                    continue;
                }
                // A guard who has not arrived yet stays away.
                if (!g.gameObject.activeInHierarchy) continue;
                var walk = g.GetComponent<NavMeshAgent>();
                if (walk.enabled && walk.Warp(s.position)) { g.transform.rotation = s.rotation; g.PatrolToDestination(); }
            }
            for (int i = 0; i < objects.Length && i < saved.objects.Length; i++) if (objects[i] != null) objects[i].SetActive(saved.objects[i]);
            if (flow.manager.missionMastery != null) flow.manager.missionMastery.RestoreElapsed(saved.elapsed);
            var intel = GetComponent<EnvironmentalIntel>();
            if (intel != null) intel.MarkShown(saved.objectives);
            foreach (var s in flow.interludes) if (s != null && saved.objectives.TryGetValue(s.playAfterObjectiveId ?? "", out var state) && state == ObjectiveState.Satisfied) s.MarkPlayed();
            for (int i = 0; i < flow.complications.Length && i < saved.complications.Length; i++) if (saved.complications[i]) flow.complications[i].RestoreApplied();
        }

        void Update()
        {
            if (flow == null || flow.manager == null) return;
            if (flow.manager.MissionSucceeded) { saved = null; return; }
            if (flow.manager.MissionEnded) { OfferContinue(); return; }
            if (Resumed && placed && !Saved && flow.CanAct)
            {
                Saved = true; Restoring = false; SavesTaken = 1;
                for (int i = 0; i < laterSaves.Length; i++) if (saved.objectives.TryGetValue(laterSaves[i].objectiveId, out var had) && had == ObjectiveState.Satisfied) SavesTaken = i + 2;
            }
            if (Saved && SavesTaken > 0 && flow.CanAct && SavesTaken <= laterSaves.Length)
            {
                var next = laterSaves[SavesTaken - 1];
                if (flow.State(next.objectiveId) == ObjectiveState.Satisfied && (next.sequence == null || next.sequence.ReadyToComplete)) { Save(); SavesTaken++; }
            }
            if (Saved || !flow.CanAct || flow.State(saveAfterObjectiveId) != ObjectiveState.Satisfied || (saveAfterSequence != null && !saveAfterSequence.ReadyToComplete)) return;
            Save();
        }

        void Save()
        {
            var s = new Snapshot { scene = gameObject.scene.path, position = flow.player.transform.position, rotation = flow.player.transform.rotation };
            if (flow.manager.missionMastery != null) s.elapsed = flow.manager.missionMastery.ElapsedSeconds;
            foreach (var stage in flow.stages)
            {
                var state = flow.State(stage.objectiveId);
                if (state == ObjectiveState.Satisfied || state == ObjectiveState.Superseded) s.objectives[stage.objectiveId] = state;
            }
            s.complications = System.Array.ConvertAll(flow.complications, c => c != null && c.Applied);
            s.objects = System.Array.ConvertAll(objects, o => o != null && o.activeSelf);
            s.guards = System.Array.ConvertAll(guards, g => g == null ? new GuardState() : new GuardState {
                position = g.transform.position, rotation = g.transform.rotation, dead = g.isDead, detections = g.PlayerDetectionCount,
                hiddenIn = g.IsBodyHidden ? System.Array.IndexOf(hidingSpots, g.HidingSpot) : -1 });
            saved = s; Saved = true; if (SavesTaken == 0) SavesTaken = 1;
        }

        // The failure screen rearranges itself: Continue leads and the other three share the row below.
        void OfferContinue()
        {
            var view = flow.manager.FailureView;
            if (saved == null || view == null || !view.IsShown) return;
            // Backing out of the loadout screen brings all three buttons back.
            if (ContinueButton != null) { ContinueButton.interactable = view.retry.interactable; return; }
            var retry = view.retry; var menu = view.mainMenu;
            var loadout = view.Loadout;
            ContinueButton = view.AddContinue(continueLabel, restartLabel);
            ContinueButton.onClick.AddListener(() => { if (saved == null) return; resume = leaving = true; ContinueButton.interactable = false; view.Retry(); });
            // Restarting or leaving gives up the save. The scene changes a moment later, so this is always read in time.
            retry.onClick.AddListener(() => resume = leaving = false); menu.onClick.AddListener(() => resume = leaving = false);
            // New gear, same checkpoint. Restart Mission is the one that gives it up.
            if (loadout != null) loadout.onClick.AddListener(() => { if (saved != null) resume = leaving = true; });
            var events = UnityEngine.EventSystems.EventSystem.current; if (events != null) events.SetSelectedGameObject(ContinueButton.gameObject);
        }
        void OnDestroy() { if (!leaving) saved = null; }
    }
}
