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

// The town: four streets north to south, two west to east, one main road, and a raised road that has come down over it. X runs east and Z north, as in the brief.
public static partial class MistReconstruction
{
    static readonly Vector3 Start=new Vector3(-14,0,23.5f),TowerAt=new Vector3(56,0,13),AmberAt=new Vector3(110,0,45),GreenAt=new Vector3(152,0,71),YaazAt=new Vector3(155,0,68.8f),RadioAt=new Vector3(145.6f,0,32.4f),LogAt=new Vector3(143.4f,0,31),ExitAt=new Vector3(30,0,112),Crossing=new Vector3(99,0,56);
    static readonly Vector3 RedLamp=new Vector3(56,17.2f,13),AmberLamp=new Vector3(110,14.2f,49),GreenLamp=new Vector3(147.6f,11.2f,65.6f);
    static readonly (Vector3 at,Vector3 step,float yaw)[] HidingPlaces={(new Vector3(34,0,-9),new Vector3(0,0,2.8f),0),(new Vector3(74,0,-9),new Vector3(0,0,2.8f),0),(new Vector3(120,0,17),new Vector3(0,0,2.8f),0),(new Vector3(106,0,95),new Vector3(0,0,-2.8f),0),(new Vector3(54,0,95),new Vector3(0,0,-2.8f),0)};
    static readonly (string,Vector3)[] Checks={("start",Start),("south street",new Vector3(20,0,23.5f)),("back lane",new Vector3(48,0,-7)),("water tower",new Vector3(56,0,8.6f)),("2nd street",new Vector3(80,0,40)),("amber light",new Vector3(106.6f,0,45)),("crossing",Crossing),("north side",new Vector3(99,0,66)),("north street",new Vector3(110,0,87.5f)),("3rd street",new Vector3(140,0,78)),("green light",GreenAt),("signal log",LogAt),("1st street",new Vector3(30,0,80)),("way out",ExitAt)};
    static float H(float x,float z)=>0;

    static partial void Run(string command){if(command=="build")Build();else if(command=="look"){Open();CaptureLook();}else if(command=="look-walks")Walks();else if(command=="look-ending")Ending();else RunMission(command);}
    static partial void RunMission(string command);
    static partial void PopulateMission();static void Populate()=>PopulateMission();
    static void Build()
    {
        RestoreBase();Directory.CreateDirectory(Folder);AssetDatabase.Refresh();assets.Clear();occluders.Clear();houses.Clear();shine.Clear();halos.Clear();font=All<TMP_Text>().Select(t=>t.font).First(f=>f!=null);File.Delete("Library/MistRecovery/build-times.txt");
        try{
            Missing();PutOldLevelAway();environment.gameObject.AddComponent<NavMeshSurface>();world=Group(World,environment);walls=Group("Walls",world);solid=Group("Props with collision",world);dressing=Group("Dressing without collision",world);
            foreach(var step in new Action[]{Pictures,Ground,Houses,RaisedRoad,WaterTower,Station,Radio,Vehicles,Poles,StreetSigns,Props,Edge,Outside,ArmouredRoad,Decals,Hiding,Stalls,Flatten,MistSheets,Lighting,Bake,Town,Populate,Bases,Save}){var began=DateTime.UtcNow;step();File.AppendAllText("Library/MistRecovery/build-times.txt",step.Method.Name+" "+(DateTime.UtcNow-began).TotalSeconds.ToString("F1")+"\n");}File.WriteAllText(BuiltHash,Hash(ScenePath));
        }catch{Open();throw;}
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",assets.OrderBy(p=>p)));CaptureLook();
    }
    static void PutOldLevelAway()
    {
        legacy=Group(Legacy,null);environment=Group("Veil of Mist environment",null);crew.Clear();var all=All<NPCController>().OrderBy(g=>g.gameObject.activeInHierarchy?0:1).ThenBy(g=>g.name).ToArray();crew.AddRange(all.Take(Posts.Length));Require(crew.Count==Posts.Length,Posts.Length+" guards, found "+crew.Count);
        foreach(var g in all.Except(crew))g.gameObject.SetActive(false);var home=crew[0].transform.parent;foreach(var g in crew)if(g.transform.parent!=home)g.transform.SetParent(home,true);var post=home;while(post!=null&&post.parent!=null)post=post.parent;
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Sound_Instance","Bar System Manager","ScoreSystem","CustomScore","MissionObjective","LevelManager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray()){if(r==legacy||r==environment||r==post||crew.Any(g=>g.transform==r)||keep.Contains(r.name)||Enumerable.Range(1,5).Any(i=>r.name.Contains("BodyHide - 0"+i))||r.GetComponentInChildren<PlayerScript>(true)!=null||r.GetComponentInChildren<GameManager>(true)!=null)continue;r.SetParent(legacy,true);}
        missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);foreach(var old in All<CustomScore>())old.gameObject.SetActive(false);
    }

    // ---- One mesh from many boxes, a list of triangles for each material
    sealed class Pile
    {
        public readonly List<Vector3> v=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();public readonly Dictionary<Material,List<int>> t=new Dictionary<Material,List<int>>();
        public List<int> Of(Material m){if(!t.TryGetValue(m,out var l))t[m]=l=new List<int>();return l;}
        public void Box(Material m,float x,float y,float z,float w,float h,float d,Quaternion? turn=null)
        {
            var c=new Vector3(x,y,z);var q=turn??Quaternion.identity;var l=Of(m);var s=new Vector3(w,h,d);foreach(var n in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){if(n==Vector3.down&&y-h/2<.06f&&turn==null)continue;var a=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up;var b=Vector3.Cross(n,a);int k=v.Count;foreach(var (i,j) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){var p=Vector3.Scale(n+a*i+b*j,s*.5f);v.Add(c+q*p);uv.Add((Mathf.Abs(n.y)>.5f?new Vector2(c.x+p.x,c.z+p.z):new Vector2(Mathf.Abs(n.x)>.5f?c.z+p.z:c.x+p.x,c.y+p.y))/6);}l.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});}
        }
        public void Face(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float tile=6){var l=Of(m);int k=v.Count;v.AddRange(new[]{a,b,c,d});float w=(d-a).magnitude/tile,h=(b-a).magnitude/tile;uv.AddRange(new[]{new Vector2(0,0),new Vector2(0,h),new Vector2(w,h),new Vector2(w,0)});l.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        public GameObject Make(string name,Transform parent){var ms=t.Keys.ToArray();return MeshObject(name,parent,SaveMesh("Mist "+name,v,ms.Select(m=>t[m]).ToArray(),uv),ms);}
    }
    static Texture2D plaster,zinc,tarPic,earthPic;
    static void Pictures()
    {
        earthPic=Grain("Earth grain",new Color(.265f,.225f,.185f),new Color(.405f,.345f,.285f),.50f,.70f,51);tarPic=Grain("Tarmac grain",new Color(.125f,.130f,.138f),new Color(.235f,.238f,.242f),.34f,.75f,52);
        // Old painted plaster: rain marks from above, patches where the blocks look through.
        plaster=Made("Plaster","4",512,false,(u,w)=>{float k=Wave(u,w,5,61)*.5f+Wave(u,w,17,62)*.3f+Wave(u,w,60,63)*.2f,streak=Wave(u,.5f,40,64)*Mathf.Clamp01(w*1.2f)*.22f;var c=Color.white*(.80f+.20f*k-streak);float hole=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.735f,.765f,Wave(u,w,6,65)*.7f+Wave(u,w,23,66)*.3f));if(hole>0){float row=Mathf.Repeat(w*16,1),col=Mathf.Repeat(u*8+(Mathf.FloorToInt(w*16)%2)*.5f,1);float joint=row<.10f||col<.05f?.62f:1;c=Color.Lerp(c,new Color(.70f,.66f,.61f)*joint*(.85f+.3f*Rnd((int)(u*8),(int)(w*16),67)),hole);}c.a=1;return c;});
        zinc=Made("Zinc","2",512,false,(u,w)=>{float rib=.84f+.16f*Mathf.Sin(u*2*Mathf.PI*20);float rust=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.66f,Wave(u,w,5,71)*.55f+Wave(u,w,14,72)*.3f+Wave(u,w,50,73)*.15f));float sheet=Mathf.Repeat(w*3,1)<.02f?.6f:1;var c=Color.Lerp(new Color(.52f,.53f,.53f),new Color(.40f,.235f,.155f),rust)*rib*sheet;c.a=1;return c;});
        LightPictures();
    }
    static Material Painted(Color c){var m=Wet("Wall "+ColorUtility.ToHtmlStringRGB(c),plaster,.05f,c);m.enableInstancing=true;return m;}
    static Material Zinc()=>Wet("Zinc roof",zinc,.18f);static Material Slabs()=>Wet("Bare concrete",Mottled("Concrete texture",new Color(.29f,.29f,.28f),new Color(.40f,.40f,.39f),4,3),.05f,new Color(1.22f,1.20f,1.15f));static Material Dark()=>Material("Window dark",new Color(.075f,.085f,.10f));static Material Bars()=>Material("Window bars",new Color(.24f,.22f,.20f));

    // ---- Ground
    const float Kerb=.05f;
    static readonly (float x0,float z0,float x1,float z1)[] Blocks=(from c in new[]{(-20f,25.5f),(34.6f,75.6f),(84.6f,135.4f),(144.6f,185.6f),(194.6f,206f)} from r in new[]{(-13f,19.2f),(27.8f,49.6f),(62.4f,83.2f),(91.8f,118f)} select (c.Item1,r.Item1,c.Item2,r.Item2)).ToArray();
    static bool OnTar(float x,float z)=>!Blocks.Any(b=>x>b.x0&&x<b.x1&&z>b.z0&&z<b.z1);
    static void Ground()
    {
        var earth=Wet("Town earth",earthPic,.05f);var tar=Wet("Old tarmac",tarPic,.22f);var edge=Slabs();
        {var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();Quad(v,t,uv,-420,-330,640,520,-.03f,26);Shape("Earth outside",dressing,v,t,earth,uv);v=new List<Vector3>();t=new List<int>();uv=new List<Vector2>();foreach(var (a,b,c,d) in new[]{(-420f,50f,640f,62f),(-300f,19.2f,520f,27.8f),(-300,83.2f,520,91.8f),(25.5f,-300,34.6f,420),(75.6f,-300,84.6f,420),(135.4f,-300,144.6f,420),(185.6f,-300,194.6f,420)})Quad(v,t,uv,a,b,c,d,.004f,18);Shape("Streets",dressing,v,t,tar,uv);}
        // The blocks stand a hand above the street, with a kerb and an open gutter round them.
        {var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();foreach(var b in Blocks)Quad(v,t,uv,b.x0,b.z0,b.x1,b.z1,Kerb,22);Shape("Yards",dressing,v,t,earth,uv);var k=new Pile();var gutter=Material("Gutter",new Color(.09f,.095f,.095f));foreach(var b in Blocks)foreach(var (x0,z0,x1,z1) in new[]{(b.x0,b.z0,b.x1,b.z0),(b.x0,b.z1,b.x1,b.z1),(b.x0,b.z0,b.x0,b.z1),(b.x1,b.z0,b.x1,b.z1)}){bool along=Mathf.Abs(x1-x0)>1;float cx=(x0+x1)/2,cz=(z0+z1)/2,sx=along?Mathf.Sign(cz-(b.z0+b.z1)/2):0,sq=along?0:Mathf.Sign(cx-(b.x0+b.x1)/2);k.Box(edge,cx,.05f,cz,along?x1-x0:.34f,.10f,along?.34f:z1-z0);k.Box(gutter,cx+sq*.62f,.012f,cz+sx*.62f,along?x1-x0:.5f,.02f,along?.5f:z1-z0);}k.Make("Kerbs",dressing);}
        {var v=new List<Vector3>();var t=new List<int>();var luck=new System.Random(4);for(float x=-120;x<330;x+=8.4f)if(luck.Next(6)>0)Quad(v,t,null,x,55.86f,x+4.4f,56.14f,.030f,1);foreach(float z in new[]{50.7f,61.3f})for(float x=-120;x<330;x+=13)if(luck.Next(5)>0)Quad(v,t,null,x,z-.09f,x+U(luck,8,13),z+.09f,.030f,1);foreach(float x in new[]{30f,80,140,190})foreach(float z in new[]{48.4f,63.6f})if(x!=80)for(int i=0;i<5;i++)Quad(v,t,null,x-3.6f+i*1.7f,z-1,x-2.8f+i*1.7f,z+1,.030f,1);Shape("Road paint",dressing,v,t,Material("Road white",new Color(.46f,.46f,.44f)));}
        Hard("Ground / town",new Vector3(93,-.5f,52),new Vector3(234,1,136));
    }
    static float U(System.Random l,float a,float b)=>Mathf.Lerp(a,b,(float)l.NextDouble());

    // ---- Houses: block walls, painted in two colours, with a zinc roof or a flat one, burglar bars and a black tank. No way in.
    static readonly List<(float x0,float z0,float x1,float z1)> houses=new List<(float,float,float,float)>();
    static readonly Color Cream=new Color(.71f,.66f,.55f),Ochre=new Color(.68f,.52f,.31f),Green=new Color(.42f,.50f,.42f),Blue=new Color(.40f,.49f,.56f),Pink=new Color(.65f,.47f,.41f),Pale=new Color(.66f,.65f,.61f),Brick=new Color(.45f,.27f,.21f);
    static void House(string name,float x0,float z0,float x1,float z1,Color paint,Color band,bool flat,float h=5.8f,string shop=null,int front=0,bool outside=false)
    {
        var p=new Pile();float w=x1-x0,d=z1-z0;var luck=new System.Random(name.GetHashCode()&0xffff);int seed=0;foreach(char c in name)seed=seed*31+c;luck=new System.Random(seed);var wall=Painted(paint);var low=Painted(band);var trim=Slabs();var dark=Dark();var bars=Bars();
        p.Box(trim,0,.2f,0,w+.3f,.4f,d+.3f);p.Box(low,0,1.05f,0,w+.08f,1.5f,d+.08f);p.Box(wall,0,h/2+.8f,0,w,h-1.6f+.001f,d);
        // Four sides: front 0 south, 1 east, 2 north, 3 west.
        for(int side=0;side<4;side++)
        {
            var turn=Quaternion.Euler(0,side*-90,0);float len=side%2==0?w:d,off=(side%2==0?d:w)/2;int n=Mathf.Max(1,Mathf.FloorToInt((len-1.6f)/4.2f));void At(Material m,float along,float y,float outw,float a,float b,float c){var q=turn*new Vector3(along,0,-(off+outw));p.Box(m,q.x,y,q.z,side%2==0?a:c,b,side%2==0?c:a);}
            int door=side==front?n/2:-1;for(int i=0;i<n;i++){float at=(i-(n-1)/2f)*(len-1.2f)/n;if(i==door){if(shop!=null){At(trim,at,1.95f,.05f,3.5f,3.9f,.16f);At(Material("Shutter "+luck.Next(3),new[]{new Color(.25f,.36f,.42f),new Color(.42f,.26f,.18f),new Color(.30f,.38f,.29f)}[luck.Next(3)]),at,1.8f,.12f,3.1f,3.4f,.10f);for(int k=0;k<6;k++)At(bars,at,.5f+k*.55f,.18f,3.1f,.05f,.04f);}else{At(trim,at,1.95f,.05f,2.1f,3.9f,.16f);At(Material("Steel door "+luck.Next(2),luck.Next(2)==0?new Color(.22f,.31f,.36f):new Color(.36f,.22f,.16f)),at,1.85f,.12f,1.6f,3.4f,.10f);At(bars,at+.55f,1.8f,.20f,.10f,.3f,.08f);At(trim,at,.22f,.6f,2.4f,.44f,1.1f);}continue;}
                if(luck.Next(7)==0)continue;At(trim,at,3.05f,.03f,2.1f,2.0f,.12f);At(dark,at,3.05f,.08f,1.7f,1.6f,.10f);At(trim,at,2.0f,.14f,2.3f,.14f,.34f);for(int k=-2;k<=2;k++)At(bars,at+k*.36f,3.05f,.17f,.06f,1.6f,.05f);At(bars,at,3.05f,.17f,1.7f,.06f,.05f);if(luck.Next(4)==0)At(Material("Board",new Color(.36f,.28f,.20f)),at,3.1f,.24f,2.0f,.5f,.06f);}
        }
        if(flat)
        {
            p.Box(trim,0,h+.12f,0,w+.7f,.34f,d+.7f);foreach(int s in new[]{-1,1}){p.Box(wall,s*(w/2-.1f),h+.65f,0,.35f,.9f,d);p.Box(wall,0,h+.65f,s*(d/2-.1f),w,.9f,.35f);}
            // The black tank every roof has.
            float tx=(luck.Next(2)==0?-1:1)*w*.24f,tz=(luck.Next(2)==0?-1:1)*d*.2f;p.Box(bars,tx,h+.7f,tz,2.2f,.14f,2.2f);foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})p.Box(bars,tx+a*.9f,h+.5f,tz+b*.9f,.14f,.5f,.14f);var tank=Material("Black tank",new Color(.10f,.10f,.11f));for(int k=0;k<3;k++)p.Box(tank,tx,h+1.6f,tz,1.9f,1.7f,.95f,Quaternion.Euler(0,k*60,0));p.Box(trim,-tx,h+.9f,-tz,2.6f,1.2f,2.2f);
        }
        else
        {
            var z=Zinc();bool ridgeX=w>=d;float a=(ridgeX?w:d)/2+.9f,b=(ridgeX?d:w)/2+1.0f,rise=b*.30f,eave=h-.12f;Vector3 V(float along,float y,float across)=>ridgeX?new Vector3(along,y,across):new Vector3(across,y,-along);
            foreach(int s in new[]{-1,1}){if(s>0)p.Face(z,V(a,eave,b),V(a,eave+rise,0),V(-a,eave+rise,0),V(-a,eave,b));else p.Face(z,V(-a,eave,-b),V(-a,eave+rise,0),V(a,eave+rise,0),V(a,eave,-b));p.Face(Bars(),V(s*a,eave-.16f,-b*s),V(s*a,eave,-b*s),V(s*a,eave,b*s),V(s*a,eave-.16f,b*s));int k=p.v.Count;float g=a-.9f;p.v.AddRange(new[]{V(s*g,h,-(b-1)*s),V(s*g,eave+rise,0),V(s*g,h,(b-1)*s)});p.uv.AddRange(new[]{Vector2.zero,new Vector2(1,.4f),new Vector2(2,0)});p.Of(wall).AddRange(new[]{k,k+1,k+2});}
            foreach(int s in new[]{-1,1}){var q=V(0,eave-.1f,s*b);p.Box(bars,q.x,q.y,q.z,ridgeX?a*2:.16f,.26f,ridgeX?.16f:a*2);}var top=V(0,eave+rise+.05f,0);p.Box(z,top.x,top.y,top.z,ridgeX?a*2:.7f,.12f,ridgeX?.7f:a*2);h=eave+rise;
        }
        var root=Group((outside?"House outside / ":"House / ")+name,outside?dressing:solid);root.position=new Vector3((x0+x1)/2,0,(z0+z1)/2);var g0=p.Make(name,root);g0.transform.localPosition=Vector3.zero;var shell=new List<Renderer>{g0.GetComponent<Renderer>()};
        if(shop!=null){var turn=Quaternion.Euler(0,front*-90,0);float off=(front%2==0?d:w)/2;var words=Words(shop,root,root.position+turn*new Vector3(0,4.75f,-(off+.10f)),turn,new Vector2(7,1),4.6f,new Color(.87f,.84f,.74f));shell.Add(words.GetComponent<Renderer>());}
        if(outside){g0.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return;}
        houses.Add((x0,z0,x1,z1));var box=root.gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*h/2;box.size=new Vector3(w,h,d);float over=flat?1:.9f;Occlude(root,new Bounds(Vector3.up*(h+(flat?1.6f:0))/2,new Vector3(w+over*2,h+(flat?1.6f:0),d+over*2)),shell,null);
    }
    // Walls that have come down: standing pieces of different height, bare blocks at the breaks, a heap inside.
    static void Ruin(string name,float x0,float z0,float x1,float z1,Color paint,float h,bool heap)
    {
        var p=new Pile();float w=x1-x0,d=z1-z0;int seed=7;foreach(char c in name)seed=seed*31+c;var luck=new System.Random(seed);var wall=Painted(paint);var bare=Slabs();var dark=Material("Rubble grey",new Color(.38f,.36f,.34f));float most=0;p.Box(bare,0,.15f,0,w+.2f,.3f,d+.2f);
        for(int side=0;side<4;side++)
        {
            bool alongX=side%2==0;float len=alongX?w:d,off=(alongX?d:w)/2-.25f,s=side<2?-1:1;int n=Mathf.RoundToInt(len/1.5f);float step=len/n,phase=U(luck,0,6);for(int i=0;i<n;i++){float c=(i+.5f)*step-len/2;float corner=Mathf.Abs(c)/(len/2);float y=h*Mathf.Clamp01(.30f+.55f*corner*corner+.28f*Mathf.Sin(phase+i*.9f)+U(luck,-.12f,.12f));if(heap)y*=.55f;if(y<.9f)y=U(luck,.5f,1.1f);most=Mathf.Max(most,y);float x=alongX?c:s*off,z=alongX?s*off:c;p.Box(wall,x,y/2,z,alongX?step+.01f:.5f,y,alongX?.5f:step+.01f);p.Box(bare,x,y+.08f,z,alongX?step*.7f:.42f,.22f,alongX?.42f:step*.7f);if(y>3.6f&&i%3==1)p.Box(Dark(),x,2.6f,z,alongX?1.0f:.56f,1.5f,alongX?.56f:1.0f);}
        }
        // Inner wall, fallen slabs, blocks.
        if(!heap){float at=U(luck,-.15f,.15f)*w;for(float z=-d/2+1;z<d/2-1;z+=1.4f){float y=h*U(luck,.25f,.7f);p.Box(wall,at,y/2,z,.4f,y,1.41f);}}
        for(int i=0;i<(heap?16:8);i++){float sx=U(luck,2,5),sz=U(luck,1.6f,4);p.Box(luck.Next(3)==0?wall:bare,U(luck,-w/2+3,w/2-3),U(luck,.5f,heap?2.4f:1.3f),U(luck,-d/2+3,d/2-3),sx,.34f,sz,Quaternion.Euler(U(luck,-34,34),U(luck,0,180),U(luck,-34,34)));}
        for(int i=0;i<(heap?90:46);i++){float s=U(luck,.4f,1.1f);bool outw=i%4==0;float x=outw?U(luck,-w/2-1.1f,w/2+1.1f):U(luck,-w/2+1,w/2-1),z=outw?(luck.Next(2)==0?-1:1)*(d/2+U(luck,.2f,1)):U(luck,-d/2+1,d/2-1);p.Box(luck.Next(3)==0?wall:dark,x,(outw?.12f:U(luck,.2f,heap?1.5f:.7f)),z,s,s*.6f,s*.7f,Quaternion.Euler(U(luck,-25,25),U(luck,0,180),U(luck,-25,25)));}
        var root=Group("Ruin / "+name,solid);root.position=new Vector3((x0+x1)/2,0,(z0+z1)/2);var g=p.Make(name,root);g.transform.localPosition=Vector3.zero;houses.Add((x0,z0,x1,z1));var box=root.gameObject.AddComponent<BoxCollider>();float solidTop=Mathf.Max(3.2f,most*.7f);box.center=Vector3.up*solidTop/2;box.size=new Vector3(w,solidTop,d);Occlude(root,new Bounds(Vector3.up*most/2,new Vector3(w,most,d)),new[]{g.GetComponent<Renderer>()},null);
    }
    static void Houses()
    {
        // South row.
        House("South 1",-2,-1.7f,14,11.2f,Cream,Brick,true,5.8f,null,2);House("South 2",38,.5f,46,15,Green,Blue,false,5.4f,"BARBER",2);Ruin("South 3",64,.5f,73.2f,16.6f,Cream,6,false);Ruin("South 4",86.4f,2,100.4f,14,Pale,5.4f,true);House("South 5",123.4f,1.5f,133.3f,14.2f,Pink,Brick,false,5.6f,"TAILOR",2);House("South 6",146.6f,1.2f,165.4f,16.6f,Pale,Green,true,6,"PROVISION STORE",2);House("South 7",168,2.6f,184,13.4f,Ochre,Brick,false);House("South 8",197,2,205.6f,15,Cream,Blue,true);
        // Between the south street and the main road.
        House("Middle 1",-14.4f,33,-.5f,43.6f,Ochre,Brick,false,5.6f,"CHEMIST",0);House("Middle 2",3.6f,31.8f,21.4f,46.6f,Brick,Pale,true,6);Ruin("Middle 3",36.6f,32,54.5f,47.4f,Pale,6.2f,true);House("Middle 4",58.4f,34,73.6f,46.8f,Pink,Brick,true,6);House("Middle 5",86,31.4f,94,46.4f,Green,Blue,false,5.4f);Ruin("Middle 6",121,30.6f,133.6f,47.8f,Cream,6.2f,false);Ruin("Middle 7",148.6f,33.4f,166.4f,47.6f,Pale,6,true);House("Middle 8",169,32.6f,184.6f,45.3f,Cream,Green,true);House("Middle 9",198,29.6f,205.6f,46.4f,Ochre,Brick,false);
        // Between the main road and the north street.
        House("North 1",-9,66,9.6f,81,Brick,Pale,true,6);Ruin("North 2",12.4f,65.6f,23.6f,81.6f,Cream,6,false);House("North 3",38,65.8f,54,78.6f,Blue,Pale,false,5.6f,"VIDEO CLUB",0);Ruin("North 4",58,66.7f,73.6f,78.5f,Pale,5.6f,true);House("North 5",86.4f,65.4f,95.4f,81,Cream,Brick,false,5.6f);Ruin("North 6",119,66.4f,133,81.8f,Pink,6.2f,true);House("North 7",199,65.7f,205.6f,82,Pale,Blue,true);
        // North row.
        Ruin("Far 1",-1,95.6f,18.4f,109.3f,Pale,6,true);House("Far 2",38,98.4f,52,110.6f,Ochre,Brick,true,6,"SCHOOL BOOKS",0);House("Far 3",62,98,71,110.4f,Green,Pale,false,5.4f);House("Far 4",86,98.6f,101.4f,110.6f,Cream,Brick,true,6);Ruin("Far 5",121,96,131.4f,111.3f,Cream,6.2f,false);House("Far 6",148.6f,99.6f,163.8f,111,Brick,Pale,false);House("Far 7",168,97.8f,184,110.4f,Pale,Green,true,6);House("Far 8",197,95.6f,205.6f,110.6f,Pink,Brick,false);
    }

    // ---- The raised road, broken over the main road
    static void RaisedRoad()
    {
        var con=Slabs();var tar=Wet("Old tarmac",tarPic,.22f);var pale=Painted(new Color(.62f,.60f,.56f));const float y=10.4f;
        void Deck(string name,float z0,float z1,bool veil)
        {
            var p=new Pile();float c=(z0+z1)/2,d=z1-z0;p.Box(con,0,y,0,14,1.1f,d);foreach(float x in new[]{-4.6f,0,4.6f})p.Box(con,x,y-1.1f,0,1.1f,1.2f,d);p.Box(tar,0,y+.56f,0,12.4f,.04f,d);for(float z=-d/2+2;z<d/2-2;z+=7)p.Box(pale,0,y+.60f,z+1.4f,.26f,.03f,3.2f);foreach(int s in new[]{-1,1}){p.Box(pale,s*6.75f,y+1.05f,0,.4f,1.1f,d);p.Box(pale,s*6.75f,y+2.0f,0,.24f,.18f,d);for(float z=-d/2+1;z<d/2;z+=3)p.Box(pale,s*6.75f,y+1.75f,z,.24f,.5f,.24f);}
            var root=Group("Raised road / "+name,dressing);root.position=new Vector3(110,0,c);var g=p.Make("Deck "+name,root);g.transform.localPosition=Vector3.zero;if(veil)Occlude(root,new Bounds(Vector3.up*y,new Vector3(14,3.4f,d)),new[]{g.GetComponent<Renderer>()},null);
        }
        Deck("far south",-90,-34,false);Deck("south 1",-34,-12,true);Deck("south 2",-12,8,true);Deck("south 3",8,28,true);Deck("south 4",28,48,true);Deck("north 1",68,88,true);Deck("north 2",88,108,true);Deck("north 3",108,128,true);Deck("far north",128,190,false);
        foreach(float z in new[]{-26f,-4,14,35.4f,76.4f,98,119,150,-60})foreach(float x in new[]{105.4f,114.6f}){var root=Group("Pier",dressing);root.position=new Vector3(x,0,z);var p=new Pile();p.Box(con,0,4.4f,0,1.7f,8.8f,1.7f);p.Box(con,0,.25f,0,2.5f,.5f,2.5f);p.Make("Pier",root).transform.localPosition=Vector3.zero;if(x<110){var beam=Box("Cross beam",dressing,new Vector3(110,9.0f,z),new Vector3(13,.9f,2),con);}if(z>-13&&z<118)Hard("Pier",new Vector3(x,3,z),new Vector3(1.9f,6,1.9f));}
        // The broken ends: slabs that hang down to the road, bent iron, blocks. The middle of the road stays free, from Z 53 to 59.
        {
            var p=new Pile();var iron=Material("Bent iron",new Color(.30f,.19f,.13f));var luck=new System.Random(15);
            void Hang(float zTop,float zLow,float x0,float x1,float lift){float dz=zLow-zTop,dy=-(y-lift),len=Mathf.Sqrt(dz*dz+dy*dy);p.Box(con,(x0+x1)/2-110,(y+lift)/2-.2f,(zTop+zLow)/2,x1-x0,.9f,len,Quaternion.LookRotation(new Vector3(0,dy,dz)));}
            Hang(47.8f,51.6f,104,109.4f,.4f);Hang(47.8f,50.4f,110,116,1.6f);Hang(68.2f,62.6f,104.4f,110.2f,.4f);Hang(68.2f,63.6f,110.8f,116,1.2f);
            foreach(float z in new[]{48.2f,67.8f})for(int i=0;i<15;i++){float x=-6.5f+i*.93f;p.Box(iron,x,y+U(luck,-.4f,.4f),z,.07f,.07f,U(luck,1.2f,2.6f),Quaternion.Euler(U(luck,-30,45),U(luck,-20,20),0));}
            for(int i=0;i<50;i++){float s=U(luck,.5f,1.6f),z=i%2==0?U(luck,48.4f,52.4f):U(luck,59.8f,67);p.Box(i%3==0?pale:con,U(luck,-7,7),s*.25f,z,s,s*.6f,s*.8f,Quaternion.Euler(U(luck,-25,25),U(luck,0,180),U(luck,-20,20)));}
            var root=Group("Raised road / broken ends",dressing);root.position=new Vector3(110,0,0);var g=p.Make("Broken ends",root);g.transform.localPosition=Vector3.zero;Hard("Fallen slabs, south",new Vector3(110,2.4f,50.2f),new Vector3(12.4f,4.8f,4.6f));Hard("Fallen slabs, north",new Vector3(110,2.4f,63.6f),new Vector3(12.4f,4.8f,8));
            foreach(var (n,z,d) in new[]{("south",50f,5f),("north",65.2f,6.6f)}){var s=Group("Camera volume / broken ends "+n,world);s.position=new Vector3(110,0,z);Occlude(s,new Bounds(Vector3.up*5,new Vector3(12.6f,10,d)),new[]{g.GetComponent<Renderer>()},null);}
        }
        // Amber lamps on the four corners.
        foreach(float x in new[]{103.4f,116.6f})foreach(float z in new[]{47.4f,68.6f}){Box("Lamp post",dressing,new Vector3(x,12.2f,z),new Vector3(.18f,3.2f,.18f),Steel());Bulb(1,new Vector3(x,14,z),.55f,new Color(1,.62f,.16f),9);}
    }
    static readonly Dictionary<int,List<Renderer>> shine=new Dictionary<int,List<Renderer>>();static readonly Dictionary<int,List<Transform>> halos=new Dictionary<int,List<Transform>>();
    // Not dimmed by the fog, because it is the light in the fog.
    static Material Halo(string name,Color c,int offset=0){string path=Folder+"/"+Safe(name)+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(m,path);}m.shader=Shader.Find("Sprites/Default");m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Soft glow.png")??Painted("Soft glow",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),2.2f);});m.color=c;m.renderQueue=3100+offset;EditorUtility.SetDirty(m);return m;}
    static Mesh square;
    static Transform Sprite(string name,Transform parent,Vector3 at,float size,Material m)
    {
        square??=SaveMesh("MistSquare",new List<Vector3>{new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)},new[]{new List<int>{0,1,2,0,2,3}},new List<Vector2>{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
        var hold=Group(name,parent);hold.position=at;var g=MeshObject("Soft light",hold,square,m);g.transform.localPosition=Vector3.zero;g.transform.localScale=Vector3.one*size;g.isStatic=hold.gameObject.isStatic=false;var r=g.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return hold;
    }
    static void Bulb(int light,Vector3 at,float size,Color c,float halo)
    {
        if(!shine.ContainsKey(light)){shine[light]=new List<Renderer>();halos[light]=new List<Transform>();}var b=GameObject.CreatePrimitive(PrimitiveType.Sphere);Object.DestroyImmediate(b.GetComponent<Collider>());b.name="Lamp "+light;b.transform.SetParent(dressing,false);b.transform.position=at;b.transform.localScale=Vector3.one*size;b.GetComponent<Renderer>().sharedMaterial=Glow("Lamp glass "+light,Color.Lerp(c,Color.white,.12f),1.9f);b.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;shine[light].Add(b.GetComponent<Renderer>());
        c.a=.55f;var h=Sprite("Halo "+light,dressing,at,halo,Halo("Halo "+light,c));halos[light].Add(h);shine[light].Add(h.GetComponentInChildren<Renderer>());c.a=.20f;var far=Sprite("Wide halo "+light,dressing,at,halo*2.8f,Halo("Wide halo "+light,c,-1));halos[light].Add(far);shine[light].Add(far.GetComponentInChildren<Renderer>());
        // Its colour on the ground below.
        c.a=.26f;var pool=PoolAt(dressing,at,halo*.62f,halo*.62f,Halo("Ground colour "+light,c,-40));shine[light].Add(pool.GetComponent<Renderer>());
    }

    // ---- First light: the water tower
    static void WaterTower()
    {
        var p=new Pile();var steel=Material("Tower steel",new Color(.25f,.22f,.20f));var tank=Wet("Tank red",zinc,.2f,new Color(.86f,.66f,.58f));
        foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1}){Beam(p.v,p.Of(steel),new Vector3(a*2.6f,0,b*2.6f),new Vector3(a*1.9f,9.4f,b*1.9f),.42f);p.Box(Slabs(),a*2.6f,.2f,b*2.6f,1.1f,.4f,1.1f);}
        foreach(float y in new[]{.9f,5}){float r=Mathf.Lerp(2.6f,1.9f,y/9.4f),q=Mathf.Lerp(2.6f,1.9f,(y+4)/9.4f);foreach(int s in new[]{-1,1}){Beam(p.v,p.Of(steel),new Vector3(-r,y,s*r),new Vector3(q,y+4,s*q),.2f);Beam(p.v,p.Of(steel),new Vector3(r,y,s*r),new Vector3(-q,y+4,s*q),.2f);Beam(p.v,p.Of(steel),new Vector3(s*r,y,-r),new Vector3(s*q,y+4,q),.2f);Beam(p.v,p.Of(steel),new Vector3(s*r,y,r),new Vector3(s*q,y+4,-q),.2f);Beam(p.v,p.Of(steel),new Vector3(-r,y,s*r),new Vector3(r,y,s*r),.24f);Beam(p.v,p.Of(steel),new Vector3(s*r,y,-r),new Vector3(s*r,y,r),.24f);}}while(p.uv.Count<p.v.Count)p.uv.Add(Vector2.zero);
        p.Box(steel,0,9.6f,0,6.2f,.4f,6.2f);const int n=14;const float R0=2.55f,y0=9.8f,y1=15;for(int i=0;i<n;i++){float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n;var A=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a))*R0;var B=new Vector3(Mathf.Sin(b),0,Mathf.Cos(b))*R0;p.Face(tank,B+Vector3.up*y0,B+Vector3.up*y1,A+Vector3.up*y1,A+Vector3.up*y0,5);int k=p.v.Count;p.v.AddRange(new[]{A*1.06f+Vector3.up*y1,Vector3.up*(y1+1.3f),B*1.06f+Vector3.up*y1});p.uv.AddRange(new[]{Vector2.zero,new Vector2(.2f,.5f),new Vector2(.4f,0)});p.Of(tank).AddRange(new[]{k+2,k+1,k});}foreach(float y in new[]{10.6f,12.4f,14.2f})for(int i=0;i<n;i++){float a=(i+.5f)*360f/n;var q=Quaternion.Euler(0,a,0);var c=q*Vector3.forward*(R0+.0f);p.Box(steel,c.x,y,c.z,1.18f,.16f,.12f,q);}
        foreach(float x in new[]{-.3f,.3f})p.Box(steel,x,5,-3.1f,.08f,10,.08f);for(float y=.5f;y<10;y+=.6f)p.Box(steel,0,y,-3.1f,.6f,.06f,.06f);p.Box(steel,0,16.6f,0,.12f,1,.12f);
        var root=Group("Water tower",world);root.position=TowerAt;var g=p.Make("Water tower",root);g.transform.localPosition=Vector3.zero;Hard("Water tower",TowerAt+Vector3.up*3,new Vector3(5.8f,6,5.8f));houses.Add((52.6f,9.4f,59.4f,16.6f));var e=Occlude(root,new Bounds(Vector3.up*8.4f,new Vector3(6.4f,16.8f,6.4f)),new[]{g.GetComponent<Renderer>()},null);Bulb(0,RedLamp,.8f,new Color(1,.14f,.10f),15);
    }

    // ---- Third light: the petrol station
    static void Station()
    {
        var white=Painted(new Color(.74f,.74f,.70f));var con=Slabs();var green=Material("Station green",new Color(.10f,.34f,.24f));var red=Material("Pump red",new Color(.50f,.15f,.11f));
        House("Station shop",166,72,183,83,new Color(.70f,.69f,.63f),new Color(.16f,.36f,.27f),true,5.8f,"FUEL SHOP",3);Slab("Station floor",147,64.6f,165.6f,78,Kerb+.014f,14,Wet("Station concrete",Mottled("Concrete texture",new Color(.29f,.29f,.28f),new Color(.40f,.40f,.39f),4,3),.18f));
        {var p=new Pile();p.Box(white,0,7.4f,0,15,.7f,9.2f);p.Box(green,0,7.4f,0,15.1f,.3f,9.3f);p.Box(con,0,7.0f,0,14.4f,.12f,8.6f);var tube=Glow("Canopy light",new Color(.45f,1,.72f),1.25f);foreach(float x in new[]{-4.4f,4.4f})p.Box(tube,x,6.92f,0,3.6f,.05f,.5f);var root=Group("Station roof",dressing);root.position=new Vector3(156,0,72);var g=p.Make("Station roof",root);g.transform.localPosition=Vector3.zero;Occlude(root,new Bounds(Vector3.up*7.4f,new Vector3(15.2f,1,9.4f)),new[]{g.GetComponent<Renderer>()},null);}
        foreach(float x in new[]{150f,162})foreach(float z in new[]{69.6f,75}){Box("Station post",dressing,new Vector3(x,3.5f,z),new Vector3(.5f,7,.5f),white);Box("Station post, foot",dressing,new Vector3(x,.7f,z),new Vector3(.75f,1.4f,.75f),red);Hard("Station post",new Vector3(x,3,z),new Vector3(.8f,6,.8f));}
        foreach(float x in new[]{154.4f,158.4f}){Box("Island",dressing,new Vector3(x,.16f,74.4f),new Vector3(1.6f,.32f,3.6f),con);Box("Pump",dressing,new Vector3(x,1.5f,74.4f),new Vector3(1.0f,2.4f,1.3f),red);Box("Pump head",dressing,new Vector3(x,2.9f,74.4f),new Vector3(1.1f,.5f,1.4f),white);Box("Pump face",dressing,new Vector3(x,2.0f,73.7f),new Vector3(.7f,.6f,.06f),Dark());Hard("Pump",new Vector3(x,1.6f,74.4f),new Vector3(1.6f,3.2f,3.4f));}
        // The sign: green, steady, and it says what it is.
        {var at=new Vector3(GreenLamp.x,0,GreenLamp.z);Box("Sign post",dressing,at+Vector3.up*4.6f,new Vector3(.4f,9.2f,.4f),Steel());var plate=Box("Sign plate",dressing,at+Vector3.up*10.6f,new Vector3(5.6f,2.8f,.5f),Glow("Fuel sign",new Color(.07f,.52f,.31f),1.5f));foreach(int s in new[]{-1,1})Words("FUEL",dressing,at+new Vector3(0,10.6f,s*.28f),Quaternion.Euler(0,s<0?0:180,0),new Vector2(5.4f,2.6f),18,new Color(.92f,1,.95f));Words("FUEL",dressing,at+new Vector3(0,12.05f,0),Quaternion.Euler(90,0,0),new Vector2(5.4f,1.4f),9,new Color(.92f,1,.95f));Hard("Sign post",at+Vector3.up*3,new Vector3(.9f,6,.9f));Bulb(2,at+new Vector3(0,12.5f,0),.4f,new Color(.22f,1,.58f),16);var c=new Color(.22f,1,.58f,.20f);var under=PoolAt(dressing,new Vector3(155,0,70.6f),9.5f,7,Halo("Ground colour 2",c,-40));}
        P("SM_Prop_Barrel_02",164.6f,70.4f,20,1.8f);P("SM_Prop_Barrel_02",164.2f,68.9f,70,1.8f);
    }
    static void Radio()
    {
        // A desk that somebody carried out of the ruin, with a field radio and a lamp that still burns.
        Fit("SM_Prop_Desk_01",solid,RadioAt+new Vector3(.2f,0,0),new Vector3(1.4f,1.35f,2.8f),90);var set=Prop("SM_Prop_Radio_01",world,new Vector3(145.7f,1.36f,32.8f),268,1.7f,false);set.name="Signal radio";Box("Log book",dressing,new Vector3(145.5f,1.40f,31.7f),new Vector3(.6f,.05f,.8f),Material("Paper",new Color(.82f,.78f,.68f)),false,8);Box("Radio lamp",dressing,new Vector3(145.9f,1.62f,33.5f),new Vector3(.16f,.5f,.16f),Glow("Radio lamp",new Color(1,.86f,.62f),2));
        P("SM_Prop_Crate_Stack_01",146.3f,36.6f,10,1.5f);
    }
    static void Beam(List<Vector3> fv,List<int> ft,Vector3 a,Vector3 b,float w){var d=(b-a).normalized;var s=Vector3.Cross(Mathf.Abs(d.y)>.95f?Vector3.forward:Vector3.up,d).normalized*w/2;var u=Vector3.Cross(d,s).normalized*w/2;var q=new[]{a-s-u,a-s+u,a+s+u,a+s-u,b-s-u,b-s+u,b+s+u,b+s-u};foreach(var f in new[]{new[]{4,5,1,0},new[]{3,2,6,7},new[]{1,5,6,2},new[]{0,3,7,4}}){int k=fv.Count;foreach(int i in f)fv.Add(q[i]);ft.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}}
    // The decals and yards are layers a few centimetres apart; pressed together, so that nobody's feet disappear in them.
    static void Flatten()
    {
        int n=0;foreach(var r in environment.GetComponentsInChildren<Renderer>(true)){var b=r.bounds;if(b.size.y>.1f||b.max.y>.1f||b.max.y<.003f||b.min.y<-.001f)continue;var t=r.transform;var p=t.position;t.position=new Vector3(p.x,p.y*.33f,p.z);if(Mathf.Abs(t.up.y)>.99f){var k=t.localScale;t.localScale=new Vector3(k.x,k.y*.33f,k.z);}n++;}
        System.IO.File.WriteAllText(Evidence+"/flattened.txt",n+" flat pieces lowered\n");
    }
    static void Vehicles()
    {
        void Car(string name,float x,float z,float yaw,Color? c,float s=1.55f){var g=P(name,x,z,yaw,s);if(c==null)return;foreach(var r in g.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(q=>q).ToArray();}
        foreach(var (n,x,z,a) in new[]{("SM_Veh_Car_Medium_Destroyed_01",32.6f,35.6f,176f),("SM_Veh_Car_Small_Destroyed_01",27.6f,8.8f,2),("SM_Veh_Car_Medium_Destroyed_01",63.4f,25.6f,92),("SM_Veh_Car_Medium_Destroyed_01",77f,33.4f,8),("SM_Veh_Pickup_Small_Destroyed_01",95.4f,26,88),("SM_Veh_Car_Small_Destroyed_01",44,51.6f,86),("SM_Veh_Car_Medium_Destroyed_01",90.6f,60.4f,272),("SM_Veh_Car_Small_Destroyed_01",58.6f,84.9f,84),("SM_Veh_Car_Small_Destroyed_01",78,76.4f,3),("SM_Veh_Pickup_Small_Destroyed_01",122.6f,85,95),("SM_Veh_Car_Medium_Destroyed_01",171,60.5f,91),("SM_Veh_Car_Medium_Destroyed_01",137.4f,39.6f,184),("SM_Veh_Car_Small_Destroyed_01",137.4f,11.6f,2),("SM_Veh_Car_Medium_Destroyed_01",192.6f,31.6f,12),("SM_Veh_Pickup_Small_Destroyed_01",187.8f,97,172),("SM_Veh_Pickup_Small_Destroyed_01",127,51.5f,95),("SM_Veh_Car_Small_Destroyed_01",10,60.4f,88)})Car(n,x,z,a,null);
    }
    static void Poles()
    {
        // The scene's power poles, in one line along the main road and one along the south street. Nothing hums in them any more.
        var v=new List<Vector3>();var t=new List<int>();void Line(float z,float x0,float x1,float gap,float yaw){var tops=new List<Vector3>();for(float x=x0;x<=x1;x+=gap){if(Mathf.Abs(x-110)<8)continue;var g=Prop("SM_Prop_Powerpole_01",dressing,new Vector3(x,0,z),yaw,1.5f,false);var b=Bounds(g);tops.Add(new Vector3(b.center.x,b.max.y-.9f,b.center.z));if(x>-20&&x<206)Round("Power pole",b.center.x,z,.35f);}for(int i=1;i<tops.Count;i++)foreach(float o in new[]{-1.1f,0,1.1f}){Vector3 a=tops[i-1]+Vector3.forward*o,b=tops[i]+Vector3.forward*o;var last=a;for(int k=1;k<=6;k++){float q=k/6f;var p=Vector3.Lerp(a,b,q)-Vector3.up*(1.5f*4*q*(1-q));Beam(v,t,last,p,.055f);last=p;}}}
        Line(63.5f,-44,260,28,0);Line(18.4f,-34,250,32.5f,0);Shape("Wires",dressing,v,t,Material("Wire black",new Color(.07f,.07f,.07f)));
        foreach(var (x,z,a) in new[]{(25f,48.8f,0f),(35.2f,28.6f,180),(75,28.6f,0),(85.2f,62.9f,180),(135,48.8f,0),(145.2f,83,180),(75,92.4f,0),(25,92.4f,0),(185,62.9f,0),(145.8f,18.6f,180)}){var g=Group("Dead street lamp",dressing);g.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,a,0));Box("Post",g,new Vector3(0,4,0),new Vector3(.2f,8,.2f),Steel());Box("Foot",g,new Vector3(0,.4f,0),new Vector3(.45f,.8f,.45f),Slabs());Box("Arm",g,new Vector3(0,7.9f,1.1f),new Vector3(.14f,.14f,2.4f),Steel());Box("Dead lamp",g,new Vector3(0,7.8f,2.4f),new Vector3(.45f,.2f,1),Dark());Round("Dead street lamp",x,z,.3f);}
    }
    static void StreetSigns()
    {
        var plate=Material("Sign green",new Color(.07f,.27f,.19f));void Sign(string words,float x,float z,float yaw){var g=Group("Street sign / "+words,dressing);g.SetPositionAndRotation(new Vector3(x,0,z),Quaternion.Euler(0,yaw,0));Box("Post",g,new Vector3(0,2,0),new Vector3(.16f,4,.16f),Steel());Box("Plate",g,new Vector3(0,4.1f,0),new Vector3(3.4f,.95f,.14f),plate);foreach(int s in new[]{-1,1}){var t=Words(words,g,Vector3.zero,Quaternion.identity,new Vector2(3.2f,.8f),5.2f,new Color(.93f,.93f,.88f));t.transform.localPosition=new Vector3(0,4.1f,s*.09f);t.transform.localRotation=Quaternion.Euler(0,s<0?0:180,0);}var top=Words(words,g,Vector3.zero,Quaternion.identity,new Vector2(3.2f,.7f),4,new Color(.93f,.93f,.88f));top.transform.localPosition=new Vector3(0,4.62f,0);top.transform.localRotation=Quaternion.Euler(90,0,0);Round("Street sign",x,z,.2f);}
        int k=0;foreach(var (n,x) in new[]{("1ST ST",30f),("2ND ST",80),("3RD ST",140),("4TH ST",190)}){foreach(float z in new[]{18.4f,48.6f,82.6f})Sign(n,x+(k++%2==0?5.4f:-5.6f),z,0);}Sign("1ST ST",35.8f,109.4f,0);Sign("MAIN ROAD",36.4f,63.2f,0);Sign("MAIN ROAD",146,49.0f,0);
    }
    static void Props()
    {
        foreach(var (n,x,z,a,s) in new[]{("SM_Prop_Pallet_Loaded_01",56f,29.4f,8f,1.4f),("SM_Prop_Barrel_02",72.6f,30.2f,0,1.8f),("SM_Prop_Barrel_02",74,31,40,1.8f),("SM_Prop_Crate_Stack_01",72.4f,80.6f,12,1.5f),("SM_Prop_Crate_Stack_01",55.6f,64.4f,0,1.4f),("SM_Prop_Barrel_02",73.6f,96,0,1.8f),("SM_Prop_Pallet_Loaded_01",36.8f,96,90,1.4f),("SM_Prop_Barrel_02",118,93.6f,0,1.8f),("SM_Prop_Crate_Stack_01",133.6f,94.4f,4,1.5f),("SM_Prop_Barrel_02",148,95.6f,0,1.8f),("SM_Prop_Pallet_Loaded_01",134,29.6f,96,1.4f),("SM_Prop_Barrel_02",98,31,0,1.8f),("SM_Prop_Pallet_Loaded_01",24,63.6f,0,1.4f),("SM_Prop_Crate_Stack_01",49.6f,3,5,1.5f),("SM_Prop_Barrel_02",62,-2.4f,0,1.8f),("SM_Prop_Pallet_Loaded_01",88,-3,60,1.4f),("SM_Prop_Crate_Stack_01",183.6f,64.4f,0,1.5f),("SM_Prop_Barrel_02",60.6f,16.8f,0,1.8f)})P(n,x,z,a,s);
        foreach(var (x,z,a) in new[]{(20f,51.6f,0f),(20,60.4f,0),(70,51.6f,0),(87.4f,51.5f,0),(133.6f,60.6f,0),(150,51.6f,0),(196,60.4f,0),(196,51.6f,0)})P("SM_Prop_Barrier_01",x,z,a,1.6f);
        // Trees that stand in the yards. No pine, no snow, no autumn.
        foreach(var (x,z,h,n) in new[]{(20f,4f,8f,3),(60.6f,2.4f,7,3),(26.6f,99,0,3),(110,3,0,3),(16,49,0,3)}.Where(q=>q.Item3>0).Concat(new[]{(18f,-6f,9f,0),(-9,15,9,1),(52,18,0,0),(118.4f,-6,9,2),(141.6f,100.6f,0,1),(22,60,0,1),(76,104,0,1),(190,-8,8,1),(182,18.4f,0,2),(57,104,8.6f,1),(108,113.4f,0,2),(149,-9,9,0),(192,108,8,2),(12,92.6f,0,1)}.Where(q=>q.Item3>0)))Tree(n==3?"Military/SM_Generic_TreeDead_01":Savanna[n],x,z,h);
        for(int i=0,k=0;i<2400&&k<150;i++){float x=R(-19,205),z=R(-12,117);if(OnTar(x,z)||houses.Any(h=>x>h.x0-.4f&&x<h.x1+.4f&&z>h.z0-.4f&&z<h.z1+.4f)||Within(x,z,146,63,166,79))continue;k++;Plant("SM_Env_Grass_01",x,z,R(.6f,1.3f),false,false);}
    }
    static readonly string[] Savanna={"Military/SM_Generic_Tree_01","Military/SM_Generic_Tree_04","SM_Env_Tree_Round_01"};
    static void Plant(string name,float x,float z,float height,bool near,bool veil)
    {
        var g=Prop(name,dressing,new Vector3(x,0,z),dice.Next(360),1,false);var b=Bounds(g);g.transform.localScale*=height/b.size.y;b=Bounds(g);g.transform.position+=new Vector3(x-b.center.x,-.08f-b.min.y,z-b.center.z);foreach(var l in g.GetComponentsInChildren<LODGroup>())Object.DestroyImmediate(l);
        if(veil){b=Bounds(g);var s=Group("Camera volume / tree",world);s.position=new Vector3(b.center.x,0,b.center.z);Occlude(s,new Bounds(Vector3.up*b.center.y,b.size),g.GetComponentsInChildren<Renderer>(),null);}
        foreach(var r in g.GetComponentsInChildren<Renderer>()){r.sharedMaterials=r.sharedMaterials.Select(q=>{string n="Damp "+(q==null?"plant":q.name)+(name.Contains("Generic_Tree_")?" green":"");var path=Folder+"/"+Safe(n)+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=q==null?new Material(Shader.Find("Universal Render Pipeline/Lit")):new Material(q);AssetDatabase.CreateAsset(m,path);}m.enableInstancing=true;var c=name.Contains("Generic_Tree_")?new Color(.82f,1.02f,.62f):new Color(.80f,.92f,.68f);if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);m.color=c;EditorUtility.SetDirty(m);return m;}).ToArray();if(!near)r.shadowCastingMode=ShadowCastingMode.Off;}
    }
    static void Tree(string name,float x,float z,float h){Plant(name,x,z,h,true,h>5);Hard("Trunk",new Vector3(x,2,z),new Vector3(.8f,4,.8f));}
    static void Edge()
    {
        // Low compound walls round the town; 1st and 4th Street are closed with barriers. The other streets stay open for the traffic, and an unseen edge keeps the player inside.
        var p=new Pile();var wall=Painted(Pale);var cap=Slabs();void Run(float x0,float z0,float x1,float z1){bool a=Mathf.Abs(x1-x0)>Mathf.Abs(z1-z0);float cx=(x0+x1)/2,cz=(z0+z1)/2,w=a?x1-x0:.5f,d=a?.5f:z1-z0;p.Box(wall,cx,1.4f,cz,w,2.8f,d);p.Box(cap,cx,2.86f,cz,a?w:.7f,.14f,a?.7f:d);Hard("Edge of the town",new Vector3(cx,3,cz),new Vector3(w,6,d),0,walls);}
        foreach(var b in Blocks.Where(b=>b.z0<-10))Run(b.x0,-12.6f,b.x1,-12.6f);foreach(var b in Blocks.Where(b=>b.z1>117))Run(b.x0,117.4f,b.x1,117.4f);foreach(var b in Blocks.Where(b=>b.x0<-10))Run(-19.6f,b.z0,-19.6f,b.z1);foreach(var b in Blocks.Where(b=>b.x1>205))Run(205.8f,b.z0,205.8f,b.z1);p.Make("Compound walls",dressing);
        foreach(var (x,z,w,d) in new[]{(30f,-12.6f,9.4f,.6f),(80,-12.6f,9.4f,.6f),(140,-12.6f,9.4f,.6f),(190,-12.6f,9.4f,.6f),(30,117.4f,9.4f,.6f),(80,117.4f,9.4f,.6f),(140,117.4f,9.4f,.6f),(190,117.4f,9.4f,.6f),(-19.6f,23.5f,.6f,9),(-19.6f,87.5f,.6f,9),(-19.6f,56,.6f,13),(205.8f,23.5f,.6f,9),(205.8f,87.5f,.6f,9),(205.8f,56,.6f,13)})Hard("Edge of the town / street",new Vector3(x,3,z),new Vector3(w,6,d),0,walls);
        foreach(var (x,z,a) in new[]{(190f,-12.4f,0f),(190,117,0),(30,-12.4f,0)})foreach(float s in new[]{-1.45f,-.5f,.5f,1.45f}){var o=a==0?new Vector3(s*2.3f,0,0):new Vector3(0,0,s*2.3f);P("SM_Prop_Barrier_01",x+o.x,z+o.z,a,1.6f,false);}
    }
    static void Outside()
    {
        int i=0;var tones=new[]{Cream,Pale,Ochre,Brick,Pink,Green};foreach(var (x,z) in new[]{(-44f,6f),(-46,36),(-48,72),(-40,102),(-72,20),(-74,84),(10,134),(48,136),(96,138),(130,134),(160,138),(196,134),(62,166),(20,164),(150,168),(4,-32),(52,-34),(96,-32),(128,-34),(166,-32),(204,-34),(228,8),(230,38),(228,76),(232,104),(262,24),(260,90)}){float w=12+i%3*3,d=11+i%2*3;House("Beyond "+(++i),x-w/2,z-d/2,x+w/2,z+d/2,tones[i%6],tones[(i+2)%6],i%2==0,i%5==0?9.6f:5.8f,null,i%4,true);}
        var stand=new List<Vector2>();for(int k=0;k<900&&stand.Count<46;k++){float x=R(-90,280),z=R(-60,190);if(x>-26&&x<212&&z>-19&&z<124||Mathf.Abs(x-110)<13||Mathf.Abs(z-56)<9||Mathf.Abs(z-23.5f)<7||Mathf.Abs(z-87.5f)<7||new[]{30f,80,140,190}.Any(q=>Mathf.Abs(x-q)<7))continue;var p=new Vector2(x,z);if(stand.Any(q=>(q-p).sqrMagnitude<150))continue;stand.Add(p);Plant(Savanna[k%3],x,z,R(8,11),false,false);}
    }

    // ---- The armoured car
    static ArmouredCar car;
    static void ArmouredRoad()
    {
        var root=Group("Armoured car",world);root.position=new Vector3(-10,0,56);root.rotation=Quaternion.Euler(0,90,0);var body=Prop("Military/SM_Veh_Light_Armored_Car_01",root,Vector3.zero,0,1,false);body.transform.localRotation=Quaternion.identity;body.transform.localPosition=Vector3.zero;var keep=root.rotation;root.rotation=Quaternion.identity;var b=Bounds(body);float s=8.6f/b.size.z;body.transform.localScale*=s;b=Bounds(body);body.transform.position+=new Vector3(root.position.x-b.center.x,-b.min.y,root.position.z-b.center.z);b=Bounds(body);File.WriteAllText(Evidence+"/car.txt",b.size.ToString("F2")+" scale "+s+"\n"+string.Join("\n",body.GetComponentsInChildren<Transform>().Select(t=>t.name)));
        var box=root.gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*b.size.y/2;box.size=b.size;var rb=root.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;var stop=root.gameObject.AddComponent<NavMeshObstacle>();stop.shape=NavMeshObstacleShape.Box;stop.center=box.center;stop.size=b.size+new Vector3(.4f,0,.4f);stop.carving=false;root.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
        float front=b.size.z/2+.15f;var zone=Group("Light zone / headlights",root);zone.localPosition=new Vector3(0,0,front+12);zone.gameObject.layer=2;var c=zone.gameObject.AddComponent<BoxCollider>();c.isTrigger=true;c.size=new Vector3(9,2,24);var lit=zone.gameObject.AddComponent<LightZone>();var eye=Group("Headlights",root);eye.localPosition=new Vector3(0,1.7f,front);lit.lamp=eye;lit.blocks=1;
        var glows=new List<Transform>();foreach(int e in new[]{-1,1}){var g=Sprite("Headlight glow",root,Vector3.zero,6.5f,Halo("Headlight glow",new Color(1,.97f,.86f,.62f)));g.localPosition=new Vector3(e*b.size.x*.34f,1.7f,front+.1f);glows.Add(g);var q=Box("Headlight",root,new Vector3(e*b.size.x*.34f,1.7f,front-.05f),new Vector3(.5f,.4f,.2f),Glow("Headlight",new Color(1,.97f,.88f),3));q.isStatic=false;q.transform.localRotation=Quaternion.identity;}
        var wide=Sprite("Headlights in the fog",root,Vector3.zero,22,Halo("Headlights in the fog",new Color(1,.96f,.86f,.22f),-1));wide.localPosition=new Vector3(0,2.2f,front+1);glows.Add(wide);
        // What the guards can use is exactly what is drawn: 24 long and 9 wide.
        string pic="Headlights on the road";var m=Halo(pic,new Color(1,.96f,.84f,.42f),-45);m.mainTexture=Painted(pic,64,128,(x,y)=>{float w=Mathf.Lerp(.34f,.5f,Mathf.Clamp01(y*2.4f)),e=Mathf.Clamp01((w-Mathf.Abs(x-.5f))*12);return e*Mathf.Clamp01((1-y)*9)*Mathf.Lerp(.95f,.45f,y)*Mathf.Clamp01(y*16);});EditorUtility.SetDirty(m);var road=MeshObject("Headlights on the road",root,cardMesh,m);road.transform.localPosition=new Vector3(0,.085f,front+12);road.transform.localRotation=Quaternion.identity;road.transform.localScale=new Vector3(4.5f,1,12);road.isStatic=false;road.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        var spot=Group("Headlight / real light",root).gameObject.AddComponent<Light>();spot.type=LightType.Spot;spot.transform.localPosition=new Vector3(0,2.4f,front);spot.transform.localRotation=Quaternion.Euler(9,0,0);spot.spotAngle=52;spot.innerSpotAngle=26;spot.range=34;spot.intensity=900;spot.color=new Color(1,.95f,.84f);spot.shadows=LightShadows.None;
        root.rotation=keep;foreach(var q in root.GetComponentsInChildren<Transform>(true))q.gameObject.isStatic=false;car=root.gameObject.AddComponent<ArmouredCar>();car.zone=lit;car.from=new Vector3(-10,0,56);car.to=new Vector3(200,0,56);car.spot=spot;car.glows=glows.ToArray();car.wheels=body.GetComponentsInChildren<Transform>().Where(t=>t!=body.transform&&t.name.ToLower().Contains("wheel")&&!t.name.ToLower().Contains("steer")).ToArray();
    }
    static void Hiding()
    {
        for(int i=HidingPlaces.Length+1;i<=10;i++)foreach(var t in new[]{"BodyHide - "+i.ToString("00"),"Concealment for BodyHide - "+i.ToString("00")})Named(t).gameObject.SetActive(false);
        for(int i=0;i<HidingPlaces.Length;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var h=HidingPlaces[i];spot.SetPositionAndRotation(h.at,Quaternion.identity);crate.SetPositionAndRotation(h.at,Quaternion.identity);crate.position+=Vector3.up*(-Bounds(crate.gameObject).min.y);var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=h.at;((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=h.at+h.step;}
    }
    static void Bases(){if(!All<MissionOccluders>().Any(c=>c.entries.Length>0))return;CampaignSeeThroughSetup.AddBases("VEIL OF MIST");}

    // ---- Dawn in the fog
    static readonly List<Transform> sheets=new List<Transform>();
    static void MistSheets()
    {
        sheets.Clear();var m=Water("Mist sheet",Painted("Mist sheet",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),1.2f)*(.45f+.55f*Mathf.PerlinNoise(x*5+3,y*5+8));}));m.SetColor("_BaseColor",new Color(.66f,.69f,.73f,.27f));m.renderQueue=(int)RenderQueue.Transparent-20;EditorUtility.SetDirty(m);
        foreach(var (x,z,a,b) in new[]{(4f,23.5f,20f,8f),(48,24,22,8),(98,23,20,8),(150,24,22,8),(30,44,8,20),(80,40,8,18),(140,36,8,20),(20,56,26,9),(70,56,24,9),(130,57,24,9),(186,56,24,9),(50,88,24,8),(110,87,22,8),(166,88,24,8),(30,104,9,16),(48,-6,20,8),(-4,14,12,10),(70,8,12,14),(92,10,14,12),(108,38,12,12),(170,56,20,10),(150,72,14,9),(62,74,16,12),(100,72,12,14),(24,90,16,10),(140,100,12,14),(190,30,10,20),(120,14,14,12)}){var g=PoolAt(world,new Vector3(x,0,z),a,b,m);g.name="Mist sheet";g.transform.position=new Vector3(x,1.1f,z);sheets.Add(g.transform);}
    }
    static void Lighting()
    {
        foreach(var l in All<Light>().Where(l=>!l.transform.IsChildOf(world)))l.enabled=false;
        var sun=Group("Dawn behind the fog",world).gameObject.AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(48,-38,0);sun.color=new Color(.62f,.74f,.98f);sun.intensity=.55f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.42f;{var u=sun.gameObject.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>()??sun.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();u.usePipelineSettings=false;sun.shadowBias=.35f;sun.shadowNormalBias=.35f;}RenderSettings.sun=sun;
        // The colour set for all levels; a little thicker than the scene had (0.007).
        var grey=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogColor=grey;RenderSettings.fogDensity=.0135f;RenderSettings.skybox=null;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.29f,.33f,.41f);RenderSettings.ambientEquatorColor=new Color(.22f,.25f,.31f);RenderSettings.ambientGroundColor=new Color(.10f,.10f,.12f);
        string path=Folder+"/Mist grade.asset";if(AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)==null)AssetDatabase.CopyAsset("Assets/CampaignRedesign/AlveoliAbyss/Alveoli grade.asset",path);var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);Require(profile!=null,"Colour grade");
        if(profile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var c)){c.postExposure.Override(.18f);c.contrast.Override(10);c.saturation.Override(-8);c.colorFilter.Override(new Color(.97f,.99f,1));EditorUtility.SetDirty(c);}if(!profile.TryGet<UnityEngine.Rendering.Universal.Vignette>(out var edge)){edge=profile.Add<UnityEngine.Rendering.Universal.Vignette>();AssetDatabase.AddObjectToAsset(edge,profile);}edge.active=true;edge.intensity.Override(.32f);edge.smoothness.Override(.55f);edge.color.Override(Color.black);EditorUtility.SetDirty(edge);if(profile.TryGet<UnityEngine.Rendering.Universal.WhiteBalance>(out var w)){w.temperature.Override(-3);EditorUtility.SetDirty(w);}EditorUtility.SetDirty(profile);
        var volume=Group("Cinematic grade",world).gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;foreach(var cam in All<Camera>().Where(q=>q.CompareTag("MainCamera"))){cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=grey;cam.farClipPlane=1000;UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam).renderPostProcessing=true;}
    }
    static readonly Vector3 Behind=new Vector3(0,16.6f,-10.6f);
    static void CaptureLook()
    {
        void Face(Vector3 eye){foreach(var g in world.GetComponentsInChildren<Transform>())if(g.name.Contains("alo ")||g.name.StartsWith("Headlight glow")||g.name=="Headlights in the fog")g.rotation=Quaternion.LookRotation(g.position-eye);}
        if(world==null)world=Named(World);var glow=All<MistSite>().FirstOrDefault()?.glow;Face(new Vector3(100,60,-60));Capture("after-reference-view",new Vector3(100,60,-60),new Vector3(100,2,50),false,0,58);float thick=RenderSettings.fogDensity;RenderSettings.fogDensity=0;Capture("after-map",new Vector3(93,180,52),new Vector3(93,0,52),true,68);RenderSettings.fogDensity=thick;Face(new Vector3(-34,24,-8));Capture("look-west",new Vector3(-34,24,-8),new Vector3(70,8,40),false,0,50);
        foreach(var (n,p) in new[]{("start",Start),("southstreet",new Vector3(42,0,23.5f)),("backlane",new Vector3(50,0,-7)),("tower",new Vector3(56,0,8.6f)),("2ndstreet",new Vector3(80,0,30)),("bridge",new Vector3(106.6f,0,45)),("crossing",Crossing),("northside",new Vector3(99,0,72)),("northstreet",new Vector3(120,0,88)),("station",new Vector3(152,0,68)),("log",LogAt),("way",new Vector3(60,0,88)),("exit",new Vector3(30,0,108)),("east",new Vector3(190,0,56))})
        {
            var focus=p+Vector3.up*1.5f;var eye=focus+Behind;if(glow!=null)glow.transform.position=p+new Vector3(0,4.6f,-1.2f);Face(eye);var gone=new List<MissionOccluders.Entry>();foreach(var e in All<MissionOccluders>().SelectMany(o=>o.entries).Concat(occluders).Distinct())if(e.space!=null&&(MissionOccluders.Blocks(e,eye,p+Vector3.up*.8f)||MissionOccluders.Blocks(e,eye,p+Vector3.up*2.6f))){gone.Add(e);foreach(var r in e.shell)if(r!=null)r.enabled=false;if(e.outline!=null)e.outline.SetActive(true);}Capture("look-"+n,eye,focus,false,0,58);foreach(var e in gone){foreach(var r in e.shell)if(r!=null)r.enabled=true;if(e.outline!=null)e.outline.SetActive(false);}
        }
    }
}
