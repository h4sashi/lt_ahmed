using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Painted ground for VEIL OF MIST: red dust from the yards, cracks, oil, puddle stains, wheels and boots. Flat cards sharing one picture, as in the levels before it.
public static partial class MistReconstruction
{
    enum Mark{Tuft,Grass,Clover,Litter,Pebbles,Twigs,Cracks,Shade,Dust,Mud,Moss,Boots,Leaves,Roots,Ash,Puddle}
    static void Decals()
    {
        var luck=new System.Random(1515);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var root=Group("Ground decals",dressing);
        bool Free(float x,float z,float r)=>x>-19.4f+r&&z>-12.4f+r&&x<205.6f-r&&z<117-r&&!houses.Any(h=>x>h.x0-r&&x<h.x1+r&&z>h.z0-r&&z<h.z1+r)&&!Within(x,z,147,64.6f,165.6f,78);
        // A yard lies a hand higher than the street, so a card may not lie over a kerb.
        bool Flush(float x,float z,float r)=>Blocks.All(b=>x+r<b.x0||x-r>b.x1||z+r<b.z0||z-r>b.z1||x-r>b.x0&&x+r<b.x1&&z-r>b.z0&&z+r<b.z1);float Up(float x,float z)=>OnTar(x,z)?0:Kerb;
        void Build(string name,Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)> heap,Material m){foreach(var (key,c) in heap.OrderBy(q=>q.Key)){var g=MeshObject(name+" "+key,root,SaveMesh("Mist"+name+" "+key,c.v,new[]{c.t},c.uv),m);var r=g.GetComponent<Renderer>();g.isStatic=false;r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}}
        var dirt=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();var marks=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();
        void Put(Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)> heap,float x,float z,float w,float d,float turn,int cell,int across,float lift)
        {
            string key=Mathf.FloorToInt((x+120)/60)+" "+Mathf.FloorToInt((z+120)/60);if(!heap.TryGetValue(key,out var c))heap[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var q=Quaternion.Euler(0,turn,0);int k=c.v.Count;bool flip=luck.Next(2)==0;
            foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(x,lift,z)+q*new Vector3(a*w/2,0,b*d/2));c.uv.Add(new Vector2((cell%across+(flip?-a:a)*.49f+.5f)/across,(cell/across+b*.49f+.5f)/across));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        const int Sand=0,Oil=1,Gravel=2,Grime=3;void Lay(float x,float z,float w,float d,float turn,int cell,float lift)=>Put(dirt,x,z,w,d,turn,cell,2,lift+Up(x,z));
        void Many(int n,int cell,float from,float to,float flat,float lift,bool tar){for(int q=0,made=0;q<n*30&&made<n;q++){float x=U(-19,205),z=U(-12,117),a=U(from,to);if(OnTar(x,z)!=tar||!Free(x,z,a*.38f)||!Flush(x,z,a*.5f))continue;made++;Lay(x,z,a,a*U(flat,flat+.25f),U(-22,22),cell,lift);}}
        Many(60,Sand,4,8,.45f,.030f,true);Many(150,Grime,4,8,.6f,.032f,true);Many(60,Oil,1.6f,4,.7f,.036f,true);Many(80,Gravel,2,4,.7f,.040f,true);Many(110,Sand,5,11,.55f,.020f,false);Many(180,Grime,4,9,.6f,.018f,false);Many(220,Gravel,2.4f,5.4f,.7f,.036f,false);
        // Dust washes off the yards and gathers in the gutters; dirt gathers at the foot of every wall.
        foreach(var b in Blocks)for(int side=0;side<4;side++){bool alongX=side<2;float len=alongX?b.x1-b.x0:b.z1-b.z0;for(float s=3;s<len-3;s+=U(5,9)){float x=alongX?b.x0+s:side==2?b.x0-1.3f:b.x1+1.3f,z=!alongX?b.z0+s:side==0?b.z0-1.3f:b.z1+1.3f;Lay(x,z,alongX?U(5,9):1.7f,alongX?1.7f:U(5,9),0,luck.Next(4)==0?Gravel:Sand,.028f);}}
        foreach(var h in houses)for(int side=0;side<4;side++){bool alongX=side<2;float len=alongX?h.x1-h.x0:h.z1-h.z0;for(float s=1.5f;s<len;s+=U(3,5)){float x=alongX?h.x0+s:side==2?h.x0-.9f:h.x1+.9f,z=!alongX?h.z0+s:side==0?h.z0-.9f:h.z1+.9f;if(!Flush(x,z,.6f))continue;Lay(x,z,alongX?U(4,6):U(1.8f,2.8f),alongX?U(1.8f,2.8f):U(4,6),U(-4,4),luck.Next(3)==0?Gravel:Grime,.042f);}}
        for(int i=0;i<16;i++){float x=104+i%8*1.7f,z=i<8?U(49,53):U(59.6f,66);Lay(x,z,U(3,5),U(2.4f,4),U(-40,40),i%2==0?Gravel:Grime,.046f);}
        Build("Dirt",dirt,Flat("Dirt decals",DirtSheet(),Color.white,-54));
        void Down(float x,float z,float size,Mark mark,float lift=.052f,float? turn=null){if(Free(x,z,size*.4f)&&Flush(x,z,size*.45f))Put(marks,x,z,size,size,turn??U(0,360),(int)mark,4,lift+Up(x,z));}
        for(int i=0;i<200;i++)Down(U(-19,205),U(-12,117),U(4,7),i%3==0?Mark.Ash:Mark.Shade,.044f);
        for(int i=0;i<2300;i++){float x=U(-19,205),z=U(-12,117);bool tar=OnTar(x,z);int k=luck.Next(12);Down(x,z,tar?U(2.2f,4.4f):U(1.3f,2.8f),tar?(k<8?Mark.Cracks:k<11?Mark.Pebbles:Mark.Twigs):k<3?Mark.Grass:k<5?Mark.Tuft:k<7?Mark.Pebbles:k<9?Mark.Cracks:k<10?Mark.Twigs:k<11?Mark.Litter:Mark.Leaves);}
        foreach(var post in Posts)for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b);for(float d=1;d<n;d+=4.2f){var p=Vector3.Lerp(a,b,d/n);Down(p.x+U(-.5f,.5f),p.z+U(-.5f,.5f),1.8f,Mark.Boots,.058f,Quaternion.LookRotation(b-a).eulerAngles.y);}}
        Build("Decals",marks,Flat("Field decals",Taken("Assets/CampaignRedesign/SilentWhirlwind/Forest decals.png","Field decals"),new Color(.76f,.74f,.70f),-50));
        {var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();void Wheels(params float[] q){var l=Smooth(L(q),3);foreach(int e in new[]{-1,1}){float far=0;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);var c=l[i]+s*e*1.5f+Vector3.up*.060f;foreach(int w in new[]{-1,1}){v.Add(c+s*w*.32f);uv.Add(new Vector2(w<0?0:1,far/1.1f));}if(i>0){int k=v.Count-4;ix.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}}}
        Wheels(-70,56.3f,60,55.8f,110,56.2f,160,55.8f,260,56.2f);Wheels(-60,55.5f,70,56.5f,190,55.6f,260,55.8f);Wheels(-10,56,-14,53.4f,-10,51.6f,-4,54);Wheels(200,56,204,58.6f,200,60.4f,194,57.6f);Wheels(80,56,81.6f,66,80.6f,88,72,88.4f,40,87);Wheels(30,-8,30.6f,20,31,50,33,56,50,56.6f);Wheels(140,-8,139.6f,24,141,50,146,55.6f);Wheels(190,-6,189.6f,40,186,55);
        var g=MeshObject("Tyre marks",root,SaveMesh("MistTyres",v,new[]{ix},uv),Flat("Tyre marks",Taken("Assets/CampaignRedesign/ArcaneBreeze/Tyre tread.png","Tyre tread"),new Color(.05f,.05f,.055f,.55f),-46));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        File.WriteAllText(Evidence+"/decals.txt",(dirt.Count+marks.Count)+" meshes, "+(dirt.Sum(c=>c.Value.t.Count/3)+marks.Sum(c=>c.Value.t.Count/3))+" triangles");
    }

    // ---- Pictures of the ground. Made once; the same values give the same file.
    static float Rnd(int x,int y,int seed){unchecked{uint h=(uint)(x*374761393+y*668265263+seed*1274126177);h=(h^(h>>13))*1274126177;return ((h^(h>>16))&0xffffff)/16777215f;}}
    static float Wave(float u,float w,int f,int seed){float x=u*f,y=w*f;int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);float s=x-i,q=y-j;s=s*s*(3-2*s);q=q*q*(3-2*q);int M(int k)=>(k%f+f)%f;return Mathf.Lerp(Mathf.Lerp(Rnd(M(i),M(j),seed+f),Rnd(M(i+1),M(j),seed+f),s),Mathf.Lerp(Rnd(M(i),M(j+1),seed+f),Rnd(M(i+1),M(j+1),seed+f),s),q);}
    // Nearest and second nearest of scattered points, and which one it is.
    static (float near,float next,float id) Cells(float u,float w,int f,int seed){float x=u*f,y=w*f;int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);float a=9,b=9,id=0;for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){int cx=((i+dx)%f+f)%f,cy=((j+dy)%f+f)%f;float px=i+dx+Rnd(cx,cy,seed),py=j+dy+Rnd(cx,cy,seed+7);float d=Mathf.Sqrt((px-x)*(px-x)+(py-y)*(py-y));if(d<a){b=a;a=d;id=Rnd(cx,cy,seed+13);}else if(d<b)b=d;}return (a,b,id);}
    static Texture2D Made(string name,string key,int n,bool alpha,Func<float,float,Color> draw)
    {
        string path=Folder+"/"+Safe(name)+".png",note="Library/MistRecovery/"+Safe(name)+".key";if(File.Exists(path)&&File.Exists(note)&&File.ReadAllText(note)==key){var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(old!=null)return old;}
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
