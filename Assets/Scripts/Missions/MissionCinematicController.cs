using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;

namespace LtAhmed.Missions
{
    // Opt-in scene component. The existing mission manager owns failure, success and time.
    [DefaultExecutionOrder(50)]
    public sealed class MissionCinematicController : MonoBehaviour
    {
        public GameManager manager;
        public PlayerScript player;
        [Tooltip("Operatives whose name this mission keeps secret. Their lines stay credited to Ahmed.")]
        public string[] withheldSpeakers=System.Array.Empty<string>();
        public NPCController[] guards;
        public PlayableDirector opening;
        [Tooltip("Optional: a short fight the player takes part in, before the opening plays.")]
        public OpeningFight fight;
        [Tooltip("Zero: the fight comes before the opening. Otherwise the opening halts at this second for the fight, and goes on from Resume At.")]
        public float fightAt, resumeAt;
        [Tooltip("The line under MISSION FAILED when the fight is lost.")]
        public string lostLine="The guards outside the fence stopped you";
        [Tooltip("Off: the player cannot leave this opening early. A retry from the checkpoint still does not repeat it.")]
        public bool skippable=true;
        public GameObject stagedActors;
        [Tooltip("The staged player role to replace with the active gameplay character. Defaults to the first staged actor in older scenes.")]
        public Animator playerActor;
        [Tooltip("Optional arrival scenery. Can remain visible throughout gameplay when Keep Opening Scenery Enabled is selected.")]
        public GameObject openingScenery;
        public bool keepOpeningSceneryEnabled;
        [Tooltip("Enable the scene's existing fog during the opening, then disable it when gameplay resumes. Fog values are unchanged.")]
        public bool fogDuringOpening;
        [Tooltip("Let guards continue their existing patrol routes during this opening. Perception and weapons remain paused.")]
        public bool allowOpeningPatrols;
        [Tooltip("Seconds the camera takes to travel from the last shot to the gameplay view.")]
        public float handoverSeconds=.65f;
        [Tooltip("The camera swings around the player during that time, keeping them in the frame.")]
        public bool handoverAroundPlayer;
        public Canvas overlay;
        public TMP_Text subtitle;
        public CinemachineVirtualCamera[] shots;
        [System.Serializable] public sealed class StagedActor
        {
            public Animator animator;
            public Vector3 start, end, euler;
            public float moveStart=8, moveEnd=10;
            public bool groundFeet;
            public float seatedHeadHeight;
            public AnimationCurve soleCorrection = AnimationCurve.Constant(0,28,0);
            // Optional authored trajectory avoids frame-by-frame support-foot switching.
            public AnimationCurve groundedRootHeight;
            public AnimationCurve xPosition, zPosition, yaw;
            [System.NonSerialized] public MissionCinematicGrounding runtimeGrounding;
            [System.NonSerialized] public bool externalMovement;
        }
        [System.Serializable] public sealed class StagedShot
        {
            public CinemachineVirtualCamera camera;
            public Animator actor;
            public HumanBodyBones focusBone=HumanBodyBones.Chest;
            public Vector3 offset;
        }
        public StagedShot[] shotStaging=System.Array.Empty<StagedShot>();
        public StagedActor[] actorStaging = System.Array.Empty<StagedActor>();
        // Timeline drives the verified humanoid pose; world staging is applied after root motion.
        // This also makes Editor previews and runtime use the same stage coordinates.
        public void EvaluateStaging()
        {
            EvaluateStaging(opening,actorStaging,shotStaging);
        }
        public static void EvaluateStaging(PlayableDirector director,StagedActor[] actors,StagedShot[] cameras)
        {
            if(director==null)return;
            float time=(float)director.time;
            foreach(var actor in actors) {
                if(actor.animator==null||actor.externalMovement)continue;
                var t=actor.animator.transform;
                var position=Vector3.Lerp(actor.start,actor.end,Mathf.InverseLerp(actor.moveStart,actor.moveEnd,time));
                if(actor.xPosition!=null && actor.xPosition.length>0)position.x=actor.xPosition.Evaluate(time);
                if(actor.zPosition!=null && actor.zPosition.length>0)position.z=actor.zPosition.Evaluate(time);
                var rotation=actor.euler;if(actor.yaw!=null && actor.yaw.length>0)rotation.y=actor.yaw.Evaluate(time);
                t.SetPositionAndRotation(position,Quaternion.Euler(rotation));
                if(actor.runtimeGrounding!=null && actor.groundFeet)actor.runtimeGrounding.Ground(actor.start.y);
                else if(actor.groundedRootHeight!=null && actor.groundedRootHeight.length>0) {
                    var grounded=t.position;grounded.y=actor.groundedRootHeight.Evaluate(time);t.position=grounded;
                }
                else if(actor.groundFeet && actor.animator.isHuman) {
                    var left=actor.animator.GetBoneTransform(HumanBodyBones.LeftFoot);var right=actor.animator.GetBoneTransform(HumanBodyBones.RightFoot);
                    if(left!=null && right!=null)t.position+=Vector3.up*(actor.start.y+.12f-Mathf.Min(left.position.y,right.position.y)+(actor.soleCorrection!=null?actor.soleCorrection.Evaluate(time):0));
                }
                if(actor.seatedHeadHeight>0 && actor.animator.isHuman) {
                    var head=actor.animator.GetBoneTransform(HumanBodyBones.Head);
                    if(head!=null)t.position+=Vector3.up*(actor.seatedHeadHeight-head.position.y);
                }
            }
            foreach(var shot in cameras)if(shot.camera!=null && shot.actor!=null && shot.actor.isHuman) {
                var bone=shot.actor.GetBoneTransform(shot.focusBone);if(bone==null)continue;
                var target=bone.position;shot.camera.transform.SetPositionAndRotation(target+shot.offset,Quaternion.LookRotation(-shot.offset));
            }
        }
        void LateUpdate(){if(IsBlockingGameplay && started && (fight==null || !fight.Running))EvaluateStaging();}
        public bool IsBlockingGameplay { get; private set; } = true;
        public int RestoreCount { get; private set; }
        readonly Dictionary<Canvas,bool> hud = new Dictionary<Canvas,bool>();
        readonly Dictionary<Renderer,bool> playerVisuals = new Dictionary<Renderer,bool>();
        readonly Dictionary<Behaviour,bool> drivers = new Dictionary<Behaviour,bool>();
        readonly Dictionary<NPCController,bool> guardEnabled = new Dictionary<NPCController,bool>();
        readonly Dictionary<NavMeshAgent,bool> guardStopped = new Dictionary<NavMeshAgent,bool>();
        readonly List<PatrolStride> strides = new List<PatrolStride>();
        CinemachineBrain brain;
        TakedownSilhouettes silhouettes;
        PlayerCameraOrbit orbit;
        bool started, restored, brainEnabled, playerEnabled, agentStopped;
        NavMeshAgent agent;
        Vector3 cameraPosition;
        Quaternion cameraRotation;
        float cameraFov;
        void Awake(){IsBlockingGameplay=true;if(fogDuringOpening)RenderSettings.fog=true;}
        void Start()
        {
            if(manager==null || player==null || opening==null){Debug.LogError("Unbound mission cinematic.",this);enabled=false;return;}
            started=true;
            silhouettes=new TakedownSilhouettes();
            var camera=Camera.main;
            if(camera!=null){cameraPosition=camera.transform.position;cameraRotation=camera.transform.rotation;cameraFov=camera.fieldOfView;brain=camera.GetComponent<CinemachineBrain>();orbit=camera.GetComponent<PlayerCameraOrbit>();}
            if(orbit!=null)orbit.SuspendForCinematic(this);
            if(brain!=null){brainEnabled=brain.enabled;brain.enabled=true;}
            foreach(var canvas in gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Canvas>(true)))
                // The failure screen is already made and see-through. Switched off here, it could not appear when the fight is lost.
                if(canvas!=overlay && !canvas.transform.IsChildOf(overlay.transform) && (manager.FailureView==null || !canvas.transform.IsChildOf(manager.FailureView.transform))){hud[canvas]=canvas.enabled;canvas.enabled=false;}
            foreach(var pause in gameObject.scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PauseScript>(true))){drivers[pause]=pause.enabled;pause.enabled=false;}
            playerEnabled=player.enabled;player.SetCombatPaused(true);
            agent=player.GetComponent<NavMeshAgent>();
            if(agent!=null && agent.enabled && agent.isOnNavMesh){agentStopped=agent.isStopped;agent.isStopped=true;}
            foreach(var r in player.GetComponentsInChildren<Renderer>(true)){playerVisuals[r]=r.enabled;r.enabled=false;}
            foreach(var guard in guards)if(guard!=null){guardEnabled[guard]=guard.enabled;guard.SetInvestigationPaused(true);guard.enabled=allowOpeningPatrols&&guardEnabled[guard];
                if(guard.enabled)strides.Add(guard.gameObject.AddComponent<PatrolStride>());
                var navigation=guard.GetComponent<NavMeshAgent>();if(navigation!=null&&navigation.enabled&&navigation.isOnNavMesh){guardStopped[navigation]=navigation.isStopped;if(!allowOpeningPatrols)navigation.isStopped=true;}
                foreach(var sensor in guard.GetComponentsInChildren<Behaviour>(true))if(sensor is FieldOfView || sensor is TriggerSound || sensor is Weapon){drivers[sensor]=sensor.enabled;sensor.enabled=false;}
                var weapon=guard.GetComponent<Weapon>();if(weapon!=null)weapon.StopShooting();}
            GuardAlertCoordinator.SetScenePaused(gameObject.scene,true);
            if(stagedActors!=null)stagedActors.SetActive(true);
            PrepareCharacter();
            if(openingScenery!=null)openingScenery.SetActive(true);
            overlay.gameObject.SetActive(true);overlay.enabled=true;
            opening.stopped+=Stopped;
            awaiting=fight!=null && fight.isActiveAndEnabled && fightAt>0;
            if(awaiting || !StartFight())opening.Play();
        }
        // The opening still has a fight ahead of it.
        bool awaiting;
        bool StartFight()
        {
            if(fight==null || !fight.isActiveAndEnabled || !fight.Begin(player,PlayOpening,LoseFight))return false;
            if(brain!=null)brain.enabled=false;if(stagedActors!=null)stagedActors.SetActive(false);SkipButton(false);return true;
        }
        void SkipButton(bool on){foreach(var b in overlay.GetComponentsInChildren<UnityEngine.UI.Button>(true))b.gameObject.SetActive(on);}
        // The fight has shown the player going down. Its last picture stays behind the failure screen.
        void LoseFight(string reason){if(restored)return;manager.TryFailMission(reason,new[]{lostLine});if(brain!=null)brain.enabled=false;}
        void PlayOpening()
        {
            if(restored)return;
            if(brain!=null)brain.enabled=true;
            if(stagedActors!=null)stagedActors.SetActive(true);
            SkipButton(true);if(resumeAt>opening.time)opening.time=resumeAt;
            opening.Play();
        }
        bool characterPrepared;
        public void PrepareCharacter()
        {
            if(characterPrepared || player==null)return;
            var entry=player.GetComponent<CharacterActivator>()?.ActiveCharacter;
            if(entry==null)return;
            if(playerActor==null && actorStaging.Length>0)playerActor=actorStaging[0].animator;
            playerActor=MissionCinematicCharacter.Bind(opening,playerActor,entry,actorStaging,shotStaging,
                GetComponentsInChildren<MissionCinematicWorldAction>(true));
            characterPrepared=true;
        }
        void Update()
        {
            if(IsBlockingGameplay && started && manager.MissionEnded)Restore();
            else if(awaiting && IsBlockingGameplay && opening.time>=fightAt){awaiting=false;opening.Pause();if(!StartFight())PlayOpening();}
            else if(skippable && IsBlockingGameplay && (fight==null || !fight.Running) && Input.GetKeyDown(KeyCode.Space))Skip();
        }
        // Skipping leads to the fight, not past it.
        public void Skip(){if(awaiting && started && IsBlockingGameplay){opening.time=Mathf.Max((float)opening.time,fightAt);return;}SkipAll();}
        /// <summary>Ends the opening at once, with everything still in it. For a retry from the checkpoint.</summary>
        public void SkipAll(){if(started && IsBlockingGameplay){awaiting=false;opening.Stop();Restore();}}
        void Stopped(PlayableDirector source){if(source==opening)Restore();}
        void Restore()
        {
            if(restored)return;restored=true;RestoreCount++;
            if(fight!=null)fight.Cancel();
            foreach(var stride in strides)if(stride!=null){stride.enabled=false;Destroy(stride);}strides.Clear();
            if(fogDuringOpening)RenderSettings.fog=false;
            if(opening!=null){opening.stopped-=Stopped;opening.Stop();}
            if(stagedActors!=null)stagedActors.SetActive(false);
            if(openingScenery!=null&&!keepOpeningSceneryEnabled)openingScenery.SetActive(false);
            foreach(var shot in shots)if(shot!=null)shot.gameObject.SetActive(false);
            if(overlay!=null)overlay.gameObject.SetActive(false);
            if(subtitle!=null)subtitle.text="";
            foreach(var r in playerVisuals)if(r.Key!=null)r.Key.enabled=r.Value;
            IsBlockingGameplay=false;
            silhouettes?.Dispose();silhouettes=null;
            if(manager!=null && manager.MissionEnded){
                if(allowOpeningPatrols){foreach(var guard in guardEnabled.Keys)if(guard!=null)guard.enabled=false;foreach(var navigation in guardStopped.Keys)if(navigation!=null&&navigation.enabled&&navigation.isOnNavMesh)navigation.isStopped=true;}
                return;
            }
            foreach(var entry in hud)if(entry.Key!=null)entry.Key.enabled=entry.Value;
            foreach(var entry in drivers)if(entry.Key!=null)entry.Key.enabled=entry.Value;
            foreach(var entry in guardEnabled)if(entry.Key!=null){entry.Key.enabled=entry.Value;entry.Key.SetInvestigationPaused(false);}
            // Live patrols still own their agent's moving/idle state at handoff.
            if(!allowOpeningPatrols)foreach(var entry in guardStopped)if(entry.Key!=null&&entry.Key.enabled&&entry.Key.isOnNavMesh)entry.Key.isStopped=entry.Value;
            GuardAlertCoordinator.SetScenePaused(gameObject.scene,false);
            if(player!=null){player.enabled=playerEnabled;player.SetCombatPaused(false);}
            if(agent!=null && agent.enabled && agent.isOnNavMesh)agent.isStopped=agentStopped;
            if(brain!=null)brain.enabled=brainEnabled;
            if(orbit!=null)orbit.ResumeFromCinematic(this,handoverSeconds,handoverAroundPlayer);
            else if(Camera.main!=null){Camera.main.transform.SetPositionAndRotation(cameraPosition,cameraRotation);Camera.main.fieldOfView=cameraFov;}
        }
        void OnDisable()
        {
            if(started)Restore();
            else {
                IsBlockingGameplay=false;
                if(openingScenery!=null&&!keepOpeningSceneryEnabled)openingScenery.SetActive(false);
                if(fogDuringOpening)RenderSettings.fog=false;
            }
        }
        void OnDestroy(){if(opening!=null)opening.stopped-=Stopped;}
    }
}
