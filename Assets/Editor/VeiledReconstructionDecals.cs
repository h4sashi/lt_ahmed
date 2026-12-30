using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Painted ground for VEILED SURGE: blown dust, cracks, oil, wheels and boots. Flat cards sharing one picture, as in the levels before it.
public static partial class VeiledReconstruction
{
    enum Mark{Tuft,Grass,Clover,Litter,Pebbles,Twigs,Cracks,Shade,Dust,Mud,Moss,Boots,Leaves,Roots,Ash,Puddle}
    static void Decals()
    {
        const string arcane="Assets/CampaignRedesign/ArcaneBreeze/";var luck=new System.Random(1414);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var root=Group("Ground decals",dressing);
        bool Free(float x,float z,float r)=>x>r&&z>r+.4f&&x<204-r&&z<121-r&&!boxes.Any(c=>Mathf.Abs(x-DoorX(c.number))<CW/2+r&&Mathf.Abs(z-(North(c.number)?60:22))<CL/2+r)&&!Within(x,z,11-r,16-r,31+r,28+r)&&!Within(x,z,165-r,43-r,190+r,68+r)&&!Within(x,z,171-r,79-r,204,116+r)&&Flat(new Vector3(x,0,z),new Vector3(16,0,64))>6+r;
        bool Tar(float x,float z)=>Within(x,z,45,33.4f,156,48.8f)||z>84&&z<108||Within(x,z,151,48.8f,164.6f,84);
        // Soft dirt: sand, oil, gravel, grime. Four pictures on one sheet, so the whole field is a handful of meshes with one material.
        var dirt=Flat("Dirt decals",DirtSheet(),Color.white,-54);var heaps=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();
        void Lay(float x,float z,float w,float d,float turn,int cell,float lift)
        {
            string key=Mathf.FloorToInt((x+120)/60)+" "+Mathf.FloorToInt((z+120)/60);if(!heaps.TryGetValue(key,out var c))heaps[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var q=Quaternion.Euler(0,turn,0);int k=c.v.Count;bool flip=luck.Next(2)==0;
            foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(x,lift,z)+q*new Vector3(a*w/2,0,b*d/2));c.uv.Add(new Vector2((cell%2+(flip?-a:a)*.49f+.5f)/2,(cell/2+b*.49f+.5f)/2));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        void Many(int n,int cell,float from,float to,float flat,float lift,Func<float,float,bool> where){for(int q=0,made=0;q<n*14&&made<n;q++){float x=U(3,202),z=U(3,119),a=U(from,to);if(!where(x,z)||!Free(x,z,a*.36f))continue;made++;Lay(x,z,a,a*U(flat,flat+.25f),U(-22,22),cell,lift);}}
        const int Sand=0,Oil=1,Gravel=2,Grime=3;
        // The wind comes from the west: sand lies in long tongues across the tarmac.
        Many(70,Sand,7,15,.34f,.042f,Tar);Many(60,Sand,8,18,.5f,.030f,(x,z)=>!Tar(x,z));Many(42,Oil,1.8f,4.6f,.7f,.044f,(x,z)=>Within(x,z,46,34,156,48.4f)||Within(x,z,151,48.8f,164,84)||Within(x,z,24,36,46,82));
        Many(70,Grime,5,11,.6f,.040f,Tar);Many(80,Grime,5,12,.6f,.028f,(x,z)=>!Tar(x,z));Many(190,Gravel,2.6f,6,.7f,.046f,(x,z)=>!Tar(x,z));Many(60,Gravel,2.2f,4.4f,.6f,.048f,Tar);
        // Dirt gathers where nobody drives: at the foot of every container, and along the edges of the tarmac.
        foreach(int n in Enumerable.Range(11,9).Concat(Enumerable.Range(21,9))){float cx=DoorX(n),cz=North(n)?60:22,door=North(n)?51.4f:30.6f;foreach(int e in new[]{-1,1})for(int k=0;k<3;k++){Lay(cx+e*(CW/2+.1f),cz-5.2f+k*5.2f,U(2.6f,3.6f),U(6,8),U(-4,4),Grime,.050f);if(k==luck.Next(3))Lay(cx+e*(CW/2+.5f),cz-5+k*5,U(2,3),U(3,5),U(-20,20),Gravel,.052f);}Lay(cx,cz+(North(n)?1:-1)*(CL/2+.3f),U(6.5f,8),U(2.6f,3.8f),0,Sand,.050f);Lay(cx+U(-1,1),door,U(5,7),U(1.8f,2.6f),0,Grime,.050f);}
        for(float x=48;x<154;x+=U(4,7))foreach(float z in new[]{33.5f,48.7f})Lay(x,z+U(-.4f,.4f),U(6,10),U(1.8f,3.2f),U(-3,3),luck.Next(3)==0?Gravel:Sand,.050f);for(float x=4;x<170;x+=U(5,9))foreach(float z in new[]{84.2f,107.8f})Lay(x,z+U(-.5f,.5f),U(8,13),U(2,3.6f),U(-3,3),luck.Next(4)==0?Gravel:Sand,.050f);for(float z=50;z<83;z+=U(4,7))foreach(float x in new[]{151.2f,164.4f})Lay(x,z,U(2,3.2f),U(6,9),U(-3,3),Sand,.050f);
        for(int i=0;i<90;i++){float x=U(-60,260),z=U(-30,170);if(x>-4&&x<210&&z>-3&&z<124||z>80&&z<112||z>32&&z<51&&x<0)continue;Lay(x,z,U(10,20),U(6,12),U(0,180),i%2==0?Sand:Grime,.012f);}
        // Outside the west fence, where the player comes running: a worn track in sand and gravel, dark dirt at the wrecks, an oil stain.
        bool Track(float x,float z)=>Mathf.Abs(x+15)<3.6f;for(int i=0;i<110;i++){float x=U(-46,-1.5f),z=U(-66,31);bool track=Track(x,z);Lay(x,z,track?U(3.5f,7):U(6,13),track?U(5,10):U(4,9),U(-25,25),track?(i%3==0?Gravel:Sand):i%3==0?Grime:i%3==1?Gravel:Sand,.030f+i%5*.002f);}
        foreach(var (x,z,s,c) in new[]{(-24.6f,-38.5f,9f,Grime),(-5,-7.6f,7,Grime),(-6.4f,-28,6,Grime),(-23,-35,3.4f,Oil),(-5.4f,-5,3,Oil),(-4,2.6f,3.4f,Oil),(-31.6f,-39.6f,4.4f,Grime),(-6.2f,8.4f,3.6f,Grime),(-19,20,3,Oil),(-11.6f,-3,2.4f,Oil)})Lay(x,z,s,s*.85f,U(-30,30),c,.044f);
        foreach(var (key,c) in heaps.OrderBy(q=>q.Key)){var g=MeshObject("Dirt "+key,root,SaveMesh("VeiledDirt "+key,c.v,new[]{c.t},c.uv),dirt);var r=g.GetComponent<Renderer>();g.isStatic=false;r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}
        var sheet=Flat("Field decals",Taken("Assets/CampaignRedesign/SilentWhirlwind/Forest decals.png","Field decals"),new Color(.80f,.72f,.60f),-50);var chunks=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();
        void Down(float px,float pz,float size,Mark mark,float lift=.055f,Vector3? along=null,bool outside=false)
        {
            if(!outside&&!Free(px,pz,size*.42f))return;string key=Mathf.FloorToInt((px+120)/60)+" "+Mathf.FloorToInt((pz+120)/60);if(!chunks.TryGetValue(key,out var c))chunks[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var f=(along??Quaternion.Euler(0,U(0,360),0)*Vector3.forward).normalized;var x=Vector3.Cross(Vector3.up,f);int k=c.v.Count,m=(int)mark;bool flip=luck.Next(2)==0;
            foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(px,lift,pz)+(x*a+f*b)*size/2);c.uv.Add(new Vector2((m%4+(flip?-a:a)*.49f+.5f)/4,(m/4+b*.49f+.5f)/4));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        for(int i=0;i<190;i++)Down(U(3,203),U(3,119),U(5,9),i%3==0?Mark.Ash:Mark.Shade,.046f);for(int i=0;i<1500;i++){float x=U(3,203),z=U(3,119);bool tar=Tar(x,z);int k=luck.Next(10);Down(x,z,tar?U(2.4f,4.6f):U(1.4f,3),tar?(k<8?Mark.Cracks:Mark.Pebbles):k<2?Mark.Grass:k<4?Mark.Tuft:k<6?Mark.Pebbles:k<8?Mark.Cracks:k<9?Mark.Twigs:Mark.Roots,.056f);}
        for(int i=0;i<260;i++){float x=U(158,204),z=U(2,33);Down(x,z,U(1.8f,3.4f),i%3==0?Mark.Leaves:i%3==1?Mark.Grass:Mark.Roots,.058f);}for(int i=0;i<160;i++){bool edge=i%2==0;Down(U(1,204),edge?U(.8f,3.6f):U(109.4f,120),U(1.6f,3),i%3==0?Mark.Leaves:Mark.Grass,.058f);}
        for(int i=0;i<500;i++){float x=U(-70,270),z=U(-36,180);if(x>-2&&x<207&&z>-1&&z<122||z>82&&z<110||z>34&&z<49&&x<0)continue;int k=luck.Next(8);Down(x,z,U(2.6f,5),k<4?Mark.Grass:k<6?Mark.Pebbles:Mark.Twigs,.02f,null,true);}
        for(int i=0;i<330;i++){float x=U(-46,-1.2f),z=U(-64,31);bool track=Mathf.Abs(x+15)<4;int k=luck.Next(10);Down(x,z,track?U(1.2f,2.4f):U(1.6f,3.4f),track?(k<4?Mark.Pebbles:k<7?Mark.Boots:Mark.Twigs):k<4?Mark.Grass:k<6?Mark.Tuft:k<8?Mark.Pebbles:Mark.Litter,.052f,k<7&&k>3&&track?new Vector3(U(-.2f,.2f),0,1):(Vector3?)null,true);}Down(-24.6f,-38.5f,9,Mark.Ash,.050f,null,true);Down(-5,-7.6f,7,Mark.Ash,.050f,null,true);Down(-31.6f,-39.6f,4,Mark.Ash,.050f,null,true);
        foreach(var post in Posts)for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b);for(float d=1;d<n;d+=4.2f){var p=Vector3.Lerp(a,b,d/n);Down(p.x+U(-.5f,.5f),p.z+U(-.5f,.5f),1.8f,Mark.Boots,.062f,b-a);}}foreach(var p in ShelfAt.Take(3))Down(110+U(-.4f,.4f),p.z,1.5f,Mark.Boots,.06f,Vector3.forward,true);
        {var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();void Wheels(params float[] q){var l=Smooth(L(q),3);foreach(int e in new[]{-1,1}){float far=0;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);var c=l[i]+s*e*1.6f+Vector3.up*.066f;foreach(int w in new[]{-1,1}){v.Add(c+s*w*.32f);uv.Add(new Vector2(w<0?0:1,far/1.1f));}if(i>0){int k=v.Count-4;ix.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}}}
        Wheels(-70,39,20,39,60,40.6f,120,40,150,42,158,50,158.6f,60);Wheels(-70,44,24,44,40,44,60,43,110,43.4f,146,45.4f);Wheels(20,42,30,50,31,64,34.6f,76,42,80,70,81,110,80.6f,150,81);Wheels(30,42,34,34,40,24,40.6f,18);Wheels(158,60,158,74,160,88,150,97,60,97);Wheels(60,90,96,110.6f,115,114.4f);Wheels(-12,-130,-17,-90,-15.6f,-56,-14.4f,-28,-15.4f,0,-15,22,-20,34,-34,40,-56,41);Wheels(-14,-26,-19,-33,-24,-38);Wheels(-16,-6,-11,-7.4f,-5.4f,-7.8f);var g=MeshObject("Tyre marks",root,SaveMesh("VeiledTyres",v,new[]{ix},uv),Flat("Tyre marks",Taken(arcane+"Tyre tread.png","Tyre tread"),new Color(.36f,.23f,.15f,.62f),-46));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        foreach(var (key,c) in chunks.OrderBy(q=>q.Key)){var g=MeshObject("Decals "+key,root,SaveMesh("VeiledDecals "+key,c.v,new[]{c.t},c.uv),sheet);var r=g.GetComponent<Renderer>();g.isStatic=false;r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}
        File.WriteAllText(Evidence+"/decals.txt",(chunks.Count+heaps.Count)+" meshes, "+(chunks.Sum(c=>c.Value.t.Count/3)+heaps.Sum(c=>c.Value.t.Count/3))+" triangles");
    }

    // ---- Pictures of the ground. Made once; the same values give the same file.
    static float Rnd(int x,int y,int seed){unchecked{uint h=(uint)(x*374761393+y*668265263+seed*1274126177);h=(h^(h>>13))*1274126177;return ((h^(h>>16))&0xffffff)/16777215f;}}
    static float Wave(float u,float w,int f,int seed){float x=u*f,y=w*f;int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);float s=x-i,q=y-j;s=s*s*(3-2*s);q=q*q*(3-2*q);int M(int k)=>(k%f+f)%f;return Mathf.Lerp(Mathf.Lerp(Rnd(M(i),M(j),seed+f),Rnd(M(i+1),M(j),seed+f),s),Mathf.Lerp(Rnd(M(i),M(j+1),seed+f),Rnd(M(i+1),M(j+1),seed+f),s),q);}
    // Nearest and second nearest of scattered points, and which one it is.
    static (float near,float next,float id) Cells(float u,float w,int f,int seed){float x=u*f,y=w*f;int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);float a=9,b=9,id=0;for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){int cx=((i+dx)%f+f)%f,cy=((j+dy)%f+f)%f;float px=i+dx+Rnd(cx,cy,seed),py=j+dy+Rnd(cx,cy,seed+7);float d=Mathf.Sqrt((px-x)*(px-x)+(py-y)*(py-y));if(d<a){b=a;a=d;id=Rnd(cx,cy,seed+13);}else if(d<b)b=d;}return (a,b,id);}
    static Texture2D Made(string name,string key,int n,bool alpha,Func<float,float,Color> draw)
    {
        string path=Folder+"/"+Safe(name)+".png",note="Library/VeiledRecovery/"+Safe(name)+".key";if(File.Exists(path)&&File.Exists(note)&&File.ReadAllText(note)==key){var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(old!=null)return old;}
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
