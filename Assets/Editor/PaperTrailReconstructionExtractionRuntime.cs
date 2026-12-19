using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

public static partial class PaperTrailReconstruction
{
    static bool documentExtractionOnly;
    static float documentLiveGripError;
    static int documentLiveFrames;
    static void ObserveDocumentGrip(ScriptableRenderContext context,Camera camera)
    {
        if(camera!=Camera.main)return;var action=Object.FindFirstObjectByType<MissionCinematicWorldAction>();
        if(action==null||!action.closing.IsPlaying||action.closing.director.time<1.6)return;
        documentLiveGripError=Mathf.Max(documentLiveGripError,Vector3.Distance(action.documentPalm.position,action.documentGrip.position));documentLiveFrames++;
    }
    static IEnumerator DocumentExtractionScenario()
    {
        yield return Wait(1);var manager=Manager;var flow=manager.authoredMission;var player=flow.player;
        manager.missionCinematic.Skip();yield return Wait(.5f);Suspend(manager.missionCinematic.guards);
        if(exfilSceneryOnly)Check(manager.missionCinematic.openingScenery.activeInHierarchy,"Neighborhood stays enabled during infiltration");
        Check(flow.CanAct&&!flow.TryExtract(flow.extraction,player),"Extraction cannot bypass file objectives");
        Interact(flow,"archive-index");Approach(flow,flow.stages.Single(s=>s.objectiveId=="classified-file"));
        var pickupPosition=player.transform.position;
        Check(flow.TryInteract("classified-file",player),"File interaction starts archive recovery");
        if(audioOnly){yield return Wait(.8f);var voice=flow.closing.director.GetComponent<CinematicDialoguePlayback>();Check(voice.Source.isPlaying&&voice.IsAudible,"Recovery ending mix plays at the archive");}
        if(exfilSceneryOnly)Check(flow.closing.extractionScenery.activeInHierarchy,"Exterior remains enabled during archive recovery");
        Check(flow.closing.IsPlaying&&!flow.extraction.Available&&!manager.MissionEnded,"Recovery blocks extraction and does not end the mission");
        Check(Vector3.Distance(flow.closing.actorStaging[0].start,flow.stages.Single(s=>s.objectiveId=="classified-file").destination.position)<3,"Reading is staged at the archive, not the loading bay");
        documentLiveFrames=0;documentLiveGripError=0;RenderPipelineManager.beginCameraRendering+=ObserveDocumentGrip;
        try{
            bool captured=false;while(flow.closing.IsPlaying){if(!captured&&flow.closing.director.time>=3){RuntimeCapture("document-extraction/runtime-reading",1280,720);captured=true;}yield return null;}
        }finally{RenderPipelineManager.beginCameraRendering-=ObserveDocumentGrip;}
        Check(documentLiveFrames>0&&documentLiveGripError<.005f,"Live rendered document stays attached to the palm ("+documentLiveFrames+" frames, error "+documentLiveGripError+")");
        yield return null;
        RuntimeCapture("document-extraction/runtime-reading-handoff",1280,720);
        if(exfilSceneryOnly)Check(flow.closing.extractionScenery.activeInHierarchy,"Natural outro restores side buildings, streets, vehicles and foliage for extraction");
        Check(flow.closing.ReadyToComplete&&flow.closing.RestoreCount==1&&flow.CanAct&&player.CanAcceptGameplayInput,"Natural reading end restores gameplay once: ready="+flow.closing.ReadyToComplete+", restores="+flow.closing.RestoreCount+", flow="+flow.CanAct+", input="+player.CanAcceptGameplayInput+", ended="+manager.MissionEnded+", cinematic="+manager.CinematicBlocksGameplay+", health="+player.GetComponent<PlayerHealth>().health+", timeScale="+Time.timeScale+", succeeded="+manager.MissionSucceeded+", failed="+manager.MissionFailed+", player="+player.transform.position+", gate="+flow.extraction.GetComponent<Collider>().bounds+", recovery="+flow.closing.PlaysOnRecovery);
        Check(Vector3.Distance(player.transform.position,pickupPosition)<.15f,"Reading returns to the same player position without teleporting");
        yield return Wait(1);
        Check(!manager.MissionEnded&&!flow.ExtractionReached&&Vector3.Distance(player.transform.position,pickupPosition)<.15f,"Player remains in the archive until movement input");
        Check(flow.extraction.GetComponent<Animator>()==null&&flow.extraction.GetComponent<Collider>().bounds.size.x<7&&flow.extraction.transform.lossyScale==Vector3.one,"Animated marker cannot scale the fixed extraction trigger");
        Check(flow.extraction.Available&&flow.extraction.beacon.activeInHierarchy&&flow.extraction.markerRenderers.All(r=>r.enabled),"Extraction perimeter and arrow become visible after reading");
        var guide=flow.extraction.GetComponent<ArrowTrigger>();guide.RefreshGuidance();yield return Wait(.3f);
        var pathLine=Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None).FirstOrDefault(l=>l.name==guide.lineRendererPrefab.name+"(Clone)"&&l.enabled&&l.positionCount>1);
        Check(pathLine!=null,"Existing green LineRenderer guides the player from archive to extraction");
        Check(pathLine.sharedMaterial.color.g>pathLine.sharedMaterial.color.r,"Extraction route uses the existing green material");
        Check((Camera.main.cullingMask&(1<<pathLine.gameObject.layer))==0&&Object.FindFirstObjectByType<MinimapFollow>().GetComponent<Camera>().cullingMask==(Object.FindFirstObjectByType<MinimapFollow>().GetComponent<Camera>().cullingMask|(1<<pathLine.gameObject.layer)),"Green extraction route is visible on the minimap and excluded from gameplay");
        Check(!flow.TryExtract(flow.extraction,player),"Calling extraction from the archive cannot finish the mission");
        RuntimeCapture("document-extraction/runtime-guided-archive",1280,720);
        // Test input drives normal navigation; there is no fixture Warp after pickup.
        player.SetClickToMove(true);var nav=player.GetComponent<NavMeshAgent>();nav.isStopped=false;
        Check(nav.SetDestination(flow.extraction.transform.position),"Normal movement accepts the marked extraction destination");
        float end=Time.time+150;var previous=player.transform.position;float distance=0,maxStep=0;int samples=0;
        var positions=new StringBuilder("time,x,y,z\n");
        while(!manager.MissionEnded&&Time.time<end){
            var current=player.transform.position;float step=Vector3.Distance(previous,current);maxStep=Mathf.Max(maxStep,step);distance+=step;previous=current;
            positions.AppendLine(Time.time+","+current.x+","+current.y+","+current.z);samples++;
            CheckWalkPosition(step);yield return null;
        }
        File.WriteAllText(Evidence+"/document-extraction/runtime-walk.csv",positions.ToString());
        Check(distance>100&&samples>10&&maxStep<10,"Player traverses the facility continuously ("+distance+" units; largest frame step "+maxStep+")");
        Check(manager.MissionSucceeded&&flow.ExtractionReached&&flow.extraction.Contains(player),"Mission completes only after the player enters extraction");
        Check(!flow.closing.IsPlaying&&flow.closing.RestoreCount==1,"Arrival at extraction does not replay or relocate the reading cinematic");
        yield return Wait(1);Check(manager.SuccessSaved&&CampaignProgressionManager.Current.Snapshot.receipts.Count==1,"Completion saves exactly one existing progression receipt");
        RuntimeCapture("document-extraction/runtime-extraction-complete",1280,720);
        yield return Reload();manager=Manager;flow=manager.authoredMission;player=flow.player;manager.missionCinematic.Skip();yield return Wait(.5f);Suspend(manager.missionCinematic.guards);
        Interact(flow,"archive-index");Approach(flow,flow.stages.Single(s=>s.objectiveId=="classified-file"));pickupPosition=player.transform.position;flow.TryInteract("classified-file",player);
        flow.closing.Skip();flow.closing.Skip();yield return null;
        if(exfilSceneryOnly)Check(flow.closing.extractionScenery.activeInHierarchy,"Skipping the outro also restores extraction surroundings");
        if(audioOnly)Check(!flow.closing.director.GetComponent<CinematicDialoguePlayback>().Source.isPlaying,"Recovery skip immediately stops ending dialogue");
        Check(flow.closing.RestoreCount==1&&flow.extraction.Available&&!manager.MissionEnded&&Vector3.Distance(player.transform.position,pickupPosition)<.15f,"Repeated recovery Skip restores controls and guidance once without completing or moving the player");
        yield return Reload();manager=Manager;flow=manager.authoredMission;player=flow.player;manager.missionCinematic.Skip();yield return Wait(.5f);Suspend(manager.missionCinematic.guards);
        Interact(flow,"archive-index");Interact(flow,"classified-file");Check(flow.closing.IsPlaying,"Recovery failure scenario starts in archive");manager.FailMission("Validation / interrupted document reading");yield return null;
        if(audioOnly)Check(!flow.closing.director.GetComponent<CinematicDialoguePlayback>().Source.isPlaying,"Mission failure stops recovery voice");
        if(exfilSceneryOnly)Check(flow.closing.extractionScenery.activeInHierarchy,"Failed recovery preserves enabled extraction surroundings");
        Check(manager.MissionFailed&&!manager.MissionSucceeded&&!flow.closing.IsPlaying&&!flow.extraction.Available&&flow.closing.RestoreCount==1,"Failure cancels recovery without opening extraction or granting success");
        File.WriteAllText(Evidence+"/document-extraction/runtime-validation.txt",validation.ToString());
    }
    static void CheckWalkPosition(float step){Require(step<10,"Unexpected teleport-sized movement during the player-controlled extraction route: "+step);}
}
