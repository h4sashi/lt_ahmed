using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Missions;
using UnityEngine;
using UnityEngine.AI;

// How long the mission really is: somebody walks all of it at the player's own speed, reads both signs, does every task and waits for the guards.
// He knows the way and never hesitates, so a person needs longer. He is never caught, so nothing is repeated.
public static partial class VeiledReconstruction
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
    static NPCController Caller(Vector3 at)=>All<NPCController>().Where(g=>!g.isDead&&g.gameObject.activeInHierarchy&&(g.enemyState==EnemyState.ReactingToSound||g.enemyState==EnemyState.SoundDetected||g.enemyState==EnemyState.UnresolvedSuspicion)&&Flat(g.transform.position,at)<34&&Mathf.Abs(g.transform.position.y-at.y)<5).OrderBy(g=>Flat(g.transform.position,at)).FirstOrDefault();
    static IEnumerator Hide(PlayerScript p,MissionFlowController f)
    {
        float began=Time.time,moved=walking,stood=waiting;var from=p.transform.position;var who=Caller(from);var path=new NavMeshPath();var a=p.GetComponent<NavMeshAgent>();var spots=Enumerable.Range(0,16).Select(i=>from+Quaternion.Euler(0,i*22.5f,0)*Vector3.forward*(i%2==0?17:13)).Where(q=>NavMesh.SamplePosition(q,out var hit,1,NavMesh.AllAreas)&&a.CalculatePath(hit.position,path)&&path.status==NavMeshPathStatus.PathComplete).OrderByDescending(q=>Flat(q,who.transform.position)).ToArray();
        if(spots.Length>0){float limit=Time.time+12;yield return Go(()=>spots[0],()=>Time.time>limit||Flat(p.transform.position,spots[0])<1.5f);}float end=Time.time+45;while(Time.time<end&&f.CanAct&&Caller(from)!=null){Pace();Now().w.lookouts.Blind(5);yield return null;}
        walking=moved;waiting=stood;hiding+=Time.time-began;
    }
    static NPCController followed;
    static IEnumerator Length()
    {
        int routes=VeiledSite.RoutesTaken;try{
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.4f);var (m,f,w,p,c)=Now();walking=waiting=working=hiding=walked=0;exposed=0;wasSeen=false;float began=Time.time,films=0;var told=new List<string>();string last="";float since=Time.time;Vector3 Me()=>p.transform.position;
        void Mark(string id){if(id==last)return;if(last!="")told.Add(last+" "+(Time.time-since).ToString("F0")+" s");last=id;since=Time.time;}
        while(!m.MissionEnded)
        {
            Pace();w.lookouts.Blind(5);var film=f.interludes.Append(f.closing).FirstOrDefault(s=>s!=null&&s.IsPlaying);if(film!=null){films+=(float)film.director.duration;while(film.IsPlaying){film.Skip();yield return null;}yield return Wait(.3f);continue;}if(!f.CanAct){yield return null;continue;}
            // What is nearest is done first, as people do.
            var jobs=w.work.jobs.Where(w.work.Wanted).OrderBy(q=>(q.inTheDark?0:Flat(Me(),w.work.Place(q)))-(q.stageId==last?15:0)).ToArray();
            if(jobs.Length>0)
            {
                var j=jobs[0];Mark(j.stageId);
                if(j.inTheDark){if(w.work.Current!=j){var dark=new Vector3(120,0,72);yield return Go(()=>dark,()=>w.work.Current==j||Flat(Me(),dark)<2);}working+=Time.deltaTime;yield return null;continue;}
                float close=j.behind?1.1f:j.man!=null?11:Mathf.Min(2,j.reach*.6f);followed=j.behind?null:j.man;Vector3 Spot()=>j.behind?j.man.transform.position-j.man.transform.forward*2:w.work.Place(j);if(Flat(Me(),Spot())>close)yield return Go(Spot,()=>f.State(j.stageId)!=ObjectiveState.Active||Flat(Me(),Spot())<=close||j.behind&&w.work.Current==j);followed=null;if(j.man==null&&Caller(Me())!=null){yield return Hide(p,f);continue;}working+=Time.deltaTime;yield return null;continue;
            }
            if(!Done(f,VeiledSite.Door)){Mark("door 16");if(Flat(Me(),Before16)>1.4f)yield return Go(()=>Before16,()=>Flat(Me(),Before16)<=1.4f);float hold=Time.time+3;while(Time.time<hold){Pace();working+=Time.deltaTime;yield return null;}f.TryInteract(VeiledSite.Door,p);yield return null;continue;}
            // The list of missions, then the record: a few seconds to look at each.
            if(!Done(f,VeiledSite.Read)){Mark("record");if(Flat(Me(),DeskAt)>1.4f)yield return Go(()=>DeskAt,()=>Flat(Me(),DeskAt)<=1.4f);float look=Time.time+8;while(Time.time<look){Pace();working+=Time.deltaTime;yield return null;}w.OpenBook();w.OpenRecord();yield return null;continue;}
            if(!Done(f,VeiledSite.Lose)){Mark("lose the team");var to=new Vector3(119,0,72);if(Flat(Me(),to)>1.5f)yield return Go(()=>to,()=>Done(f,VeiledSite.Lose)||Flat(Me(),to)<=1.5f);waiting+=Time.deltaTime;yield return null;continue;}
            Mark("way out");var gate=f.extraction.transform;yield return Go(()=>gate.position,()=>m.MissionEnded||!f.CanAct);
        }
        Mark("");Time.timeScale=1;float all=Time.time-began;validation.AppendLine("INFO: one clean pass "+(int)(all/60)+":"+((int)all%60).ToString("00")+" of gameplay; walking "+walking.ToString("F0")+" s ("+walked.ToString("F0")+" units), waiting for guards "+waiting.ToString("F0")+" s, hiding after a noise "+hiding.ToString("F0")+" s, tasks "+working.ToString("F0")+" s; in view "+exposed+" times; cutscenes "+(films+15).ToString("F0")+" s more");validation.AppendLine("INFO: stages: "+string.Join(", ",told));if(!m.MissionSucceeded)validation.AppendLine("INFO: ended at "+Me()+"; seen by "+string.Join(", ",All<NPCController>().Where(g=>g.PlayerDetectionCount>0).Select(g=>g.name+" "+g.enemyState)));Check(m.MissionSucceeded,"The whole mission can be walked from start to finish");
        }finally{VeiledSite.RoutesTaken=routes;}
    }
}
