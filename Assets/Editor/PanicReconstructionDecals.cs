using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Worn floors for PERFORMANCE REVIEW PANIC: dirt at the walls, worn ways, wet boots by the open window, oil in the plant room, loose papers. Flat cards sharing one picture.
public static partial class PanicReconstruction
{
    enum Mark{Tuft,Grass,Clover,Litter,Pebbles,Twigs,Cracks,Shade,Dust,Mud,Moss,Boots,Leaves,Roots,Ash,Puddle}
    static void Decals()
    {
        var luck=new System.Random(1616);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());Physics.SyncTransforms();var hard=solid.GetComponentsInChildren<Collider>().Concat(walls.GetComponentsInChildren<Collider>()).Select(c=>c.bounds).Where(b=>b.max.y>.3f).ToArray();
        // A card has to lie on one floor: every room keeps its own, so a switch darkens the dirt together with the room.
        bool Free(float x,float z,float r)=>!hard.Any(b=>x>b.min.x-r&&x<b.max.x+r&&z>b.min.z-r&&z<b.max.z+r);string RoomAt(float x,float z,float r){foreach(var a in Areas)foreach(var q in a.Value)if(x-r>q.x0&&x+r<q.x1&&z-r>q.z0&&z+r<q.z1)return a.Key;return null;}
        var dirt=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();var marks=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();int made=0;
        void Put(Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)> heap,float x,float z,float w,float d,float turn,int cell,int across,float lift)
        {
            string key=RoomAt(x,z,Mathf.Min(w,d)*.3f);if(key==null)return;if(!heap.TryGetValue(key,out var c))heap[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var q=Quaternion.Euler(0,turn,0);int k=c.v.Count;bool flip=luck.Next(2)==0;made++;
            foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(x,lift,z)+q*new Vector3(a*w/2,0,b*d/2));c.uv.Add(new Vector2((cell%across+(flip?-a:a)*.49f+.5f)/across,(cell/across+b*.49f+.5f)/across));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        void Build(string name,Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)> heap,Material m){foreach(var (key,c) in heap.OrderBy(q=>q.Key)){var g=MeshObject(name+" "+key,rooms[key],SaveMesh("Panic"+name+" "+key,c.v,new[]{c.t},c.uv),m);g.isStatic=false;var r=g.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}}
        const int Oil=1,Gravel=2,Grime=3;void Lay(float x,float z,float w,float d,float turn,int cell,float lift)=>Put(dirt,x,z,w,d,turn,cell,2,lift);
        // Dirt collects at the foot of the walls and furniture.
        foreach(var b in hard.Where(b=>b.size.x<14&&b.size.z<14))for(int side=0;side<4;side++){bool ax=side<2;float len=ax?b.size.x:b.size.z;if(len<1.2f)continue;for(float s=U(.6f,2);s<len;s+=U(3.2f,5.4f)){float x=ax?b.min.x+s:side==2?b.min.x-.5f:b.max.x+.5f,z=!ax?b.min.z+s:side==0?b.min.z-.5f:b.max.z+.5f;if(!Free(x,z,.1f))continue;Lay(x,z,ax?U(2.6f,4.4f):U(1,1.5f),ax?U(1,1.5f):U(2.6f,4.4f),U(-3,3),Grime,.030f);}}
        void Many(string room,int n,int cell,float from,float to,float lift){foreach(var q in Areas[room])for(int i=0;i<n;i++){float x=U(q.x0+1,q.x1-1),z=U(q.z0+1,q.z1-1),a=U(from,to);if(Free(x,z,a*.25f))Lay(x,z,a,a*U(.6f,1),U(0,360),cell,lift);}}
        foreach(var (room,n) in new[]{(Office,26),(Print,30),(Vault,34),(Staff,14),(Old,24),(Meet,10),(Lobby,8),(Hall,5),(Boss,6)})Many(room,n,Grime,3,6,.026f);Many(Plant,26,Oil,1.6f,3.8f,.036f);Many(Plant,34,Grime,3.5f,7,.026f);Many(Plant,16,Gravel,1.8f,3,.040f);Many(Old,10,Gravel,1.6f,2.6f,.040f);Many(Print,7,Oil,1,2,.036f);
        Build("Dirt",dirt,Flat("Dirt decals",DirtSheet(),new Color(.62f,.66f,.72f,.75f),-54));
        void Down(float x,float z,float size,Mark mark,float lift=.050f,float? turn=null){if(Free(x,z,size*.3f))Put(marks,x,z,size,size,turn??U(0,360),(int)mark,4,lift);}
        foreach(var post in Posts)for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b),yaw=Quaternion.LookRotation(b-a).eulerAngles.y;for(float d=1;d<n;d+=5.4f){var p=Vector3.Lerp(a,b,d/n);Down(p.x+U(-.4f,.4f),p.z+U(-.4f,.4f),1.6f,Mark.Boots,.054f,yaw);}}
        // Wet boots come in where the cleaners left the window open.
        for(int i=0;i<9;i++){float x=148.6f-i*2.1f;Down(x,18.5f+U(-.8f,.8f),1.8f,Mark.Boots,.056f,-90);}
        foreach(var (room,n) in new[]{(Plant,26),(Print,14),(Old,18)}){var q=Areas[room][0];for(int i=0;i<n;i++)Down(U(q.x0+2,q.x1-2),U(q.z0+2,q.z1-2),U(1.8f,3.4f),Mark.Cracks);}
        Build("Decals",marks,Flat("Field decals",Taken("Assets/CampaignRedesign/SilentWhirlwind/Forest decals.png","Field decals"),new Color(.52f,.58f,.66f,.8f),-50));
        // Papers on the floor, most of them where nobody is supposed to look.
        var sheet=Material("Loose paper",new Color(.80f,.78f,.70f));foreach(var (room,n) in new[]{(Office,34),(Print,40),(Old,46),(Vault,26),(Boss,7)}){var p=new Pile();var q=Areas[room][0];for(int i=0,left=n;i<n*12&&left>0;i++){float x=U(q.x0+2,q.x1-2),z=U(q.z0+2,q.z1-2);if(!Free(x,z,.7f))continue;for(int k=luck.Next(3);k>=0&&left>0;k--,left--)p.Box(sheet,x+U(-.9f,.9f),.034f+k*.012f,z+U(-.9f,.9f),.62f,.008f,.84f,Quaternion.Euler(0,U(0,180),0));}p.Make("Loose papers "+room,rooms[room],false).transform.position=Vector3.zero;}
        File.WriteAllText(Evidence+"/decals.txt",(dirt.Count+marks.Count)+" meshes, "+made*2+" triangles");
    }

    // ---- Pictures of the ground. Made once; the same values give the same file.
    static float Rnd(int x,int y,int seed){unchecked{uint h=(uint)(x*374761393+y*668265263+seed*1274126177);h=(h^(h>>13))*1274126177;return ((h^(h>>16))&0xffffff)/16777215f;}}
    static float Wave(float u,float w,int f,int seed){float x=u*f,y=w*f;int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);float s=x-i,q=y-j;s=s*s*(3-2*s);q=q*q*(3-2*q);int M(int k)=>(k%f+f)%f;return Mathf.Lerp(Mathf.Lerp(Rnd(M(i),M(j),seed+f),Rnd(M(i+1),M(j),seed+f),s),Mathf.Lerp(Rnd(M(i),M(j+1),seed+f),Rnd(M(i+1),M(j+1),seed+f),s),q);}
    // Nearest and second nearest of scattered points, and which one it is.
    static (float near,float next,float id) Cells(float u,float w,int f,int seed){float x=u*f,y=w*f;int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);float a=9,b=9,id=0;for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){int cx=((i+dx)%f+f)%f,cy=((j+dy)%f+f)%f;float px=i+dx+Rnd(cx,cy,seed),py=j+dy+Rnd(cx,cy,seed+7);float d=Mathf.Sqrt((px-x)*(px-x)+(py-y)*(py-y));if(d<a){b=a;a=d;id=Rnd(cx,cy,seed+13);}else if(d<b)b=d;}return (a,b,id);}
    static Texture2D Made(string name,string key,int n,bool alpha,Func<float,float,Color> draw)
    {
        string path=Folder+"/"+Safe(name)+".png",note="Library/PanicRecovery/"+Safe(name)+".key";if(File.Exists(path)&&File.Exists(note)&&File.ReadAllText(note)==key){var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(old!=null)return old;}
        var px=new Color[n*n];System.Threading.Tasks.Parallel.For(0,n,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=4},y=>{for(int x=0;x<n;x++)px[y*n+x]=draw((x+.5f)/n,(y+.5f)/n);});var t=new Texture2D(n,n,alpha?TextureFormat.RGBA32:TextureFormat.RGB24,false);t.SetPixels(px);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
        var i=(TextureImporter)AssetImporter.GetAtPath(path);i.wrapMode=alpha?TextureWrapMode.Clamp:TextureWrapMode.Repeat;i.alphaIsTransparency=alpha;i.mipmapEnabled=true;i.anisoLevel=4;i.maxTextureSize=1024;i.SaveAndReimport();File.WriteAllText(note,key);return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    // Soil or old tarmac: broad stains, fine grain, small stones with a lit and a dark side, and dry cracks.
    static Texture2D Grain(string name,Color dark,Color light,float stones,float cracks,int seed)=>Made(name,"1|"+dark+light+stones+"|"+cracks+"|"+seed,1024,false,(u,w)=>
    {
        float k=Wave(u,w,4,seed)*.34f+Wave(u,w,9,seed)*.26f+Wave(u,w,23,seed)*.18f+Wave(u,w,61,seed)*.12f+Wave(u,w,170,seed)*.10f;var c=Color.Lerp(dark,light,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.27f,.73f,k)));float fine=Rnd((int)(u*1024),(int)(w*1024),seed);c*=.93f+.14f*fine;
        float bend=(Wave(u,w,31,seed+3)-.5f)*.012f;var q=Cells(Mathf.Repeat(u+bend,1),Mathf.Repeat(w-bend,1),11,seed+40);float where=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,.66f,Wave(u,w,5,seed+9)));c*=1-Mathf.Clamp01(1-(q.next-q.near)/.045f)*where*cracks*.62f;
        foreach(var (f,most) in new[]{(46,.24f),(96,.26f)}){var g=Cells(u,w,f,seed+f);if(g.id>stones*.55f)continue;float r=most*(.45f+g.id/stones);if(g.near<r){var up=Cells(u+.0009f,w+.0009f,f,seed+f);float lit=Mathf.Clamp((up.near-g.near)*f*.02f*9,-1,1);c=Color.Lerp(c,Color.Lerp(dark,light,.35f+g.id)*(1.12f+lit*.22f),.85f);}else if(g.near<r+.07f)c*=.84f;}
        c.a=1;return c;
    });
    static Texture2D DirtSheet()=>Made("Dirt sheet","2",1024,true,(U0,V0)=>
    {
        int cell=(U0<.5f?0:1)+(V0<.5f?0:2);float u=Mathf.Repeat(U0*2,1),w=Mathf.Repeat(V0*2,1);float dx=(u-.5f)*2,dy=(w-.5f)*2,rough=(Wave(u,w,5,60+cell)-.5f)*.55f+(Wave(u,w,13,70+cell)-.5f)*.28f,r=Mathf.Sqrt(dx*dx+dy*dy)+rough,edge=Mathf.Clamp01((1-Mathf.Max(Mathf.Abs(dx),Mathf.Abs(dy)))*7);float fine=Rnd((int)(U0*1024),(int)(V0*1024),80);
        if(cell==0){float ripple=Mathf.Sin((dy*9+Wave(u,w,6,61)*5)*2)*.5f+.5f;var c=Color.Lerp(new Color(.47f,.345f,.235f),new Color(.63f,.495f,.36f),ripple*.55f+fine*.35f);c.a=Mathf.Pow(Mathf.Clamp01((.92f-r)*1.5f),1.2f)*edge*(.62f+.28f*ripple);return c;}
        if(cell==1){float drop=0;var g=Cells(u,w,9,90);if(g.id<.22f)drop=Mathf.Clamp01((.30f-g.near)*9)*Mathf.Clamp01((1-r)*3);var c=Color.Lerp(new Color(.085f,.072f,.062f),new Color(.14f,.115f,.095f),fine);c.a=Mathf.Max(Mathf.Clamp01((.58f-r)*4)*(.55f+.3f*Wave(u,w,17,91)),drop*.7f)*edge;return c;}
        if(cell==2){var c=new Color(.40f,.30f,.22f,0);foreach(var (f,most) in new[]{(13,.34f),(27,.36f),(52,.34f)}){var g=Cells(u,w,f,100+f);float size=most*(.5f+.5f*g.id);if(g.id>1.05f-r*.8f||r>1||g.near>size)continue;var up=Cells(Mathf.Repeat(u+.004f,1),Mathf.Repeat(w+.004f,1),f,100+f);float lit=Mathf.Clamp((up.near-g.near)*4,-1,1);c=Color.Lerp(new Color(.33f,.26f,.205f),new Color(.66f,.56f,.45f),g.id)*(1+lit*.28f);c.a=Mathf.Clamp01((size-g.near)*14)*.95f;}if(c.a<.05f){float dusty=Mathf.Clamp01((.8f-r)*1.4f)*.30f;c=new Color(.42f,.32f,.235f,dusty);}c.a*=edge;return c;}
        {float spots=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.42f,.66f,Wave(u,w,19,110)*.6f+Wave(u,w,47,111)*.4f));var c=Color.Lerp(new Color(.17f,.115f,.08f),new Color(.27f,.19f,.135f),fine);c.a=Mathf.Clamp01((.94f-r)*1.5f)*(.22f+.42f*spots)*edge;return c;}
    });
}
