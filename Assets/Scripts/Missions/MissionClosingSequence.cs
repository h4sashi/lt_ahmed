using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;

namespace LtAhmed.Missions
{
    // Opt-in extraction presentation. Existing MissionFlow/GameManager retain completion authority.
    [DefaultExecutionOrder(50)]
    public sealed class MissionClosingSequence : MonoBehaviour
    {
        public MissionFlowController flow;
        public PlayableDirector director;
        public Canvas overlay;
        public GameObject actors;
        [Tooltip("Optional exterior scenery restored after a successful recovery presentation or Skip.")]
        public GameObject extractionScenery;
        [Tooltip("The staged player role to replace with the active gameplay character. Defaults to the first staged actor in older scenes.")]
        public Animator playerActor;
        public NPCController[] guards;
        public CinemachineVirtualCamera[] cameras;
        public MissionCinematicController.StagedActor[] actorStaging;
        public MissionCinematicController.StagedShot[] shotStaging;
        // Optional recovery presentation; completion still requires a later walk to extraction.
        public string playAfterObjectiveId;
        [Tooltip("Intermediate investigation scenes can play before every required objective is complete.")]
        public bool requiresAllObjectives = true;
        public bool showGameplayPlayer;
        [Tooltip("Guards on patrol keep walking, unseeing, while the scene plays. Anyone else stands still.")]
        public bool allowPatrols;
        [Tooltip("Guards inside this box when the scene starts are hidden and held until it ends. For vehicles. Zero size: off.")]
        public Bounds keepClear;
        readonly List<PatrolStride> strides=new List<PatrolStride>();
        [Tooltip("Optional times at which a new part begins. Skip then goes to the next part, and ends the scene in the last one.")]
        public float[] parts=System.Array.Empty<float>();
        public GameObject[] hideDuringSequence = System.Array.Empty<GameObject>();
        public bool PlaysOnRecovery => !string.IsNullOrEmpty(playAfterObjectiveId);
        public bool IsPlaying { get; private set; }
        public bool ReadyToComplete { get; private set; }
        public int RestoreCount { get; private set; }
        readonly Dictionary<Renderer,bool> visuals=new Dictionary<Renderer,bool>();
        readonly Dictionary<Canvas,bool> hud=new Dictionary<Canvas,bool>();
        readonly Dictionary<Behaviour,bool> drivers=new Dictionary<Behaviour,bool>();
        readonly Dictionary<NavMeshAgent,bool> navigationStates=new Dictionary<NavMeshAgent,bool>();
        readonly Dictionary<GameObject,bool> sceneryStates=new Dictionary<GameObject,bool>();
        PlayerCameraOrbit orbit;
        CinemachineBrain brain;
        bool brainEnabled,agentStopped;
        NavMeshAgent agent;
        TakedownSilhouettes silhouettes;
        public bool Begin(PlayerScript actor)
        {
            if(IsPlaying||ReadyToComplete||flow==null||!flow.CanAct||actor!=flow.player||(requiresAllObjectives&&!flow.RequirementsSatisfied)||director==null)return false;
            if(PlaysOnRecovery ? flow.State(playAfterObjectiveId)!=ObjectiveState.Satisfied : !flow.extraction.Contains(actor))return false;
            IsPlaying=true;silhouettes=new TakedownSilhouettes();flow.player.SetCombatPaused(true);
            agent=actor.GetComponent<NavMeshAgent>();if(agent!=null&&agent.enabled&&agent.isOnNavMesh){agentStopped=agent.isStopped;agent.isStopped=true;}
            var camera=Camera.main;if(camera!=null){orbit=camera.GetComponent<PlayerCameraOrbit>();brain=camera.GetComponent<CinemachineBrain>();}
            if(orbit!=null)orbit.SuspendForCinematic(this);if(brain!=null){brainEnabled=brain.enabled;brain.enabled=true;}
            if(!showGameplayPlayer)foreach(var r in actor.GetComponentsInChildren<Renderer>(true)){visuals[r]=r.enabled;r.enabled=false;}
            foreach(var root in gameObject.scene.GetRootGameObjects()){
                foreach(var canvas in root.GetComponentsInChildren<Canvas>(true))if(canvas!=overlay){hud[canvas]=canvas.enabled;canvas.enabled=false;}
                foreach(var pause in root.GetComponentsInChildren<PauseScript>(true)){drivers[pause]=pause.enabled;pause.enabled=false;}
            }
            foreach(var guard in guards)if(guard!=null){drivers[guard]=guard.enabled;guard.SetInvestigationPaused(true);
                bool inTheWay=keepClear.size!=Vector3.zero&&keepClear.Contains(new Vector3(guard.transform.position.x,keepClear.center.y,guard.transform.position.z));
                if(inTheWay)foreach(var r in guard.GetComponentsInChildren<Renderer>(true)){visuals[r]=r.enabled;r.enabled=false;}
                bool walks=allowPatrols&&!inTheWay&&guard.enabled&&!guard.isDead&&guard.enemyState==EnemyState.Patrol;guard.enabled=walks;
                if(allowPatrols&&!guard.isDead&&guard.gameObject.activeInHierarchy&&guard.GetComponent<PatrolStride>()==null){var stride=guard.gameObject.AddComponent<PatrolStride>();stride.still=!walks;strides.Add(stride);}
                var weapon=guard.GetComponent<Weapon>();if(weapon!=null)weapon.StopShooting();
                var navigation=guard.GetComponent<NavMeshAgent>();if(!walks&&navigation!=null&&navigation.enabled&&navigation.isOnNavMesh){navigationStates[navigation]=navigation.isStopped;navigation.isStopped=true;}
                foreach(var sensor in guard.GetComponentsInChildren<Behaviour>(true))if(sensor is FieldOfView||sensor is TriggerSound||sensor is Weapon){drivers[sensor]=sensor.enabled;sensor.enabled=false;}}
            GuardAlertCoordinator.SetScenePaused(gameObject.scene,true);
            foreach(var scenery in hideDuringSequence)if(scenery!=null){sceneryStates[scenery]=scenery.activeSelf;scenery.SetActive(false);}
            actors.SetActive(true);PrepareCharacter();foreach(var c in cameras)c.gameObject.SetActive(true);overlay.gameObject.SetActive(true);overlay.enabled=true;
            director.stopped+=Stopped;director.time=0;director.Play();return true;
        }
        // A checkpoint taken after this scene must not play it again.
        internal void MarkPlayed(){if(!IsPlaying)ReadyToComplete=true;}
        bool characterPrepared;
        public void PrepareCharacter()
        {
            if(characterPrepared || showGameplayPlayer || flow==null || flow.player==null)return;
            var entry=flow.player.GetComponent<CharacterActivator>()?.ActiveCharacter;
            if(entry==null)return;
            if(playerActor==null && actorStaging!=null && actorStaging.Length>0)playerActor=actorStaging[0].animator;
            playerActor=MissionCinematicCharacter.Bind(director,playerActor,entry,actorStaging,shotStaging,
                GetComponentsInChildren<MissionCinematicWorldAction>(true));
            characterPrepared=true;
        }
        void Update(){if(IsPlaying){if(flow.manager.MissionEnded)Restore(false);else if(Input.GetKeyDown(KeyCode.Space))Skip();}}
        void LateUpdate(){if(IsPlaying)MissionCinematicController.EvaluateStaging(director,actorStaging,shotStaging);}
        public void Skip()
        {
            if(!IsPlaying)return;
            foreach(var part in parts)if(director.time<part){director.time=part;director.Evaluate();return;}
            Restore(true);
        }
        void Stopped(PlayableDirector source){if(IsPlaying)Restore(true);}
        void Restore(bool complete)
        {
            if(!IsPlaying)return;IsPlaying=false;RestoreCount++;
            foreach(var stride in strides)if(stride!=null){stride.enabled=false;Destroy(stride);}strides.Clear();
            director.stopped-=Stopped;director.Stop();actors.SetActive(false);foreach(var c in cameras)c.gameObject.SetActive(false);overlay.gameObject.SetActive(false);
            foreach(var r in visuals)if(r.Key!=null)r.Key.enabled=r.Value;visuals.Clear();
            foreach(var scenery in sceneryStates)if(scenery.Key!=null)scenery.Key.SetActive(scenery.Value);sceneryStates.Clear();
            silhouettes?.Dispose();silhouettes=null;
            if(flow.manager.MissionEnded)return;
            foreach(var c in hud)if(c.Key!=null)c.Key.enabled=c.Value;foreach(var d in drivers)if(d.Key!=null)d.Key.enabled=d.Value;
            foreach(var n in navigationStates)if(n.Key!=null&&n.Key.enabled&&n.Key.isOnNavMesh)n.Key.isStopped=n.Value;
            foreach(var guard in guards)if(guard!=null)guard.SetInvestigationPaused(false);GuardAlertCoordinator.SetScenePaused(gameObject.scene,false);
            flow.player.SetCombatPaused(false);if(agent!=null&&agent.enabled&&agent.isOnNavMesh)agent.isStopped=agentStopped;
            if(brain!=null)brain.enabled=brainEnabled;if(orbit!=null)orbit.ResumeFromCinematic(this,.4f);
            if(complete){ReadyToComplete=true;if(extractionScenery!=null)extractionScenery.SetActive(true);if(PlaysOnRecovery)flow.RefreshExtractionAvailability();else flow.TryExtract(flow.extraction,flow.player);}
        }
        void OnDisable(){if(IsPlaying)Restore(false);}
    }
}
