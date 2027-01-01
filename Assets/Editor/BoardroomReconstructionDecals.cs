using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Ground pictures for BOARDROOM BREACH, drawn once.
public static partial class BoardroomReconstruction
{
    enum Mark{Tuft,Grass,Clover,Litter,Pebbles,Twigs,Cracks,Shade,Dust,Mud,Moss,Boots,Leaves,Roots,Ash,Puddle}
    // ---- Pictures of the ground. Made once; the same values give the same file.
    static float Rnd(int x,int y,int seed){unchecked{uint h=(uint)(x*374761393+y*668265263+seed*1274126177);h=(h^(h>>13))*1274126177;return ((h^(h>>16))&0xffffff)/16777215f;}}
    static float Wave(float u,float w,int f,int seed){float x=u*f,y=w*f;int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);float s=x-i,q=y-j;s=s*s*(3-2*s);q=q*q*(3-2*q);int M(int k)=>(k%f+f)%f;return Mathf.Lerp(Mathf.Lerp(Rnd(M(i),M(j),seed+f),Rnd(M(i+1),M(j),seed+f),s),Mathf.Lerp(Rnd(M(i),M(j+1),seed+f),Rnd(M(i+1),M(j+1),seed+f),s),q);}
    // Nearest and second nearest of scattered points, and which one it is.
    static (float near,float next,float id) Cells(float u,float w,int f,int seed){float x=u*f,y=w*f;int i=Mathf.FloorToInt(x),j=Mathf.FloorToInt(y);float a=9,b=9,id=0;for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++){int cx=((i+dx)%f+f)%f,cy=((j+dy)%f+f)%f;float px=i+dx+Rnd(cx,cy,seed),py=j+dy+Rnd(cx,cy,seed+7);float d=Mathf.Sqrt((px-x)*(px-x)+(py-y)*(py-y));if(d<a){b=a;a=d;id=Rnd(cx,cy,seed+13);}else if(d<b)b=d;}return (a,b,id);}
    static Texture2D Made(string name,string key,int n,bool alpha,Func<float,float,Color> draw)
    {
        string path=Folder+"/"+Safe(name)+".png",note="Library/BoardroomRecovery/"+Safe(name)+".key";if(File.Exists(path)&&File.Exists(note)&&File.ReadAllText(note)==key){var old=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(old!=null)return old;}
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
