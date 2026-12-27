using UnityEngine;

namespace LtAhmed.Missions
{
    // Tyre marks that appear behind a scripted vehicle as it drives, with turning wheels and dust. No physics.
    [DefaultExecutionOrder(310)]
    public sealed class VehicleTracks : MonoBehaviour
    {
        public Transform vehicle;
        [Tooltip("Laid in driving order. Each step of the route adds the same number of indices.")] public MeshFilter marks;
        public Vector3[] route = System.Array.Empty<Vector3>();
        public int indicesPerStep = 12;
        [Tooltip("Rear axle, measured back from the middle of the vehicle.")] public float axle = 3f;
        public Transform[] wheels = System.Array.Empty<Transform>();
        public float wheelRadius = .8f;
        public ParticleSystem dust;
        public int Shown { get; private set; }
        public int Steps => Mathf.Max(0, route.Length - 1);
        Mesh mesh; int[] all; Vector3 last; bool ready;

        void OnEnable()
        {
            if (marks == null) return;
            if (mesh == null) { mesh = Instantiate(marks.sharedMesh); mesh.name = "Tyre marks being laid"; all = mesh.triangles; marks.sharedMesh = mesh; }
            Shown = 0; ready = false; mesh.SetTriangles(all, 0, 0, 0, false);
        }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
        void LateUpdate()
        {
            if (vehicle == null || mesh == null) return;
            var at = vehicle.position; float moved = ready ? Vector3.Dot(at - last, vehicle.forward) : 0; last = at; bool jump = Mathf.Abs(moved) > 6f; ready = true;
            if (!jump && wheels.Length > 0) { float turn = moved / wheelRadius * Mathf.Rad2Deg; foreach (var w in wheels) if (w != null) w.Rotate(turn, 0, 0, Space.Self); }
            var rear = at - vehicle.forward * axle; int before = Shown;
            // Only stretches the axle has passed, and only near it, so a bend further on is never laid early.
            while (Shown < Steps && Vector3.Dot(route[Shown + 1] - rear, vehicle.forward) <= 0 && (jump || Shown > 0 || Vector3.Distance(route[Shown + 1], rear) < 12f)) Shown++;
            if (Shown != before) mesh.SetTriangles(all, 0, Shown * indicesPerStep, 0, false);
            if (dust != null) { bool kick = moved / Mathf.Max(.0001f, Time.deltaTime) > 1.5f; if (kick != dust.isEmitting) { if (kick) dust.Play(); else dust.Stop(true, ParticleSystemStopBehavior.StopEmitting); } }
        }
    }
}
