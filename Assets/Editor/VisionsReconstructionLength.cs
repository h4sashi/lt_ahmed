using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Missions;
using UnityEngine;
using UnityEngine.AI;

// How long the mission really is: somebody walks all of it at the player's own speed, does every task and waits for the guards.
// He knows the way and never hesitates, so a person needs longer. He is never caught, so nothing is repeated.
public static partial class VisionsReconstruction
{
    static float walking,waiting,working,hiding,walked;static int exposed;static bool wasSeen;
    static bool Seen(Vector3 at,IEnumerable<NPCController> guards,float more)
    {
        foreach(var g in guards)
        {
            if(g==null||g.isDead||!g.gameObject.activeInHierarchy||g==followed)continue;var v=g.GetComponent<FieldOfView>();var eye=g.transform.position+Vector3.up*1.6f;var d=at+Vector3.up*1.2f-eye;if(Mathf.Abs(d.y)>5||d.magnitude>(v.ignoresDark||Now().w.rules.Lit(at)?v.viewRadius:v.viewRadius*.5f)+more)continue;
            if(Vector3.Angle(g.transform.forward,new Vector3(d.x,0,d.z))<v.viewAngle/2+6&&!Physics.Raycast(eye,d.normalized,d.magnitude,v.obstacleMask,QueryTriggerInteraction.Ignore))return true;
        }
        return false;
    }
    static void Pace(){Now().w.lookouts.Blind(5);Time.timeScale=Mathf.Clamp(.22f/Mathf.Max(.01f,Time.unscaledDeltaTime),1,8);}
    // Walks there, and stands still while the next few steps lie in somebody's view.
    static IEnumerator Go(Func<Vector3> to,Func<bool> there)
    {
        var (m,f,w,p,c)=Now();var a=p.GetComponent<NavMeshAgent>();var path=new NavMeshPath();float plan=0,stood=0,brave=0;var line=new List<Vector3>();float end=Time.time+400;
        while(!there()&&f!=null&&f.CanAct)
        {
            Require(Time.time<end,"Reached "+to()+" from "+p.transform.position);Pace();if(Time.time>plan){plan=Time.time+.8f;if(a.CalculatePath(Floor(to()),path)&&path.corners.Length>1)line=path.corners.Skip(1).ToList();}
            var here=p.transform.position;while(line.Count>1&&Flat(here,line[0])<.5f)line.RemoveAt(0);if(line.Count==0){yield return null;continue;}
            var way=line[0]-here;way.y=0;var ahead=here+Vector3.ClampMagnitude(way,5);bool now=Seen(here,All<NPCController>(),0);if(now&&!wasSeen)exposed++;wasSeen=now;
            if(brave<=0&&!now&&Seen(ahead,All<NPCController>(),1)){waiting+=Time.deltaTime;stood+=Time.deltaTime;if(stood>25){brave=3;stood=0;}yield return null;continue;}
            brave-=Time.deltaTime;stood=Mathf.Max(0,stood-Time.deltaTime);var step=Vector3.ClampMagnitude(way,PlayerScript.TopSpeed*Time.deltaTime);a.Move(step);walked+=step.magnitude;walking+=Time.deltaTime;yield return null;
        }
    }
    const bool withPatch=false;static NPCController followed;
    static NPCController Caller(Vector3 at)=>All<NPCController>().Where(g=>!g.isDead&&g.gameObject.activeInHierarchy&&(g.enemyState==EnemyState.ReactingToSound||g.enemyState==EnemyState.SoundDetected||g.enemyState==EnemyState.UnresolvedSuspicion)&&Flat(g.transform.position,at)<34&&Mathf.Abs(g.transform.position.y-at.y)<5).OrderBy(g=>Flat(g.transform.position,at)).FirstOrDefault();
    static IEnumerator Hide(PlayerScript p,MissionFlowController f)
    {
        float began=Time.time,moved=walking,stood=waiting;var from=p.transform.position;var who=Caller(from);var path=new NavMeshPath();var a=p.GetComponent<NavMeshAgent>();var spots=Enumerable.Range(0,16).Select(i=>from+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*(i%2==0?17:13)).Where(q=>NavMesh.SamplePosition(q,out var hit,1,NavMesh.AllAreas)&&a.CalculatePath(hit.position,path)&&path.status==NavMeshPathStatus.PathComplete).OrderByDescending(q=>Flat(q,who.transform.position)).ToArray();
        if(spots.Length>0){float limit=Time.time+12;yield return Go(()=>spots[0],()=>Time.time>limit||Flat(p.transform.position,spots[0])<1.5f);}float end=Time.time+45;while(Time.time<end&&f.CanAct&&Caller(from)!=null){Pace();Now().w.lookouts.Blind(5);yield return null;}
        walking=moved;waiting=stood;hiding+=Time.time-began;
    }
    static IEnumerator Length()
    {
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.4f);var (m,f,w,p,c)=Now();walking=waiting=working=hiding=walked=0;exposed=0;wasSeen=false;float began=Time.time,films=0;var told=new List<string>();string last="";float since=Time.time;
        void Mark(string id){if(last!="")told.Add(last+" "+(Time.time-since).ToString("F0")+" s");last=id;since=Time.time;}
        while(!m.MissionEnded)
        {
            Pace();w.lookouts.Blind(5);var film=f.interludes.Append(f.closing).FirstOrDefault(s=>s!=null&&s.IsPlaying);if(film!=null){films+=(float)film.director.duration;film.Skip();yield return Wait(.3f);continue;}if(!f.CanAct){yield return null;continue;}
            var s=f.stages.FirstOrDefault(q=>q.required&&f.State(q.objectiveId)==ObjectiveState.Active);if(s==null){if(last!="way out")Mark("way out");var gate=f.extraction.transform;yield return Go(()=>gate.position,()=>m.MissionEnded||!f.CanAct);continue;}
            string id=s.objectiveId;if(id==VisionsSite.Found){yield return null;continue;}
            // What is nearest is done first, as people do.
            var jobs=w.work.jobs.Where(q=>q.seconds>0&&f.State(q.stageId)==ObjectiveState.Active).OrderBy(q=>Flat(p.transform.position,w.work.Place(q))-(q.stageId==last?15:0)).ToArray();if(jobs.Length>0&&(s.condition!=MissionCondition.Interact||Flat(p.transform.position,s.destination.position)>Flat(p.transform.position,w.work.Place(jobs[0])))){var j=jobs[0];if(j.stageId!=last)Mark(j.stageId);float close=j.man!=null?11:j.reach*.6f;followed=j.man;if(Flat(p.transform.position,w.work.Place(j))>close)yield return Go(()=>w.work.Place(j),()=>f.State(j.stageId)!=ObjectiveState.Active||Flat(p.transform.position,w.work.Place(j))<=close);followed=null;if(j.man==null&&Caller(p.transform.position)!=null){yield return Hide(p,f);continue;}working+=Time.deltaTime;yield return null;continue;}
            if(id!=last)Mark(id);
            // The patch lies near the way at the beginning. At the board he looks at the three papers for as long as it takes to read three dates.
            bool patch=withPatch&&f.State(VisionsSite.Patch)!=ObjectiveState.Satisfied;if(patch){s=f.stages.First(q=>q.objectiveId==VisionsSite.Patch);id=VisionsSite.Patch;}var at=id==VisionsSite.Rebuild?BoardAt:s.destination.position;at.y=0;float near=s.condition==MissionCondition.Interact||id==VisionsSite.Rebuild?1.6f:2;
            if(Flat(p.transform.position,at)>near)yield return Go(()=>at,()=>f.State(id)!=ObjectiveState.Active||Flat(p.transform.position,at)<=near);if(f.State(id)!=ObjectiveState.Active)continue;
            if(id==VisionsSite.Rebuild){float read=Time.time+20;while(Time.time<read){Pace();working+=Time.deltaTime;yield return null;}w.board.Open(w);yield return null;for(int i=0;i<3;i++)w.board.Place(i,i);float till=Time.time+6;while(Time.time<till&&f.State(id)==ObjectiveState.Active)yield return null;}
            else if(s.condition==MissionCondition.Interact){float hold=Time.time+s.holdSeconds;while(Time.time<hold){Pace();working+=Time.deltaTime;yield return null;}f.TryInteract(id,p);yield return null;}else{working+=Time.deltaTime;yield return null;}
        }
        Mark("");Time.timeScale=1;float all=Time.time-began;validation.AppendLine("INFO: one clean pass "+(int)(all/60)+":"+((int)all%60).ToString("00")+" of gameplay; walking "+walking.ToString("F0")+" s ("+walked.ToString("F0")+" units), waiting for guards "+waiting.ToString("F0")+" s, hiding after a noise "+hiding.ToString("F0")+" s, tasks "+working.ToString("F0")+" s; in view "+exposed+" times; cutscenes "+(films+17).ToString("F0")+" s more");validation.AppendLine("INFO: stages: "+string.Join(", ",told));if(!m.MissionSucceeded)validation.AppendLine("INFO: ended at "+Now().p.transform.position+"; seen by "+string.Join(", ",All<NPCController>().Where(g=>g.PlayerDetectionCount>0).Select(g=>g.name+" "+g.enemyState)));Check(m.MissionSucceeded,"The whole mission can be walked from start to finish");
    }
}
