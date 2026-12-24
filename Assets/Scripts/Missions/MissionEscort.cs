using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    public enum EscortState { Off, Follow, Wait }

    // Leads one unarmed person: he follows, or he waits at a marked shelter. Nothing more.
    // MissionFlowController keeps the objectives and GameManager keeps failure.
    [DefaultExecutionOrder(90)]
    public sealed class MissionEscort : MonoBehaviour
    {
        public MissionFlowController flow;
        public NavMeshAgent agent;
        [Tooltip("Shown during play and hidden during cutscenes, which stage their own double.")]
        public Animator body;
        public NPCController[] guards = Array.Empty<NPCController>();
        [Tooltip("Marked places where he can be told to wait. Guards do not see him while he waits there.")]
        public Transform[] shelters = Array.Empty<Transform>();

        [Header("Following")]
        [Min(1f)] public float keepBehind = 3.5f;
        public float speed = 5f, hurrySpeed = 7.6f;
        [Tooltip("Further away than this he stops and waits in the open.")]
        public float leash = 25f, resumeWithin = 14f;
        public float stuckSeconds = 3f;
        [Tooltip("He never walks further east than this. Used to keep him away from a shut gate.")]
        public float eastLimit = 1000f;

        [Header("Waiting")]
        public float shelterReach = 4.5f, callReach = 13f;
        public string waitLabel = "WAIT HERE", callLabel = "CALL LOWTIDE", heldLabel = "LEAVE HIM HERE";

        [Header("Being seen")]
        public string caughtReason = "Lowtide was caught.";
        public float caughtReach = 2.4f, touchReach = 1.3f;

        public EscortState State { get; private set; }
        public Transform Shelter { get; private set; }
        public bool AtShelter { get; private set; }
        public bool Sheltered => State == EscortState.Wait && AtShelter;
        public bool LeftBehind { get; private set; }
        public bool Limited { get; private set; }
        // Set by the scene while he must stay where he is.
        public bool Held { get; set; }
        public int TimesSeen { get; private set; }
        public int Rescues { get; private set; }
        public Vector3 Position => agent.transform.position;
        public event Action HeldAsked;

        readonly List<Vector3> trail = new List<Vector3>();
        readonly RaycastHit[] hit = new RaycastHit[1];
        NavMeshPath path;
        Vector3 goal, asked, stuckFrom; bool hasGoal, errand, crouched;
        float nextLook, nextPath, stuckFor, shownSpeed;
        static readonly int Speed = Animator.StringToHash("Speed"), Crouch = Animator.StringToHash("Crouch"), Rate = Animator.StringToHash("Rate");

        void Awake() { path = new NavMeshPath(); agent.avoidancePriority = 99; agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance; agent.updateRotation = true; }

        // ---- Orders
        // An errand of his own, before or after the escort. Guards pay him no attention.
        public void SendTo(Vector3 place, bool crouch)
        {
            State = EscortState.Off; errand = true; crouched = crouch; Shelter = null; AtShelter = LeftBehind = Limited = false;
            Go(place);
        }
        public bool ErrandDone => errand && Flat(Position, goal) < .6f;
        public void Place(Vector3 place, float yaw)
        {
            if (agent.enabled) agent.Warp(place); else agent.transform.position = place;
            agent.transform.rotation = Quaternion.Euler(0, yaw, 0); hasGoal = false;
        }
        public void Follow()
        {
            aside = false;
            if (Held) { HeldAsked?.Invoke(); return; }
            State = EscortState.Follow; errand = false; crouched = true; Shelter = null; AtShelter = LeftBehind = Limited = false; stuckFor = 0;
            Retrace();
        }
        public void WaitAt(Transform shelter, bool alreadyThere = false)
        {
            State = EscortState.Wait; errand = false; crouched = true; Shelter = shelter; LeftBehind = Limited = false; stuckFor = 0;
            if (alreadyThere) Place(shelter.position, shelter.eulerAngles.y);
            AtShelter = alreadyThere; Go(shelter.position);
            // If Ahmed stands on the mark, he crouches down right beside him.
            var him = flow.player.transform.position;
            if (alreadyThere || Flat(him, shelter.position) > 1.2f) return;
            var side = Position - him; side.y = 0; if (side.sqrMagnitude < .01f) side = -flow.player.transform.forward;
            if (NavMesh.SamplePosition(him + side.normalized * 1.5f, out var beside, .5f, NavMesh.AllAreas)) Go(beside.position);
        }

        // ---- One button: the shared mission prompt shows it when no objective wants the button.
        public bool Offer(out string label)
        {
            label = null;
            if (flow == null || !flow.CanAct || State == EscortState.Off || flow.player.IsCarryingBody) return false;
            float near = Flat(flow.player.transform.position, Position);
            if (State == EscortState.Wait)
            {
                if (near > (Held ? 4.5f : callReach)) return false;
                label = Held ? heldLabel : callLabel; return true;
            }
            if (NearShelter() == null) return false;
            label = waitLabel; return true;
        }
        public void Press()
        {
            if (!Offer(out _)) return;
            if (State == EscortState.Wait) Follow(); else WaitAt(NearShelter());
        }
        Transform NearShelter()
        {
            Transform best = null; float reach = shelterReach;
            foreach (var s in shelters)
            {
                if (s == null) continue;
                float d = Flat(flow.player.transform.position, s.position);
                if (d < reach && Flat(Position, s.position) < shelterReach + keepBehind + 2f) { best = s; reach = d; }
            }
            return best;
        }

        // ---- Walking
        void Update()
        {
            bool playing = flow != null && flow.CanAct;
            if (!agent.enabled || !agent.isOnNavMesh) return;
            if (!playing) { agent.isStopped = true; Animate(0); return; }
            if (State == EscortState.Follow) Trail();
            if (State == EscortState.Wait && !AtShelter)
            {
                if (Flat(Position, goal) < .45f) AtShelter = true;
            }
            bool move = hasGoal && !LeftBehind && !Limited && !Sheltered && Flat(Position, goal) > .35f;
            agent.isStopped = !move;
            if (move)
            {
                float gap = State == EscortState.Follow ? Flat(Position, flow.player.transform.position) : 5f;
                agent.speed = errand ? speed : gap > 6.5f ? hurrySpeed : speed;
                // Only ask for a new way when the goal has moved. Asking every frame would keep him standing at a low frame rate.
                if (Time.time >= nextPath && !agent.pathPending && (!agent.hasPath || Flat(asked, goal) > .3f)) { nextPath = Time.time + .15f; asked = goal; agent.SetDestination(goal); }
                Unstick();
            }
            else { stuckFor = 0; stuckFrom = Position; if (Sheltered) Turn(Shelter.eulerAngles.y); else if (State == EscortState.Follow) Face(flow.player.transform.position); }
            Animate(agent.velocity.magnitude);
            if (Time.time >= nextLook) { nextLook = Time.time + .2f; Watch(); }
        }
        // He walks where Ahmed walked, so he uses the same cover and the same crossing.
        void Trail()
        {
            var lead = flow.player.transform.position;
            if (trail.Count == 0 || Flat(trail[trail.Count - 1], lead) > .5f) { trail.Add(lead); if (trail.Count > 160) trail.RemoveAt(0); }
            float apart = Flat(Position, lead);
            if (LeftBehind) { if (apart < resumeWithin) { LeftBehind = false; Retrace(); } else return; }
            else if (apart > leash) { LeftBehind = true; return; }
            float left = keepBehind; var at = lead; var place = trail[0]; bool found = false;
            for (int i = trail.Count - 1; i >= 0 && !found; i--)
            {
                float step = Flat(at, trail[i]);
                if (step >= left) { place = Vector3.Lerp(at, trail[i], left / step); found = true; }
                else { left -= step; at = trail[i]; }
            }
            Limited = (found ? place.x : lead.x) > eastLimit;
            // Never on the same spot as Ahmed: one step aside.
            if (apart < 1.3f && !aside) aside = StepAside(lead);
            if (aside) { if (apart > 2f || Flat(Position, goal) < .4f) aside = false; else { hasGoal = true; return; } }
            // Close enough already: Ahmed has stopped or is walking back past him.
            if (apart <= keepBehind + .1f || !found) { hasGoal = false; return; }
            goal = place; hasGoal = true;
        }
        bool aside;
        bool StepAside(Vector3 lead)
        {
            float back = flow.player.transform.eulerAngles.y + 180f;
            foreach (float turn in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
            {
                var p = lead + Quaternion.Euler(0, back + turn, 0) * Vector3.forward * 2.4f;
                if (!NavMesh.SamplePosition(p, out var spot, .4f, NavMesh.AllAreas) || NavMesh.Raycast(Position, spot.position, out _, NavMesh.AllAreas)) continue;
                goal = spot.position; hasGoal = true; return true;
            }
            return false;
        }
        void Retrace()
        {
            trail.Clear();
            if (NavMesh.CalculatePath(Position, flow.player.transform.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                foreach (var c in path.corners) trail.Add(c);
            else trail.Add(Position);
        }
        void Go(Vector3 place) { goal = place; hasGoal = true; nextPath = 0; stuckFor = 0; }
        void Unstick()
        {
            if (Flat(Position, stuckFrom) > .4f) { stuckFrom = Position; stuckFor = 0; return; }
            stuckFor += Time.deltaTime;
            if (stuckFor < stuckSeconds) return;
            stuckFor = 0;
            if (State == EscortState.Follow) Rescue();
            else if (NavMesh.SamplePosition(goal, out var near, 2f, NavMesh.AllAreas)) { agent.Warp(near.position); Rescues++; }
        }
        // Nearest point behind Ahmed that the camera cannot see.
        void Rescue()
        {
            var lead = flow.player.transform; var view = Camera.main;
            for (float r = keepBehind; r <= 24f; r += 1.5f)
                foreach (float turn in new[] { 180f, 160f, 200f, 135f, 225f, 110f, 250f })
                {
                    var p = lead.position + Quaternion.Euler(0, lead.eulerAngles.y + turn, 0) * Vector3.forward * r;
                    if (!NavMesh.SamplePosition(p, out var spot, 1.2f, NavMesh.AllAreas) || OnScreen(view, spot.position)) continue;
                    if (!NavMesh.CalculatePath(spot.position, lead.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    agent.Warp(spot.position); Rescues++; Retrace(); return;
                }
            agent.ResetPath(); nextPath = 0;
        }
        static bool OnScreen(Camera view, Vector3 p)
        {
            if (view == null) return false;
            for (int i = 0; i < 2; i++) { var s = view.WorldToViewportPoint(p + Vector3.up * i * 3f); if (s.z > 0 && s.x > -.03f && s.x < 1.03f && s.y > -.03f && s.y < 1.03f) return true; }
            return false;
        }

        // ---- Guards. The same distance, angle and walls as for Ahmed.
        void Watch()
        {
            if (State == EscortState.Off || Sheltered) return;
            foreach (var g in guards)
            {
                if (g == null || g.isDead || g.IsBeingExecuted || !g.isActiveAndEnabled || !g.TryGetComponent(out FieldOfView view) || !view.isActiveAndEnabled) continue;
                var to = Position - g.transform.position; float far = to.magnitude;
                bool aware = g.enemyState == EnemyState.Alert || g.enemyState == EnemyState.Chase || g.enemyState == EnemyState.ShootAtSight || g.IsRespondingToPlayerAlert;
                bool clear = far < .5f || Physics.RaycastNonAlloc(g.transform.position + Vector3.up * view.sightHeight, to / far, hit, far, view.obstacleMask, QueryTriggerInteraction.Ignore) == 0;
                if (clear && far < (aware ? caughtReach : touchReach)) { flow.manager.TryFailMission(caughtReason); return; }
                if (clear && far <= view.viewRadius && Vector3.Angle(g.transform.forward, to) < view.viewAngle / 2f && g.SpotCompanion(Position)) TimesSeen++;
            }
        }

        // ---- Presentation
        void Animate(float pace)
        {
            if (body == null || !body.isActiveAndEnabled) return;
            shownSpeed = Mathf.MoveTowards(shownSpeed, pace, 22f * Time.deltaTime);
            body.SetFloat(Speed, shownSpeed); body.SetFloat(Crouch, crouched ? 1 : 0);
            body.SetFloat(Rate, Mathf.Clamp(shownSpeed / (crouched ? 2.6f : 2.9f), .7f, 2.1f));
        }
        void Face(Vector3 p) { var d = p - Position; d.y = 0; if (d.sqrMagnitude > .1f) Turn(Quaternion.LookRotation(d).eulerAngles.y); }
        void Turn(float yaw) => agent.transform.rotation = Quaternion.RotateTowards(agent.transform.rotation, Quaternion.Euler(0, yaw, 0), 240f * Time.deltaTime);
        void LateUpdate()
        {
            if (body == null || flow == null || flow.manager == null) return;
            bool show = !flow.manager.CinematicBlocksGameplay;
            if (body.gameObject.activeSelf != show) body.gameObject.SetActive(show);
        }
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
    }
}
