using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class TacticalMapGraphic : MaskableGraphic
{
    public Vector3[] vertices = System.Array.Empty<Vector3>();
    public int[] triangles = System.Array.Empty<int>();
    public readonly List<Vector3[]> routes = new List<Vector3[]>();
    public readonly List<Vector3> objectives = new List<Vector3>();
    public readonly List<Vector3> guards = new List<Vector3>();
    public readonly List<(Vector3 from, Vector3[] edge, Color color)> sights = new List<(Vector3, Vector3[], Color)>();
    public Bounds worldBounds;
    public Vector3 playerPosition;
    public float playerYaw;
    readonly Dictionary<ulong, int> edges = new Dictionary<ulong, int>();
    public float Scale => Mathf.Min((rectTransform.rect.width - 36) / Mathf.Max(1, worldBounds.size.x),
        (rectTransform.rect.height - 36) / Mathf.Max(1, worldBounds.size.z));
    public Vector2 Project(Vector3 world) => new Vector2(world.x-worldBounds.center.x, world.z-worldBounds.center.z) * Scale;
    public void RebuildEdges()
    {
        edges.Clear();
        // NavMesh tiles may repeat the same corner under different vertex indices.
        var welded=new Dictionary<Vector3Int,uint>();var canonical=new uint[vertices.Length];
        for(int i=0;i<vertices.Length;i++){
            var key=Vector3Int.RoundToInt(vertices[i]*1000f);
            if(!welded.TryGetValue(key,out uint index)){index=(uint)i;welded.Add(key,index);}canonical[i]=index;
        }
        for (int i=0; i+2<triangles.Length; i+=3)
            for (int e=0;e<3;e++) {
                uint a=canonical[triangles[i+e]], b=canonical[triangles[i+(e+1)%3]];
                uint low=a<b?a:b,high=a>b?a:b;ulong key=((ulong)low<<32)|high;
                edges.TryGetValue(key,out int count);edges[key]=count+1;
            }
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        int count=Mathf.Min(vertices.Length,55000);
        for(int i=0;i<count;i++)mesh.AddVert(Project(vertices[i]),new Color(.37f,.53f,.54f,.62f),Vector2.zero);
        for(int i=0;i+2<triangles.Length;i+=3)
            if(triangles[i]<count&&triangles[i+1]<count&&triangles[i+2]<count)mesh.AddTriangle(triangles[i],triangles[i+1],triangles[i+2]);
        foreach(var edge in edges)if(edge.Value==1&&mesh.currentVertCount<62000){
            int a=(int)(edge.Key>>32),b=(int)(edge.Key&uint.MaxValue);
            if(a<count&&b<count)Line(mesh,Project(vertices[a]),Project(vertices[b]),1.2f,new Color(.72f,.79f,.72f,.8f));
        }
        foreach(var (from,edge,color) in sights)if(mesh.currentVertCount+edge.Length<63000){
            int n=mesh.currentVertCount;var near=color;near.a=.55f;var far=color;far.a=.25f;mesh.AddVert(Project(from),near,Vector2.zero);
            for(int i=0;i<edge.Length;i++){mesh.AddVert(Project(edge[i]),far,Vector2.zero);if(i>0)mesh.AddTriangle(n,n+i,n+i+1);}
        }
        foreach(var route in routes)for(int i=1;i<route.Length;i++)if(mesh.currentVertCount<64000)
            Line(mesh,Project(route[i-1]),Project(route[i]),3,new Color(.3f,1,.12f,1));
        foreach(var point in objectives)Diamond(mesh,Project(point),5,new Color(1,.77f,.25f,1));
        foreach(var point in guards)Diamond(mesh,Project(point),3.5f,new Color(.93f,.42f,.25f,1));
        var centre=Project(playerPosition);float yaw=playerYaw*Mathf.Deg2Rad;
        var forward=new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw));var right=new Vector2(forward.y,-forward.x);
        int start=mesh.currentVertCount;var cyan=new Color(.4f,.95f,1,1);
        mesh.AddVert(centre+forward*9,cyan,Vector2.zero);mesh.AddVert(centre-forward*6-right*6,cyan,Vector2.zero);mesh.AddVert(centre-forward*6+right*6,cyan,Vector2.zero);mesh.AddTriangle(start,start+1,start+2);
    }
    static void Line(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color color)
    {
        if((b-a).sqrMagnitude<.001f)return;
        var side=new Vector2(-(b-a).y,(b-a).x).normalized*width*.5f;int n=mesh.currentVertCount;
        mesh.AddVert(a-side,color,Vector2.zero);mesh.AddVert(a+side,color,Vector2.zero);mesh.AddVert(b+side,color,Vector2.zero);mesh.AddVert(b-side,color,Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
    }
    static void Diamond(VertexHelper mesh,Vector2 p,float r,Color c)
    {
        int n=mesh.currentVertCount;mesh.AddVert(p+Vector2.up*r,c,Vector2.zero);mesh.AddVert(p+Vector2.right*r,c,Vector2.zero);
        mesh.AddVert(p+Vector2.down*r,c,Vector2.zero);mesh.AddVert(p+Vector2.left*r,c,Vector2.zero);
        mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
    }
}
