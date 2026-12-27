using UnityEngine;
using UnityEngine.AI;

namespace LtAhmed.Missions
{
    // A guard who carries things by hand: he bends down, lifts, walks and puts down. He stays a normal guard, so he
    // still sees and hears, and he drops what he holds when something happens to him.
    [DefaultExecutionOrder(320)]
    public sealed class LoadCarrier : MonoBehaviour
    {
        [System.Serializable] public sealed class Load
        {
            public Transform item; [Tooltip("The ring must have reached this before he takes it. Above 1: only after the detail was tapped.")] public float at;
            public Vector3 pickAt, dropAt; public float pickYaw, dropYaw;
            [Tooltip("First touch of the place where it goes, in the world.")] public Vector3 edge;
            [Tooltip("Final place, inside the parent if there is one.")] public Transform parent; public Vector3 to; public Quaternion turn = Quaternion.identity;
            [Tooltip("Same shape again after this many degrees.")] public float symmetry = 90;
            [System.NonSerialized] public bool placed, dropped; [System.NonSerialized] public Vector3 rest;
        }
        public WhirlwindWatch watch; public NPCController carrier;
        [Tooltip("He works while this stage is active or done.")] public string stage;
        [Tooltip("From here on everything is simply in its place.")] public string settledAfter;
        [Tooltip("Shown only once the truck is on its way.")] public bool comesWithTruck;
        public Load[] loads = System.Array.Empty<Load>();
        [Header("How he holds it")] public float holdHeight = 1.4f, holdAhead = 1.15f, grip = .5f, half = .68f, back = .35f;

        public enum Phase { None, ToPick, Lift, ToDrop, Put }
        public Phase Now { get; private set; }
        [Tooltip("How far the present step has got. Walking counts seconds from the moment he set off.")] public float Phased => Now == Phase.Lift ? clock / LiftSeconds : Now == Phase.Put ? clock / putEnd : walked;
        [Tooltip("How far his hands are from where they should hold.")] public float Miss { get; private set; }
        public Transform Slung => gun;
        public Transform Held { get; private set; }
        public int Placed { get { int n = 0; foreach (var l in loads) if (l.placed) n++; return n; } }

        const float LiftSeconds = 1.5f, Gravity = 17f;
        AudioSource knock; bool thud; float putEnd = 1, sway, swaySpeed, hipLevel; Load job; float walked, clock, facing, weight, crouch; Quaternion heldTurn, liftTurn; Vector3 liftFrom, putFrom; Quaternion putTurn;
        Waypoint pick, drop; Waypoint[] home; NavMeshAgent agent; Animator body; GuardLookouts lookouts; bool working;
        Transform gun, gunParent; Vector3 gunPlace, slungPlace; Quaternion gunTurn, slungTurn; bool fitted;

        void Awake()
        {
            agent = carrier.GetComponent<NavMeshAgent>(); body = carrier.GetComponent<Animator>();
            Waypoint Stop(string title) { var t = new GameObject(title); t.transform.SetParent(transform, false); return t.AddComponent<Waypoint>(); }
            var turning = watch.GetComponent<GuardLookouts>(); if (turning != null) lookouts = turning; pick = Stop("Carrier / picks up"); drop = Stop("Carrier / puts down");
            foreach (var l in loads) l.rest = l.item.position;
        }
        static float S(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        Vector3 Ahead => Quaternion.Euler(0, facing, 0) * Vector3.forward;
        Vector3 Floor => carrier.transform.position - Vector3.up * agent.baseOffset * Mathf.Abs(carrier.transform.lossyScale.y);
        bool At(Vector3 p) { var d = carrier.transform.position - p; d.y = 0; return agent.isStopped && d.magnitude < 1.6f; }
        Vector3 Final(Load l) => l.parent != null ? l.parent.TransformPoint(l.to) : l.to;
        // The nearest way round that looks the same as the authored one.
        Quaternion FinalTurn(Load l, Quaternion now)
        {
            var goal = (l.parent != null ? l.parent.rotation : Quaternion.identity) * l.turn; var best = goal; for (float a = l.symmetry; a < 360; a += l.symmetry) { var q = goal * Quaternion.Euler(0, a, 0); if (Quaternion.Angle(q, now) < Quaternion.Angle(best, now)) best = q; }
            return best;
        }
        void Place(Load l)
        {
            l.item.SetParent(l.parent, true); if (!l.item.gameObject.activeSelf) l.item.gameObject.SetActive(true);
            l.item.SetPositionAndRotation(Final(l), FinalTurn(l, l.item.rotation)); l.placed = true; l.dropped = false; watch.Carried(stage, l.item);
        }
        void Settle()
        {
            if (Now != Phase.None || Held != null) { Held = null; job = null; Now = Phase.None; Gun(false); }
            foreach (var l in loads) if (!l.placed) Place(l); GoHome();
        }
        void GoHome() { if (!working) return; working = false; if (lookouts != null) lookouts.Busy.Remove(carrier); if (!carrier.isDead && carrier.enemyState == EnemyState.Patrol) carrier.StartRoute(home); else carrier.waypoints = home; }
        Load Next() { foreach (var l in loads) if (!l.placed) return l; return null; }

        void Update()
        {
            if (watch == null || carrier == null || Time.timeScale <= 0) return;
            bool open = watch.Begun(stage);
            if (comesWithTruck) foreach (var l in loads) { bool show = open || l.placed || watch.TruckDistance > 0; if (l.item.gameObject.activeSelf != show) l.item.gameObject.SetActive(show); }
            if (watch.IsDone(settledAfter) || watch.IsRestoring && watch.IsDone(stage) || open && comesWithTruck && carrier.isDead && !watch.Watching) { if (Next() != null) Settle(); else GoHome(); return; }
            if (!open) return;
            bool alert = carrier.isDead || carrier.IsBeingExecuted || !carrier.gameObject.activeInHierarchy || carrier.enabled && carrier.enemyState != EnemyState.Patrol && carrier.enemyState != EnemyState.Idle;
            if (alert) { if (Now != Phase.None) LetGo(); return; }
            if (!carrier.enabled || !agent.enabled || !agent.isOnNavMesh) return;
            clock += Time.deltaTime;
            switch (Now)
            {
                case Phase.None:
                    job = Next(); if (job == null) { GoHome(); return; }
                    if (!working) { working = true; home = carrier.waypoints; if (lookouts != null) lookouts.Busy.Add(carrier); }
                    pick.transform.position = job.pickAt; drop.transform.position = job.dropAt; pick.idleDuration = 9999; drop.idleDuration = .2f; carrier.StartRoute(new[] { pick, drop }); Now = Phase.ToPick; break;
                case Phase.ToPick:
                    if (!At(job.pickAt)) { facing = carrier.transform.eulerAngles.y; clock = 0; break; }
                    facing = Mathf.MoveTowardsAngle(facing, job.pickYaw, 260 * Time.deltaTime);
                    if (Mathf.Abs(Mathf.DeltaAngle(facing, job.pickYaw)) > 1 || !watch.Allows(stage, job.at)) break;
                    Now = Phase.Lift; clock = 0; Held = job.item; Held.SetParent(null, true); liftFrom = Held.position; liftTurn = Held.rotation;
                    // Held square to the body, whichever side of it he stands at.
                    float yaw = Mathf.Round(Mathf.DeltaAngle(facing, liftTurn.eulerAngles.y) / 90) * 90; heldTurn = Quaternion.Euler(0, yaw, 0); Gun(true); break;
                case Phase.Lift:
                    if (clock < LiftSeconds) break; Now = Phase.ToDrop; walked = 0; swaySpeed = -.55f; drop.idleDuration = 9999; pick.idleDuration = 0; break;
                case Phase.ToDrop:
                    if (!At(job.dropAt)) { walked += Time.deltaTime; if (walked > .5f) pick.idleDuration = .2f; facing = carrier.transform.eulerAngles.y; clock = 0; break; }
                    facing = Mathf.MoveTowardsAngle(facing, job.dropYaw, 260 * Time.deltaTime); if (Mathf.Abs(Mathf.DeltaAngle(facing, job.dropYaw)) > 1) break;
                    Now = Phase.Put; clock = 0; thud = false; putEnd = PutLength(); putFrom = Held.position; putTurn = Held.rotation; break;
                case Phase.Put:
                    if (clock < putEnd) break; Held = null; Gun(false); Place(job); job = null; Now = Phase.None; break;
            }
        }
        // He is startled or falls: the load lands where he stands, and he can take it up again from there.
        void LetGo()
        {
            if (Held != null) { var p = Floor + Ahead * 1.5f; job.item = Held; job.rest = new Vector3(p.x, Floor.y, p.z); job.dropped = true; job.pickAt = carrier.transform.position; job.pickYaw = facing; }
            Held = null; Now = Phase.None; job = null; Gun(false);
        }
        void Gun(bool onBack)
        {
            if (onBack)
            {
                var w = carrier.GetComponent<Weapon>(); if (gun != null || w == null || w.origin == null || w.origin.parent == null || w.origin.parent == carrier.transform) return;
                Transform B(HumanBodyBones b) => body.GetBoneTransform(b); var back = B(HumanBodyBones.UpperChest); if (back == null) back = B(HumanBodyBones.Chest); if (back == null) back = B(HumanBodyBones.Spine);
                Transform sl = B(HumanBodyBones.LeftUpperArm), sr = B(HumanBodyBones.RightUpperArm), neck = B(HumanBodyBones.Neck), low = B(HumanBodyBones.Spine); if (neck == null) neck = B(HumanBodyBones.Head);
                var mesh = w.origin.parent.GetComponentInChildren<MeshFilter>(); if (back == null || mesh == null || sl == null || sr == null || neck == null || low == null) return;
                gun = w.origin.parent; gunParent = gun.parent; gunPlace = gun.localPosition; gunTurn = gun.localRotation; gun.SetParent(back, true);
                if (fitted) { gun.localPosition = slungPlace; gun.localRotation = slungTurn; return; }
                // Measured in the frame of his own chest, which the rifle pose has turned away from where he faces.
                var up = (neck.position - low.position).normalized; var ahead = Vector3.Cross(sr.position - sl.position, up).normalized; var look = Quaternion.LookRotation(ahead, up); var middle = (sl.position + sr.position) / 2 - up * .28f;
                // The surface of his back, clothes and vest included.
                var baked = new Mesh(); var points = new System.Collections.Generic.List<Vector3>(); var depth = new System.Collections.Generic.List<float>();
                foreach (var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>()) { if (!skin.enabled || skin.sharedMesh == null) continue; skin.BakeMesh(baked, false); baked.GetVertices(points); var m = skin.localToWorldMatrix; foreach (var v in points) { var d = Quaternion.Inverse(look) * (m.MultiplyPoint3x4(v) - middle); if (Mathf.Abs(d.x) < .3f && Mathf.Abs(d.y) < .35f && d.z < 0) depth.Add(-d.z); } }
                Destroy(baked); depth.Sort(); float surface = depth.Count > 0 ? depth[(int)(depth.Count * .9f)] : .3f;
                // Its longest side runs across his back, its flat side lies against it.
                var size = Vector3.Scale(mesh.sharedMesh.bounds.size, mesh.transform.lossyScale); size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)); int longest = 0, thin = 0; for (int i = 1; i < 3; i++) { if (size[i] > size[longest]) longest = i; if (size[i] < size[thin]) thin = i; }
                Vector3 Axis(int i) => mesh.transform.rotation * (i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward);
                gun.rotation = Quaternion.LookRotation(look * new Vector3(.55f, .83f, 0), look * Vector3.back) * Quaternion.Inverse(Quaternion.LookRotation(Axis(longest), Axis(thin))) * gun.rotation;
                gun.position += middle + look * new Vector3(0, 0, -(surface + size[thin] / 2 - .04f)) - mesh.transform.TransformPoint(mesh.sharedMesh.bounds.center);
                slungPlace = gun.localPosition; slungTurn = gun.localRotation; fitted = true;
            }
            else if (gun != null) { if (gunParent != null) { gun.SetParent(gunParent, true); gun.localPosition = gunPlace; gun.localRotation = gunTurn; } gun = null; }
        }

        void LateUpdate()
        {
            if (carrier == null || Time.timeScale <= 0) return;
            foreach (var l in loads) if (l.dropped && l.item != Held) { l.item.position = Vector3.MoveTowards(l.item.position, l.rest, 6 * Time.deltaTime); if (l.item.position == l.rest) l.dropped = false; }
            if (carrier.isDead || Now == Phase.None || body == null || !body.isHuman) { weight = crouch = 0; return; }
            bool stands = Now == Phase.Lift || Now == Phase.Put || At(Now == Phase.ToPick ? job.pickAt : job.dropAt); if (stands) carrier.transform.rotation = Quaternion.Euler(0, facing, 0); else facing = carrier.transform.eulerAngles.y;
            if (Held == null) return;
            var turn = Quaternion.Euler(0, facing, 0); var held = Floor + turn * new Vector3(0, holdHeight, holdAhead); var heldRotation = turn * heldTurn;
            // The load hangs in his arms like a weight on a spring, set moving by his own steps.
            var hipBone = body.GetBoneTransform(HumanBodyBones.Hips); float hip = hipBone.position.y; if (Now == Phase.Lift) { hipLevel = hip; sway = swaySpeed = 0; }
            else { float dt = Mathf.Min(Time.deltaTime, .03f); hipLevel = Mathf.Lerp(hipLevel, hip, dt * 2); swaySpeed += ((hip - hipLevel - sway) * 130 - swaySpeed * 10) * dt; sway = Mathf.Clamp(sway + swaySpeed * dt, -.12f, .12f); }
            held.y += sway;
            if (Now == Phase.Lift)
            {
                float k = clock / LiftSeconds, reach = S(0, .38f, k), rise = S(.42f, 1, k); weight = reach; crouch = reach * (1 - rise) * Low(liftFrom.y); Held.SetPositionAndRotation(Vector3.Lerp(liftFrom, held, rise), Quaternion.Slerp(liftTurn, heldRotation, rise));
            }
            else if (Now == Phase.ToDrop) { weight = 1; crouch = 0; Held.SetPositionAndRotation(held, heldRotation); }
            else if (Now == Phase.Put)
            {
                PutDown(turn);
            }
            Pose(turn);
        }
        // Three ways to let go, each with weight: shoved onto a truck, set on the ground, or thrown.
        bool Shoves => Final(job).y > 1.5f;
        bool Throws => !Shoves && Final(job).y > .4f;
        const float Heave = .36f, Above = .2f, Bounce = .1f, Down = .62f, Swing = .34f, Flight = .55f;
        static readonly float Fall = Mathf.Sqrt(2 * Above / Gravity);
        void Shove(out float distance, out float push, out float glide) { distance = Vector3.Distance(job.edge, Final(job)); float size = Mathf.Sqrt(distance / 2.3f); push = .3f * size; glide = .58f * size; }
        float PutLength() { if (Shoves) { Shove(out _, out float push, out float glide); return Heave + Fall + Bounce + push + glide + .15f; } return Throws ? Swing + Flight + .25f : Down + .6f; }
        void PutDown(Quaternion turn)
        {
            float t = clock; var end = Final(job); var endTurn = FinalTurn(job, putTurn); Vector3 at; var round = putTurn; crouch = 0; weight = 1;
            if (Shoves)
            {
                Shove(out float distance, out float push, out float glide); var over = job.edge + Vector3.up * Above; float tilt = 0;
                // Heaved up over the edge, still moving when he lets it drop.
                if (t < Heave) { float k = t / Heave; k = k * k * (2.2f - 1.2f * k); at = Vector3.Lerp(putFrom, over, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .1f; tilt = -9 * k; crouch = .12f * Mathf.Sin(t / Heave * Mathf.PI); }
                else if ((t -= Heave) < Fall) { at = over + Vector3.down * Gravity * t * t / 2; tilt = -9 * (1 - t / Fall * .5f); }
                else if ((t -= Fall) < Bounce) { Knock(job.edge, 1); float k = t / Bounce; at = job.edge + Vector3.up * Mathf.Sin(k * Mathf.PI) * .035f; tilt = -4.5f * (1 - k) * (1 - k); }
                else
                {
                    // He pushes: it speeds up. He lets go: friction alone brings it to rest.
                    t -= Bounce; float top = 2 * distance / (push + glide), gone; if (t < push) gone = top / push * t * t / 2; else { float s = Mathf.Min(t - push, glide); gone = top * push / 2 + top * s - top / glide * s * s / 2; }
                    float k = Mathf.Clamp01(gone / distance); at = Vector3.Lerp(job.edge, end, k); round = Quaternion.Slerp(putTurn, endTurn, k); crouch = .3f * S(0, push, t) * (1 - S(push, push + .35f, t)); weight = 1 - S(push * .8f, push + .22f, t);
                }
                round = Quaternion.AngleAxis(tilt, turn * Vector3.right) * round;
            }
            else if (Throws)
            {
                // Swung back once, then a free flight under gravity.
                var release = putFrom + turn * new Vector3(0, .35f, .35f); if (t < Swing) { float k = t / Swing; at = Vector3.Lerp(putFrom, release, k * k) + turn * new Vector3(0, -.22f, -.2f) * Mathf.Sin(k * Mathf.PI); crouch = .25f * Mathf.Sin(k * Mathf.PI); }
                else { t = Mathf.Min(t - Swing, Flight); at = Vector3.Lerp(release, end, t / Flight) + Vector3.up * Gravity / 2 * t * (Flight - t); round = Quaternion.Slerp(putTurn, endTurn, t / Flight); weight = 1 - S(0, .15f, t); if (t >= Flight) Knock(end, .8f); }
            }
            else
            {
                // Lowered under control; the last hand's breadth falls.
                float slip = .09f, fall = Mathf.Sqrt(2 * slip / Gravity); if (t < Down) { float k = S(0, Down, t); at = Vector3.Lerp(putFrom, end + Vector3.up * slip, k); round = Quaternion.Slerp(putTurn, endTurn, k); crouch = k * Low(end.y); }
                else { t -= Down; at = end + Vector3.up * Mathf.Max(0, slip - Gravity * t * t / 2); round = endTurn; if (t >= fall) Knock(end, .7f); crouch = (1 - S(.12f, .6f, t)) * Low(end.y); weight = 1 - S(fall, fall + .2f, t); }
            }
            Held.SetPositionAndRotation(at, round);
        }
        void Knock(Vector3 at, float loud)
        {
            if (thud) return; thud = true;
            if (knock == null)
            {
                knock = new GameObject("Thud").AddComponent<AudioSource>(); knock.transform.SetParent(transform, false); knock.playOnAwake = false; knock.spatialBlend = .8f; knock.minDistance = 8; knock.maxDistance = 45; knock.rolloffMode = AudioRolloffMode.Linear;
                const int rate = 22050, n = rate / 4; var data = new float[n]; var dice = new System.Random(3); float low = 0; for (int i = 0; i < n; i++) { float s = i / (float)rate; low += ((float)dice.NextDouble() * 2 - 1 - low) * .16f; data[i] = (Mathf.Sin(2 * Mathf.PI * (62 + 50 * Mathf.Exp(-s * 40)) * s) * .7f + low * .9f) * Mathf.Exp(-s * 22); }
                var clip = AudioClip.Create("Thud", n, 1, rate, false); clip.SetData(data, 0); knock.clip = clip;
            }
            knock.transform.position = at; knock.volume = .7f * loud; knock.pitch = Random.Range(.9f, 1.1f); knock.Play();
        }
        static float Low(float height) => Mathf.Clamp01((1.5f - height) / 1.5f);
        void Pose(Quaternion turn)
        {
            Transform B(HumanBodyBones b) => body.GetBoneTransform(b);
            var hips = B(HumanBodyBones.Hips); var spine = B(HumanBodyBones.Spine); Transform fl = B(HumanBodyBones.LeftFoot), fr = B(HumanBodyBones.RightFoot);
            if (crouch > .001f && hips != null && spine != null && fl != null && fr != null)
            {
                Vector3 l = fl.position, r = fr.position; hips.position += Vector3.down * .85f * crouch - turn * Vector3.forward * .3f * crouch; spine.rotation = Quaternion.AngleAxis(34 * crouch, turn * Vector3.right) * spine.rotation;
                CinematicWalk.Reach(B(HumanBodyBones.LeftUpperLeg), B(HumanBodyBones.LeftLowerLeg), fl, l); CinematicWalk.Reach(B(HumanBodyBones.RightUpperLeg), B(HumanBodyBones.RightLowerLeg), fr, r);
            }
            // The walk is made for a rifle and turns the shoulders. With a load he faces it.
            Transform chest = B(HumanBodyBones.Chest), sl = B(HumanBodyBones.LeftUpperArm), sr = B(HumanBodyBones.RightUpperArm); if (chest == null) chest = spine;
            if (chest != null && sl != null && sr != null) { var across = sr.position - sl.position; across.y = 0; chest.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(across, turn * Vector3.right, Vector3.up) * weight, Vector3.up) * chest.rotation; }
            Miss = 0; var middle = Held.position + Vector3.up * grip;
            foreach (int s in new[] { -1, 1 })
            {
                var hand = B(s < 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand); if (hand == null) continue; var goal = middle + turn * new Vector3(s * half, 0, -back);
                CinematicWalk.Reach(B(s < 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm), B(s < 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm), hand, Vector3.Lerp(hand.position, goal, weight)); if (weight >= 1) Miss = Mathf.Max(Miss, Vector3.Distance(hand.position, goal));
            }
        }
        void OnDisable() { Gun(false); }
    }
}
