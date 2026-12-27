using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for SILENT WHIRLWIND: binoculars, the three watched events, wind and dry leaves, the truck, and the no-contact rule.
    // MissionFlowController keeps every objective decision.
    [DefaultExecutionOrder(300)]
    public sealed class WhirlwindWatch : MonoBehaviour
    {
        public const string Edge = "reach-edge", Records = "watch-records", Packs = "watch-packs", Follow = "follow-truck", Beds = "watch-beds", Log = "logbook", NearHides = "near-hides";
        [System.Serializable] public sealed class Hide { public Transform spot; public bool near; public float seconds = 14f; public Renderer[] cover = System.Array.Empty<Renderer>(); }
        [System.Serializable] public sealed class Mover { public Transform item; public Vector3 from, to; public float at; public bool hiddenBefore; [Tooltip("A guard carries it. See LoadCarrier.")] public bool carried; [System.NonSerialized] public float t; }
        [System.Serializable] public sealed class Event
        {
            public string stageId, hint; public Hide[] hides = System.Array.Empty<Hide>();
            [Tooltip("The ring fills while this is inside the lenses.")] public Transform focus;
            [Tooltip("The scene waits while this guard is away from his work.")] public NPCController actor;
            public Transform[] details = System.Array.Empty<Transform>(); public Mover[] movers = System.Array.Empty<Mover>();
            [System.NonSerialized] public float progress, waited; [System.NonSerialized] public bool tapped, usedNear;
        }
        public MissionFlowController flow;
        public MissionCheckpoint checkpoint;
        public MissionMasteryTracker mastery;
        public MissionCinematicController cinematic;
        public NPCController[] guards = System.Array.Empty<NPCController>();
        public Event[] events = System.Array.Empty<Event>();
        public TMP_FontAsset font;

        [Header("Binoculars")]
        public GameObject binoculars;
        public float raiseSeconds = .5f, lensFov = 27f, yawLimit = 25f, pitchLimit = 10f, focusAngle = 9f, hideRadius = 3.2f, warnSeconds = 4f;

        [Header("Being seen")]
        public float recognitionDelay = 1f;

        [Header("Wind and leaves")]
        public Vector3[] drifts = System.Array.Empty<Vector3>();
        public float driftRadius = 3f, gustSeconds = 6f, gustEvery = 25f, runRange = 12f, walkRange = 8f, crouchRange = 3f;
        public ParticleSystem gust;

        [Header("The truck")]
        public Transform truck;
        public Vector3[] road = System.Array.Empty<Vector3>();
        public int[] stops = System.Array.Empty<int>();
        public float truckSpeed = 3f, stopSeconds = 16f, loseDistance = 36f, loseSeconds = 10f;
        public GameObject headlights;

        [Header("The way out")]
        public NPCController latecomer;
        public float latecomerBlind = 10f;

        [Header("The stranger")]
        public GameObject kenji, standIn;
        [Header("The arrival")]
        public Transform driverSeat;
        public GameObject parkedCar;
        public float seatedHead = 2.75f;
        public TMP_Text[] subtitles = System.Array.Empty<TMP_Text>();

        public bool Watching { get; private set; }
        public Event Current { get; private set; }
        public bool Gusting => gustLeft > 0;
        public bool TruckArrived { get; private set; }
        public float TruckDistance { get; private set; }
        public int NoiseCount { get; private set; }

        static bool retry;
        Hide hide; Camera cam; CinemachineBrain brain; PlayerCameraOrbit orbit; bool brainWas; float fovWas, yaw, pitch, raise, travelled; Vector3 dragFrom; bool dragging;
        readonly Dictionary<Renderer, bool> hidden = new Dictionary<Renderer, bool>();
        FieldOfView[] sight; int[] seenBefore; bool failed, counted, windStarted;
        float gustLeft, gustWait, rustleAt, stopLeft, lostFor, latecomerFor = -1; int nextStop; Vector3 lastPlayer; float playerSpeed;
        float[] along;
        Canvas ui; RawImage lens; RawImage ringBack, ring; Texture2D ringTexture; Button action; TMP_Text actionText, message, mark, warning; RectTransform detailMark; Image plate; string words = ""; float wordsUntil;
        AudioSource leaves, wind;

        MissionStage Stage(string id) { foreach (var s in flow.stages) if (s.objectiveId == id) return s; return null; }
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        bool Active(string id) => flow.State(id) == ObjectiveState.Active;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
        public void Say(string text, float seconds) { if (seconds < 1f && Time.time < wordsUntil - .5f) return; words = text; wordsUntil = Time.time + seconds; }

        void Awake()
        {
            sight = guards.Select(g => g.GetComponent<FieldOfView>()).ToArray(); seenBefore = new int[guards.Length];
            foreach (var s in sight) if (s != null) s.recognitionDelay = recognitionDelay;
            if (latecomer != null) latecomer.gameObject.SetActive(false);
            along = new float[road.Length]; for (int i = 1; i < road.Length; i++) along[i] = along[i - 1] + Vector3.Distance(road[i - 1], road[i]);
            if (truck != null) PlaceTruck();
            foreach (var e in events) foreach (var m in e.movers) { m.t = 0; PlaceMover(m); }
            if (binoculars != null) binoculars.SetActive(false);
            gustWait = gustEvery; BuildUi();
            leaves = Voice("Dry leaves", .5f, false, 1.1f, .35f); wind = Voice("Wind", .35f, true, 6f, .03f);
        }
        void OnEnable() { foreach (var g in guards) if (g != null) g.IncidentConfirmed += Incident; }
        void OnDisable() { foreach (var g in guards) if (g != null) g.IncidentConfirmed -= Incident; if (Watching) Lower(true); }
        void Start()
        {
            // The arrival plays on the first start only. A retry hands over control at once.
            if (retry && cinematic != null) StartCoroutine(SkipOpening()); retry = false;
            var entry = flow.player.GetComponent<CharacterActivator>(); bool same = entry != null && entry.ActiveCharacter != null && entry.ActiveCharacter.id == "kenji";
            playingAsKenji = same; if (kenji != null) kenji.SetActive(!same); if (standIn != null) standIn.SetActive(same);
        }
        bool playingAsKenji;
        System.Collections.IEnumerator SkipOpening() { yield return null; cinematic.Skip(); }
        void Incident(GuardIncident i) { if (i.Evidence != GuardEvidence.Body) Seen(); }
        void Seen()
        {
            if (failed || flow.manager.MissionEnded || flow.manager.CinematicBlocksGameplay) return;
            failed = true; if (Watching) Lower(true); flow.manager.TryFailMission("You were seen.");
        }

        void Update()
        {
            if (flow == null || flow.manager == null) return;
            if (flow.manager.MissionEnded) { if (!flow.manager.MissionSucceeded) retry = true; if (Watching) Lower(true); ui.gameObject.SetActive(false); gust.Stop(); return; }
            bool playing = flow.CanAct || Watching && Time.timeScale > 0;
            Scenes(); OpeningWind();
            if (!flow.Initialized) return;
            if (playing)
            {
                if (!counted) { counted = true; }
                for (int i = 0; i < guards.Length; i++) if (guards[i] != null) { int n = guards[i].PlayerDetectionCount; if (n > seenBefore[i] && !Restoring) { Seen(); return; } seenBefore[i] = n; }
                var p = flow.player.transform.position; playerSpeed = Mathf.Lerp(playerSpeed, Flat(p, lastPlayer) / Mathf.Max(.001f, Time.deltaTime), 10f * Time.deltaTime); lastPlayer = p;
                Wind(p); Leaves(p); Truck(p); Latecomer();
                if (Watching) Look(); else Offer(p);
            }
            Finish();
            ui.gameObject.SetActive(playing);
            if (playing) ShowUi();
        }
        bool Restoring => checkpoint != null && checkpoint.Restoring;

        // ---- Watching
        Event Ready() { foreach (var e in events) if (Active(e.stageId) && !e.tapped) return e; return null; }
        void Offer(Vector3 p)
        {
            var e = Ready(); hide = null;
            if (e != null && !flow.player.IsCarryingBody) foreach (var h in e.hides) if (Flat(p, h.spot.position) < hideRadius) { hide = h; Current = e; }
            if (hide != null && Input.GetKeyDown(KeyCode.E)) Press();
        }
        public void Press()
        {
            if (Watching) { Lower(false); return; }
            if (hide == null || Current == null || !flow.CanAct) return;
            cam = Camera.main; if (cam == null) return;
            Watching = true; HideHud(); raise = 0; yaw = pitch = 0; fovWas = cam.fieldOfView; brain = cam.GetComponent<CinemachineBrain>(); orbit = cam.GetComponent<PlayerCameraOrbit>();
            flow.player.SetCombatPaused(true); flow.player.transform.rotation = hide.spot.rotation;
            var agent = flow.player.GetComponent<UnityEngine.AI.NavMeshAgent>(); if (agent != null && agent.enabled && agent.isOnNavMesh) agent.ResetPath();
        }
        // Through the binoculars only their own button is on the screen: no joystick, no abilities, no pause.
        readonly Dictionary<Canvas, bool> put = new Dictionary<Canvas, bool>();
        void HideHud() { foreach (var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (c != ui && c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && !put.ContainsKey(c)) { put[c] = c.enabled; c.enabled = false; } }
        bool LensUp => Watching && raise >= raiseSeconds;
        void Lower(bool atOnce)
        {
            if (!Watching) return; Watching = false; foreach (var c in put) if (c.Key != null) c.Key.enabled = c.Value; put.Clear();
            foreach (var r in hidden) if (r.Key != null) r.Key.enabled = r.Value; hidden.Clear();
            if (binoculars != null) binoculars.SetActive(false);
            if (cam != null) cam.fieldOfView = fovWas;
            if (lensOn) { lensOn = false; if (brain != null) brain.enabled = brainWas; if (orbit != null) orbit.ResumeFromCinematic(this, atOnce ? 0 : .25f); }
            if (!flow.manager.MissionEnded) flow.player.SetCombatPaused(false);
        }
        bool lensOn;
        void Look()
        {
            raise += Time.deltaTime; if (!LensUp) return;
            if (!lensOn)
            {
                lensOn = true; if (orbit != null) orbit.SuspendForCinematic(this); if (brain != null) { brainWas = brain.enabled; brain.enabled = false; }
                foreach (var r in flow.player.GetComponentsInChildren<Renderer>().Concat(hide.cover).Concat(sight.Where(v => v != null && v.fovMesh != null).SelectMany(v => v.fovMesh.GetComponentsInChildren<Renderer>(true)))) if (r != null && !hidden.ContainsKey(r)) { hidden[r] = r.enabled; r.enabled = false; }
                if (binoculars != null) binoculars.SetActive(false);
            }
            if (Input.GetKeyDown(KeyCode.E) || Mathf.Abs(Input.GetAxisRaw("Horizontal")) > .3f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > .3f) { Lower(false); return; }
            bool down = Input.GetMouseButton(0); var at = Input.mousePosition; bool tap = false;
            if (down && !dragging && Input.GetMouseButtonDown(0) && !OverButton()) { dragging = true; dragFrom = at; travelled = 0; }
            else if (dragging && down) { var d = at - dragFrom; dragFrom = at; travelled += d.magnitude; float k = 60f / Mathf.Max(1, Screen.height); yaw = Mathf.Clamp(yaw - d.x * k, -yawLimit, yawLimit); pitch = Mathf.Clamp(pitch + d.y * k, -pitchLimit, pitchLimit); }
            else if (dragging) { dragging = false; tap = travelled < Screen.height * .02f; }
            var e = Current; bool working = e.actor == null || e.actor.isDead || e.actor.enemyState == EnemyState.Patrol;
            if (working && e.focus != null && Vector3.Angle(cam.transform.forward, e.focus.position + Vector3.up * (e.actor != null && e.focus == e.actor.transform ? 1.8f : 0) - cam.transform.position) < focusAngle) e.progress = Mathf.Min(1, e.progress + Time.deltaTime / hide.seconds);
            if (e.progress >= .75f) { e.waited += Time.deltaTime; if (tap) Tap(at); }
        }
        // Turns the lenses towards a place, within their limits.
        public void Aim(Vector3 point)
        {
            if (hide == null) return; var turn = Quaternion.LookRotation(point - Eye()).eulerAngles; var from = hide.spot.eulerAngles;
            yaw = Mathf.Clamp(Mathf.DeltaAngle(from.y, turn.y), -yawLimit, yawLimit); pitch = Mathf.Clamp(Mathf.DeltaAngle(from.x, turn.x), -pitchLimit, pitchLimit);
        }
        bool OverButton() => RectTransformUtility.RectangleContainsScreenPoint((RectTransform)action.transform, Input.mousePosition);
        public bool Tap(Vector2 screen)
        {
            if (!LensUp || Current.progress < .75f) return false;
            foreach (var d in Current.details) if (d.gameObject.activeInHierarchy) { var s = cam.WorldToScreenPoint(d.position); if (s.z > 0 && Vector2.Distance(s, screen) < Screen.height * .12f) { Current.tapped = true; Current.progress = 1; Current.usedNear = hide.near; Lower(false); return true; } }
            return false;
        }
        // A finished stage is reported through the flow, like every other objective.
        void Finish()
        {
            if (!flow.CanAct) return;
            foreach (var e in events) if (e.tapped && Active(e.stageId)) Stage(e.stageId).radius = 4000f;
            if (TruckArrived && Active(Follow)) Stage(Follow).radius = 4000f;
            if (events.All(e => e.usedNear) && Active(NearHides)) Stage(NearHides).radius = 4000f;
        }
        Vector3 Eye()
        {
            var p = hide.spot.position; return new Vector3(p.x, p.y + 2.7f, p.z);
        }
        void LateUpdate()
        {
            if (playingAsKenji) foreach (var t in subtitles) if (t != null && t.text.Contains("KENJI")) t.text = t.text.Replace("KENJI", "STRANGER");
            Arrival();
            if (!Watching) return;
            if (!LensUp) { Raise(Mathf.SmoothStep(0, 1, raise / raiseSeconds)); return; }
            var look = hide.spot.eulerAngles; cam.transform.SetPositionAndRotation(Eye(), Quaternion.Euler(look.x + pitch, look.y + yaw, 0)); cam.fieldOfView = lensFov;
        }
        // Hands to the eyes, by the character's own bones, so it fits every operative.
        void Raise(float k)
        {
            var a = flow.player.CharacterAnimator; if (a == null || !a.isHuman) return;
            var head = a.GetBoneTransform(HumanBodyBones.Head); if (head == null) return;
            var f = flow.player.transform; float size = f.lossyScale.y; var eyes = head.position + Vector3.up * .11f * size + f.forward * .16f * size;
            if (binoculars != null) { binoculars.SetActive(k > .35f); binoculars.transform.SetPositionAndRotation(eyes, f.rotation); }
            foreach (int s in new[] { -1, 1 })
            {
                var upper = a.GetBoneTransform(s < 0 ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm); var fore = a.GetBoneTransform(s < 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm); var hand = a.GetBoneTransform(s < 0 ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                if (upper == null || fore == null || hand == null) continue;
                var goal = Vector3.Lerp(hand.position, eyes + f.right * s * .07f * size - Vector3.up * .04f * size, k);
                float l1 = Vector3.Distance(upper.position, fore.position), l2 = Vector3.Distance(fore.position, hand.position); var to = goal - upper.position; float d = Mathf.Clamp(to.magnitude, .01f, (l1 + l2) * .99f); to.Normalize();
                float bend = Mathf.Clamp((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1); var side = Vector3.ProjectOnPlane(Vector3.down + f.right * s * .6f, to).normalized; var elbow = upper.position + to * l1 * bend + side * l1 * Mathf.Sqrt(1 - bend * bend);
                upper.rotation = Quaternion.FromToRotation(fore.position - upper.position, elbow - upper.position) * upper.rotation; fore.rotation = Quaternion.FromToRotation(hand.position - fore.position, upper.position + to * d - fore.position) * fore.rotation;
            }
        }

        // ---- What happens in the clearings
        void Scenes()
        {
            foreach (var e in events)
            {
                bool done = Done(e.stageId), begun = done || Active(e.stageId);
                if (e.stageId == Beds && !TruckArrived && !Done(Follow)) begun = false;
                foreach (var m in e.movers) if (!m.carried) { bool go = begun && (done || e.tapped || e.progress >= m.at); m.t = Mathf.MoveTowards(m.t, go ? 1 : 0, Time.deltaTime * (Restoring ? 100 : .8f)); PlaceMover(m); }
            }
        }
        // For the guards who carry things.
        public bool IsRestoring => Restoring;
        public bool IsDone(string id) => Done(id);
        public bool Begun(string id) => flow.Initialized && (Done(id) || Active(id) && (id != Beds || TruckArrived));
        public bool Allows(string id, float at) { if (Done(id)) return true; foreach (var e in events) if (e.stageId == id) return e.tapped || e.progress >= at; return true; }
        public void Carried(string id, Transform item) { foreach (var e in events) if (e.stageId == id) foreach (var m in e.movers) if (m.item == item) m.t = 1; }
        static void PlaceMover(Mover m)
        {
            if (m.item == null || m.carried) return; bool show = !m.hiddenBefore || m.t > 0; if (m.item.gameObject.activeSelf != show) m.item.gameObject.SetActive(show);
            var to = m.item.parent != null ? m.item.parent.TransformPoint(m.to) : m.to; float k = Mathf.SmoothStep(0, 1, m.t); if (k >= 1) { m.item.position = to; return; }
            m.item.position = Vector3.Lerp(m.from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.4f;
        }

        // The staged operative sits at the wheel. CinematicWalk takes over when he gets out.
        void Arrival()
        {
            bool playing = cinematic != null && cinematic.IsBlockingGameplay && cinematic.opening != null; double t = playing ? cinematic.opening.time : 99;
            if (parkedCar != null && parkedCar.activeSelf == t < 14) parkedCar.SetActive(t >= 14);
            if (!playing || t >= 10 || driverSeat == null || cinematic.playerActor == null) return;
            var a = cinematic.playerActor; a.transform.SetPositionAndRotation(driverSeat.position, driverSeat.rotation);
            if (a.isHuman) { var head = a.GetBoneTransform(HumanBodyBones.Head); if (head != null) a.transform.position += Vector3.up * (seatedHead - head.position.y); }
        }

        // ---- Wind and leaves
        void OpeningWind()
        {
            if (cinematic == null || !cinematic.IsBlockingGameplay || cinematic.opening == null || gust == null) return;
            double t = cinematic.opening.time; bool blow = t > 5 && t < 14 || t > 24 && t < 33; var at = t < 14 ? new Vector3(178, 0, 34) : new Vector3(96, 0, 54);
            gust.transform.position = at + new Vector3(-16, 7, 0); if (blow != gust.isEmitting) { if (blow) gust.Play(); else gust.Stop(); }
        }
        void Wind(Vector3 p)
        {
            if (!windStarted) { if (Done(Edge) || drifts.Length > 0 && Flat(p, drifts[0]) < 8f) { windStarted = true; gustWait = 0; } else { if (gust.isEmitting) gust.Stop(); return; } }
            if (gustLeft > 0) { gustLeft -= Time.deltaTime; if (gustLeft <= 0) { gustWait = gustEvery - gustSeconds; gust.Stop(); } }
            else { gustWait -= Time.deltaTime; if (gustWait <= 0) { gustLeft = gustSeconds; gust.Play(); wind.Play(); if (!Done(Records)) Say("WIND. Nobody can hear you in the leaves while it blows.", 5f); } }
            gust.transform.position = p + new Vector3(-16, 7, 0);
        }
        void Leaves(Vector3 p)
        {
            if (Watching || playerSpeed < .4f || Time.time < rustleAt) return;
            foreach (var d in drifts) if (Flat(p, d) < driftRadius)
            {
                rustleAt = Time.time + .45f; leaves.panStereo = 0; leaves.pitch = Random.Range(.85f, 1.2f); leaves.Play();
                if (!Gusting) { NoiseCount++; Sounds.MakeSound(new Sound(p, playerSpeed > 5f ? runRange : playerSpeed > 2.4f ? walkRange : crouchRange, Sound.SoundType.Interesting, 0, 5f)); if (!Done(Records)) Say("DRY LEAVES ARE LOUD. Go round, or wait for the wind.", 3f); }
                return;
            }
        }

        // ---- The truck
        void PlaceTruck()
        {
            if (road.Length < 2) return;
            Vector3 On(float d) { int i = 1; while (i < road.Length - 1 && along[i] < d) i++; return Vector3.LerpUnclamped(road[i - 1], road[i], Mathf.InverseLerp(along[i - 1], along[i], d)); }
            float end = along[road.Length - 1]; var at = On(TruckDistance); var ahead = On(Mathf.Min(end, TruckDistance + 3)) - On(Mathf.Max(0, TruckDistance - 3)); ahead.y = 0;
            truck.SetPositionAndRotation(at, Quaternion.LookRotation(ahead));
        }
        void Truck(Vector3 p)
        {
            if (truck == null) return; float end = along[road.Length - 1];
            if (Done(Follow)) { if (!TruckArrived) { TruckArrived = true; TruckDistance = end; PlaceTruck(); } return; }
            if (!Done(Packs) || TruckArrived || checkpoint != null && !checkpoint.IsSaved(Packs)) return;
            float away = Flat(p, truck.position); bool lost = away > loseDistance; lostFor = lost ? lostFor + Time.deltaTime : 0;
            if (lostFor > loseSeconds) Say("You're losing it. The truck waits at its next stop.", .4f);
            if (stopLeft > 0) { if (!lost) stopLeft -= Time.deltaTime; if (headlights != null) headlights.SetActive(true); return; }
            float before = TruckDistance; TruckDistance = Mathf.Min(end, TruckDistance + truckSpeed * Time.deltaTime);
            if (nextStop < stops.Length && before <= along[stops[nextStop]] && TruckDistance >= along[stops[nextStop]]) { TruckDistance = along[stops[nextStop]]; nextStop++; stopLeft = stopSeconds; }
            PlaceTruck(); if (TruckDistance >= end) TruckArrived = true;
        }
        void Latecomer()
        {
            if (latecomer == null || !Done(Beds) || !flow.CanAct) return; var f = latecomer.GetComponent<FieldOfView>();
            if (latecomerFor < 0) { latecomerFor = 0; latecomer.gameObject.SetActive(true); Say("Another guard is coming down the road. Leave by the south or the north path.", 6f); }
            if (latecomerFor < latecomerBlind) { latecomerFor += Time.deltaTime; bool see = latecomerFor >= latecomerBlind; f.enabled = see; if (f.fovMesh != null) f.fovMesh.gameObject.SetActive(see); }
        }

        // ---- Screen
        AudioSource Voice(string title, float volume, bool swell, float seconds, float keep)
        {
            var a = new GameObject(title).AddComponent<AudioSource>(); a.transform.SetParent(transform, false); a.playOnAwake = false; a.volume = volume; a.spatialBlend = 0;
            int rate = 22050, n = (int)(rate * seconds); var data = new float[n]; var dice = new System.Random(7); float low = 0;
            for (int i = 0; i < n; i++) { float t = i / (float)n, noise = (float)dice.NextDouble() * 2 - 1; low += (noise - low) * keep; float shape = Mathf.Sin(t * Mathf.PI); data[i] = low * shape * (swell ? 3.2f : .7f + .3f * Mathf.Sin(t * 70)) ; }
            var c = AudioClip.Create(title, n, 1, rate, false); c.SetData(data, 0); a.clip = c; return a;
        }
        void BuildUi()
        {
            var go = new GameObject("Watching / lenses and warnings", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); go.transform.SetParent(transform, false); ui = go.GetComponent<Canvas>(); ui.renderMode = RenderMode.ScreenSpaceOverlay; ui.sortingOrder = 55;
            var s = go.GetComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1600, 900); s.matchWidthOrHeight = 1;
            lens = Raw("Two round lenses", Lenses()); lens.rectTransform.anchorMin = Vector2.zero; lens.rectTransform.anchorMax = Vector2.one; lens.rectTransform.offsetMin = lens.rectTransform.offsetMax = Vector2.zero;
            ringTexture = new Texture2D(128, 128, TextureFormat.RGBA32, false); ring = Raw("Progress ring", ringTexture); ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(.14f, .15f); ring.rectTransform.sizeDelta = new Vector2(110, 110);
            detailMark = Raw("Detail outline", Circle()).rectTransform; detailMark.sizeDelta = new Vector2(150, 150); detailMark.anchorMin = detailMark.anchorMax = Vector2.zero;
            var back = new GameObject("Message plate", typeof(RectTransform), typeof(Image)); back.transform.SetParent(go.transform, false); plate = back.GetComponent<Image>(); plate.color = new Color(.025f, .05f, .07f, .8f); plate.raycastTarget = false; plate.rectTransform.anchorMin = new Vector2(.26f, .205f); plate.rectTransform.anchorMax = new Vector2(.74f, .265f); plate.rectTransform.offsetMin = plate.rectTransform.offsetMax = Vector2.zero;
            message = Label("Message", 26, new Vector2(.26f, .205f), new Vector2(.74f, .265f)); mark = Label("Suspicion", 90, Vector2.zero, Vector2.zero); mark.color = new Color(1, .3f, .2f); mark.text = "!"; mark.rectTransform.sizeDelta = new Vector2(80, 110);
            warning = Label("Patrol warning", 60, new Vector2(.02f, .42f), new Vector2(.14f, .58f)); warning.color = new Color(1, .27f, .2f);
            var b = new GameObject("Watch button", typeof(RectTransform), typeof(Image), typeof(Button)); b.transform.SetParent(go.transform, false); var r = (RectTransform)b.transform; r.anchorMin = r.anchorMax = new Vector2(.5f, .26f); r.sizeDelta = new Vector2(250, 78); b.GetComponent<Image>().color = new Color(.05f, .08f, .1f, .88f);
            action = b.GetComponent<Button>(); action.navigation = new Navigation { mode = Navigation.Mode.None }; action.onClick.AddListener(Press); actionText = Label("Text", 34, Vector2.zero, Vector2.one); actionText.transform.SetParent(b.transform, false); actionText.rectTransform.offsetMin = actionText.rectTransform.offsetMax = Vector2.zero;
            go.SetActive(false);
        }
        RawImage Raw(string title, Texture2D t) { var g = new GameObject(title, typeof(RectTransform), typeof(RawImage)); g.transform.SetParent(ui.transform, false); var i = g.GetComponent<RawImage>(); i.texture = t; i.raycastTarget = false; return i; }
        TMP_Text Label(string title, float size, Vector2 min, Vector2 max) { var g = new GameObject(title, typeof(RectTransform), typeof(TextMeshProUGUI)); g.transform.SetParent(ui.transform, false); var t = g.GetComponent<TMP_Text>(); if (font != null) t.font = font; t.fontSize = size; t.fontStyle = FontStyles.Bold; t.alignment = TextAlignmentOptions.Center; t.color = new Color(.96f, .92f, .8f); t.raycastTarget = false; t.text = ""; t.rectTransform.anchorMin = min; t.rectTransform.anchorMax = max; t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero; return t; }
        static Texture2D Lenses()
        {
            int w = 480, h = 270; var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var c = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float dy = y - h / 2f, l = Mathf.Sqrt(Mathf.Pow(x - w * .37f, 2) + dy * dy), r = Mathf.Sqrt(Mathf.Pow(x - w * .63f, 2) + dy * dy), e = Mathf.Min(l, r) / (h * .485f); c[y * w + x] = new Color32(4, 6, 10, (byte)(255 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.93f, 1f, e)))); }
            t.SetPixels32(c); t.Apply(); return t;
        }
        static Texture2D Circle()
        {
            int n = 96; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); var c = new Color32[n * n]; for (int i = 0; i < c.Length; i++) { float d = Vector2.Distance(new Vector2(i % n, i / n), Vector2.one * (n / 2f)) / (n / 2f); c[i] = new Color32(255, 214, 110, (byte)(d > .84f && d < .96f ? 255 : 0)); }
            t.SetPixels32(c); t.Apply(); return t;
        }
        int drawn = -1;
        void DrawRing(float k)
        {
            int step = Mathf.RoundToInt(k * 72); if (step == drawn) return; drawn = step; var c = new Color32[128 * 128];
            for (int i = 0; i < c.Length; i++) { float x = i % 128 - 63.5f, y = i / 128 - 63.5f, d = Mathf.Sqrt(x * x + y * y); if (d < 44 || d > 60) continue; float a = Mathf.Repeat(Mathf.Atan2(x, y) / (2 * Mathf.PI), 1); c[i] = a <= k && k > 0 ? new Color32(255, 200, 70, 255) : new Color32(20, 28, 36, 190); }
            ringTexture.SetPixels32(c); ringTexture.Apply();
        }
        void ShowUi()
        {
            var camera = Camera.main; bool up = LensUp; lens.gameObject.SetActive(up); ring.gameObject.SetActive(up); action.gameObject.SetActive(Watching || hide != null);
            var place = (RectTransform)action.transform; place.anchorMin = place.anchorMax = up ? new Vector2(.86f, .12f) : new Vector2(.5f, .3f); actionText.text = Watching ? "STOP" : "WATCH";
            bool outline = false; warning.text = "";
            if (up)
            {
                DrawRing(Current.progress); if (Current.progress >= .75f) Say("Something matters here. " + Current.hint, .4f); else Say("Drag to look. Keep the event inside the lenses.", .4f);
                if (Current.waited > 6f) { var best = Current.details.Where(d => d.gameObject.activeInHierarchy).OrderBy(d => Vector3.Angle(camera.transform.forward, d.position - camera.transform.position)).First(); var s = camera.WorldToScreenPoint(best.position); if (s.z > 0) { outline = true; s.x = Mathf.Clamp(s.x, Screen.width * .14f, Screen.width * .86f); s.y = Mathf.Clamp(s.y, Screen.height * .1f, Screen.height * .9f); detailMark.position = new Vector3(s.x, s.y); } }
                foreach (var g in guards)
                {
                    if (g == null || g.isDead || !g.gameObject.activeInHierarchy || Current.actor == g) continue; var a = g.GetComponent<UnityEngine.AI.NavMeshAgent>(); var v = a.enabled ? a.velocity : Vector3.zero; var to = hide.spot.position - g.transform.position; to.y = 0; float closing = Vector3.Dot(v, to.normalized);
                    if (closing < .3f || to.magnitude > g.GetComponent<FieldOfView>().viewRadius + closing * warnSeconds) continue;
                    bool left = Vector3.Dot(camera.transform.right, -to) < 0; warning.text = left ? "◄" : "►"; warning.rectTransform.anchorMin = new Vector2(left ? .02f : .88f, .42f); warning.rectTransform.anchorMax = new Vector2(left ? .12f : .98f, .58f);
                    if (!leaves.isPlaying) { leaves.panStereo = left ? -.9f : .9f; leaves.pitch = .9f; leaves.Play(); } break;
                }
            }
            detailMark.gameObject.SetActive(outline);
            float worst = 0; int who = -1; for (int i = 0; i < sight.Length; i++) if (sight[i] != null && sight[i].isActiveAndEnabled && sight[i].Suspicion > worst) { worst = sight[i].Suspicion; who = i; }
            mark.gameObject.SetActive(who >= 0);
            if (who >= 0 && camera != null) { var s = camera.WorldToScreenPoint(guards[who].transform.position + Vector3.up * 4.4f); if (s.z < 0) { s.x = Screen.width - s.x; s.y = 0; } mark.transform.position = new Vector3(Mathf.Clamp(s.x, 60, Screen.width - 60), Mathf.Clamp(s.y, 80, Screen.height - 80)); mark.color = Color.Lerp(new Color(1, .8f, .3f), new Color(1, .2f, .12f), worst); }
            message.text = Time.time < wordsUntil ? words : ""; plate.enabled = message.text != "";
        }
    }
}
