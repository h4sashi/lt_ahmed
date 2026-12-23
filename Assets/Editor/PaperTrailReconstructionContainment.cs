using System.Collections;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using Object=UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    static bool containmentOnly;
    const string ContainmentEvidence="Docs/CampaignRedesign/Evidence/paper-trail-containment";
    const string BoundaryRoot="Gameplay containment / facility perimeter";
    static readonly Vector3[] BoundaryInside={new Vector3(12,0,3),new Vector3(3,0,12),new Vector3(40,0,101),new Vector3(77,0,60),new Vector3(93,0,10),new Vector3(89,0,17)};
    static readonly Vector3[] BoundaryOutward={Vector3.back,Vector3.left,Vector3.forward,Vector3.right,Vector3.right,Vector3.forward};
    static readonly string[] BoundaryNames={"Front entrance","West perimeter","Archive north perimeter","Service east perimeter","Extraction east perimeter","Extraction north perimeter"};
    static bool InsideFacility(Vector3 p,float tolerance=.05f) => p.x>=-tolerance&&p.z>=-tolerance&&
        ((p.x<=80+tolerance&&p.z<=104+tolerance)||(p.x<=96+tolerance&&p.z<=20+tolerance));
    static void BuildFacilityContainment()
    {
        Open();Directory.CreateDirectory(ContainmentEvidence);Directory.CreateDirectory(ContainmentEvidence+"/document-extraction");
        var existing=world.Cast<Transform>().FirstOrDefault(t=>t.name==BoundaryRoot);if(existing!=null)Object.DestroyImmediate(existing.gameObject);
        var root=new GameObject(BoundaryRoot).transform;root.SetParent(world,false);
        void Barrier(string name,Vector3 centre,Vector3 size){
            var go=new GameObject(name);go.transform.SetParent(root,false);go.transform.position=centre;
            go.layer=2; // Ignore Raycast: never masks floor taps, interactions or cinematic compositions.
            var collider=go.AddComponent<BoxCollider>();collider.size=size;go.isStatic=true;
        }
        Barrier(BoundaryNames[0],new Vector3(48,3,0),new Vector3(96.8f,8,.4f));
        Barrier(BoundaryNames[1],new Vector3(0,3,52),new Vector3(.4f,8,104.8f));
        Barrier(BoundaryNames[2],new Vector3(40,3,104),new Vector3(80.8f,8,.4f));
        Barrier(BoundaryNames[3],new Vector3(80,3,62),new Vector3(.4f,8,84.8f));
        Barrier(BoundaryNames[4],new Vector3(96,3,10),new Vector3(.4f,8,20.8f));
        Barrier(BoundaryNames[5],new Vector3(88,3,20),new Vector3(16.8f,8,.4f));
        void Exclude(string name,Vector3 centre,Vector3 size){
            var go=new GameObject(name);go.transform.SetParent(root,false);go.transform.position=centre;
            var volume=go.AddComponent<NavMeshModifierVolume>();volume.center=Vector3.zero;volume.size=size;volume.area=NavMesh.GetAreaFromName("Not Walkable");
        }
        Exclude("Outside / south forecourt",new Vector3(0,12,-256),new Vector3(1024,40,512));
        Exclude("Outside / west",new Vector3(-256,12,256),new Vector3(512,40,512));
        Exclude("Outside / north",new Vector3(256,12,308),new Vector3(512,40,408));
        Exclude("Outside / east beyond service wing",new Vector3(296,12,62),new Vector3(432,40,84));
        Exclude("Outside / east beyond extraction",new Vector3(304,12,10),new Vector3(416,40,20));
        Bake(world.GetComponent<NavMeshSurface>());Save();ValidateFacilityContainment();
    }
    static void ValidateFacilityContainment()
    {
        Open();Directory.CreateDirectory(ContainmentEvidence);validation.Clear();count=0;
        var flow=All<MissionFlowController>().Single();var root=world.Cast<Transform>().Single(t=>t.name==BoundaryRoot);
        Check(root.GetComponentsInChildren<BoxCollider>().Length==6&&root.GetComponentsInChildren<Renderer>().Length==0,"Six invisible physical perimeter barriers; no architecture or visual changes");
        Check(root.GetComponentsInChildren<NavMeshModifierVolume>().Length==5,"Exterior is excluded from the navigation bake");
        var nav=flow.player.GetComponent<NavMeshAgent>();var filter=new NavMeshQueryFilter{agentTypeID=nav.agentTypeID,areaMask=nav.areaMask};
        var triangles=NavMesh.CalculateTriangulation();
        Check(triangles.vertices.Length>0&&triangles.vertices.All(p=>InsideFacility(p,.15f)),"Every baked navigation vertex remains inside the facility/extraction footprint");
        for(int i=0;i<BoundaryInside.Length;i++){
            var outside=BoundaryInside[i]+BoundaryOutward[i]*7;
            Check(!NavMesh.SamplePosition(outside,out var _,.4f,filter),"No walkable exterior navigation at "+BoundaryNames[i]);
            var collider=root.Cast<Transform>().Single(t=>t.name==BoundaryNames[i]).GetComponent<BoxCollider>();
            Check(collider.enabled&&!collider.isTrigger&&collider.Raycast(new Ray(BoundaryInside[i]+Vector3.up,BoundaryOutward[i]),out var hit,7),"Physical collision seals "+BoundaryNames[i]);
        }
        foreach(var stage in flow.stages)Check(PathLength(flow.player.transform.position,stage.destination.position)>0,"Objective remains reachable: "+stage.objectiveId);
        Check(PathLength(flow.player.transform.position,flow.extraction.transform.position)>0,"Designated extraction remains reachable from inside");
        foreach(var route in new[]{PublicRoute,OfficeRoute,ServiceRoute})for(int i=1;i<route.Length;i++)Check(PathLength(route[i-1],route[i])>0,"Interior mission route remains connected: "+route[i-1]+" to "+route[i]);
        foreach(var guard in All<NPCController>())foreach(var waypoint in guard.waypoints)Check(PathLength(guard.transform.position,waypoint.transform.position)>=0,"Patrol remains reachable: "+waypoint.name);
        foreach(var spot in All<BodyHidingSpot>())Check(PathLength(flow.player.transform.position,spot.RemovalPosition)>0,"Concealment approach remains reachable: "+spot.name);
        Check(flow.manager.missionCinematic.actorStaging[0].start.z<0&&flow.player.transform.position.z>0,"Exterior arrival remains cinematic-only; gameplay player starts indoors");
        File.WriteAllText(ContainmentEvidence+"/edit-validation.txt",validation+"PASS: "+count+" native containment/navigation checks.\n");
    }
    static IEnumerator FacilityContainmentScenario()
    {
        yield return Wait(1);var cine=Manager.missionCinematic;
        Check(cine.IsBlockingGameplay&&!Manager.authoredMission.CanAct,"Exterior arrival blocks gameplay while boundary remains active");
        while(cine.IsBlockingGameplay)yield return null;
        var flow=Manager.authoredMission;var player=flow.player;var agent=player.GetComponent<NavMeshAgent>();Suspend(cine.guards);
        // MissionFlowController starts the mission on its next check, up to .15 s after the cutscene lets go.
        float handed=Time.time;while(!flow.CanAct&&Time.time<handed+.5f)yield return null;
        validation.AppendLine("INFO: Control came back "+(Time.time-handed).ToString("F2")+" s after the opening, player at "+player.transform.position.ToString("F2"));
        Check(flow.CanAct&&InsideFacility(player.transform.position),"Natural opening handoff leaves the controllable player inside");
        var stick=Object.FindFirstObjectByType<PlayerJoystick>();player.SetClickToMove(false);yield return null;
        var filter=new NavMeshQueryFilter{agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
        for(int i=0;i<BoundaryInside.Length;i++){
            Check(NavMesh.SamplePosition(BoundaryInside[i],out var inside,3,filter),"Reachable test approach for "+BoundaryNames[i]);
            agent.Warp(inside.position);agent.ResetPath();yield return Wait(.2f);
            var rect=(RectTransform)stick.transform;var canvas=stick.GetComponentInParent<Canvas>();
            var uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var pointer=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left};
            bool contained=true;float end=Time.time+1.3f;
            while(Time.time<end){
                var view=Camera.main.transform;var forward=Vector3.ProjectOnPlane(view.forward,Vector3.up);if(forward.sqrMagnitude<.001f)forward=Vector3.ProjectOnPlane(view.up,Vector3.up);forward.Normalize();
                var direction=BoundaryOutward[i];var input=new Vector2(Vector3.Dot(direction,Vector3.Cross(Vector3.up,forward)),Vector3.Dot(direction,forward));
                pointer.position=RectTransformUtility.WorldToScreenPoint(uiCamera,rect.TransformPoint(rect.rect.center))+input*250;
                if(stick.Value.sqrMagnitude<.01f)stick.OnPointerDown(pointer);else stick.OnDrag(pointer);
                contained&=InsideFacility(player.transform.position);yield return null;
            }
            Check(stick.Value.magnitude>.9f&&contained&&InsideFacility(player.transform.position),"Held mobile joystick cannot escape through "+BoundaryNames[i]);stick.OnPointerUp(pointer);
            player.SetClickToMove(true);yield return null;agent.Warp(inside.position);agent.isStopped=false;
            agent.SetDestination(BoundaryInside[i]+BoundaryOutward[i]*7);yield return Wait(.5f);
            Check(InsideFacility(player.transform.position),"Outside click destination cannot move player out through "+BoundaryNames[i]);
            agent.ResetPath();player.SetClickToMove(false);yield return null;
        }
        yield return Reload();
        yield return DocumentExtractionScenario();
    }
}
