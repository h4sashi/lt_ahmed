using TMPro;
using UnityEngine;
using UnityEngine.Playables;

namespace LtAhmed.Missions
{
    // Local staging for LARYNX: overheard clerks, the lockdown search and the two boats.
    // MissionFlowController keeps every objective decision.
    [DefaultExecutionOrder(80)]
    public sealed class LarynxIsland : MonoBehaviour
    {
        [System.Serializable] public sealed class Line { public float start, length; public string words; }
        [System.Serializable] public sealed class Search { public NPCController guard; public Waypoint[] route; }
        [System.Serializable] public sealed class Card { public MissionClosingSequence sequence; public GameObject panel; public float start, end; }
        public MissionFlowController flow;

        [Header("Overheard clerks")]
        public GameObject registerPoint, clerks;
        public PlayableDirector clerkMotion;
        public MissionCinematicController.StagedActor[] clerkStaging = System.Array.Empty<MissionCinematicController.StagedActor>();
        public Line[] overheard = System.Array.Empty<Line>();
        public float listenRange = 17f, waitLoop = 6f;
        public Canvas chatter;
        public TMP_Text chatterLabel;
        public bool Listening { get; private set; }
        public bool ClerksGone { get; private set; }

        [Header("Inspection and lockdown")]
        public GameObject[] decoys = System.Array.Empty<GameObject>();
        public GameObject orderPapers;
        public Search[] search = System.Array.Empty<Search>();
        public Light[] alarms = System.Array.Empty<Light>();
        public MissionClosingSequence courierSequence;
        public GameObject[] launchGuards = System.Array.Empty<GameObject>();
        public bool Lockdown { get; private set; }
        public bool LaunchCrewAshore { get; private set; }

        [Header("Boats and cutscene cards")]
        public Transform westBoat, launch;
        public Vector3 arrivalOffset = new Vector3(0, 0, -46), departureOffset = new Vector3(0, 0, -11);
        public float arrivalSeconds = 7f;
        public Card[] cards = System.Array.Empty<Card>();
        bool alarmRaised;
        Vector3 westMooring, launchMooring;

        void Awake()
        {
            if (westBoat != null) westMooring = westBoat.position;
            if (launch != null) launchMooring = launch.position;
            foreach (var g in launchGuards) if (g != null) g.SetActive(false);
            // Octane's launch is not there until the lockdown brings it in.
            if (launch != null) launch.gameObject.SetActive(false);
            foreach (var a in alarms) if (a != null) a.enabled = false;
            foreach (var c in cards) if (c.panel != null) c.panel.SetActive(false);
            if (registerPoint != null) registerPoint.SetActive(false);
            if (chatter != null) chatter.gameObject.SetActive(false);
        }
        void OnEnable() { if (flow != null) flow.Changed += Refresh; }
        void OnDisable() { if (flow != null) flow.Changed -= Refresh; }
        void Refresh()
        {
            // Whether the right container came first is settled the moment D-17 is opened.
            if (flow.State("inspect-d17") == ObjectiveState.Satisfied) foreach (var d in decoys) if (d != null) d.SetActive(false);
            if (Lockdown || flow.State("transfer-order") != ObjectiveState.Satisfied) return;
            Lockdown = true;
            if (orderPapers != null) orderPapers.SetActive(false);
            if (launch != null) launch.gameObject.SetActive(true);
            foreach (var s in search) if (s.guard != null && !s.guard.isDead) s.guard.waypoints = s.route;
        }
        void Update()
        {
            // The alarm starts after the radio call, not during it.
            if (Lockdown && flow.CanAct) alarmRaised = true;
            if (alarmRaised) for (int i = 0; i < alarms.Length; i++) if (alarms[i] != null) { alarms[i].enabled = true; alarms[i].intensity = Mathf.Lerp(6f, 60f, .5f + .5f * Mathf.Sin(Time.time * 4.5f + i)); }
            if (!LaunchCrewAshore && courierSequence != null && courierSequence.ReadyToComplete)
            {
                LaunchCrewAshore = true;
                foreach (var g in launchGuards) if (g != null) g.SetActive(true);
            }
        }
        void LateUpdate()
        {
            var cine = flow.manager != null ? flow.manager.missionCinematic : null;
            if (westBoat != null)
            {
                bool arriving = cine != null && cine.IsBlockingGameplay && cine.opening != null;
                float t = arriving ? Mathf.InverseLerp(0f, arrivalSeconds, (float)cine.opening.time) : 1f;
                westBoat.position = westMooring + arrivalOffset * (1f - t);
            }
            if (launch != null && flow.closing != null)
                launch.position = launchMooring + (flow.closing.IsPlaying ? departureOffset * Mathf.InverseLerp(0f, (float)flow.closing.director.duration, (float)flow.closing.director.time) : Vector3.zero);
            foreach (var c in cards)
            {
                bool show = c.sequence != null && c.sequence.IsPlaying && c.sequence.director.time >= c.start && c.sequence.director.time < c.end;
                if (c.panel != null && c.panel.activeSelf != show) c.panel.SetActive(show);
            }
            Overhear();
        }
        void Overhear()
        {
            if (ClerksGone || clerkMotion == null) return;
            bool play = flow.CanAct, near = play && flow.State("yard-register") == ObjectiveState.Active &&
                (flow.player.transform.position - registerPoint.transform.position).sqrMagnitude < listenRange * listenRange;
            if (!Listening && near) { Listening = true; clerkMotion.time = 0; }
            // Until somebody is close enough to hear, the pair just keep talking.
            if (!Listening && clerkMotion.time > waitLoop) clerkMotion.time = 0;
            MissionCinematicController.EvaluateStaging(clerkMotion, clerkStaging, System.Array.Empty<MissionCinematicController.StagedShot>());
            string words = "";
            float now = (float)clerkMotion.time;
            if (Listening && play) foreach (var l in overheard) if (now >= l.start && now < l.start + l.length) words = l.words;
            if (chatter != null && chatter.gameObject.activeSelf != (words != "")) chatter.gameObject.SetActive(words != "");
            if (words != "") chatterLabel.text = words;
            if (Listening && now >= clerkMotion.duration - .1f)
            {
                ClerksGone = true; clerkMotion.Stop(); clerks.SetActive(false); registerPoint.SetActive(true);
                if (chatter != null) chatter.gameObject.SetActive(false);
            }
        }
    }
}
