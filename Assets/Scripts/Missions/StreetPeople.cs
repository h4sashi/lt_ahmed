using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace LtAhmed.Missions
{
    // Opt-in. Civilians in the street. They stand, talk or walk slowly. When a guard near them opens fire on the player they run away
    // from the shots and are gone once nobody can see them any more. They cannot be attacked, call nobody and never fail a mission.
    [DefaultExecutionOrder(82)]
    public sealed class StreetPeople : MonoBehaviour
    {
        [Serializable] public sealed class Person
        {
            public Animator body; public NavMeshAgent agent; public AnimationClip calm, walk, run;
            [Tooltip("Ground covered per second by each clip at its own speed.")] public float walkPace = 2, runPace = 6; [Tooltip("How far the soles lie above the root in each clip.")] public Vector3 soles;
            [Tooltip("Walks from one to the next and back. Empty: stays.")] public Vector3[] way = Array.Empty<Vector3>(); public float rest = 6;
            [NonSerialized] public PlayableGraph graph; [NonSerialized] public AnimationMixerPlayable mix; [NonSerialized] public AnimationClipPlayable step, dash; [NonSerialized] public Vector3 shots; [NonSerialized] public float wait, start, moving, running, ran, look, yaw; [NonSerialized] public int next, turn = 1; [NonSerialized] public bool afraid, gone;
        }
        public MissionFlowController flow; public Person[] people = Array.Empty<Person>(); [Tooltip("Places to run to, away from the streets where the guards are.")] public Vector3[] refuges = Array.Empty<Vector3>();
        [Tooltip("How near the gunfire scares them.")] public float hears = 28f; public float strollSpeed = 1.25f, runSpeed = 6.2f; [Tooltip("They run at least this far before they are gone.")] public float least = 10f;
        NavMeshPath path;

        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        void OnEnable() => Weapon.Fired += Shots;
        void OnDisable() => Weapon.Fired -= Shots;
        void Awake()
        {
            path = new NavMeshPath(); int n = 0;
            foreach (var p in people)
            {
                p.graph = PlayableGraph.Create("Civilian"); p.graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime); p.mix = AnimationMixerPlayable.Create(p.graph, 3); var c = AnimationClipPlayable.Create(p.graph, p.calm); c.SetTime(n * 1.37 % p.calm.length); p.step = AnimationClipPlayable.Create(p.graph, p.walk); p.dash = AnimationClipPlayable.Create(p.graph, p.run);
                p.step.SetTime(n * .31); p.dash.SetTime(n * .17); p.step.SetSpeed(strollSpeed / p.walkPace); p.dash.SetSpeed(runSpeed / p.runPace); int i = 0; foreach (var q in new[] { c, p.step, p.dash }) { q.SetApplyFootIK(true); p.graph.Connect(q, 0, p.mix, i++); }
                p.mix.SetInputWeight(0, 1); AnimationPlayableOutput.Create(p.graph, "Civilian", p.body).SetSourcePlayable(p.mix); p.body.applyRootMotion = false; p.body.cullingMode = AnimatorCullingMode.CullCompletely; p.graph.Play();
                p.agent.updateRotation = false; p.agent.speed = strollSpeed; p.agent.acceleration = 5; p.agent.avoidancePriority = 90; p.yaw = p.body.transform.eulerAngles.y; p.wait = 1 + n++ % 5;
            }
        }
        void OnDestroy() { foreach (var p in people) if (p.graph.IsValid()) p.graph.Destroy(); }

        void Shots(Vector3 from, Vector3 at)
        {
            if (flow == null) return;
            foreach (var p in people)
            {
                if (p.gone) continue; var here = p.body.transform.position; float near = Mathf.Min(Flat(here, from), Flat(here, at)); if (near > hears) continue; if (p.afraid && Time.time < p.look) continue;
                if (!p.afraid) { p.start = Time.time + .1f + near * .015f; p.afraid = true; } p.shots = from; p.look = Time.time + 3; Flee(p);
            }
        }
        // The refuge that lies farthest from the shots, and whose way does not lead past them.
        void Flee(Person p)
        {
            var here = p.body.transform.position; float best = float.NegativeInfinity; Vector3 goal = here; bool found = false; if (!p.agent.isOnNavMesh) return;
            foreach (var r in refuges)
            {
                float far = Flat(r, here); if (far < least + 2) continue; if (!p.agent.CalculatePath(r, path) || path.status != NavMeshPathStatus.PathComplete) continue; float score = Flat(r, p.shots) - far * .8f; var c = path.corners; if (c.Length > 1) { var first = c[1] - here; first.y = 0; var away = here - p.shots; away.y = 0; score += Vector3.Dot(first.normalized, away.normalized) * 18; }
                for (int i = 1; i < c.Length; i++) { var s = c[i] - c[i - 1]; float k = s.sqrMagnitude < .01f ? 0 : Mathf.Clamp01(Vector3.Dot(p.shots - c[i - 1], s) / s.sqrMagnitude); if (Flat(c[i - 1] + s * k, p.shots) < Mathf.Min(7, Flat(here, p.shots) - .5f)) { score -= 60; break; } }
                if (score > best) { best = score; goal = r; found = true; }
            }
            if (found) p.agent.SetDestination(goal);
        }
        static bool InView(Vector3 at) { var cam = Camera.main; if (cam == null) return false; foreach (float up in new[] { 0f, 2.6f }) { var v = cam.WorldToViewportPoint(at + Vector3.up * up); if (v.z > 0 && v.x > -.08f && v.x < 1.08f && v.y > -.08f && v.y < 1.08f) return true; } return false; }

        void Update()
        {
            if (flow == null || flow.manager == null || Time.timeScale <= 0) return; float dt = Mathf.Min(Time.deltaTime, .1f);
            foreach (var p in people)
            {
                if (p.gone) continue; var t = p.body.transform; var a = p.agent; if (!a.isOnNavMesh) continue;
                if (p.afraid)
                {
                    bool go = Time.time >= p.start; a.isStopped = !go; a.speed = runSpeed; a.acceleration = 16; a.avoidancePriority = 60; p.ran += a.velocity.magnitude * dt;
                    if (go && p.ran > least && !InView(t.position)) { p.gone = true; p.body.gameObject.SetActive(false); continue; }
                    if (go && !a.pathPending && a.remainingDistance < 1.2f) Flee(p);
                }
                else if (p.way.Length > 1)
                {
                    if (p.wait > 0) { p.wait -= dt; if (p.wait <= 0) { p.next += p.turn; if (p.next < 0 || p.next >= p.way.Length) { p.turn = -p.turn; p.next += p.turn * 2; } a.SetDestination(p.way[p.next]); } }
                    else if (!a.pathPending && a.remainingDistance < .35f) p.wait = p.next == 0 || p.next == p.way.Length - 1 ? p.rest : .05f;
                }
                var v = a.velocity; v.y = 0; float speed = v.magnitude; bool afoot = speed > .25f; float want = afoot ? Quaternion.LookRotation(v).eulerAngles.y : p.way.Length > 1 || p.afraid ? t.eulerAngles.y : p.yaw;
                t.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(t.eulerAngles.y, want, (p.afraid ? 540 : 200) * dt), 0);
                p.moving = Mathf.MoveTowards(p.moving, afoot ? 1 : 0, dt * 5); p.running = Mathf.MoveTowards(p.running, p.afraid && speed > strollSpeed * 1.5f ? 1 : 0, dt * 6); float stand = 1 - p.moving, dash = p.moving * p.running, step = p.moving - dash;
                p.mix.SetInputWeight(0, stand); p.mix.SetInputWeight(1, step); p.mix.SetInputWeight(2, dash); if (afoot) { p.step.SetSpeed(Mathf.Clamp(speed, .5f, 3) / p.walkPace); p.dash.SetSpeed(Mathf.Clamp(speed, 2, 8) / p.runPace); }
                a.baseOffset = -(stand * p.soles.x + step * p.soles.y + dash * p.soles.z) / t.lossyScale.y;
            }
        }
    }
}
