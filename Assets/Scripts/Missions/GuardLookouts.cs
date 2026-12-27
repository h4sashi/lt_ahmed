using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // Standing guards turn to look before they walk on, and can all be made blind for a few seconds.
    // The same behaviour SinusYard has built in, for missions made after it.
    [DefaultExecutionOrder(85)]
    public sealed class GuardLookouts : MonoBehaviour
    {
        [Tooltip("Directions a guard looks while standing at this stop. Stops not listed get one look back along the route.")]
        [System.Serializable] public sealed class Look { public Waypoint stop; public float[] yaw = System.Array.Empty<float>(), hold = System.Array.Empty<float>(); }
        public MissionFlowController flow;
        public NPCController[] guards = System.Array.Empty<NPCController>();
        public Look[] looks = System.Array.Empty<Look>();
        public float turnSpeed = 130f;
        // Guards whose hands are full: something else turns them.
        public readonly System.Collections.Generic.HashSet<NPCController> Busy = new System.Collections.Generic.HashSet<NPCController>();
        public float Grace { get; private set; }
        float[] still, arrived, lookTime; int[] lookStep; bool blind;

        void Awake() { int n = guards.Length; still = new float[n]; arrived = new float[n]; lookTime = new float[n]; lookStep = new int[n]; }
        // Nobody sees anything for this long. Their cones are gone, so the player can read it.
        public void Blind(float seconds) { Grace = Mathf.Max(Grace, seconds); Sight(true); }
        void Update()
        {
            if (flow == null || flow.manager == null) return;
            bool playing = flow.Initialized && !flow.manager.CinematicBlocksGameplay && !flow.manager.MissionEnded && Time.timeScale > 0;
            if (Grace > 0 && playing) Grace -= Time.deltaTime;
            if (playing) Sight(Grace > 0);
            for (int i = 0; i < guards.Length; i++) LookAround(i, playing);
        }
        void Sight(bool off)
        {
            // Guards who arrive during the quiet seconds are blind as well.
            if (off == blind && !off) return;
            blind = off;
            foreach (var g in guards)
            {
                if (g == null || g.isDead || !g.gameObject.activeInHierarchy || !g.TryGetComponent(out FieldOfView view) || view.enabled == !off) continue;
                view.enabled = !off;
                if (view.fovMesh != null) view.fovMesh.gameObject.SetActive(!off);
            }
        }
        void LookAround(int i, bool playing)
        {
            var g = guards[i];
            if (!playing || g == null || g.isDead || !g.gameObject.activeInHierarchy || g.enemyState != EnemyState.Patrol || g.IsBeingExecuted || Busy.Contains(g)) { arrived[i] = 0; return; }
            var a = g.GetComponent<NavMeshAgent>();
            if (!a.enabled || !a.isOnNavMesh || !a.isStopped) { arrived[i] = 0; return; }
            if (arrived[i] == 0) { still[i] = g.transform.eulerAngles.y; lookStep[i] = 0; lookTime[i] = 0; }
            arrived[i] += Time.deltaTime;
            Look look = null;
            foreach (var l in looks)
            {
                if (l.stop == null || System.Array.IndexOf(g.waypoints, l.stop) < 0) continue;
                var d = g.transform.position - l.stop.transform.position; d.y = 0;
                if (d.sqrMagnitude < 2.2f) { look = l; break; }
            }
            float yaw;
            if (look != null && look.yaw.Length > 0)
            {
                lookTime[i] += Time.deltaTime;
                if (lookTime[i] > look.hold[lookStep[i] % look.hold.Length]) { lookTime[i] = 0; lookStep[i] = (lookStep[i] + 1) % look.yaw.Length; }
                yaw = look.yaw[lookStep[i] % look.yaw.Length];
            }
            else if (arrived[i] < 2.2f) return;
            else yaw = still[i] + 180f;
            float now = g.transform.eulerAngles.y;
            if (Mathf.Abs(Mathf.DeltaAngle(now, yaw)) < .5f) return;
            g.transform.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(now, yaw, turnSpeed * Time.deltaTime), 0);
            g.GetComponent<Animator>().SetFloat("Speed", .2f);
        }
    }
}
