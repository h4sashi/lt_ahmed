using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// The island ground is a thin slab eight metres above the sea. This gives it layered cliffs down into the water. Drawing only.
public static partial class LarynxReconstruction
{
    const string Foundation="Island foundation / layered cliffs";
    static void Cliffs()
    {
        var old=dressing.Find(Foundation);if(old!=null)Object.DestroyImmediate(old.gameObject);
        var root=Group(Foundation,dressing);var random=new System.Random(73);float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());float sea=Named("Plane").position.y;
        // height, distance out from the ground edge, height jitter, distance jitter
        var rings=new (float y,float o,float jy,float jo)[]{(-.45f,-.3f,0,0),(-1.35f,.55f,.2f,.3f),(-3.05f,.3f,.3f,.35f),(-3.4f,1.6f,.25f,.5f),(-5.6f,1.4f,.35f,.45f),(-6.05f,3.1f,.25f,.7f),(-8.05f,3.3f,.2f,.5f),(-8.5f,4.7f,.12f,.8f),(-13f,6.8f,.4f,.8f)};
        // topsoil, clay, clay ledge, rock, rock ledge, dark rock, wet ledge, under water
        var skin=new[]{0,1,1,2,2,3,4,4};var mats=new[]{Material("Cliff topsoil",new Color(.27f,.22f,.16f)),Material("Cliff clay",new Color(.50f,.38f,.26f)),Material("Cliff rock",new Color(.40f,.39f,.37f)),Material("Cliff dark rock",new Color(.26f,.27f,.28f)),Material("Cliff wet rock",new Color(.12f,.14f,.16f))};
        var vs=new List<Vector3>();var ts=mats.Select(_=>new List<int>()).ToArray();var foam=new List<Vector3>();var foamT=new List<int>();int loops=0,rocks=0;
        foreach(var line in GroundOutline())
        {
            loops++;int n=line.Count;var outward=new Vector3[n];for(int i=0;i<n;i++){var d=(line[(i+1)%n]-line[(i-1+n)%n]).normalized;outward[i]=new Vector3(d.z,0,-d.x);}
            var p=new Vector3[rings.Length,n];for(int i=0;i<n;i++){float bulge=R(-.35f,.45f);for(int r=0;r<rings.Length;r++){var g=rings[r];var q=line[i]+outward[i]*(g.o+R(-g.jo,g.jo)+(r>1?bulge:0));p[r,i]=new Vector3(q.x,g.y+R(-g.jy,g.jy),q.z);}}
            for(int r=0;r<rings.Length-1;r++)for(int i=0;i<n;i++){int j=(i+1)%n;var t=ts[skin[r]];void Tri(Vector3 a,Vector3 b,Vector3 c){int k=vs.Count;vs.Add(a);vs.Add(b);vs.Add(c);t.Add(k);t.Add(k+1);t.Add(k+2);}if((i+r)%2==0){Tri(p[r,i],p[r,j],p[r+1,j]);Tri(p[r,i],p[r+1,j],p[r+1,i]);}else{Tri(p[r,i],p[r,j],p[r+1,i]);Tri(p[r,j],p[r+1,j],p[r+1,i]);}}
            int first=foam.Count;for(int i=0;i<n;i++){float w=R(.35f,1.3f);var a=line[i]+outward[i]*4.2f;var b=line[i]+outward[i]*(5.3f+w);foam.Add(new Vector3(a.x,sea+.06f,a.z));foam.Add(new Vector3(b.x,sea+.06f,b.z));}
            for(int i=0;i<n;i++){int a=first+i*2,b=first+(i+1)%n*2;foamT.AddRange(new[]{a,b,b+1,a,b+1,a+1});}
            for(int i=2;i<n;i+=random.Next(4,8)){float s=R(2.2f,4.6f);var at=line[i]+outward[i]*R(4.6f,6.6f);var rock=Fit("SM_Env_Rock_01",root,new Vector3(at.x,sea-1.6f,at.z),new Vector3(s*1.3f,1.6f+s*R(.35f,.75f),s),random.Next(360),false);rock.name="Shore boulder "+ ++rocks;foreach(var q in rock.GetComponentsInChildren<Renderer>())q.sharedMaterials=q.sharedMaterials.Select(_=>mats[rocks%2==0?3:2]).ToArray();}
        }
        Require(loops>0&&vs.Count>600,"Island outline found.");
        var cliff=MeshObject("Cliff layers",root,SaveMesh("LarynxCliffs",vs,ts),mats);cliff.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        var wash=MeshObject("Waterline",root,SaveMesh("LarynxWaterline",foam,new[]{foamT}),Material("Waterline wash",new Color(.34f,.45f,.52f)));wash.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        System.IO.File.WriteAllText(Evidence+"/island-cliffs.txt","outlines "+loops+", cliff triangles "+vs.Count/3+", boulders "+rocks+", sea "+sea+"\n");
    }
    // Walks the edge of the ground on a one-metre grid, then evens it out to points about three metres apart.
    static List<List<Vector3>> GroundOutline()
    {
        const int x0=-40,z0=-200,w=170,h=175;Physics.SyncTransforms();bool Ground(int ix,int iz)
        {
            if(ix<0||iz<0||ix>=w||iz>=h)return false;int n=Physics.RaycastNonAlloc(new Vector3(x0+ix+.5f,30,z0+iz+.5f),Vector3.down,hits,60,~0,QueryTriggerInteraction.Ignore);
            for(int i=0;i<n;i++)if(hits[i].collider.name.StartsWith("SM_Env_Grass_Square"))return true;return false;
        }
        var g=new bool[w,h];for(int x=0;x<w;x++)for(int z=0;z<h;z++)g[x,z]=Ground(x,z);bool G(int x,int z)=>x>=0&&z>=0&&x<w&&z<h&&g[x,z];
        var next=new Dictionary<(int,int),List<(int,int)>>();void Edge(int a,int b,int c,int d){if(!next.TryGetValue((a,b),out var l))next[(a,b)]=l=new List<(int,int)>();l.Add((c,d));}
        for(int x=0;x<w;x++)for(int z=0;z<h;z++)if(g[x,z]){if(!G(x,z-1))Edge(x,z,x+1,z);if(!G(x+1,z))Edge(x+1,z,x+1,z+1);if(!G(x,z+1))Edge(x+1,z+1,x,z+1);if(!G(x-1,z))Edge(x,z+1,x,z);}
        var result=new List<List<Vector3>>();
        while(next.Count>0)
        {
            var start=next.Keys.First();var at=start;var raw=new List<Vector3>();do{raw.Add(new Vector3(x0+at.Item1,0,z0+at.Item2));var l=next[at];var to=l[0];l.RemoveAt(0);if(l.Count==0)next.Remove(at);at=to;}while(at!=start&&next.ContainsKey(at));
            float area=0;for(int i=0;i<raw.Count;i++){var a=raw[i];var b=raw[(i+1)%raw.Count];area+=(a.x*b.z-b.x*a.z)/2;}if(area<100)continue;
            // Every edge is one metre long, so a running average both smooths the steps and allows even spacing.
            int count=raw.Count;var even=new List<Vector3>();int steps=count/3;for(int s=0;s<steps;s++){int c=s*count/steps;var sum=Vector3.zero;for(int k=-1;k<=1;k++)sum+=raw[(c+k+count)%count];even.Add(sum/3);}result.Add(even);
        }
        return result;
    }
}
