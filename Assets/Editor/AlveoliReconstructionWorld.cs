using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// The quarry: forest rim, ledge and floor, one below the other. X runs east and Z north, as in the brief.
public static partial class AlveoliReconstruction
{
    const float LedgeY=-6.5f,FloorY=-13;
    static readonly Vector3 Start=new Vector3(46.4f,0,-7),Shaft=new Vector3(86,FloorY,38),BookAt=new Vector3(22.4f,0,75.3f),SlipAt=new Vector3(139.8f,0,42.2f),FileAt=new Vector3(132.6f,0,80.6f),SwitchAt=new Vector3(136.8f,0,80.6f),BoxAt=new Vector3(89,0,76),GateAt=new Vector3(-3,0,48),TunnelAt=new Vector3(128.4f,0,35.3f);
    static readonly float[] DoorX={56,66.6f,77.2f,87.8f,98.4f,109},UpperX={52,65.4f,79,92.6f,106};
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(33,0,87),new Vector3(0,0,-2.8f),0),(new Vector3(14,0,33),new Vector3(2.8f,0,0),0),(new Vector3(60,0,5.6f),new Vector3(2.8f,0,0),0),(new Vector3(126,0,8.4f),new Vector3(-2.8f,0,0),0),(new Vector3(147,0,57),new Vector3(-2.8f,0,0),0),(new Vector3(102,0,88),new Vector3(0,0,-2.8f),0),(new Vector3(62,0,65),new Vector3(0,0,-2.8f),0),(new Vector3(113,0,25),new Vector3(0,0,2.8f),0)};
    static readonly (string,Vector3)[] Checks={("start",Start),("path",new Vector3(12.8f,0,-7.5f)),("gap",new Vector3(47,0,-6)),("steps",new Vector3(47,0,4)),("ledge at the steps",new Vector3(47,0,14.2f)),("book",BookAt),("slip",SlipAt),("file",FileAt),("switch",SwitchAt),("floor ramp top",new Vector3(35,0,36)),("floor ramp",new Vector3(48,0,36)),("floor ramp foot",new Vector3(63,0,36)),("east steps top",new Vector3(134,0,53)),("east steps",new Vector3(121,0,53)),("east steps foot",new Vector3(110.6f,0,53)),("door 1",new Vector3(56,0,68)),("door 4",new Vector3(87.8f,0,68)),("door 6",new Vector3(109,0,68)),("box",BoxAt),("main ramp",new Vector3(16,0,48)),("main gate",GateAt),("road",new Vector3(-20,0,48)),("tunnel",TunnelAt)};

    // ---- The shape of the pit. One function decides every edge, so picture, walls, floor and height always agree.
    static float Wave(float x,float z)=>.42f*Mathf.Sin(x*.31f+1)*Mathf.Cos(z*.37f)+.25f*Mathf.Sin(x*.83f+z*.61f);
    static float Rect(float x,float z,float x0,float z0,float x1,float z1,float r){float qx=Mathf.Abs(x-(x0+x1)/2)-(x1-x0)/2+r,qz=Mathf.Abs(z-(z0+z1)/2)-(z1-z0)/2+r;return new Vector2(Mathf.Max(qx,0),Mathf.Max(qz,0)).magnitude+Mathf.Min(Mathf.Max(qx,qz),0)-r;}
    static float Quiet(float x,float z,bool inner){float k=1;if(inner)k=Mathf.Clamp01((67-z)/4);else k=Mathf.Clamp01((89-z)/4);foreach(var p in inner?new[]{new Vector2(38,36),new Vector2(130,53),new Vector2(130,35.3f)}:new[]{new Vector2(4,48),new Vector2(47,-2)})k=Mathf.Min(k,Mathf.Clamp01((Vector2.Distance(p,new Vector2(x,z))-6)/4));return k;}
    static float Outer(float x,float z)=>Rect(x,z,4,-2,156,94,26)+Wave(x,z)*1.5f*Quiet(x,z,false);
    static float Inner(float x,float z)=>Rect(x,z,38,17,130,71,13)+Wave(x+40,z)*1.5f*Quiet(x,z,true);
    static bool Within(float x,float z,float x0,float z0,float x1,float z1)=>x>=x0&&x<=x1&&z>=z0&&z<=z1;
    static float H(float x,float z)
    {
        if(Within(x,z,2.6f,44,27,52))return Mathf.Lerp(0,LedgeY,(x-4.5f)/22.5f);if(Within(x,z,36.6f,32.4f,61.2f,39.6f))return Mathf.Lerp(LedgeY,FloorY,(x-38.2f)/23);if(Within(x,z,113.4f,50.8f,131.4f,55.2f))return Mathf.Lerp(FloorY,LedgeY,(x-113.4f)/16.4f);if(Within(x,z,45.1f,-3.6f,48.9f,12))return Mathf.Lerp(0,LedgeY,(z+2)/14);
        if(Within(x,z,82.6f,70,93.4f,81)||Within(x,z,128,32,142,38.6f))return FloorY;return Inner(x,z)<0?FloorY:Outer(x,z)<0?LedgeY:0;
    }
    static Vector2 Ray(Vector2 c,Vector2 d,Func<float,float,float> f){float a=0,b=160;for(int i=0;i<34;i++){float m=(a+b)/2;var p=c+d*m;if(f(p.x,p.y)<0)a=m;else b=m;}return c+d*a;}
    static Vector2 Out(Vector2 p,Func<float,float,float> f){const float e=.6f;return new Vector2(f(p.x+e,p.y)-f(p.x-e,p.y),f(p.x,p.y+e)-f(p.x,p.y-e)).normalized;}
    static readonly Vector2 Mid=new Vector2(82,45);
    static float[] Turns(Vector2 c,int n,params Vector2[] exact){var a=Enumerable.Range(0,n).Select(i=>i*2*Mathf.PI/n).ToList();foreach(var p in exact){var d=p-c;float t=Mathf.Repeat(Mathf.Atan2(d.x,d.y),2*Mathf.PI);int near=Enumerable.Range(0,a.Count).OrderBy(i=>Mathf.Abs(a[i]-t)).First();if(Mathf.Abs(a[near]-t)<.6f*Mathf.PI/n)a[near]=t;else a.Add(t);}a.Sort();return a.ToArray();}
    static Vector2 Dir(float a)=>new Vector2(Mathf.Sin(a),Mathf.Cos(a));
    static Vector3 At(Vector2 p,float y)=>new Vector3(p.x,y,p.y);

    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else RunMission(command);}
    static partial void RunMission(string command);
    static partial void PopulateMission();static void Populate()=>PopulateMission();
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();blob=null;font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        try{
            Missing();PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);walls=Group("Walls",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);
            foreach(var step in new Action[]{Pit,Ways,Doorways,Store,Tunnel,Huts,Machines,WorkProps,Props,Rim,Decals,Hiding,Lighting,Storm,Unlock,Bake,Populate,Bases,Lock,Save}){var began=DateTime.UtcNow;step();File.AppendAllText("Library/AlveoliRecovery/build-times.txt",step.Method.Name+" "+(DateTime.UtcNow-began).TotalSeconds.ToString("F1")+"\n");}File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    // Scripts that no longer exist, wherever they hang: named first, then taken off this scene's copies.
    static void Missing()
    {
        var told=new System.Text.StringBuilder();int found=0,cleared=0;foreach(var t in All<Transform>()){int n=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);if(n==0)continue;found+=n;told.AppendLine(n+" "+Hierarchy(t)+(PrefabUtility.IsPartOfPrefabInstance(t)?" / from "+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t):""));cleared+=GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);}
        // A lost reference: something was assigned once and is gone now.
        int lost=0;foreach(var c in All<Component>())if(c!=null){var it=new SerializedObject(c).GetIterator();while(it.NextVisible(true))if(it.propertyType==SerializedPropertyType.ObjectReference&&it.objectReferenceValue==null&&it.objectReferenceInstanceIDValue!=0){lost++;if(!(c is MeshCollider))told.AppendLine("lost "+Hierarchy(c.transform)+" "+c.GetType().Name+"."+it.propertyPath);}}
        File.WriteAllText(Evidence+"/missing-components.txt",found+" missing scripts, "+cleared+" removed, "+lost+" lost references\n"+told);
    }
    static Transform rain;
    static void PutOldLevelAway()
    {
        legacy=Group(Legacy,null);environment=Group("Alveoli environment",null);crew.Clear();var all=All<NPCController>().OrderBy(g=>g.gameObject.activeInHierarchy?0:1).ThenBy(g=>g.name).ToArray();crew.AddRange(all.Take(23));Require(crew.Count==23,"Twenty-three guards, found "+crew.Count);
        var post=crew[0].transform.parent;while(post!=null&&post.parent!=null)post=post.parent;foreach(var g in all.Except(crew))g.gameObject.SetActive(false);
        // Every guard on duty stands under the same live parent; one of them came from the old town, which is switched off.
        var home=crew[0].transform.parent;foreach(var g in crew)if(g.transform.parent!=home)g.transform.SetParent(home,true);
        // The scene's own rain is kept, and lifted out of the ruined town.
        rain=All<ParticleSystem>().Where(p=>p.name.ToLower().Contains("rain")||p.GetComponent<ParticleSystemRenderer>().sharedMaterial!=null&&p.GetComponent<ParticleSystemRenderer>().sharedMaterial.name.ToLower().Contains("rain")).Select(p=>p.transform).FirstOrDefault();if(rain!=null){while(rain.parent!=null&&rain.parent.GetComponent<ParticleSystem>()!=null)rain=rain.parent;var top=PrefabUtility.GetOutermostPrefabInstanceRoot(rain.gameObject);if(top!=null&&top.transform!=rain)PrefabUtility.UnpackPrefabInstance(top,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);rain.SetParent(environment,true);}
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Sound_Instance","Bar System Manager","ScoreSystem","CustomScore","MissionObjective","LevelManager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray()){if(r==legacy||r==environment||r==post||keep.Contains(r.name)||r.name.Contains("BodyHide - 0")||r.GetComponentInChildren<PlayerScript>(true)!=null||r.GetComponentInChildren<GameManager>(true)!=null)continue;r.SetParent(legacy,true);}
        missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);
    }

    // ---- Ground on three levels, and the rock between them
    static Material Sand()=>Material("Ledge gravel",new Color(.55f,.50f,.40f));
    static Material Stone()=>Material("Pit floor",new Color(.43f,.44f,.44f));
    static Material Moss()=>Material("Forest floor",new Color(.25f,.36f,.26f));
    static Material CliffA()=>Material("Rock light",new Color(.40f,.345f,.285f),false,true);
    static Material CliffB()=>Material("Rock dark",new Color(.345f,.295f,.245f),false,true);
    static GameObject Shape(string name,Transform parent,List<Vector3> v,List<int> t,Material m,bool shadows=false){var g=MeshObject(name,parent,SaveMesh("Alveoli "+name,v,new[]{t}),m);if(!shadows)g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return g;}
    static void Tread(Transform parent,string name,List<Vector3> v,List<int> t){var g=Group("Ground / "+name,parent);var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();string path=Folder+"/Alveoli collider "+name+".asset";AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(m,path);g.gameObject.AddComponent<MeshCollider>().sharedMesh=m;g.gameObject.isStatic=true;}
    static Renderer storeRoof;static readonly List<Renderer> storeWall=new List<Renderer>();
    static void Pit()
    {
        var root=Group("Ground picture",dressing);var turns=Turns(Mid,190,new Vector2(4,43.9f),new Vector2(4,52.1f),new Vector2(45,-2),new Vector2(49,-2),new Vector2(38,32.3f),new Vector2(38,39.7f),new Vector2(130,50.7f),new Vector2(130,55.3f),new Vector2(84.9f,71),new Vector2(90.7f,71),new Vector2(82,71),new Vector2(94,71),new Vector2(130,31.8f),new Vector2(130,38.8f));int n=turns.Length;
        var rim=turns.Select(a=>Ray(Mid,Dir(a),Outer)).ToArray();var edge=turns.Select(a=>Ray(Mid,Dir(a),Inner)).ToArray();var no=rim.Select(p=>Out(p,Outer)).ToArray();var ni=edge.Select(p=>Out(p,Inner)).ToArray();
        // Loops from the outside inwards; a quad belongs to its loop and to its turn.
        Vector3[] Loop(Func<int,Vector2> f,float y)=>Enumerable.Range(0,n).Select(i=>At(f(i),y)).ToArray();
        void Quad(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d){int k=v.Count;v.AddRange(new[]{a,b,c,a,c,d});var up=Vector3.Cross(b-a,c-a);t.AddRange(up.y>=0||Mathf.Abs(up.normalized.y)<.2f?new[]{k,k+1,k+2,k+3,k+4,k+5}:new[]{k,k+2,k+1,k+3,k+5,k+4});}
        var rimLoops=new[]{Loop(i=>rim[i],0),Loop(i=>rim[i]+no[i]*4.5f,0),Loop(i=>rim[i]+no[i]*11,0),Loop(i=>rim[i]+no[i]*30,0),Loop(i=>rim[i]+no[i]*90,0),Loop(i=>rim[i]+no[i]*420,0)};
        var ledgeLoops=new[]{Loop(i=>edge[i],LedgeY),Loop(i=>edge[i]+ni[i]*4.5f,LedgeY),Loop(i=>edge[i]+ni[i]*10.5f,LedgeY),Loop(i=>Vector2.Lerp(edge[i]+ni[i]*10.5f,rim[i],.5f),LedgeY),Loop(i=>rim[i],LedgeY)};
        bool Roof(int i){int j=(i+1)%n;float x=(edge[i].x+edge[j].x)/2;return edge[i].y>69&&edge[j].y>69&&x>82&&x<94;}
        bool Passage(string which,Vector2 a,Vector2 b){var m=(a+b)/2;return which=="rim"?m.x<9&&m.y>43.2f&&m.y<52.8f||m.y<2&&m.x>44.4f&&m.x<49.6f:m.x<43&&m.y>31.7f&&m.y<40.3f||m.x>125&&m.y>50.2f&&m.y<55.8f;}
        void Level(string name,Vector3[][] loops,Material m,Vector2[] line,Vector2[] normal,Func<int,bool> open,float top,float bottom,List<int>[] unused=null)
        {
            var v=new List<Vector3>();var t=new List<int>();var cv=new List<Vector3>();var ct=new List<int>();
            for(int k=0;k+1<loops.Length;k++)for(int i=0;i<n;i++){int j=(i+1)%n;Quad(cv,ct,loops[k][i],loops[k][j],loops[k+1][j],loops[k+1][i]);bool south=k==0&&(normal[i].y<-.22f||normal[j].y<-.22f);if(south||name=="ledge"&&k<2&&Roof(i))continue;Quad(v,t,loops[k][i],loops[k][j],loops[k+1][j],loops[k+1][i]);}
            Shape(name=="ledge"?"Ledge top":"Rim top",root,v,t,m);if(name=="ledge")Tread(solid,name,cv,ct);
            // Rock face: four rows, pushed in and out, in two tones. South faces come away in pieces for the camera.
            var rows=new[]{0f,.3f,.62f,1};var grid=rows.Select((r,q)=>Enumerable.Range(0,n).Select(i=>At(line[i]-normal[i]*(q==0||q==3?0:.55f*Mathf.Sin(i*1.7f+q*2.1f)*Quiet(line[i].x,line[i].y,name=="ledge")),Mathf.Lerp(top,bottom,r))).ToArray()).ToArray();
            void Face(List<Vector3> fv,List<int>[] ft,int i){int j=(i+1)%n;for(int q=0;q<3;q++){int b=fv.Count;fv.AddRange(new[]{grid[q][i],grid[q][j],grid[q+1][j],grid[q][i],grid[q+1][j],grid[q+1][i]});int Tone(int w)=>Mathf.Repeat(Mathf.Sin((i*3+q*47+w*19)*12.9898f)*43758.55f,1)<.45f?1:0;ft[Tone(0)].AddRange(new[]{b,b+1,b+2});ft[Tone(1)].AddRange(new[]{b+3,b+4,b+5});}}
            var sides=new List<Vector3>();var bands=new[]{new List<int>(),new List<int>()};var wv=new List<Vector3>();var wt=new List<int>();
            for(int i=0;i<n;i++){int j=(i+1)%n;if(open(i))continue;if(!Passage(name,line[i],line[j])){int b=wv.Count;wv.AddRange(new[]{At(line[i],top),At(line[j],top),At(line[j],bottom),At(line[i],bottom)});wt.AddRange(new[]{b,b+1,b+2,b,b+2,b+3,b,b+2,b+1,b,b+3,b+2});}bool south=normal[i].y<-.22f||normal[j].y<-.22f;if(south)continue;if(name=="ledge"&&edge[i].y>69&&edge[i].x>80&&edge[i].x<96){var sv=new List<Vector3>();var st=new[]{new List<int>(),new List<int>()};Face(sv,st,i);storeWall.Add(MeshObject("Rock beside door 4",root,SaveMesh("Alveoli rock store "+i,sv,st),CliffA(),CliffB()).GetComponent<Renderer>());continue;}Face(sides,bands,i);}
            MeshObject("Rock face / "+name,root,SaveMesh("Alveoli rock "+name,sides,bands),CliffA(),CliffB());
            {var g=Group("Rock / "+name,walls);var c=new Mesh{name="Rock "+name};c.SetVertices(wv);c.SetTriangles(wt,0);string path=Folder+"/Alveoli collider rock "+name+".asset";AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(c,path);g.gameObject.AddComponent<MeshCollider>().sharedMesh=c;}
            var south2=Enumerable.Range(0,n).Where(i=>normal[i].y<-.22f||normal[(i+1)%n].y<-.22f).OrderBy(i=>line[i].x).ToArray();
            for(int s=0;s<south2.Length;s+=6)
            {
                var part=south2.Skip(s).Take(6).ToArray();var tv=new List<Vector3>();var tt=new List<int>();var fv=new List<Vector3>();var ft=new[]{new List<int>(),new List<int>()};foreach(int i in part){int j=(i+1)%n;Quad(tv,tt,loops[0][i],loops[0][j],loops[1][j],loops[1][i]);if(!open(i))Face(fv,ft,i);}
                string id=name+" "+(s/6);var a=Shape("South edge "+id,root,tv,tt,m).GetComponent<Renderer>();var rs=new List<Renderer>{a};if(fv.Count>0)rs.Add(MeshObject("South rock "+id,root,SaveMesh("Alveoli rock south "+id,fv,ft),CliffA(),CliffB()).GetComponent<Renderer>());
                var p=line[part[0]];var e=line[(part[part.Length-1]+1)%n];if(part.Length>1&&e.x<p.x)e=line[part[part.Length-1]];var along=(e-p).normalized;var space=Group("Camera volume / south rock "+id,world);var centre=(p+e)/2;space.SetPositionAndRotation(At(centre,bottom),Quaternion.LookRotation(new Vector3(-along.y,0,along.x)));
                float len=(e-p).magnitude;Occlude(space,new Bounds(new Vector3(0,(top-bottom)/2-.1f,-2.3f),new Vector3(len+1,top-bottom,4.4f)),rs,null);
            }
            // Dark earth below the part that comes away, so the opening shows ground and not sky.
            var uv=new List<Vector3>();var ut=new List<int>();foreach(int i in south2){int j=(i+1)%n;Quad(uv,ut,At(line[i]-normal[i]*.3f,bottom+.03f),At(line[j]-normal[j]*.3f,bottom+.03f),At(line[j]+normal[j]*9,bottom+.03f),At(line[i]+normal[i]*9,bottom+.03f));}Shape("Earth under the "+name,root,uv,ut,Material("Cut earth",new Color(.17f,.15f,.13f)));
        }
        Level("rim",rimLoops,Moss(),rim,no,i=>false,0,LedgeY);
        Level("ledge",ledgeLoops,Sand(),edge,ni,i=>{var m=(edge[i]+edge[(i+1)%n])/2;return m.y>69&&m.x>84.8f&&m.x<90.8f||m.x>127&&m.y>31.7f&&m.y<38.9f;},LedgeY,FloorY);
        {var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<n;i++)if(Roof(i))for(int k=0;k<2;k++){int j=(i+1)%n;Quad(v,t,ledgeLoops[k][i],ledgeLoops[k][j],ledgeLoops[k+1][j],ledgeLoops[k+1][i]);}storeRoof=Shape("Ledge above the store",root,v,t,Sand()).GetComponent<Renderer>();}
        // The floor, drawn round the shaft.
        {var c=new Vector2(Shaft.x,Shaft.z);const int q=150;var far=Enumerable.Range(0,q).Select(i=>Ray(c,Dir(i*2*Mathf.PI/q),Inner)).ToArray();var loops=new[]{0f,.06f,.3f,.65f,1f}.Select(k=>Enumerable.Range(0,q).Select(i=>At(Vector2.Lerp(c+Dir(i*2*Mathf.PI/q)*8.5f,far[i],k),FloorY)).ToArray()).ToArray();var v=new List<Vector3>();var t=new List<int>();for(int k=0;k<4;k++)for(int i=0;i<q;i++){int j=(i+1)%q;Quad(v,t,loops[k][i],loops[k][j],loops[k+1][j],loops[k+1][i]);}Shape("Floor top",root,v,t,Stone());Tread(solid,"floor",v,t);
        // The shaft: rings that darken until nothing is left.
        var sv=new List<Vector3>();var st=new[]{new List<int>(),new List<int>(),new List<int>()};float[] y={0,-1.6f,-4.5f,-60};for(int r=0;r<3;r++)for(int i=0;i<40;i++){float a=i*Mathf.PI/20,b=(i+1)*Mathf.PI/20;Vector3 S(float w,float d)=>At(c+Dir(w)*8.5f,FloorY+d);int k=sv.Count;sv.AddRange(new[]{S(a,y[r]),S(b,y[r]),S(b,y[r+1]),S(a,y[r]),S(b,y[r+1]),S(a,y[r+1])});st[r].AddRange(new[]{k,k+1,k+2,k+3,k+4,k+5});}MeshObject("Shaft",root,SaveMesh("AlveoliShaft",sv,st),Material("Shaft rim",new Color(.20f,.20f,.20f),false,true),Material("Shaft deep",new Color(.09f,.09f,.095f),false,true),Material("Shaft black",new Color(.012f,.013f,.016f),true,true)).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;Box("Shaft black",dressing,new Vector3(c.x,FloorY-34,c.y),new Vector3(20,.1f,20),Material("Shaft black",new Color(.012f,.013f,.016f),true,true));}
        // The quiet path, and the road at the gate: the only rim anyone can stand on.
        var path=new[]{new Vector3(-33,0,13.4f),new Vector3(12.8f,0,-7.5f),new Vector3(30.4f,0,-11.4f),new Vector3(42.6f,0,-10.4f),new Vector3(47,0,-6.4f),new Vector3(47,0,-2.6f)};for(int i=1;i<path.Length;i++){var a=path[i-1];var b=path[i];var g=Group("Ground / path",solid);g.SetPositionAndRotation((a+b)/2+Vector3.down*.5f,Quaternion.LookRotation(b-a));g.gameObject.AddComponent<BoxCollider>().size=new Vector3(i>3?3.4f:5,1,(b-a).magnitude+2.4f);}
        {var g=Group("Ground / road",solid);g.position=new Vector3(-13,-.5f,48);g.gameObject.AddComponent<BoxCollider>().size=new Vector3(35.2f,1,8);}
        SightEdges(rim,edge,n);
    }
    // A guard sees his own level and the ramp he stands on, exactly as his drawn cone shows. Never the level below.
    static void SightEdges(Vector2[] rim,Vector2[] edge,int n)
    {
        var root=Group("Sight edges / invisible",world);var ignore=root.gameObject.AddComponent<NavMeshModifier>();ignore.ignoreFromBuild=true;
        void Ribbon(string name,Vector2[] line,float y,Func<Vector2,bool> gap){var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<n;i++){var a=line[i];var b=line[(i+1)%n];if(gap((a+b)/2))continue;int k=v.Count;v.AddRange(new[]{At(a,y),At(b,y),At(b,y+4.4f),At(a,y+4.4f)});t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3,k,k+2,k+1,k,k+3,k+2});}var m=new Mesh{name=name};m.SetVertices(v);m.SetTriangles(t,0);string path=Folder+"/Alveoli sight "+name+".asset";AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(m,path);var g=Group("Sight edge / "+name,root);g.gameObject.AddComponent<MeshCollider>().sharedMesh=m;}
        Ribbon("rim",rim,0,p=>p.x<10&&p.y>43.4f&&p.y<52.6f||p.y<4&&p.x>44.6f&&p.x<49.4f);Ribbon("ledge",edge,LedgeY,p=>p.x<44&&p.y>31.8f&&p.y<40.2f||p.x>124&&p.y>50.2f&&p.y<55.8f);
    }

    // ---- Ways between the levels: 30 degrees or less, with rails
    static Material Yellow()=>Material("Safety yellow",new Color(.86f,.64f,.10f));
    static Material Steel()=>Material("Dark steel",new Color(.25f,.28f,.31f));
    static void Bar(Transform parent,Vector3 a,Vector3 b,float wide,Material m){var g=Box("Rail",parent,Vector3.zero,Vector3.one,m);g.transform.SetPositionAndRotation((a+b)/2,Quaternion.LookRotation(b-a));g.transform.localScale=new Vector3(wide,wide,(b-a).magnitude);}
    static void Way(string name,Vector3 top,Vector3 foot,float width,bool steps,Material deck,Material rail)
    {
        var d=foot-top;d.y=0;float length=d.magnitude;d/=length;var s=Vector3.Cross(Vector3.up,d);float low=foot.y;var root=Group(name,world);var back=top-d*1.6f;
        // One smooth wedge carries people and eyes; what is drawn over it may have treads.
        var v=new List<Vector3>();var t=new List<int>();void Tri(Vector3 a,Vector3 b,Vector3 c){int k=v.Count;v.AddRange(new[]{a,b,c});t.AddRange(new[]{k,k+1,k+2});}void Four(Vector3 a,Vector3 b,Vector3 c,Vector3 e){Tri(a,b,c);Tri(a,c,e);}
        Vector3 L(Vector3 p,float side,float y)=>new Vector3(p.x,y,p.z)+s*side*width/2;
        Four(L(back,-1,top.y),L(top,-1,top.y),L(top,1,top.y),L(back,1,top.y));Four(L(top,-1,top.y),L(foot,-1,low),L(foot,1,low),L(top,1,top.y));foreach(int q in new[]{-1,1}){var a=L(back,q,top.y);var b=L(top,q,top.y);var c=L(foot,q,low);var e=L(back,q,low-.2f);if(q<0){Tri(e,c,b);Tri(e,b,a);}else{Tri(e,b,c);Tri(e,a,b);}}
        Tread(solid,name,v,t);var drawn=new List<Renderer>();
        if(!steps){drawn.Add(Shape(name,root,v,t,deck,true).GetComponent<Renderer>());for(int i=1;i<length/2.2f;i++){var p=Vector3.Lerp(top,foot,i*2.2f/length)+Vector3.up*.03f;var g=Box("Grip",root,p,new Vector3(width-.6f,.05f,.14f),Material("Ramp grip",new Color(.42f,.41f,.34f)));g.transform.rotation=Quaternion.LookRotation(foot-top);drawn.Add(g.GetComponent<Renderer>());}}
        else{int m=Mathf.RoundToInt((top.y-low)/.42f);var sv=new List<Vector3>();var st=new List<int>();for(int i=0;i<m;i++){float k=(i+.5f)/m;var p=Vector3.Lerp(new Vector3(top.x,0,top.z),new Vector3(foot.x,0,foot.z),k);float y=Mathf.Lerp(top.y,low,(i+.62f)/m);Cube(sv,st,new Vector3(p.x,y-.08f,p.z),new Vector3(Mathf.Abs(d.x)>.5f?length/m*.92f:width-.2f,.16f,Mathf.Abs(d.x)>.5f?width-.2f:length/m*.92f));}drawn.Add(Shape(name+" treads",root,sv,st,deck,true).GetComponent<Renderer>());foreach(int q in new[]{-1,1}){Bar(root,L(top,q,top.y-.35f),L(foot,q,low-.1f),.34f,Steel());}var under=v.Select(p=>p+Vector3.down*.5f).ToList();drawn.Add(Shape(name+" shadow side",root,under,t,Material("Under the steps",new Color(.13f,.13f,.13f))).GetComponent<Renderer>());}
        foreach(int q in new[]{-1,1}){Vector3 A(float k,float up)=>L(Vector3.Lerp(top,foot,k),q,Mathf.Lerp(top.y,low,k)+up)-s*q*.12f;Bar(root,A(0,1.5f),A(1,1.5f),.12f,rail);Bar(root,A(0,.8f),A(1,.8f),.09f,rail);int m=Mathf.CeilToInt(length/3);for(int i=0;i<=m;i++)Bar(root,A(i/(float)m,0),A(i/(float)m,1.56f),.12f,rail);
            var hand=Group("Handrail",solid);hand.position=A(.5f,.6f);hand.rotation=Quaternion.LookRotation(A(1,.8f)-A(0,.8f));hand.gameObject.AddComponent<BoxCollider>().size=new Vector3(.2f,1.1f,(foot-top).magnitude);}
        foreach(var r in root.GetComponentsInChildren<Renderer>())if(!drawn.Contains(r))drawn.Add(r);
        var space=Group("Camera volume / "+name,world);space.SetPositionAndRotation(new Vector3((back.x+foot.x)/2,low,(back.z+foot.z)/2),Quaternion.LookRotation(d));float whole=length+1.6f,high=top.y-low;var e2=Occlude(space,new Bounds(Vector3.up*high/2,new Vector3(width,high,whole)),drawn,null);
        // Only the solid wedge hides anyone, and never someone who stands on it.
        e2.parts=Enumerable.Range(0,6).Select(i=>{float z0=-whole/2+i*whole/6,h=high*(1-Mathf.Clamp01(((i+1)*whole/6-1.6f)/length))-.5f;return new Bounds(new Vector3(0,Mathf.Max(.05f,h/2),z0+whole/12),new Vector3(width-.3f,Mathf.Max(.1f,h),whole/6));}).ToArray();
    }
    static void Ways()
    {
        var plank=Material("Ramp deck",new Color(.56f,.54f,.42f));var metal=Material("Metal steps",new Color(.62f,.66f,.66f));
        Way("main ramp",new Vector3(4.5f,0,48),new Vector3(27,LedgeY,48),8,false,plank,Steel());Way("floor ramp",new Vector3(38.2f,LedgeY,36),new Vector3(61.2f,FloorY,36),7.2f,false,plank,Steel());Way("east steps",new Vector3(129.8f,LedgeY,53),new Vector3(113.4f,FloorY,53),4.4f,true,metal,Yellow());Way("quiet steps",new Vector3(47,0,-2),new Vector3(47,LedgeY,12),3.8f,true,metal,Yellow());
    }

    // ---- Eleven container doors in the north walls
    const float CW=5.6f,CH=5.5f;
    static readonly Dictionary<string,Color> paints=new Dictionary<string,Color>{["pale"]=new Color(.72f,.69f,.59f),["red"]=new Color(.66f,.20f,.14f),["blue"]=new Color(.18f,.30f,.42f),["green"]=new Color(.34f,.38f,.20f),["grey"]=new Color(.42f,.47f,.47f)};
    static Material[] Paint(string p)=>new[]{Material("Door "+p,paints[p],false,true),AssetDatabase.LoadAssetAtPath<Material>("Assets/PolygonBattleRoyale/Materials/PolygonBattleRoyale_01_A.mat")};
    static readonly List<Transform> storeLeaves=new List<Transform>();static GameObject storeBlock;static readonly Transform[] seals=new Transform[6];
    static Transform DoorFrame(string label,float x,float z,float y,string paint,bool lit,bool open)
    {
        var root=Group("Door "+label,world);root.position=new Vector3(x,y,z);var concrete=Material("Door concrete",new Color(.55f,.55f,.50f));const float w=5,h=4.9f;
        foreach(int s in new[]{-1,1}){Box("Pillar",root,new Vector3(s*(w/2+.65f),h/2+.3f,-.5f),new Vector3(1.3f,h+.6f,2),concrete);var c=Group("Door pillar",solid);c.position=new Vector3(x+s*(w/2+.65f),y+3,z-.5f);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.3f,6,2);}
        Box("Lintel",root,new Vector3(0,h+.75f,-.6f),new Vector3(w+3,1.5f,2.4f),concrete);
        var lamp=lit?Glow("Door sign lit",new Color(1,.76f,.12f),1.25f):Material("Door sign dark",new Color(.48f,.40f,.13f),true);Box("Sign",root,new Vector3(0,h+.85f,-1.9f),new Vector3(2.4f,1.3f,.14f),lamp);Words(label,root,new Vector3(x,y+h+.85f,z-2),Quaternion.identity,new Vector2(2.2f,1.2f),11,new Color(.12f,.10f,.05f));if(lit)Box("Door lamp",root,new Vector3(0,h-.12f,-1.5f),new Vector3(1.3f,.22f,.5f),Glow("Door lamp",new Color(1,.93f,.74f),2.2f));
        if(open)Box("Dark inside",root,new Vector3(0,h/2,.5f),new Vector3(w,h,.1f),Material("Recess",new Color(.20f,.14f,.10f)));
        for(int i=0;i<2;i++){float side=i==0?-1:1;var hinge=Group("Door hinge",root);hinge.localPosition=new Vector3(side*w/2,0,-.3f);var leaf=MeshObject("Door leaf",hinge,SharedMesh("LarynxContainerDoor"+i),Paint(paint));{var mb=leaf.GetComponent<MeshFilter>().sharedMesh.bounds;leaf.transform.localScale=new Vector3((w/2-.02f)/Mathf.Max(Mathf.Abs(mb.min.x),Mathf.Abs(mb.max.x)),h/mb.max.y,1);};leaf.isStatic=false;hinge.localRotation=Quaternion.Euler(0,open?(i==0?1:-1)*112:0,0);if(label=="4")storeLeaves.Add(hinge);}
        if(label!="4"){var c=Group("Door behind the seal",solid);c.position=new Vector3(x,y+h/2,z);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(w,h,.8f);}
        return root;
    }
    static void Doorways()
    {
        storeLeaves.Clear();var low=new[]{"pale","red","blue","pale","green","red"};var high=new[]{"blue","grey","grey","red","pale"};
        for(int i=0;i<5;i++)DoorFrame("ABCDE".Substring(i,1),UpperX[i],94,LedgeY,high[i],i!=1&&i!=3,i==2);
        for(int i=0;i<6;i++){var d=DoorFrame((i+1).ToString(),DoorX[i],71,FloorY,low[i],true,false);
            // A lead seal hangs beside every door on the floor; the close-up on screen shows its marks.
            var s=Group("Lead seal",d);s.localPosition=new Vector3(3.15f,2.5f,-1.62f);var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Object.DestroyImmediate(disc.GetComponent<Collider>());disc.name="Lead";disc.transform.SetParent(s,false);disc.transform.localScale=new Vector3(.85f,.06f,.85f);disc.transform.localRotation=Quaternion.Euler(90,0,0);disc.GetComponent<Renderer>().sharedMaterial=Material("Lead",new Color(.50f,.53f,.56f));Words(Marks[i].number,s,s.position+new Vector3(0,-.17f,-.09f),Quaternion.identity,new Vector2(.8f,.3f),1.9f,new Color(.90f,.92f,.92f));Words(Marks[i].shape=="Triangle"?"<rotate=0>/\\</rotate>":Marks[i].shape=="Square"?"[ ]":"O",s,s.position+new Vector3(0,.13f,-.09f),Quaternion.identity,new Vector2(.8f,.4f),2.4f,new Color(.90f,.92f,.92f));Box("Wire",s,new Vector3(-.45f,.5f,.05f),new Vector3(.05f,1,.05f),Steel(),false).transform.localRotation=Quaternion.Euler(0,0,42);seals[i]=s;foreach(var t in s.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;}
    }
    // Number, mark and notches on the six seals, exactly as in the brief. Only door 4 agrees with the slip in all three.
    public static readonly (string number,string shape,int notches)[] Marks={("6148","Triangle",3),("6184","Square",3),("6184","Triangle",2),("6184","Triangle",3),("6814","Triangle",3),("6184","Circle",4)};
    static GameObject boxProp;static Transform storeSet;
    static void Store()
    {
        var root=storeSet=Group("Store behind door 4",world);var wall=Material("Store wall",new Color(.36f,.30f,.23f));var y=FloorY;
        {var g=Group("Ground / store floor",solid);g.position=new Vector3(88,y-.5f,75.5f);g.gameObject.AddComponent<BoxCollider>().size=new Vector3(10,1,11);}Box("Store slab",root,new Vector3(88,y-.03f,75.8f),new Vector3(10,.12f,10),Material("Store slab",new Color(.33f,.29f,.24f)));
        var rs=new List<Renderer>();void W(Vector3 c,Vector3 s){var b=Box("Store wall",root,c,s,wall);rs.Add(b.GetComponent<Renderer>());var k=Group("Store wall",solid);k.position=c;k.gameObject.AddComponent<BoxCollider>().size=s;}
        W(new Vector3(88,y+2.9f,80.8f),new Vector3(10.4f,5.8f,.3f));W(new Vector3(82.9f,y+2.9f,75.9f),new Vector3(.3f,5.8f,9.8f));W(new Vector3(93.1f,y+2.9f,75.9f),new Vector3(.3f,5.8f,9.8f));W(new Vector3(83.8f,y+2.9f,71.5f),new Vector3(2.4f,5.8f,.5f));W(new Vector3(91.8f,y+2.9f,71.5f),new Vector3(2.4f,5.8f,.5f));var roof=Box("Store ceiling",root,new Vector3(88,y+5.9f,75.9f),new Vector3(10.4f,.2f,10),wall);
        // The camera looks in from the south and from above: ceiling, ledge, front wall and frame come away.
        var front=rs.Skip(3).Concat(new[]{roof.GetComponent<Renderer>(),storeRoof}).Concat(storeWall).Concat(Named("Door 4").GetComponentsInChildren<Renderer>()).Distinct();var space=Group("Camera volume / store",world);space.position=new Vector3(88,y,76);var low=Low(space,wall,(new Vector3(-4,.4f,-4.6f),new Vector3(2.4f,.8f,.4f)),(new Vector3(3.8f,.4f,-4.6f),new Vector3(2.4f,.8f,.4f)));Occlude(space,new Bounds(new Vector3(0,3.2f,0),new Vector3(10,6.4f,9.6f)),front,low);
        foreach(float x in new[]{85.4f,90.8f}){var shelf=Fit("SM_Prop_Shelf_05",root,new Vector3(x,y+.03f,79.9f),new Vector3(4.2f,4.2f,1.1f),0,false);for(int k=0;k<3;k++)for(int i=0;i<4;i++)Fit("SM_Prop_CardboardBox_01",root,new Vector3(x-1.5f+i,y+.2f+k*1.35f,79.8f),new Vector3(.8f,.62f,.7f),R(-6,6),false);var c=Group("Shelf",solid);c.position=new Vector3(x,y+2,79.9f);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(4.2f,4,1.2f);}
        Fit("SM_Prop_Crate_Wood_01",root,new Vector3(84.1f,y+.03f,74.4f),new Vector3(1.5f,1.4f,1.5f),0,false);{var c=Group("Crate",solid);c.position=new Vector3(84.1f,y+.7f,74.4f);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(1.6f,1.4f,1.6f);}
        var table=Material("Trestle",new Color(.36f,.24f,.15f));Box("Table",root,new Vector3(89.6f,y+1.45f,77.6f),new Vector3(3.4f,.14f,1.3f),table);foreach(float x in new[]{88.3f,90.9f})Box("Table leg",root,new Vector3(x,y+.7f,77.6f),new Vector3(.16f,1.4f,1.1f),table);{var c=Group("Table",solid);c.position=new Vector3(89.6f,y+.75f,77.6f);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(3.4f,1.5f,1.3f);}
        boxProp=Fit("SM_Prop_CardboardBox_01",root,new Vector3(89.2f,y+1.53f,77.6f),new Vector3(1.1f,.66f,.9f),8,false);foreach(var t in boxProp.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;var lampBox=Box("Bulb",root,new Vector3(88.6f,y+4.7f,76),new Vector3(.5f,.3f,.5f),Glow("Door lamp",new Color(1,.93f,.74f),2.2f));Lamp("Store lamp",new Vector3(88.6f,y+4.3f,76),new Color(1,.78f,.5f),24,11).transform.SetParent(root,true);
        var block=Group("Door 4 / shut",world);block.position=new Vector3(DoorX[3],y+2.4f,70.8f);block.gameObject.AddComponent<BoxCollider>().size=new Vector3(5,4.8f,.8f);var o=block.gameObject.AddComponent<NavMeshObstacle>();o.size=new Vector3(5,4.8f,1.2f);o.carving=true;block.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;storeBlock=block.gameObject;
    }
    // Both ways stand open while the ground is baked and every place is checked; the finished scene has them shut.
    // The shared step puts a base under everything that opens. A ramp keeps its own stepped shape, or it would open under the feet of whoever walks on it.
    static void Bases()
    {
        var ways=occluders.Where(e=>e.parts!=null&&e.parts.Length==6).ToDictionary(e=>e.space,e=>(e.volume,e.parts));CampaignSeeThroughSetup.AddBases("ALVEOLI ABYSS");int kept=0;
        foreach(var o in All<MissionOccluders>())foreach(var e in o.entries)if(e.space!=null&&ways.TryGetValue(e.space,out var own)){e.volume=own.volume;e.parts=own.parts;kept++;}Require(kept==4,"Four ways keep their shape, "+kept);
    }
    static void Unlock(){storeBlock.SetActive(false);tunnelBlock.SetActive(false);}static void Lock(){storeBlock.SetActive(true);tunnelBlock.SetActive(true);}
    static Transform tunnelBars;static GameObject tunnelBlock,tunnelRed,tunnelGreen;
    static void Tunnel()
    {
        var y=FloorY;var concrete=Material("Door concrete",new Color(.55f,.55f,.50f));var root=Group("Rail tunnel",world);var dark=Material("Tunnel dark",new Color(.075f,.075f,.08f));
        {var g=Group("Ground / tunnel",solid);g.position=new Vector3(134,y-.5f,35.3f);g.gameObject.AddComponent<BoxCollider>().size=new Vector3(13,1,6.4f);}Box("Tunnel floor",root,new Vector3(135.4f,y-.02f,35.3f),new Vector3(11,.1f,6.6f),dark);
        foreach(int s in new[]{-1,1}){Box("Portal",root,new Vector3(130,y+2.9f,35.3f+s*4),new Vector3(2.6f,5.8f,1.6f),concrete);Box("Tunnel wall",root,new Vector3(136,y+2.8f,35.3f+s*3.4f),new Vector3(10,5.6f,.3f),dark);var c=Group("Portal",solid);c.position=new Vector3(135,y+2.9f,35.3f+s*3.9f);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(12.6f,5.8f,1.4f);}Box("Portal top",root,new Vector3(130,y+6,35.3f),new Vector3(2.8f,1.4f,9.8f),concrete);Box("Tunnel ceiling",root,new Vector3(136,y+5.6f,35.3f),new Vector3(10,.2f,6.8f),dark);Box("Tunnel end",root,new Vector3(141,y+2.8f,35.3f),new Vector3(.2f,5.6f,6.8f),Material("Shaft black",new Color(.012f,.013f,.016f),true,true));
        tunnelBars=Group("Barred gate",root);var bar=Material("Gate bars",new Color(.62f,.47f,.12f));for(int i=0;i<9;i++)Box("Bar",tunnelBars,new Vector3(129.2f,y+2.6f,32.3f+i*.75f),new Vector3(.16f,5.2f,.16f),bar);foreach(float h in new[]{.5f,2.6f,4.8f})Box("Bar",tunnelBars,new Vector3(129.2f,y+h,35.3f),new Vector3(.18f,.2f,6.4f),bar);foreach(var t in tunnelBars.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;
        var block=Group("Rail tunnel / shut",world);block.position=new Vector3(129.4f,y+2.6f,35.3f);block.gameObject.AddComponent<BoxCollider>().size=new Vector3(.8f,5.2f,6.4f);var o=block.gameObject.AddComponent<NavMeshObstacle>();o.size=new Vector3(1.4f,5.2f,6.6f);o.carving=true;block.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;tunnelBlock=block.gameObject;
        tunnelRed=Box("Gate lamp, shut",root,new Vector3(128.5f,y+6,35.3f),new Vector3(.2f,.6f,1.2f),Glow("Lamp red",new Color(1,.16f,.10f),1.9f));tunnelGreen=Box("Gate lamp, open",root,new Vector3(128.5f,y+6,35.3f),new Vector3(.2f,.6f,1.2f),Glow("Lamp green",new Color(.2f,1,.4f),1.6f));tunnelGreen.SetActive(false);foreach(var g in new[]{tunnelRed,tunnelGreen})g.isStatic=false;
        // Rails across the floor to the crane.
        var v=new List<Vector3>();var t2=new[]{new List<int>(),new List<int>()};for(int i=0;i<23;i++)Cube(v,t2[0],new Vector3(98.6f+i*1.5f,y+.05f,35.3f),new Vector3(.5f,.1f,3.4f));foreach(int s in new[]{-1,1})Cube(v,t2[1],new Vector3(115,y+.16f,35.3f+s*1.05f),new Vector3(33.6f,.14f,.16f));MeshObject("Rails",dressing,SaveMesh("AlveoliRails",v,t2),Material("Sleepers",new Color(.27f,.19f,.13f)),Material("Rail steel",new Color(.42f,.36f,.32f)));
    }

    // ---- Three huts on the ledge: doors to the south, roofs that come away
    static void Hut(string name,Vector3 at,float w,float d,Color paint)
    {
        float y=LedgeY;const float h=4.3f,gap=3.4f;var root=Group(name,world);root.position=new Vector3(at.x,y,at.z);var m=Material(name+" wall",paint);var rs=new List<Renderer>();
        void W(Vector3 c,Vector3 s,bool hit=true,Material q=null){var b=Box("Wall",root,c,s,q??m);rs.Add(b.GetComponent<Renderer>());if(!hit)return;var k=Group("Hut wall",solid);k.position=root.position+c;k.gameObject.AddComponent<BoxCollider>().size=s;}
        float side=(w-gap)/2;W(new Vector3(0,h/2,d/2),new Vector3(w,h,.3f));foreach(int s in new[]{-1,1}){W(new Vector3(s*w/2,h/2,0),new Vector3(.3f,h,d));W(new Vector3(s*(gap/2+side/2),h/2,-d/2),new Vector3(side,h,.3f));}W(new Vector3(0,h-.4f,-d/2),new Vector3(gap,.8f,.3f),false);
        var roof=Material("Hut roof",new Color(.27f,.37f,.44f));var top=new[]{(new Vector3(0,h+.35f,-d/4-.25f),-9f),(new Vector3(0,h+.35f,d/4+.25f),9f)};foreach(var (c,a) in top){var g=Box("Roof",root,c,new Vector3(w+1.2f,.2f,d/2+.9f),roof);g.transform.localRotation=Quaternion.Euler(a,0,0);rs.Add(g.GetComponent<Renderer>());}
        Box("Hut floor",root,new Vector3(0,.04f,0),new Vector3(w,.08f,d),Material("Hut floor",new Color(.40f,.33f,.25f)));Box("Hut lamp",root,new Vector3(0,h-.5f,-d/2-.35f),new Vector3(1.2f,.22f,.4f),Glow("Door lamp",new Color(1,.93f,.74f),2.2f));
        var space=Group("Camera volume / "+name,world);space.position=root.position;var low=Low(space,m,(new Vector3(-w/2,.4f,0),new Vector3(.3f,.8f,d)),(new Vector3(w/2,.4f,0),new Vector3(.3f,.8f,d)),(new Vector3(0,.4f,d/2),new Vector3(w,.8f,.3f)),(new Vector3(-(gap+side)/2,.4f,-d/2),new Vector3(side,.8f,.3f)),((new Vector3((gap+side)/2,.4f,-d/2),new Vector3(side,.8f,.3f))));Occlude(space,new Bounds(Vector3.up*(h/2+.4f),new Vector3(w+.8f,h+.8f,d+1)),rs,low);
    }
    static void Note(string name,Vector3 at,Vector2 size,float yaw,string words,float letters,Color paper){var g=Box(name,dressing,at,new Vector3(size.x,.03f,size.y),Material("Paper "+ColorUtility.ToHtmlStringRGB(paper),paper),false,yaw);if(words!=null)Words(words,dressing,at+Vector3.up*.03f,Quaternion.Euler(90,yaw,0),size*.94f,letters,new Color(.15f,.12f,.1f));}
    static Transform lever;
    static void Huts()
    {
        float y=LedgeY;Hut("Office",new Vector3(24,0,76.5f),10.4f,8,new Color(.42f,.46f,.37f));Hut("Seal hut",new Vector3(139.8f,0,42.6f),7.8f,7.4f,new Color(.47f,.41f,.27f));Hut("Pump house",new Vector3(134.7f,0,80.8f),8.6f,7.2f,new Color(.27f,.36f,.42f));
        float Desk(float x,float z,float w){var d=Fit("SM_Prop_Desk_01",solid,new Vector3(x,y+.08f,z),new Vector3(w,1.45f,1.4f));return Bounds(d).max.y;}
        float t=Desk(22.6f,78.9f,3.6f);Note("Delivery book",new Vector3(22.2f,t+.03f,78.8f),new Vector2(1.3f,.95f),-6,"PERSONAL EFFECTS\nSTORED BELOW\nDOORS 1 TO 6",1.1f,new Color(.90f,.86f,.72f));Prop("SM_Prop_Radio_01",dressing,new Vector3(23.6f,t,79),190,1.5f,false);Fit("SM_Prop_Shelf_05",solid,new Vector3(27.6f,y+.08f,79.6f),new Vector3(2.8f,3.6f,1));P("SM_Prop_Crate_Wood_01",20,74,0,1.3f);
        t=Desk(139.8f,45.3f,3.4f);Note("Seal slip",new Vector3(139.6f,t+.03f,45.2f),new Vector2(.7f,1),4,"6184",1.6f,new Color(.93f,.88f,.74f));P("SM_Prop_Crate_Wood_01",142.3f,41,12,1.2f);
        t=Desk(132.6f,83.2f,3);Note("Extra file",new Vector3(132.5f,t+.03f,83),new Vector2(.8f,1.05f),-8,"1 OCT",1.4f,new Color(.92f,.86f,.72f));var pump=P("SM_Prop_Barrel_01",134.9f,83.4f,0,1.5f);
        // The red switch for the tunnel gate.
        Box("Switch box",dressing,new Vector3(137,y+2,84),new Vector3(1.1f,1.7f,.3f),Material("Switch box",new Color(.60f,.12f,.09f)));lever=Group("Lever",world);lever.position=new Vector3(137,y+2,83.8f);Box("Handle",lever,new Vector3(0,.4f,-.1f),new Vector3(.16f,.9f,.16f),Material("Handle",new Color(.92f,.90f,.84f))).isStatic=false;lever.localRotation=Quaternion.Euler(-35,0,0);Words("RAIL TUNNEL",dressing,new Vector3(137,y+3.2f,83.8f),Quaternion.identity,new Vector2(3,.5f),2.2f,new Color(.95f,.92f,.84f));
    }
    static Transform hook;
    static void Machines()
    {
        float y=FloorY;var yellow=Yellow();
        // A crane stands over the shaft; its load hangs where nothing can be seen below it.
        var crane=Group("Crane",world);foreach(float x in new[]{74.2f,97.8f}){Box("Crane leg",crane,new Vector3(x,y+5.6f,38),new Vector3(.9f,11.2f,.9f),yellow);var c=Group("Crane leg",solid);c.position=new Vector3(x,y+3,38);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(1,6,1);}Box("Crane beam",crane,new Vector3(86,y+11.4f,38),new Vector3(24.5f,.9f,1),yellow);Box("Crane trolley",crane,new Vector3(86,y+10.7f,38),new Vector3(1.6f,.6f,1.4f),Steel());
        hook=Group("Load on the hook",world);hook.position=new Vector3(86,y+10.6f,38);Box("Cable",hook,new Vector3(0,-5,0),new Vector3(.09f,10,.09f),Steel()).isStatic=false;var load=Fit("SM_Prop_Crate_Stack_01",hook,new Vector3(86,y-.6f,38),new Vector3(2.4f,1.7f,2.4f),0,false);foreach(var t in load.GetComponentsInChildren<Transform>())t.gameObject.isStatic=false;Box("Load board",hook,new Vector3(0,-11.3f,0),new Vector3(3,.2f,3),Material("Pallet",new Color(.48f,.34f,.20f))).isStatic=false;
        // Rail round the shaft: seen, and solid.
        var v=new List<Vector3>();var tr=new List<int>();var ring=Group("Shaft rail",dressing);for(int i=0;i<28;i++){float a=i*Mathf.PI/14,b=(i+1)*Mathf.PI/14;var c=new Vector2(Shaft.x,Shaft.z);var p=At(c+Dir(a)*9.4f,y);var q=At(c+Dir(b)*9.4f,y);Cube(v,tr,p+Vector3.up*.75f,new Vector3(.18f,1.5f,.18f));foreach(float h in new[]{.75f,1.45f})Bar(ring,p+Vector3.up*h,q+Vector3.up*h,.1f,yellow);var w=Group("Shaft rail",solid);w.SetPositionAndRotation((p+q)/2+Vector3.up*.65f,Quaternion.LookRotation(q-p));w.gameObject.AddComponent<BoxCollider>().size=new Vector3(.4f,1.3f,(q-p).magnitude+.3f);}MeshObject("Shaft rail posts",dressing,SaveMesh("AlveoliRailPosts",v,new[]{tr}),yellow);
        // Truck and generator by the office; the tower and barrier at the main gate.
        var truck=P("SM_Veh_Truck_01",16.6f,58.6f,92,1.6f);var cover=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Resolve("SM_Veh_Truck_01_Canopy")),truck.transform);cover.transform.localPosition=Vector3.zero;cover.transform.localRotation=Quaternion.identity;cover.transform.localScale=Vector3.one;foreach(var c in cover.GetComponentsInChildren<Collider>())c.enabled=false;occluders.RemoveAll(e=>e.space.name=="Camera volume / SM_Veh_Truck_01");Veil(truck);P("SM_Prop_Generator_Large_01",12.6f,68,0,1.4f);
        var tower=Prop("SM_Bld_GuardTower_01",dressing,new Vector3(-12,0,63),160,1.3f,false);foreach(float z in new[]{43.2f,52.8f})Box("Gate post",dressing,new Vector3(-3,1.7f,z),new Vector3(.8f,3.4f,.8f),yellow);var arm=Box("Barrier, raised",dressing,new Vector3(-3,5.4f,51),new Vector3(.24f,.24f,8),Material("Barrier",new Color(.86f,.84f,.78f)));arm.transform.localRotation=Quaternion.Euler(66,0,0);
    }
    static readonly (float x,float z)[] Posts1={(13,41),(32,28),(34,63),(46,82),(72,88),(100,82),(127,82),(150,62),(148,34),(122,5.4f),(84,4),(53,5),(66,56),(97,51),(116,62),(63,20),(106,19.6f),(121,43.4f)};
    static void LampPost(float x,float z)
    {
        float y=H(x,z);var steel=Steel();var root=Group("Lamp post",dressing);Box("Pole",root,new Vector3(x,y+3.3f,z),new Vector3(.2f,6.6f,.2f),steel);Box("Arm",root,new Vector3(x,y+6.6f,z),new Vector3(1.8f,.14f,.14f),steel);foreach(int s in new[]{-1,1})Box("Lamp head",root,new Vector3(x+s*.7f,y+6.5f,z-.15f),new Vector3(.7f,.34f,.5f),Glow("Lamp head",new Color(1,.90f,.66f),1.9f));var c=Group("Lamp post",solid);c.position=new Vector3(x,y+2,z);c.gameObject.AddComponent<BoxCollider>().size=new Vector3(.5f,4,.5f);
    }
    // Hexagonal canisters on a pallet, strapped together, as in the pictures.
    static void Canisters(float x,float z,float yaw,Color paint)
    {
        float y=H(x,z);var root=Group("Canisters",solid);root.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,yaw,0));var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>(),new List<int>()};Cube(v,t[2],new Vector3(0,.12f,0),new Vector3(2.9f,.24f,2.9f));
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1}){var c=new Vector3(i*.68f,0,j*.68f);for(int k=0;k<6;k++){float a=k*Mathf.PI/3,b=(k+1)*Mathf.PI/3;Vector3 Q(float w,float h)=>c+new Vector3(Mathf.Sin(w)*.64f,h,Mathf.Cos(w)*.64f);int n=v.Count;v.AddRange(new[]{Q(a,.24f),Q(b,2.1f),Q(b,.24f),Q(a,.24f),Q(a,2.1f),Q(b,2.1f),c+Vector3.up*2.1f,Q(a,2.1f),Q(b,2.1f)});t[0].AddRange(new[]{n,n+2,n+1,n+3,n+5,n+4,n+6,n+7,n+8});}Cube(v,t[1],c+new Vector3(.2f,2.13f,.1f),new Vector3(.2f,.08f,.2f));}foreach(float h in new[]{.8f,1.6f})foreach(var (c,s) in new[]{(new Vector3(0,h,1.27f),new Vector3(2.1f,.14f,.06f)),(new Vector3(0,h,-1.27f),new Vector3(2.1f,.14f,.06f)),(new Vector3(1.25f,h,0),new Vector3(.06f,.14f,2.1f)),(new Vector3(-1.25f,h,0),new Vector3(.06f,.14f,2.1f))})Cube(v,t[1],c,s);
        // Corners first, so the shape is the same everywhere and needs one mesh only.
        var g=MeshObject("Canisters",root,SaveMesh("AlveoliCanisters",v,t),Material("Canister "+ColorUtility.ToHtmlStringRGB(paint),paint),Material("Strap",new Color(.24f,.25f,.26f)),Material("Pallet",new Color(.48f,.34f,.20f)));var b2=root.gameObject.AddComponent<BoxCollider>();b2.center=Vector3.up*1.05f;b2.size=new Vector3(2.8f,2.1f,2.8f);
    }
    static void Props()
    {
        foreach(var (x,z) in Posts1)LampPost(x,z);
        foreach(var (x,z,a) in new[]{(59.6f,73.2f,4f),(74,73.4f,-6),(99.6f,73.4f,0),(118,82,8),(32.6f,17,20),(21,31,12),(150,66,-10),(144,53.4f,6),(107,7,0),(85,4.6f+2,-8),(47,60,0),(79.6f,61,10),(102.6f,62,-12),(112,60.6f,0),(69.6f,43.6f,14),(101.6f,44.6f,0),(73,22,4),(97,22,-8),(108,22,6),(52,29,0)})P("SM_Prop_Crate_Stack_01",x,z,a,1.55f);
        var white=new Color(.60f,.67f,.71f);var olive=new Color(.33f,.37f,.17f);foreach(var (x,z,a,c) in new[]{(114f,74.6f,10f,white),(148,71,0,white),(11.6f,24.6f,14,white),(74,4.6f,0,white),(117.6f,7.6f,30,white),(134.4f,64.4f,0,olive),(22.6f,39,8,olive),(97,5,-6,olive),(57.4f,24.4f,0,olive),(64.4f,28.4f,12,white),(106.6f,41.4f,0,white),(93.4f,61.4f,20,white)})Canisters(x,z,a,c);
        // An empty cable drum.
        {var root=Group("Cable drum",solid);root.position=new Vector3(76.4f,FloorY,51.4f);foreach(float h in new[]{.1f,1.3f}){var d=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Object.DestroyImmediate(d.GetComponent<Collider>());d.transform.SetParent(root,false);d.transform.localPosition=Vector3.up*h;d.transform.localScale=new Vector3(2.6f,.1f,2.6f);d.GetComponent<Renderer>().sharedMaterial=Material("Drum",new Color(.50f,.38f,.24f));}var c=GameObject.CreatePrimitive(PrimitiveType.Cylinder);Object.DestroyImmediate(c.GetComponent<Collider>());c.transform.SetParent(root,false);c.transform.localPosition=Vector3.up*.7f;c.transform.localScale=new Vector3(1.5f,.6f,1.5f);c.GetComponent<Renderer>().sharedMaterial=Steel();var b=root.gameObject.AddComponent<BoxCollider>();b.center=Vector3.up*.7f;b.size=new Vector3(2.3f,1.4f,2.3f);}
        foreach(var (x,z,s) in new[]{(34f,43.4f,1.7f),(36,57,1.4f),(37,70,1.5f),(8,37,2.6f),(24,8,2.4f),(38,4,2.2f),(66,3,1.6f),(136,14,2.8f),(150,26,2.4f),(151,76,2.2f),(112,88,1.7f),(82,90,1.4f),(44,24,1.8f),(48,66,1.6f),(58,61,1.2f),(84,63,1.3f),(104,57,1.2f),(120,24,1.9f),(84,21,1.7f),(70,34,1.1f)})Boulder(new Vector3(x,H(x,z),z),s,true,new Color(.44f,.42f,.37f));
        foreach(var (x,z,h) in new[]{(44f,88f,6.4f),(122,89,6),(143,76,5.6f),(20,20,6.6f),(9,31,6),(92,5.6f,5.6f),(130,18,6.4f),(146,36.6f,6),(138,22,5.4f)})Tree(new Vector3(x,H(x,z),z),true,h,true);
        foreach(var (x,z) in new[]{(35f,31f),(30,69),(56,83),(90,89),(112,79),(147,44),(118,15),(64,8),(28,13),(46.6f,49),(70,63),(92,28),(124,58),(60,46)}){var g=Prop("Military/SM_Generic_TreeDead_01",dressing,new Vector3(x,H(x,z),z),dice.Next(360),1,false);var b=Bounds(g);g.transform.localScale*=1.5f/b.size.y;b=Bounds(g);g.transform.position+=Vector3.up*(H(x,z)-.1f-b.min.y);foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(_=>Material("Dead bush",new Color(.36f,.30f,.23f))).ToArray();r.shadowCastingMode=ShadowCastingMode.Off;}}
    }
    static GameObject Boulder(Vector3 at,float s,bool collide,Color color)
    {
        var g=Lump(collide?solid:dressing,at+Vector3.up*s*.18f,new Vector3(s*R(.55f,.7f),s*R(.34f,.46f),s*R(.5f,.62f)),Material("Boulder",color));if(collide){var box=g.AddComponent<BoxCollider>();box.size=new Vector3(1.5f,1.4f,1.5f);}return g;
    }
    static Mesh blob;static GameObject Lump(Transform parent,Vector3 at,Vector3 size,Material m){if(blob==null){Sphere();var v=new List<Vector3>();var t=new List<int>();var wild=ball.Select(q=>q*R(.86f,1.12f)).ToArray();for(int i=0;i<ballFaces.Length;i++){v.Add(wild[ballFaces[i]]);t.Add(i);}blob=SaveMesh("AlveoliLump",v,new[]{t});}var g=MeshObject("Boulder",parent,blob,m);g.transform.position=at;g.transform.localScale=size;g.transform.rotation=Quaternion.Euler(0,R(0,360),0);return g;}

    // ---- The forest: the project's own trees in the pictures' two shapes, in shared meshes
    static void Tree(Vector3 at,bool fir,float height,bool near)
    {
        var g=Prop("Military/"+(fir?FirTree:Pick("SM_Generic_Tree_01","SM_Generic_Tree_03")),near?solid:dressing,at,dice.Next(360),1,false);var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=Vector3.up*(at.y-.1f-b.min.y);
        foreach(var r in g.GetComponentsInChildren<Renderer>()){var source=r.sharedMaterial;string n="Forest "+source.name+(fir?" fir":" broad");var path=Folder+"/"+n+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(source);AssetDatabase.CreateAsset(m,path);}m.color=fir?new Color(.42f,.62f,.52f):new Color(.52f,.70f,.60f);m.enableInstancing=true;EditorUtility.SetDirty(m);r.sharedMaterials=r.sharedMaterials.Select(_=>m).ToArray();if(!near&&Outer(at.x,at.z)>40)r.shadowCastingMode=ShadowCastingMode.Off;}
        if(!near)return;var trunk=Group("Tree trunk",solid);trunk.position=at+Vector3.up*2;trunk.gameObject.AddComponent<BoxCollider>().size=new Vector3(1,4,1);b=Bounds(g);var space=Group("Camera volume / tree",world);space.position=new Vector3(b.center.x,at.y,b.center.z);Occlude(space,new Bounds(Vector3.up*b.size.y/2,new Vector3(b.size.x*.8f,b.size.y,b.size.z*.8f)),g.GetComponentsInChildren<Renderer>(),null);
    }
    const string FirTree="SM_Generic_Tree_02";
    static void Rim()
    {
        // Fence along the edge of the forest floor, with the gap in the south and the gate in the west.
        var panels=new List<Vector3>();var pt=new List<int>();var frame=new List<Vector3>();var ft=new List<int>();var turns=Turns(Mid,64,new Vector2(44.4f,-8.5f),new Vector2(49.6f,-8.5f),new Vector2(-2.5f,43),new Vector2(-2.5f,53));var line=turns.Select(a=>{var p=Ray(Mid,Dir(a),Outer);return p+Out(p,Outer)*6.5f;}).ToArray();
        void Beam(Vector3 a,Vector3 b,float w,float h,List<Vector3> v,List<int> t){var d=(b-a).normalized;var s=Vector3.Cross(Vector3.up,d).normalized*w/2;var u=Vector3.up*h/2;var q=new[]{a-s-u,a-s+u,a+s+u,a+s-u,b-s-u,b-s+u,b+s+u,b+s-u};foreach(var f in new[]{new[]{0,1,2,3},new[]{7,6,5,4},new[]{4,5,1,0},new[]{3,2,6,7},new[]{1,5,6,2},new[]{4,0,3,7}}){int k=v.Count;foreach(int i in f)v.Add(q[i]);t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}}
        for(int i=0;i<line.Length;i++)
        {
            var a=line[i];var b=line[(i+1)%line.Length];var m=(a+b)/2;if(m.x>44&&m.x<50&&m.y<0||m.x<2&&m.y>42.8f&&m.y<53.2f)continue;Vector3 A(float y)=>At(a,y);Vector3 B(float y)=>At(b,y);Beam(A(2),B(2),.06f,3.3f,panels,pt);foreach(float y in new[]{.25f,3.75f})Beam(A(y),B(y),.16f,.16f,frame,ft);foreach(float y in new[]{4.3f,4.8f})Beam(A(y),B(y),.05f,.05f,frame,ft);foreach(var p in new[]{a,b})Cube(frame,ft,At(p,2.45f),new Vector3(.22f,4.9f,.22f));
        }
        MeshObject("Fence panels",dressing,SaveMesh("AlveoliFencePanels",panels,new[]{pt}),Material("Fence mesh",new Color(.09f,.12f,.15f),false,true));MeshObject("Fence frame",dressing,SaveMesh("AlveoliFenceFrame",frame,new[]{ft}),Material("Fence steel",new Color(.30f,.35f,.40f),false,true));
        // The gap: two bent yellow posts mark the metal steps.
        foreach(float x in new[]{44.4f,49.6f})Box("Bent post",dressing,new Vector3(x,.8f,-8.4f),new Vector3(.2f,1.6f,.2f),Yellow()).transform.localRotation=Quaternion.Euler(8,0,x<47?14:-10);
        bool Clear(float x,float z){var q=new Vector3(x,0,z);return ToLine(q,L(-60,24,-33,13.4f,12.8f,-7.5f,30.4f,-11.4f,42.6f,-10.4f,47,-6))<5.4f||z>27&&z<55&&x<8||x>-20&&x<-4&&z>55&&z<71;}
        // Dense to the north, thin in the south, where the camera flies.
        var stand=new List<Vector2>();for(int i=0;i<4200&&stand.Count<430;i++){float x=R(-90,250),z=R(-70,205);float d=Outer(x,z);bool south=z<8&&x>-26&&x<176;if(d<(south?20:11.5f)||Clear(x,z)||south&&(d<30||i%3>0)&&!(i%7==0&&d>22))continue;var p=new Vector2(x,z);float room=d<45?6.2f:8.6f;if(stand.Any(q=>(q-p).sqrMagnitude<room*room))continue;stand.Add(p);bool walk=x<50&&z<40&&ToLine(new Vector3(x,0,z),L(-33,13.4f,12.8f,-7.5f,30.4f,-11.4f,47,-6))<22;Tree(new Vector3(x,0,z),i%5<3,R(9,15)*(south?.8f:1),walk);}
        for(int i=0;i<60;i++){float x=R(-50,190),z=R(-40,120);if(Outer(x,z)<9||Clear(x,z))continue;Boulder(new Vector3(x,0,z),R(1,2.6f),false,new Color(.40f,.42f,.38f));}
    }
    static void Hiding()
    {
        for(int i=0;i<8;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var h=HidingPlaces[i];var p=new Vector3(h.at.x,H(h.at.x,h.at.z),h.at.z);spot.SetPositionAndRotation(p,Quaternion.identity);crate.SetPositionAndRotation(p,Quaternion.identity);crate.position+=Vector3.up*(p.y-Bounds(crate.gameObject).min.y);var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=p;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=p+h.step;}
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Wet daylight",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(52,-34,0);sun.color=new Color(.74f,.85f,.92f);sun.intensity=.95f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.55f;RenderSettings.sun=sun;
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogStartDistance=95;RenderSettings.fogEndDistance=430;
        var sky=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Rain sky.mat");if(sky==null){sky=new Material(SharedMaterial("Larynx cloud sky"));AssetDatabase.CreateAsset(sky,Folder+"/Rain sky.mat");}sky.SetColor("_Zenith",new Color(.27f,.34f,.37f));sky.SetColor("_Shade",new Color(.30f,.37f,.40f));sky.SetColor("_Lit",new Color(.40f,.48f,.51f));sky.SetColor("_Glow",new Color(.38f,.45f,.47f));sky.SetFloat("_Cover",.6f);EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.42f,.50f,.54f);RenderSettings.ambientEquatorColor=new Color(.34f,.38f,.38f);RenderSettings.ambientGroundColor=new Color(.20f,.20f,.18f);
        string path=Folder+"/Alveoli grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset(Shared+"Larynx grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.colorFilter.Override(Color.white);c.postExposure.Override(.72f);c.saturation.Override(-4);EditorUtility.SetDirty(c);}if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(-4);EditorUtility.SetDirty(w);}
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.Skybox;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }
    static readonly Vector3 Behind=new Vector3(0,16.6f,-10.6f);
    static void CaptureLook()
    {
        bool fog=RenderSettings.fog;Capture("after-reference-view",new Vector3(80,64,-62),new Vector3(80,-9,42),false,0,56);Capture("after-map",new Vector3(82,180,46),new Vector3(82,0,46),true,60);Capture("after-doors-view",new Vector3(76,-3.4f,55),new Vector3(92,-11.4f,71),false,0,56);
        foreach(var (n,p) in new[]{("start",Start),("path",new Vector3(20,0,-9)),("gap",new Vector3(47,0,-6)),("steps",new Vector3(47,0,12)),("south",new Vector3(80,0,1.4f)),("office",BookAt),("west",new Vector3(17,0,53.6f)),("north",new Vector3(80,0,82)),("hut",SlipAt),("pump",FileAt),("east",new Vector3(123,0,53)),("stepside",new Vector3(122,0,57)),("door3",new Vector3(77,0,68)),("store",BoxAt),("floor",new Vector3(86,0,50)),("floorsouth",new Vector3(80,0,18.2f)),("rampside",new Vector3(46,0,41)),("tunnel",TunnelAt),("gate",GateAt)})
        {
            var at=new Vector3(p.x,H(p.x,p.z),p.z);var focus=at+Vector3.up*1.5f;var eye=focus+Behind;var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,at+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,at+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)if(r!=null)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone){foreach(var r in e.shell)if(r!=null)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}
        }
    }
}
