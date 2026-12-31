using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for VEIL OF MIST: three coloured lights that lead the way, their sounds, the person under the green one, the car in the cutscene and the papers one can read again.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class MistSite : MonoBehaviour
    {
        public const string Red = "red-light", Amber = "amber-light", Cross = "cross-road", Green = "green-light", Log = "signal-log";
        public enum Blink { Slow, Pairs, Steady }
        [System.Serializable] public sealed class Landmark
        {
            public string stageId; public Transform lamp; public Blink blink; public Color color = Color.white; [Tooltip("Drawn only while the lamp burns.")] public Renderer[] shine = System.Array.Empty<Renderer>(); [Tooltip("Soft pictures that always face the camera.")] public Transform[] halos = System.Array.Empty<Transform>();
            [System.NonSerialized] public AudioSource sound; [System.NonSerialized] public float power; [System.NonSerialized] public bool lit;
        }
        [System.Serializable] public sealed class Paper { public string stageId; public GameObject page; }

        public MissionFlowController flow; public GuardLookouts lookouts; public MissionLightRules rules; public MissionMasteryTracker mastery; public ArmouredCar car;
        public Landmark[] lights = System.Array.Empty<Landmark>();
        [Tooltip("How far the glow of a lamp reaches through the fog.")] public float glowReach = 85f, soundReach = 30f, lostSeconds = 90f;
        public Vector3 wayOut; public float farSide = 63.4f, grace = 10f;
        [Header("Looks")] public Canvas eyeCanvas, glowCanvas; public RawImage eye, glowPicture; public Texture eyeOpen, eyeShut; public Light glow; public Transform[] sheets = System.Array.Empty<Transform>(); public GameObject[] torches = System.Array.Empty<GameObject>(); public NPCController[] torchBearers = System.Array.Empty<NPCController>(); public Material rim;
        [Header("Yaaz")] public Animator yaaz, standIn, stagedYaaz, stagedStandIn; public AnimationClip waiting; public MissionClosingSequence meeting; public NPCController watcher; public Vector3 watcherPost;
        [Header("The road")] public MissionClosingSequence amberScene; public float carFrom = 146f, carTo = 100f, carSceneAt = 6f;
        [Header("Papers")] public TMP_Text[] named = System.Array.Empty<TMP_Text>(); public Canvas log; public Button logOpen, logClose; public GameObject logPanel; public Paper[] papers = System.Array.Empty<Paper>();

        public string PlayerName { get; private set; } = "AHMED";
        public string Contact { get; private set; } = "YAAZ";
        public int Turns { get; private set; }
        float lost, best = 9999, turnTime = -1; string wanted = ""; bool began, met, carPlaced; PlayableGraph idle; AudioSource still, wind; RawImage[] glowing; Vector3[] sheetAt; TMP_Text[] lines; PlayerCameraOrbit orbit;

        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        Vector3 Here => flow.player.transform.position;
        // The task that is open now. A light or the way out has none.
        MissionStage Task => flow.stages.FirstOrDefault(s => s.required && s.condition == MissionCondition.Interact && flow.State(s.objectiveId) == ObjectiveState.Active);
        /// <summary>Where the player should be looking just now.</summary>
        public Vector3 Next => Task != null ? Task.destination.position : !Done(Red) ? lights[0].lamp.position : !Done(Amber) ? lights[1].lamp.position : !Done(Green) ? lights[2].lamp.position : wayOut;

        static AudioClip Clip(string name, float seconds, System.Func<float, float> wave, int blend = 0)
        {
            const int rate = 22050; int n = (int)(rate * seconds); var data = new float[n + blend]; for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)rate);
            for (int i = 0; i < blend; i++) data[i] = Mathf.Lerp(data[n + i], data[i], i / (float)blend); var clip = AudioClip.Create(name, n, 1, rate, false); clip.SetData(data.Take(n).Select(v => Mathf.Clamp(v, -1, 1)).ToArray(), 0); return clip;
        }
        AudioSource Source(GameObject on, AudioClip clip, float volume, float reach)
        {
            var s = on.AddComponent<AudioSource>(); s.clip = clip; s.loop = true; s.playOnAwake = false; s.volume = volume; if (reach > 0) { s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 3; s.maxDistance = reach; s.dopplerLevel = 0; } return s;
        }
        void Awake()
        {
            foreach (var c in new[] { eyeCanvas, glowCanvas, log }) if (c != null) c.gameObject.SetActive(false); if (logPanel != null) logPanel.SetActive(false); sheetAt = sheets.Select(s => s.position).ToArray();
            var dice = new System.Random(15); float D() => (float)dice.NextDouble() * 2 - 1; float a = 0, b = 0;
            wind = Source(gameObject, Clip("Morning air", 8, t => { a += (D() - a) * .04f; b += (a - b) * .06f; return b * (1.6f + .7f * Mathf.Sin(t * .8f)); }, 3000), .45f, 0); still = Source(gameObject, Clip("Radio static", 3, t => D() * .22f * (.75f + .25f * Mathf.Sin(t * 41)), 600), 0, 0);
            // A drip and a creak, a relay that clicks, a sign that buzzes.
            var drip = Clip("Drip and creak", 5, t => { float v = 0; foreach (float at in new[] { .4f, 1.9f, 2.25f, 4.1f }) { float q = t - at; if (q > 0 && q < .2f) v += Mathf.Sin(2 * Mathf.PI * (900 + 2600 * q) * q) * Mathf.Exp(-q * 26) * .55f; } float c = t - 2.8f; if (c > 0 && c < 1) v += Mathf.Sin(2 * Mathf.PI * (180 + 50 * Mathf.Sin(c * 5)) * c) * .2f * (Mathf.Sin(c * 62) > .1f ? 1 : .15f) * Mathf.Sin(Mathf.PI * c); return v; });
            var clicks = Clip("Relay", 2.4f, t => { float v = 0; foreach (float at in new[] { 0f, .22f, .44f, .66f }) { float q = t - at; if (q >= 0 && q < .05f) v += D() * Mathf.Exp(-q * 120) * .8f + Mathf.Sin(2 * Mathf.PI * 1400 * q) * Mathf.Exp(-q * 90) * .4f; } return v; });
            var buzz = Clip("Sign", 2, t => (Mathf.Sin(2 * Mathf.PI * 100 * t) * .3f + Mathf.Sin(2 * Mathf.PI * 200 * t) * .22f + Mathf.Sin(2 * Mathf.PI * 400 * t) * .1f + D() * .05f) * (.8f + .2f * Mathf.Sin(2 * Mathf.PI * 3 * t)));
            for (int i = 0; i < lights.Length; i++) { var hold = new GameObject("Sound of the lamp"); hold.transform.SetParent(transform, false); var p = lights[i].lamp.position; p.y = 2; hold.transform.position = p; lights[i].sound = Source(hold, i == 0 ? drip : i == 1 ? clicks : buzz, i == 2 ? .6f : 1, soundReach); }
        }
        void Start()
        {
            flow.Changed += Changed; var who = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter; if (who != null && !string.IsNullOrEmpty(who.displayName)) PlayerName = who.displayName.ToUpperInvariant().Replace("LT. ", ""); bool same = who != null && who.id == "yaaz"; if (same) Contact = "SOURCE";
            string Fill(string t) => t.Replace("{NAME}", PlayerName).Replace("{CONTACT}", Contact).Replace("{HAND}", same ? "By hand" : "In Yaaz’s handwriting").Replace("AHMED:", (who != null ? who.displayName.ToUpperInvariant() : "AHMED") + ":");
            foreach (var l in named) if (l != null) l.text = Fill(l.text); if (TryGetComponent(out EnvironmentalIntel intel)) foreach (var c in intel.cues) { c.text = Fill(c.text); c.then = c.then.Select(Fill).ToArray(); } if (mastery != null) mastery.narrativeHandoff = Fill(mastery.narrativeHandoff);
            foreach (var (one, other) in new[] { (yaaz, standIn), (stagedYaaz, stagedStandIn) }) { one.gameObject.SetActive(!same); other.gameObject.SetActive(same); } if (same) (yaaz, standIn) = (standIn, yaaz);
            idle = PlayableGraph.Create("Waiting"); var play = AnimationClipPlayable.Create(idle, waiting); play.SetApplyFootIK(true); AnimationPlayableOutput.Create(idle, "Waiting", yaaz).SetSourcePlayable(play); idle.Play();
            lines = flow.interludes.Select(s => s.overlay.transform.Find("Subtitle")?.GetComponentInChildren<TMP_Text>(true)).Where(t => t != null).ToArray(); orbit = Camera.main != null ? Camera.main.GetComponent<PlayerCameraOrbit>() : null;
            if (logOpen != null) logOpen.onClick.AddListener(() => ShowLog(!logPanel.activeSelf)); if (logClose != null) logClose.onClick.AddListener(() => ShowLog(false));
            if (rim != null) foreach (var g in lookouts.guards) foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true)) s.sharedMaterials = s.sharedMaterials.Append(rim).ToArray();
            glowing = new RawImage[lights.Length]; for (int i = 0; i < lights.Length; i++) { glowing[i] = i == 0 ? glowPicture : Instantiate(glowPicture, glowPicture.transform.parent); glowing[i].color = Color.clear; }
        }
        void OnDestroy() { if (flow != null) flow.Changed -= Changed; if (idle.IsValid()) idle.Destroy(); }
        void Changed() { if (Done(Green) && yaaz != null && !meeting.IsPlaying && meeting.ReadyToComplete) yaaz.gameObject.SetActive(false); }
        public void ShowLog(bool on) { logPanel.SetActive(on); foreach (var p in papers) p.page.SetActive(p.stageId == "" || Done(p.stageId)); }

        void Update()
        {
            if (flow == null || flow.manager == null) return; Lamps(); Opening(); Staging(); Air();
            for (int i = 0; i < torches.Length; i++) { var g = torchBearers[i]; bool on = g != null && !g.isDead && g.gameObject.activeInHierarchy; if (torches[i] != null && torches[i].activeSelf != on) torches[i].SetActive(on); }
            bool playing = flow.Initialized && flow.CanAct; Panels(playing); if (!playing) { turnTime = -1; return; }
            if (!began) { began = true; lookouts.Blind(grace); if (Done(Green)) { met = true; yaaz.gameObject.SetActive(false); } if (Done(Amber) && !carPlaced) DriveAway(); }
            if (flow.State(Cross) == ObjectiveState.Active && Here.z > farSide) flow.stages.First(s => s.objectiveId == Cross).radius = 9000;
            Lost();
        }
        // Ninety seconds without coming nearer: the camera looks once towards the next light, and back.
        void Lost()
        {
            string now = Task != null ? Task.objectiveId : !Done(Red) ? Red : !Done(Amber) ? Amber : !Done(Green) ? Green : "out"; if (now != wanted) { wanted = now; lost = 0; best = 9999; turnTime = -1; }
            float d = Flat(Here, Next); if (d < best - 6) { best = d; lost = 0; } if (lost >= 0) lost += Time.deltaTime; if (lost > lostSeconds) { lost = -1; turnTime = 0; Turns++; }
            if (turnTime < 0 || orbit == null) return; var to = Next - Here; if (!orbit.Guide(Quaternion.LookRotation(new Vector3(to.x, 0, to.z)).eulerAngles.y, Time.deltaTime * 28)) { turnTime = -1; return; } turnTime += Time.deltaTime; if (turnTime > 5) turnTime = -1;
        }

        // ---- Lamps. Each can be told apart without its colour: slow, in pairs, steady.
        public static float Burning(Blink how, float t) => how == Blink.Steady ? 1 : how == Blink.Slow ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Sin(t * 2 * Mathf.PI / 3.2f) * 1.6f + .5f)) : Mathf.Repeat(t, 2.4f) is float q && (q < .22f || q > .44f && q < .66f) ? 1 : 0;
        void Lamps()
        {
            var cam = Camera.main; bool sound = Time.timeScale > 0 && !flow.manager.MissionEnded;
            foreach (var l in lights)
            {
                l.power = l == lights[0] && flow.interludes.Length > 0 && flow.interludes[0].IsPlaying ? 1 : Burning(l.blink, Time.time); bool on = l.power > .05f; if (on != l.lit || Time.frameCount < 3) { l.lit = on; foreach (var r in l.shine) if (r != null) r.enabled = on; }
                if (cam != null) foreach (var h in l.halos) if (h != null) { h.rotation = Quaternion.LookRotation(h.position - cam.transform.position); if (l.blink == Blink.Slow) h.localScale = Vector3.one * Mathf.Lerp(.55f, 1, l.power); }
                if (l.sound.isPlaying != sound) { if (sound) { l.sound.time = l.blink == Blink.Pairs ? Mathf.Repeat(Time.time, 2.4f) : 0; l.sound.Play(); } else l.sound.Pause(); }
            }
            if (sound != wind.isPlaying) { if (sound) wind.Play(); else wind.Pause(); }
        }
        // The camera looks down on the street, so a lamp above the roofs is seen as a glow in the fog at the edge of the picture.
        void EdgeGlow(bool playing)
        {
            if (glowCanvas.gameObject.activeSelf != playing) glowCanvas.gameObject.SetActive(playing); var cam = Camera.main; if (!playing || cam == null) return;
            for (int i = 0; i < lights.Length; i++)
            {
                var l = lights[i]; float d = Flat(Here, l.lamp.position), strength = Done(l.stageId) ? 0 : Mathf.Clamp01((glowReach - d) / 25) * Mathf.Lerp(.95f, .62f, d / glowReach); var v = cam.WorldToViewportPoint(l.lamp.position); bool inside = v.z > 0 && v.x > .02f && v.x < .98f && v.y > .02f && v.y < .96f; if (inside) strength *= .25f;
                var c = l.color; c.a = strength * Mathf.Lerp(.25f, 1, l.power); glowing[i].color = c; var to = Quaternion.Euler(0, -cam.transform.eulerAngles.y, 0) * (l.lamp.position - Here); var e = new Vector2(to.x, to.z).normalized; float k = .56f / Mathf.Max(Mathf.Abs(e.x), Mathf.Abs(e.y)); var at = new Vector2(.5f + e.x * k, .5f + e.y * k); if (inside) at = new Vector2(v.x, v.y);
                var r = glowing[i].rectTransform; r.anchorMin = r.anchorMax = Vector2.Lerp(r.anchorMin, at, 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime));
            }
        }

        // ---- Cutscenes
        void Opening()
        {
            var cine = flow.manager.missionCinematic; float v = 0; if (cine != null && cine.IsBlockingGameplay && cine.opening != null && Time.timeScale > 0) { float t = (float)cine.opening.time; v = t < 8 ? Mathf.Lerp(.55f, .12f, t / 7.5f) : t < 10.2f ? .12f : t < 13.4f ? .5f : Mathf.Lerp(.3f, 0, (t - 13.4f) / 2); }
            still.volume = v; if (v > 0 != still.isPlaying) { if (v > 0) still.Play(); else still.Stop(); }
        }
        void Staging()
        {
            if (amberScene != null && amberScene.IsPlaying) { car.Staged = true; float t = (float)amberScene.director.time; car.Place(Mathf.Lerp(carFrom, carTo, Mathf.Clamp01((t - carSceneAt) / 6)) - car.from.x, false); carPlaced = true; }
            else if (carPlaced && car.Staged) DriveAway();
            if (meeting != null && meeting.IsPlaying)
            {
                if (!met) { met = true; yaaz.gameObject.SetActive(false); if (watcher != null && !watcher.isDead) { watcher.GetComponent<NavMeshAgent>().Warp(watcherPost); watcher.transform.rotation = Quaternion.Euler(0, 20, 0); lookouts.Busy.Add(watcher); } }
                if (watcher != null && !watcher.isDead) { var a = watcher.GetComponent<NavMeshAgent>(); if (a.enabled && a.isOnNavMesh) { a.isStopped = true; a.velocity = Vector3.zero; } watcher.animator.SetFloat("Speed", 0); }
            }
            else if (met && watcher != null && lookouts.Busy.Remove(watcher) && !watcher.isDead) { var a = watcher.GetComponent<NavMeshAgent>(); if (a.enabled && a.isOnNavMesh) a.isStopped = false; watcher.StartRoute(watcher.waypoints); }
        }
        // After the cutscene, and after a retry: the car has just passed and drives away to the west.
        void DriveAway() { carPlaced = true; car.Place(carTo - car.from.x, false); car.Staged = false; }
        void LateUpdate() { if (Contact == "YAAZ" || lines == null) return; foreach (var l in lines) if (l.text.StartsWith("YAAZ:")) l.text = Contact + l.text.Substring(4); }

        // ---- Looks
        void Panels(bool playing)
        {
            EdgeGlow(playing); if (log != null && log.gameObject.activeSelf != playing) { log.gameObject.SetActive(playing); if (!playing) logPanel.SetActive(false); }
            if (eyeCanvas.gameObject.activeSelf != playing) eyeCanvas.gameObject.SetActive(playing); if (!playing || !flow.player.TryGetComponent(out PlayerVisibility seen)) return;
            var t = seen.Lit ? eyeOpen : eyeShut; if (eye.texture != t) eye.texture = t; eye.color = Color.Lerp(new Color(.45f, .62f, .74f, .85f), new Color(1, .84f, .45f, 1), Mathf.InverseLerp(rules.darkSight, 1, seen.SightFactor));
        }
        void Air()
        {
            if (glow != null) glow.transform.position = Here + new Vector3(0, 4.6f, -1.2f);
            for (int i = 0; i < sheets.Length; i++) sheets[i].position = sheetAt[i] + new Vector3(Mathf.Sin(Time.time * .07f + i * 1.7f) * 5, Mathf.Sin(Time.time * .11f + i) * .15f, Mathf.Cos(Time.time * .05f + i * 2.3f) * 2);
        }
    }
}
