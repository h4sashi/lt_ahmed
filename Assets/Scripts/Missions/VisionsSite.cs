using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Local staging for VISIONS & VAPOUR: lamps that can be switched off, the few real lights, the rain, the board and the clearing team.
    // MissionFlowController keeps every objective decision; nothing here can fail the mission.
    [DefaultExecutionOrder(80)]
    public sealed class VisionsSite : MonoBehaviour
    {
        public const string Duty = "duty-sheet", Order = "burned-order", Photo = "photograph", Found = "clues-found", Rebuild = "rebuild-incident", Leave = "leave-quietly", Out = "leave-the-building", Patch = "torn-patch", Lamp = "lamp-", Wrong = "wrong-order", South = "south-way";
        public static readonly string[] Clues = { Duty, Order, Photo };

        // One lamp on the site. Without a stage it cannot be switched off.
        [System.Serializable] public sealed class SiteLamp { public string stageId = ""; public LightZone zone; public Transform bulb, handle; public GameObject[] shine = System.Array.Empty<GameObject>(); public GameObject dark; public Color color = Color.white; public float power = 24; public bool On => zone == null || zone.on; }

        public MissionFlowController flow; public GuardLookouts lookouts; public MissionLightRules rules; public MissionInteractionPrompt prompt; public MissionMasteryTracker mastery; public IncidentBoard board; public SiteWork work; public Transform boardAt;

        [Header("Light")]
        public SiteLamp[] lamps = System.Array.Empty<SiteLamp>();
        [Tooltip("The only moving real lights. Each stands at one of the nearest lamps that still burn.")] public Light[] near = System.Array.Empty<Light>(); public float lampReach = 24f;
        [Tooltip("Faint and cool, always over the player.")] public Light glow; float glowPower;
        [Tooltip("A thin cold edge round every guard, so he can be told from the dark behind him.")] public Material rim; public GameObject[] torches = System.Array.Empty<GameObject>(); public NPCController[] torchBearers = System.Array.Empty<NPCController>();
        [Tooltip("Open in the light, shut in the dark.")] public Canvas eyeCanvas; public RawImage eye; public Texture eyeOpen, eyeShut;

        [Header("The clearing team")]
        public NPCController[] team = System.Array.Empty<NPCController>(); [Tooltip("Where each of them waits before the building is searched.")] public Waypoint[] gather; [Tooltip("Optional corner on the way there, so that nobody cuts through the building.")] public Waypoint[] via = System.Array.Empty<Waypoint>();
        [System.Serializable] public sealed class Round { public Waypoint[] stops; }
        public Round[] search = System.Array.Empty<Round>(); public NPCController watcher; public Round watcherPost; public MissionClosingSequence reportScene; public Transform horn; [Tooltip("No one of the team goes in earlier than this.")] public float fair = 10f; public float grace = 10f;
        public bool Moving { get; private set; }
        public float MoveTime { get; private set; }
        public float FirstInside { get; private set; }
        public int Horns { get; private set; }
        public int Clicks { get; private set; }
        bool[] inside;

        [Header("Photograph")]
        [Tooltip("Nobody finds himself in the picture.")] public RawImage[] photographs = System.Array.Empty<RawImage>(); public Texture photo, photoWithoutRook, photoWithoutTaji;

        [Header("Weather and words")]
        public Transform rain; public float rainHeight = 13f; public Bounds[] roofs = System.Array.Empty<Bounds>(); public MissionClosingSequence[] indoor = System.Array.Empty<MissionClosingSequence>();
        public Vector3 Eye { get; private set; }
        public bool Dry { get; private set; }
        public Canvas messages; public TMP_Text messageLabel; float wordsUntil, waited; bool told, began;
        AudioSource rainSound, once; AudioClip hornClip, click;

        MissionStage Stage(string id) => flow.stages.First(s => s.objectiveId == id);
        bool Done(string id) => flow.State(id) == ObjectiveState.Satisfied;
        static float Flat(Vector3 a, Vector3 b) { a.y = b.y = 0; return (a - b).magnitude; }
        public bool BoardReady => flow.State(Rebuild) == ObjectiveState.Active;

        static AudioClip Clip(string name, float seconds, System.Func<float, float> wave, int blend = 0)
        {
            const int rate = 22050; int n = (int)(rate * seconds); var data = new float[n + blend]; for (int i = 0; i < data.Length; i++) data[i] = wave(i / (float)rate);
            for (int i = 0; i < blend; i++) data[i] = Mathf.Lerp(data[n + i], data[i], i / (float)blend); var clip = AudioClip.Create(name, n, 1, rate, false); clip.SetData(data.Take(n).Select(v => Mathf.Clamp(v, -1, 1)).ToArray(), 0); return clip;
        }
        void Awake()
        {
            if (messages != null) messages.gameObject.SetActive(false); if (eyeCanvas != null) eyeCanvas.gameObject.SetActive(false); if (glow != null) { glowPower = glow.intensity; glow.intensity = 0; } foreach (var l in near) l.intensity = 0; inside = new bool[team.Length];
            var dice = new System.Random(13); float low = 0, lower = 0, rough = 0;
            rainSound = gameObject.AddComponent<AudioSource>(); rainSound.clip = Clip("Rain on concrete", 7, t => { float d = (float)dice.NextDouble() * 2 - 1; low += (d - low) * .36f; lower += (low - lower) * .05f; return low * .28f + lower * .7f + (dice.NextDouble() < .0016 ? d * .35f : 0); }, 1200); rainSound.loop = true; rainSound.playOnAwake = false; rainSound.volume = .30f;
            once = gameObject.AddComponent<AudioSource>(); once.playOnAwake = false;
            hornClip = Clip("Truck horn", .8f, t => { float d = (float)dice.NextDouble() * 2 - 1; rough += (d - rough) * .1f; float v = 0; foreach (var f in new[] { 233f, 294f }) for (int h = 1; h < 6; h++) v += Mathf.Sin(2 * Mathf.PI * f * h * t) / h; return (v * .17f + rough * .1f) * Mathf.Clamp01(t / .04f) * Mathf.Clamp01((.8f - t) / .15f); });
            click = Clip("Switch", .25f, t => ((float)dice.NextDouble() * 2 - 1) * .6f * Mathf.Exp(-t * 90) + Mathf.Sin(2 * Mathf.PI * 640 * t) * .5f * Mathf.Exp(-t * 45));
        }
        void Start()
        {
            flow.Changed += Changed; string id = flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter?.id;
            var picture = id == "rook" ? photoWithoutRook : id == "taji" ? photoWithoutTaji : photo; foreach (var p in photographs) if (p != null) p.texture = picture;
            // What the player's own character says in a scene can be read again on the card.
            var name = MissionCinematicCharacter.SpeakerName(gameObject); if (!string.IsNullOrEmpty(name) && TryGetComponent(out EnvironmentalIntel intel)) foreach (var c in intel.cues) c.text = c.text.Replace("AHMED:", name.ToUpperInvariant() + ":");
            if (prompt != null) { prompt.extraOffer = () => BoardReady && !board.IsOpen && Flat(flow.player.transform.position, boardAt.position) < 3 ? "Open the board" : null; prompt.extraPress = () => board.Open(this); }
            if (rim != null) foreach (var g in lookouts.guards) foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) s.sharedMaterials = s.sharedMaterials.Append(rim).ToArray();
        }
        void OnDestroy() { if (flow != null) flow.Changed -= Changed; }

        // After a retry everything that was done before the save is simply in place: no sound and nobody comes to look.
        void Changed()
        {
            foreach (var l in lamps)
            {
                if (l.stageId == "" || !l.zone.on || !Done(l.stageId)) continue; l.zone.on = false; foreach (var g in l.shine) if (g != null) g.SetActive(false); if (l.dark != null) l.dark.SetActive(true); if (l.handle != null) l.handle.localRotation = Quaternion.Euler(35, 0, 0);
                if (!began) continue; Clicks++; once.PlayOneShot(click, .8f); Sounds.MakeSound(new Sound(flow.player.transform.position, 8, Sound.SoundType.Interesting, 0, 4f));
            }
            if (mastery != null && !Clues.Any(c => c != Photo && Done(c)) && Done(Photo)) mastery.extraAchieved = true;
        }
        void Update()
        {
            if (flow == null || flow.manager == null) return; Weather(); Lights(); // It rains in the opening too.
            for (int i = 0; i < torches.Length; i++) { var g = torchBearers[i]; bool on = g != null && !g.isDead && g.gameObject.activeInHierarchy; if (torches[i] != null && torches[i].activeSelf != on) torches[i].SetActive(on); }
            bool playing = flow.Initialized && flow.CanAct; Panels(playing); if (!playing) return;
            var here = flow.player.transform.position; if (!began) { began = true; lookouts.Blind(Done(Found) ? 5 : grace); if (Done(Found)) told = true; }
            if (!told && lamps.Any(l => l.zone != null && Flat(l.bulb.position, here) < 13)) { told = true; Say("Guards see less far in the dark.", 7); }
            if (flow.State(Rebuild) != ObjectiveState.Satisfied || reportScene != null && !reportScene.ReadyToComplete) return;
            if (!Moving) { Moving = true; Send(); } MoveTime += Time.deltaTime; if (Horns < 2 && MoveTime > Horns * 1.1f) { Horns++; if (horn != null) AudioSource.PlayClipAtPoint(hornClip, Vector3.Lerp(here, horn.position, .35f) + Vector3.up * 2, .9f); if (Horns == 2) Say("GUARD (RADIO): Yard's done. Control building next.", 7); }
            Searching();
        }
        void Send()
        {
            for (int i = 0; i < team.Length; i++) if (team[i] != null && !team[i].isDead) team[i].StartRoute(i < via.Length && via[i] != null ? new[] { via[i], gather[i] } : new[] { gather[i] });
            if (watcher != null && !watcher.isDead) watcher.StartRoute(watcherPost.stops);
        }
        // They come together outside the south door, and only then go in.
        void Searching()
        {
            if (MoveTime < fair) return; for (int i = 0; i < team.Length; i++) { var g = team[i]; if (inside[i] || g == null || g.isDead || g.enemyState != EnemyState.Patrol || Flat(g.transform.position, gather[i].transform.position) > 2.4f) continue; inside[i] = true; if (FirstInside == 0) FirstInside = MoveTime; g.StartRoute(search[i].stops); }
        }
        public void Solved(int tries) { if (mastery != null && tries > 0) mastery.narrativeHandoff += " The board took " + (tries + 1) + " tries."; Stage(Rebuild).radius = 900f; }
        public void WrongOrder() { var s = Stage(Wrong); s.radius = 900f; }

        void Panels(bool playing)
        {
            if (messages != null) { bool speak = playing && Time.time < wordsUntil; if (messages.gameObject.activeSelf != speak) messages.gameObject.SetActive(speak); }
            if (eyeCanvas == null) return; if (eyeCanvas.gameObject.activeSelf != playing) eyeCanvas.gameObject.SetActive(playing); if (!playing || !flow.player.TryGetComponent(out PlayerVisibility seen)) return;
            var t = seen.Lit ? eyeOpen : eyeShut; if (eye.texture != t) eye.texture = t; float k = Mathf.InverseLerp(rules.darkSight, 1, seen.SightFactor); eye.color = Color.Lerp(new Color(.45f, .62f, .74f, .85f), new Color(1, .84f, .45f, 1), k);
        }
        void Lights()
        {
            var at = Eye; bool playing = flow.CanAct; if (glow != null) { glow.transform.position = flow.player.transform.position + new Vector3(0, 4.4f, -1.2f); glow.intensity = Mathf.MoveTowards(glow.intensity, playing ? glowPower : 0, glowPower * 3 * Time.deltaTime); }
            // A light moves only while it is out, so the change is never seen.
            var want = lamps.Where(l => l.On && l.bulb != null).OrderBy(l => Flat(l.bulb.position, at)).Take(near.Length).ToList();
            var free = near.Where(q => !want.Any(l => (l.bulb.position - q.transform.position).sqrMagnitude < .01f)).ToList(); var open = want.Where(l => !near.Any(q => (l.bulb.position - q.transform.position).sqrMagnitude < .01f)).ToList();
            foreach (var q in near) { var l = want.FirstOrDefault(w => (w.bulb.position - q.transform.position).sqrMagnitude < .01f); float to = l == null ? 0 : l.power * Mathf.Clamp01((lampReach - Flat(l.bulb.position, at)) / 6); if (l != null) q.color = l.color; q.intensity = Mathf.MoveTowards(q.intensity, to, 60 * Time.deltaTime); }
            for (int i = 0; i < free.Count && i < open.Count; i++) if (free[i].intensity <= .01f) free[i].transform.position = open[i].bulb.position;
        }
        bool Roofed(Vector3 p) { foreach (var b in roofs) if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z) return true; return false; }
        // Rain falls only round whoever is being watched.
        void Weather()
        {
            bool on = Time.timeScale > 0 && !flow.manager.MissionEnded; if (on != rainSound.isPlaying) { if (on) rainSound.Play(); else rainSound.Pause(); }
            bool scene = !flow.CanAct && !flow.manager.MissionEnded; Dry = scene ? indoor.Any(s => s != null && s.IsPlaying) : Roofed(flow.player.transform.position); if (rain != null && rain.gameObject.activeSelf == Dry) rain.gameObject.SetActive(!Dry); rainSound.volume = Mathf.MoveTowards(rainSound.volume, Dry ? .14f : .30f, Time.deltaTime * .4f);
            var cam = Camera.main; if (cam == null) return; var f = cam.transform.forward; f.y = 0; f = f.sqrMagnitude > .01f ? f.normalized : Vector3.forward; var at = scene ? cam.transform.position + f * 11 : flow.player.transform.position + f * 2; at.y = 0; Eye = at;
            if (rain != null) rain.position = at + Vector3.up * (scene ? Mathf.Max(rainHeight, cam.transform.position.y + 8) : rainHeight) + (scene ? f * 13 : Vector3.zero);
        }
        public void Say(string text, float length) { wordsUntil = Time.time + length; if (messageLabel != null) messageLabel.text = text; }
    }
}
