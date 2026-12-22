using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class WindpipeReconstruction
{
    const float PatrolSpacing=2.6f; // Two enlarged guards (0.9 m radius each) plus walking room.

    static MeshRenderer[] VisibleSolids(bool foliage)
    {
        return All<MeshRenderer>().Where(r=>{
            if(!r.enabled||!r.gameObject.activeInHierarchy||r.GetComponentInParent<NPCController>()!=null||r.GetComponentInParent<PlayerScript>()!=null||r.GetComponentInParent<Canvas>()!=null)return false;
            var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null)return false;
            var b=r.bounds;if(b.size.y<.4f||Mathf.Abs(b.center.x)>62||Mathf.Abs(b.center.z)>56)return false;
            // Judge a part by its prefab: names such as "_Wires" and "_Drawer" are children.
            var n=string.Join("/",r.GetComponentsInParent<Transform>().Select(t=>t.name));
            if(n.Contains("Grass")||n.Contains("Papers")||n.Contains("Small_Rocks")||n.Contains("Area cues"))return false;
            if(n.Contains("Bush"))return foliage;
            return n.Contains("SM_");
        }).ToArray();
    }
    // Dressing keeps its colliders off so sight lines, bullets and clicks are unchanged.
    // Its real meshes still shape navigation: nobody can path through a fence or a desk.
    static GameObject NavigationBlockers()
    {
        var root=Group("Temporary navigation blockers",solid).gameObject;
        var modifier=root.AddComponent<Unity.AI.Navigation.NavMeshModifier>();modifier.overrideArea=true;modifier.area=NavMesh.GetAreaFromName("Not Walkable");
        foreach(var r in VisibleSolids(false).Where(r=>r.transform.IsChildOf(dressing))){
            if(!r.name.Contains("Tree")){MeshProxy(r,root.transform,0);continue;}
            // Only the trunk is solid; walking under the branches stays possible.
            var trunk=new GameObject("Trunk proxy");trunk.transform.SetParent(root.transform,false);trunk.transform.position=new Vector3(r.transform.position.x,r.bounds.min.y+1,r.transform.position.z);trunk.AddComponent<BoxCollider>().size=new Vector3(.5f,2,.5f);
        }
        return root;
    }
    static MeshCollider MeshProxy(MeshRenderer source,Transform parent,int layer)
    {
        var p=new GameObject("Mesh proxy"){layer=layer};if(parent!=null)p.transform.SetParent(parent,false);
        p.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);p.transform.localScale=source.transform.lossyScale;
        var c=p.AddComponent<MeshCollider>();c.sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;return c;
    }
    // Hidden probes on an unused layer: "would a guard's body visibly touch something here?"
    sealed class BodyProbes:IDisposable
    {
        readonly Dictionary<Collider,Renderer> source=new Dictionary<Collider,Renderer>();
        public BodyProbes(bool foliage){foreach(var r in VisibleSolids(foliage)){var c=MeshProxy(r,null,31);c.gameObject.hideFlags=HideFlags.HideAndDontSave;source[c]=r;}Physics.SyncTransforms();}
        public Renderer Touch(Vector3 ground,float scale=1.8f)
        {
            var hits=Physics.OverlapCapsule(ground+Vector3.up*.6f,ground+Vector3.up*(1.75f*scale-.2f),.2f*scale,1<<31);
            return hits.Length>0&&source.TryGetValue(hits[0],out var r)?r:null;
        }
        public void Dispose(){foreach(var c in source.Keys)if(c!=null)Object.DestroyImmediate(c.gameObject);}
    }
    static Vector3[] PatrolPoints(NPCController g)=>g.waypoints.Select(w=>w.transform.position).ToArray();
    static IEnumerable<Vector3> LoopSamples(Vector3[] loop,float step)
    {
        for(int i=0;i<loop.Length;i++){Vector3 a=loop[i],b=loop[(i+1)%loop.Length];int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/step));for(int k=0;k<n;k++)yield return Vector3.Lerp(a,b,k/(float)n);}
    }
    static float Flat(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));

    static void BuildSeparatedPatrols()
    {
        Require(!SceneManager.GetActiveScene().isDirty,"Save or discard the open scene's changes before rebuilding patrols.");
        Open();world=All<Transform>().Single(t=>t.name==World);solid=world.Cast<Transform>().Single(t=>t.name=="Navigation / collision and purposeful cover");dressing=world.Cast<Transform>().Single(t=>t.name=="Dressing / noncolliding terrain and debris");
        ClearHidingApproaches();Bake();RebuildMinimapFloor();
        var guards=All<MissionFlowController>().Single().manager.missionCinematic.guards;
        try{SeparatePatrols(guards);ClearCutsceneExits();}catch{Open();throw;} // Leave no half-built patrols in the editor.
        Save();Validate();
    }
    // Loose cargo or a tree that was placed against a hiding crate would now wall it in.
    static void ClearHidingApproaches()
    {
        foreach(var spot in All<BodyHidingSpot>().Where(s=>s.isActiveAndEnabled)){
            var removal=spot.RemovalPosition;
            foreach(var t in dressing.GetComponentsInChildren<Transform>().Where(t=>PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject)&&(t.name.Contains("CardboardBox")||t.name.Contains("Pallet")||t.name.Contains("Tree"))).ToArray()){
                var b=Bounds(t.gameObject);if(t.name.Contains("Tree"))b=new Bounds(new Vector3(t.position.x,b.min.y+1,t.position.z),new Vector3(.5f,2,.5f));b.Expand(new Vector3(1.8f,4,1.8f));if(!b.Contains(removal))continue;
                float side=b.center.x<=removal.x?removal.x-b.max.x:removal.x-b.min.x;t.position+=Vector3.right*(side+Mathf.Sign(side)*.3f);
            }
        }
        Physics.SyncTransforms();
    }
    static Renderer ExitObstacle(BodyProbes probes,Vector3 from,Vector3 to)
    {
        // The first metre is the standing conversation pose beside the dispatch desk.
        float length=Flat(from,to);for(float d=1;d<=length;d+=.1f){var p=Vector3.Lerp(from,to,d/length);p.y=GroundElevation(p.x,p.z);var r=probes.Touch(p,1.95f);if(r!=null&&!Hierarchy(r.transform).StartsWith("Cold State"))return r;}
        return null;
    }
    static void ClearCutsceneExits()
    {
        using(var probes=new BodyProbes(true))foreach(var a in All<WindpipeExchange>().Single().identificationSequence.actorStaging){
            if(a.animator==All<WindpipeExchange>().Single().identificationSequence.actorStaging[0].animator)a.end=new Vector3(14,0,-4);
            if(ExitObstacle(probes,a.start,a.end)==null)continue;
            var ends=from turn in Enumerable.Range(-20,41) from reach in new[]{1f,.85f} let end=a.start+Quaternion.Euler(0,turn*3,0)*(a.end-a.start)*reach where ExitObstacle(probes,a.start,end)==null orderby Mathf.Abs(turn)+(1-reach)*20 select end;
            Require(ends.Any(),"A clear cutscene exit exists for "+a.animator.name);a.end=ends.First();
        }
        EditorUtility.SetDirty(All<WindpipeExchange>().Single().identificationSequence);
    }
    static void SeparatePatrols(NPCController[] guards)
    {
        // Half-metre map of floor where an enlarged guard stands clear of everything visible.
        const float cell=.5f;const int width=240,depth=216;var clear=new bool[width,depth];
        Vector3 At(int x,int z)=>new Vector3((x-width/2)*cell,0,(z-depth/2)*cell);
        var keepOut=new[]{(WestObserve,8f),(EastObserve,8f),(WestConfirm,7f),(EastConfirm,7f),(Exchange,6f),(new Vector3(4,0,-5),5f),(Insertion,8f),(new Vector3(0,0,48),6f)};
        Require(NavMesh.SamplePosition(Insertion,out var start,2,NavMesh.AllAreas),"Insertion floor");var path=new NavMeshPath();
        using(var probes=new BodyProbes(true))
            for(int x=0;x<width;x++)for(int z=0;z<depth;z++){
                var p=At(x,z);p.y=GroundElevation(p.x,p.z);
                if(keepOut.Any(k=>Flat(k.Item1,p)<k.Item2)||!NavMesh.SamplePosition(p,out var hit,.35f,NavMesh.AllAreas)||Flat(hit.position,p)>.1f)continue;
                if(NavMesh.FindClosestEdge(hit.position,out var edge,NavMesh.AllAreas)&&edge.distance<.45f)continue;
                clear[x,z]=probes.Touch(hit.position)==null;
            }
        bool Open2(Vector3 p){int x=Mathf.RoundToInt(p.x/cell)+width/2,z=Mathf.RoundToInt(p.z/cell)+depth/2;return Mathf.Abs(p.x)<57.5f&&p.z>-46.5f&&p.z<47.5f&&x>=0&&z>=0&&x<width&&z<depth&&clear[x,z];}
        bool Straight(Vector3 a,Vector3 b){float d=Flat(a,b);for(float t=0;t<=d;t+=cell*.5f)if(!Open2(Vector3.Lerp(a,b,t/d)))return false;return true;}
        bool Reachable(Vector3 p)=>NavMesh.SamplePosition(new Vector3(p.x,GroundElevation(p.x,p.z),p.z),out var hit,.6f,NavMesh.AllAreas)&&Flat(hit.position,p)<.2f&&NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
        var homes=guards.Select(g=>PatrolPoints(g).Aggregate(Vector3.zero,(s,p)=>s+p)/g.waypoints.Length).ToArray();
        var random=new System.Random(4100);float Next(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        // Every straight loop that fits near each guard's own area. Narrow loops are
        // fine: only one guard walks each of them, always in the same direction.
        var choices=homes.Select(home=>{
            var found=new List<(float score,Vector3[] loop,Vector3[] line)>();
            for(int tries=0;tries<9000;tries++){
                float reach=3+15*tries/9000f;var centre=home+new Vector3(Next(-reach,reach),0,Next(-reach,reach));centre.y=0;
                float w=Next(6,20),d=random.Next(2)==0?1.2f:Next(1.2f,11);var turn=Quaternion.Euler(0,random.Next(12)*15,0);
                var loop=new[]{new Vector3(-w,0,-d),new Vector3(w,0,-d),new Vector3(w,0,d),new Vector3(-w,0,d)}.Select(p=>centre+turn*p*.5f).ToArray();
                if(!loop.All(Open2)||!Enumerable.Range(0,4).All(i=>Straight(loop[i],loop[(i+1)%4])))continue;
                if(!loop.All(Reachable))continue;
                found.Add(((w+Mathf.Min(d,6))*.6f-Flat(centre,home)*.8f,loop,LoopSamples(loop,.8f).ToArray()));
            }
            return found.OrderByDescending(f=>f.score).ToArray();
        }).ToArray();
        Vector3[][] best=null;float bestScore=float.NegativeInfinity;
        for(int attempt=0;attempt<40;attempt++){
            var result=new Vector3[guards.Length][];var used=new List<Vector3>();float total=0;
            foreach(int g in Enumerable.Range(0,guards.Length).OrderBy(g=>choices[g].Length*Next(.3f,1.7f)).ToArray()){
                foreach(var option in choices[g]){
                    if(random.NextDouble()<.15||option.line.Any(p=>used.Any(q=>Flat(p,q)<PatrolSpacing+.5f)))continue;
                    result[g]=option.loop;used.AddRange(option.line);total+=option.score;break;
                }
                if(result[g]==null)break;
            }
            if(result.All(r=>r!=null)&&total>bestScore){bestScore=total;best=result;}
        }
        Require(best!=null,"Fifteen separate, straight, unobstructed patrol loops must fit the courtyard");
        for(int g=0;g<guards.Length;g++){
            var guard=guards[g];
            for(int i=0;i<4;i++){Require(NavMesh.SamplePosition(best[g][i]+Vector3.up*GroundElevation(best[g][i].x,best[g][i].z),out var hit,.6f,NavMesh.AllAreas)&&NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Patrol stop joins the main floor");guard.waypoints[i].transform.position=hit.position;EditorUtility.SetDirty(guard.waypoints[i].transform);}
            guard.patrolInOrder=true;var agent=guard.GetComponent<NavMeshAgent>();var pts=PatrolPoints(guard);
            guard.transform.position=pts[0]+Vector3.up*agent.baseOffset*Mathf.Abs(guard.transform.lossyScale.y);
            var heading=pts[1]-pts[0];heading.y=0;guard.transform.rotation=Quaternion.LookRotation(heading);EditorUtility.SetDirty(guard);
        }
        Physics.SyncTransforms();
    }
    static void ValidatePatrols()
    {
        var guards=All<MissionFlowController>().Single().manager.missionCinematic.guards;var loops=guards.Select(PatrolPoints).ToArray();
        Check(guards.All(g=>g.patrolInOrder),"Guards walk their loops in order, without random crossings");
        var bent=new List<string>();var touching=new List<string>();var close=new List<string>();
        using(var probes=new BodyProbes(true))for(int g=0;g<guards.Length;g++){
            for(int i=0;i<4;i++)if(NavMesh.Raycast(loops[g][i],loops[g][(i+1)%4],out _,NavMesh.AllAreas))bent.Add(guards[g].name+" / "+i);
            foreach(var p in LoopSamples(loops[g],.25f)){if(!NavMesh.SamplePosition(p,out var hit,1,NavMesh.AllAreas))continue;var r=probes.Touch(hit.position);if(r!=null)touching.Add(guards[g].name+" → "+r.name+" "+p.ToString("F1"));}
            for(int h=g+1;h<guards.Length;h++){float gap=LoopSamples(loops[g],.4f).Min(p=>LoopSamples(loops[h],.4f).Min(q=>Flat(p,q)));if(gap<PatrolSpacing)close.Add(guards[g].name+" / "+guards[h].name+" "+gap.ToString("F2"));}
        }
        using(var probes=new BodyProbes(true))foreach(var a in All<WindpipeExchange>().Single().identificationSequence.actorStaging){var r=ExitObstacle(probes,a.start,a.end);Check(r==null,"Cutscene exit is clear for "+a.animator.name+(r==null?"":" / "+r.name));}
        Check(bent.Count==0,"Every patrol leg is one straight unobstructed line "+string.Join("; ",bent));
        Check(touching.Count==0,"No patrol leg passes through a visible object "+string.Join("; ",touching.Take(6)));
        Check(close.Count==0,"No two guards share or cross a patrol lane "+string.Join("; ",close));
    }
    // Read-only listing for the current scene.
    static void AuditPatrols()
    {
        var log=new StringBuilder("Scene "+SceneManager.GetActiveScene().path+"\n");
        var guards=All<MissionFlowController>().Single().manager.missionCinematic.guards;var exchange=All<WindpipeExchange>().Single();
        foreach(var a in exchange.identificationSequence.actorStaging)log.AppendLine("EXIT PATH "+a.animator.name+" "+a.start+" → "+a.end);
        foreach(var g in guards)log.AppendLine(g.name+" "+string.Join(" ",PatrolPoints(g).Select(p=>p.ToString("F1"))));
        using(var probes=new BodyProbes(false))foreach(var a in exchange.identificationSequence.actorStaging)
            for(float t=0;t<=1;t+=.01f){var p=Vector3.Lerp(a.start,a.end,t);p.y=GroundElevation(p.x,p.z);var r=probes.Touch(p);if(r!=null)log.AppendLine("CUTSCENE EXIT "+a.animator.name+" "+a.start+"→"+a.end+" touches "+Hierarchy(r.transform)+" at "+p.ToString("F1"));}
        foreach(var s in All<BodyHidingSpot>().Where(s=>s.isActiveAndEnabled)){var c=s.Concealer.position;log.AppendLine("SPOT "+s.name+" "+c.ToString("F1")+": "+string.Join("; ",VisibleSolids(false).Where(r=>r.bounds.SqrDistance(c+Vector3.up)<16).Select(r=>r.name+" "+r.bounds.center.ToString("F1")+"/"+r.bounds.size.ToString("F1"))));}
        File.WriteAllText(Evidence+"/patrol-audit.txt",log.ToString());
    }
    // Play Mode swaps static meshes for combined batches, so record the real shapes first.
    static List<(Mesh mesh,Vector3 position,Quaternion rotation,Vector3 scale,string name)> solidShapes;
    static Transform BuildSolidProbes()
    {
        var root=new GameObject("Patrol test shapes").transform;
        foreach(var x in solidShapes){var p=new GameObject(x.name){layer=31};p.transform.SetParent(root);p.transform.SetPositionAndRotation(x.position,x.rotation);p.transform.localScale=x.scale;p.AddComponent<MeshCollider>().sharedMesh=x.mesh;}
        Physics.SyncTransforms();return root;
    }
    static void PlaytestPatrols()
    {
        Open();solidShapes=VisibleSolids(false).Where(r=>!Hierarchy(r.transform).StartsWith("Cold State")).Select(r=>(r.GetComponent<MeshFilter>().sharedMesh,r.transform.position,r.transform.rotation,r.transform.lossyScale,r.name)).ToList();
        Playtest();stack.Clear();stack.Push(PatrolScenario());
    }
    static IEnumerator PatrolScenario()
    {
        yield return Reload();var flow=All<MissionFlowController>().Single();var cine=flow.manager.missionCinematic;var guards=cine.guards;
        var shapes=BuildSolidProbes();
        {
            var travelled=new float[guards.Length];var slow=new float[guards.Length];var last=guards.Select(g=>g.transform.position).ToArray();float worst=0,nearest=99;var touched=new HashSet<string>();
            void Sample(){
                for(int i=0;i<guards.Length;i++){var g=guards[i];var a=g.GetComponent<NavMeshAgent>();travelled[i]+=Flat(last[i],g.transform.position);last[i]=g.transform.position;
                    slow[i]=a.hasPath&&!a.isStopped&&a.velocity.magnitude<.2f?slow[i]+Time.deltaTime:0;worst=Mathf.Max(worst,slow[i]);
                    var ground=g.transform.position-Vector3.up*a.baseOffset*Mathf.Abs(g.transform.lossyScale.y);float size=Mathf.Abs(g.transform.lossyScale.x);var r=Physics.OverlapCapsule(ground+Vector3.up*.6f,ground+Vector3.up*(1.75f*size-.2f),.2f*size,1<<31).FirstOrDefault();if(r!=null)touched.Add(g.name+" → "+r.name+" "+ground.ToString("F1"));
                    for(int j=i+1;j<guards.Length;j++)nearest=Mathf.Min(nearest,Flat(g.transform.position,guards[j].transform.position));}
            }
            while(cine.IsBlockingGameplay){Sample();yield return null;}
            Check(touched.Count==0,"Opening cutscene: no patrolling guard passes through an object "+string.Join("; ",touched.Take(5)));
            foreach(var g in guards)foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView)b.enabled=false;
            Time.timeScale=2;float until=Time.time+80;while(Time.time<until){Sample();yield return null;}Time.timeScale=1;
            Check(touched.Count==0,"Gameplay: no patrolling guard passes through an object "+string.Join("; ",touched.Take(5)));
            Check(nearest>1.8f,"Patrolling guards never touch; nearest pair "+nearest.ToString("F2")+" m");
            Check(worst<1.5f,"No guard walks on the spot; longest "+worst.ToString("F2")+" s");
            Check(travelled.All(d=>d>25),"Every guard keeps patrolling; least "+travelled.Min().ToString("F0")+" m");
        }
        Object.Destroy(shapes.gameObject);
        // Force the old problem: four guards sharing one straight lane, two from each end.
        var lane=guards.Select(PatrolPoints).OrderByDescending(p=>Flat(p[0],p[1])).First();var team=guards.Take(4).ToArray();var visits=new int[4];var at=new Vector3[4];
        foreach(var g in guards.Skip(4))g.gameObject.SetActive(false);
        for(int i=0;i<4;i++){var g=team[i];var ends=i%2==0?new[]{lane[0],lane[1]}:new[]{lane[1],lane[0]};var side=(ends[1]-ends[0]).normalized*(i/2*2.2f);
            g.waypoints=ends.Select((p,k)=>{var w=new GameObject("Head-on test").AddComponent<Waypoint>();w.transform.position=p+(k==0?side:-side);w.idleDuration=.5f;return w;}).ToArray();
            Require(g.GetComponent<NavMeshAgent>().Warp(g.waypoints[0].transform.position),"Head-on fixture");g.SendMessage("ReturnToPatrol");at[i]=g.waypoints[0].transform.position;}
        var stuck=new float[4];float longest=0,gap=99;Time.timeScale=2;float end=Time.time+70;
        while(Time.time<end){for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)gap=Mathf.Min(gap,Flat(team[i].transform.position,team[j].transform.position));for(int i=0;i<4;i++){var a=team[i].GetComponent<NavMeshAgent>();stuck[i]=a.hasPath&&!a.isStopped&&a.velocity.magnitude<.2f?stuck[i]+Time.deltaTime:0;longest=Mathf.Max(longest,stuck[i]);
                foreach(var w in team[i].waypoints)if(Flat(team[i].transform.position,w.transform.position)<.4f&&Flat(at[i],w.transform.position)>1){visits[i]++;at[i]=w.transform.position;}}yield return null;}
        Time.timeScale=1;
        Check(visits.All(v=>v>=2),"Head-on guards all still complete their lane; visits "+string.Join(",",visits)+" yields "+string.Join(",",team.Select(g=>g.YieldCount)));
        Check(longest<4,"A blocked guard gives way; longest standstill "+longest.ToString("F2")+" s");
        validation.AppendLine("INFO: closest centres in the head-on lane "+gap.ToString("F2")+" m");
        // A corridor only one guard wide: dodging cannot solve this one, somebody must turn back.
        foreach(var g in team.Skip(2))g.gameObject.SetActive(false);
        Vector3 from=lane[0],to=lane[1],along=(to-from).normalized,middle=(from+to)*.5f;var across=Vector3.Cross(Vector3.up,along);
        foreach(int side in new[]{-1,1}){var o=new GameObject("Corridor test wall").AddComponent<NavMeshObstacle>();o.shape=NavMeshObstacleShape.Box;o.size=new Vector3(10,6,Flat(from,to)*.5f);o.transform.SetPositionAndRotation(middle+across*side*5.8f,Quaternion.LookRotation(along));o.carving=true;}
        yield return Wait(1);
        for(int i=0;i<2;i++){Require(team[i].GetComponent<NavMeshAgent>().Warp(i==0?from:to),"Corridor fixture");foreach(var w in team[i].waypoints)w.Release();team[i].waypoints[0].transform.position=i==0?from:to;team[i].waypoints[1].transform.position=i==0?to:from;team[i].SendMessage("ReturnToPatrol");at[i]=team[i].transform.position;visits[i]=0;stuck[i]=0;}
        longest=0;gap=99;int yieldsBefore=team[0].YieldCount+team[1].YieldCount;Time.timeScale=2;end=Time.time+90;
        while(Time.time<end){gap=Mathf.Min(gap,Flat(team[0].transform.position,team[1].transform.position));for(int i=0;i<2;i++){var a=team[i].GetComponent<NavMeshAgent>();stuck[i]=a.hasPath&&!a.isStopped&&a.velocity.magnitude<.2f?stuck[i]+Time.deltaTime:0;longest=Mathf.Max(longest,stuck[i]);
                foreach(var w in team[i].waypoints)if(Flat(team[i].transform.position,w.transform.position)<.5f&&Flat(at[i],w.transform.position)>1){visits[i]++;at[i]=w.transform.position;}}yield return null;}
        Time.timeScale=1;int yielded=team[0].YieldCount+team[1].YieldCount-yieldsBefore;
        Check(yielded>0&&gap>1.1f&&longest<5&&visits.Take(2).All(v=>v>=2),"Single-width corridor clears itself; yields "+yielded+" visits "+visits[0]+","+visits[1]+" closest "+gap.ToString("F2")+" m, longest standstill "+longest.ToString("F2")+" s");
        Check(runtimeErrors.Count==0,"No game-script errors during patrol movement");
    }
}
