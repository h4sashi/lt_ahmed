using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public static partial class PaperTrailReconstruction
{
    static void RepairDetection()
    {
        Open();foreach(var guard in All<NPCController>())guard.GetComponent<FieldOfView>().sightHeight=2.2f;Save();
    }
    static void InspectDetection()
    {
        Open();Physics.SyncTransforms();var log=new StringBuilder();
        var player=All<PlayerScript>().Single();
        foreach(var g in All<NPCController>()){
            var f=g.GetComponent<FieldOfView>();
            log.AppendLine(g.name+" enabled="+g.enabled+" sight="+f.enabled+" position="+g.transform.position+" targets="+f.targetMask.value+" obstacles="+f.obstacleMask.value);
        }
        foreach(var point in new[]{new Vector3(40,0,8),new Vector3(40,0,14),new Vector3(42,0,40)}){
            if(!NavMesh.SamplePosition(point,out var sample,1,NavMesh.AllAreas))continue;
            var origin=sample.position;var end=origin+Vector3.forward*5;
            foreach(var height in new[]{0f,1.5f}){
                var from=origin+Vector3.up*height;var to=end+Vector3.up*height;
                var hits=Physics.RaycastAll(from,(to-from).normalized,5,1,QueryTriggerInteraction.Collide);
                log.AppendLine("Sight "+from+" → "+to+": "+string.Join(", ",hits.Select(h=>h.collider.name+" at "+h.point+" trigger="+h.collider.isTrigger)));
            }
        }
        log.AppendLine("Player layer="+player.gameObject.layer+" colliders="+string.Join(",",player.GetComponentsInChildren<Collider>().Select(c=>c.name+" layer="+c.gameObject.layer+" bounds="+c.bounds)));
        File.WriteAllText(Evidence+"/detection-diagnosis.txt",log.ToString());
    }

    static IEnumerator DetectionScenarios()
    {
        yield return Wait(1);
        foreach(var skip in new[]{true,false}){
            yield return Reload();var cine=Manager.missionCinematic;var player=Manager.authoredMission.player;
            yield return Wait(.4f);
            Check(cine.IsBlockingGameplay&&cine.guards.All(g=>!g.GetComponent<FieldOfView>().enabled&&g.PlayerDetectionCount==0),"Opening suspends all guard sight scans");
            if(skip)cine.Skip();
            while(cine.IsBlockingGameplay)yield return null;
            yield return Wait(.4f);
            Check(cine.guards.All(g=>g.isActiveAndEnabled&&g.GetComponent<FieldOfView>().isActiveAndEnabled),"All guard controllers and sight sensors resume after "+(skip?"Skip":"natural opening"));
            var guard=cine.guards.OrderBy(g=>g.name).First();var agent=guard.GetComponent<NavMeshAgent>();
            Check(agent.Warp(new Vector3(22,.03f,16)),"Occlusion fixture guard occupies reception floor");
            agent.isStopped=true;agent.updateRotation=false;guard.transform.rotation=Quaternion.Euler(0,90,0);
            Warp(player,new Vector3(26,0,16));yield return Wait(.5f);
            Check(guard.PlayerDetectionCount==0,"Reception/security wall still conceals player");
            Check(agent.Warp(new Vector3(40,.03f,8)),"Detection fixture guard occupies security floor");
            agent.isStopped=true;agent.updateRotation=false;guard.transform.rotation=Quaternion.identity;
            Warp(player,new Vector3(40,0,4));yield return Wait(.5f);
            int initial=guard.PlayerDetectionCount;
            Check(initial==0,"Player behind guard is not detected after "+(skip?"Skip":"natural opening"));
            Warp(player,new Vector3(40,0,13));yield return Wait(.7f);
            var sight=guard.GetComponent<FieldOfView>();var origin=guard.transform.position;var delta=player.transform.position-origin;
            var hits=Physics.RaycastAll(origin,delta.normalized,delta.magnitude,sight.obstacleMask);
            validation.AppendLine("Detection diagnostics: origin="+origin+" target="+player.transform.position+" colliders="+Physics.OverlapSphere(origin,sight.viewRadius,sight.targetMask).Length+" blockers="+string.Join(",",hits.Select(h=>h.collider.name+" at "+h.point))+" state="+guard.enemyState);
            Check(!Physics.Raycast(origin+Vector3.up*sight.sightHeight,delta.normalized,delta.magnitude,sight.obstacleMask,QueryTriggerInteraction.Ignore),"Elevated sight ray clears floor toward exposed player");
            File.WriteAllText(Evidence+"/detection-runtime-diagnosis.txt",validation.ToString());
            Check(guard.PlayerDetectionCount>initial,"Real field-of-view scan detects exposed player after "+(skip?"Skip":"natural opening"));
            Check(guard.enemyState==EnemyState.Alert||guard.enemyState==EnemyState.Chase||guard.enemyState==EnemyState.ShootAtSight,"Detection enters guard alert/combat state");
            yield return Wait(3);
            Check(guard.enemyState==EnemyState.ShootAtSight||guard.enemyState==EnemyState.Chase,"Guard progresses from alert to shooting/pursuit");
            RuntimeCapture("enemy-detection-"+(skip?"skip":"natural"));
        }
        yield return Reload();
    }
}
