using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Outdoor helpers of the CRYPTIC AIRFLOW builder, the same as in the towns and yards before it.
public static partial class CrypticReconstruction
{
    static void PutOldLevelAway()
    {
        legacy=Group(Legacy,null);environment=Group("Cryptic Airflow environment",null);crew.Clear();var all=All<NPCController>().OrderBy(g=>g.gameObject.activeInHierarchy?0:1).ThenBy(g=>g.name).ToArray();crew.AddRange(all.Take(Posts.Length));// The old level has fewer: the rest are copies of its own guards.
        for(int i=0;crew.Count<Posts.Length;i++){var more=Object.Instantiate(all[i%all.Length].gameObject,all[i%all.Length].transform.parent);more.name=all[i%all.Length].name+" / copy "+i;crew.Add(more.GetComponent<NPCController>());}Require(crew.Count==Posts.Length,Posts.Length+" guards, found "+crew.Count);
        foreach(var g in all.Except(crew))g.gameObject.SetActive(false);var home=crew[0].transform.parent;foreach(var g in crew)if(g.transform.parent!=home)g.transform.SetParent(home,true);var post=home;while(post!=null&&post.parent!=null)post=post.parent;for(var t=home;t!=null;t=t.parent)t.gameObject.SetActive(true);
        var keep=new HashSet<string>{"Player","Enemy","CANVASES","CAMERA SYSTEM","MANAGERS","EventSystem","Sound_Instance","Bar System Manager","ScoreSystem","CustomScore","MissionObjective","LevelManager","TextDamageManager_WORLDSPACE"};
        foreach(var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Select(g=>g.transform).ToArray()){if(r==legacy||r==environment||r==post||crew.Any(g=>g.transform==r)||keep.Contains(r.name)||Enumerable.Range(1,5).Any(i=>r.name.Contains("BodyHide - 0"+i))||r.GetComponentInChildren<PlayerScript>(true)!=null||r.GetComponentInChildren<GameManager>(true)!=null)continue;r.SetParent(legacy,true);}
        missionRoot=Group(Mission,null);legacy.gameObject.SetActive(false);foreach(var old in All<CustomScore>())old.gameObject.SetActive(false);
    }

    sealed class Pile
    {
        public readonly List<Vector3> v=new List<Vector3>();public readonly List<Vector2> uv=new List<Vector2>();public readonly Dictionary<Material,List<int>> t=new Dictionary<Material,List<int>>();
        public List<int> Of(Material m){if(!t.TryGetValue(m,out var l))t[m]=l=new List<int>();return l;}
        public void Box(Material m,float x,float y,float z,float w,float h,float d,Quaternion? turn=null)
        {
            var c=new Vector3(x,y,z);var q=turn??Quaternion.identity;var l=Of(m);var s=new Vector3(w,h,d);foreach(var n in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){if(n==Vector3.down&&y-h/2<.06f&&turn==null)continue;var a=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up;var b=Vector3.Cross(n,a);int k=v.Count;foreach(var (i,j) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){var p=Vector3.Scale(n+a*i+b*j,s*.5f);v.Add(c+q*p);uv.Add((Mathf.Abs(n.y)>.5f?new Vector2(c.x+p.x,c.z+p.z):new Vector2(Mathf.Abs(n.x)>.5f?c.z+p.z:c.x+p.x,c.y+p.y))/6);}l.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});}
        }
        public void Face(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,float tile=6){var l=Of(m);int k=v.Count;v.AddRange(new[]{a,b,c,d});float w=(d-a).magnitude/tile,h=(b-a).magnitude/tile;uv.AddRange(new[]{new Vector2(0,0),new Vector2(0,h),new Vector2(w,h),new Vector2(w,0)});l.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        public GameObject Make(string name,Transform parent){var ms=t.Keys.ToArray();return MeshObject(name,parent,SaveMesh("Cryptic "+name,v,ms.Select(m=>t[m]).ToArray(),uv),ms);}
    }
    static Texture2D plaster,zinc;static float U(System.Random l,float a,float b)=>Mathf.Lerp(a,b,(float)l.NextDouble());
    static void PlasterAndZinc()
    {
        // Old painted plaster: rain marks from above, patches where the blocks look through.
        plaster=Made("Plaster","4",512,false,(u,w)=>{float k=Wave(u,w,5,61)*.5f+Wave(u,w,17,62)*.3f+Wave(u,w,60,63)*.2f,streak=Wave(u,.5f,40,64)*Mathf.Clamp01(w*1.2f)*.22f;var c=Color.white*(.80f+.20f*k-streak);float hole=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.735f,.765f,Wave(u,w,6,65)*.7f+Wave(u,w,23,66)*.3f));if(hole>0){float row=Mathf.Repeat(w*16,1),col=Mathf.Repeat(u*8+(Mathf.FloorToInt(w*16)%2)*.5f,1);float joint=row<.10f||col<.05f?.62f:1;c=Color.Lerp(c,new Color(.70f,.66f,.61f)*joint*(.85f+.3f*Rnd((int)(u*8),(int)(w*16),67)),hole);}c.a=1;return c;});
        zinc=Made("Zinc","2",512,false,(u,w)=>{float rib=.84f+.16f*Mathf.Sin(u*2*Mathf.PI*20);float rust=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.66f,Wave(u,w,5,71)*.55f+Wave(u,w,14,72)*.3f+Wave(u,w,50,73)*.15f));float sheet=Mathf.Repeat(w*3,1)<.02f?.6f:1;var c=Color.Lerp(new Color(.52f,.53f,.53f),new Color(.40f,.235f,.155f),rust)*rib*sheet;c.a=1;return c;});
    }
    static Material Painted(Color c){var m=Wet("Wall "+ColorUtility.ToHtmlStringRGB(c),plaster,.05f,c);m.enableInstancing=true;return m;}
    static Material Zinc()=>Wet("Zinc roof",zinc,.18f);static Material Slabs()=>Wet("Bare concrete",Mottled("Concrete texture",new Color(.29f,.29f,.28f),new Color(.40f,.40f,.39f),4,3),.05f,new Color(1.22f,1.20f,1.15f));static Material Dark()=>Material("Window dark",new Color(.075f,.085f,.10f));static Material Bars()=>Material("Window bars",new Color(.24f,.22f,.20f));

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
    static void Beam(List<Vector3> fv,List<int> ft,Vector3 a,Vector3 b,float w){var d=(b-a).normalized;var s=Vector3.Cross(Mathf.Abs(d.y)>.95f?Vector3.forward:Vector3.up,d).normalized*w/2;var u=Vector3.Cross(d,s).normalized*w/2;var q=new[]{a-s-u,a-s+u,a+s+u,a+s-u,b-s-u,b-s+u,b+s+u,b+s-u};foreach(var f in new[]{new[]{4,5,1,0},new[]{3,2,6,7},new[]{1,5,6,2},new[]{0,3,7,4}}){int k=fv.Count;foreach(int i in f)fv.Add(q[i]);ft.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}}
    // The decals and yards are layers a few centimetres apart; pressed together, so that nobody's feet disappear in them.
    static void Flatten()
    {
        int n=0;foreach(var r in environment.GetComponentsInChildren<Renderer>(true)){var b=r.bounds;if(b.size.y>.1f||b.max.y>.1f||b.max.y<.003f||b.min.y<-.001f)continue;var t=r.transform;var p=t.position;t.position=new Vector3(p.x,p.y*.33f,p.z);if(Mathf.Abs(t.up.y)>.99f){var k=t.localScale;t.localScale=new Vector3(k.x,k.y*.33f,k.z);}n++;}
        System.IO.File.WriteAllText(Evidence+"/flattened.txt",n+" flat pieces lowered\n");
    }
    static Material Halo(string name,Color c,int offset=0){string path=Folder+"/"+Safe(name)+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Sprites/Default"));AssetDatabase.CreateAsset(m,path);}m.shader=Shader.Find("Sprites/Default");m.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Soft glow.png");m.color=c;m.renderQueue=3100+offset;EditorUtility.SetDirty(m);return m;}
    static Mesh square;
    static Transform Sprite(string name,Transform parent,Vector3 at,float size,Material m)
    {
        square??=SaveMesh("CrypticSquare",new List<Vector3>{new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)},new[]{new List<int>{0,1,2,0,2,3}},new List<Vector2>{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
        var hold=Group(name,parent);hold.position=at;var g=MeshObject("Soft light",hold,square,m);g.transform.localPosition=Vector3.zero;g.transform.localScale=Vector3.one*size;g.isStatic=hold.gameObject.isStatic=false;var r=g.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return hold;
    }
    static Vector3 High(Vector3 p,float more)=>new Vector3(p.x,H(p.x,p.z)+more,p.z);
    static void Hiding()
    {
        for(int i=HidingPlaces.Length+1;i<=12;i++)foreach(var t in new[]{"BodyHide - "+i.ToString("00"),"Concealment for BodyHide - "+i.ToString("00")}){var old=All<Transform>().FirstOrDefault(q=>q.name==t);if(old!=null)old.gameObject.SetActive(false);}
        for(int i=0;i<HidingPlaces.Length;i++){var spot=Named("BodyHide - 0"+(i+1));var crate=Named("Concealment for BodyHide - 0"+(i+1));spot.gameObject.SetActive(true);crate.gameObject.SetActive(true);var h=HidingPlaces[i];spot.SetPositionAndRotation(High(h.at,0),Quaternion.identity);crate.SetPositionAndRotation(High(h.at,0),Quaternion.Euler(0,h.step.z<0?180:0,0));crate.position+=Vector3.up*(H(h.at.x,h.at.z)-Bounds(crate.gameObject).min.y);var so=new SerializedObject(spot.GetComponent<BodyHidingSpot>());((Transform)so.FindProperty("storageAnchor").objectReferenceValue).position=High(h.at,0);((Transform)so.FindProperty("removalAnchor").objectReferenceValue).position=High(h.at+h.step,0);}
    }
}
