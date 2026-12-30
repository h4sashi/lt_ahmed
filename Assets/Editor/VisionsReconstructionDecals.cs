using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Painted ground for VISIONS & VAPOUR: standing water, oil, cracks, wheels and boots. Flat cards sharing one picture, as in the levels before it.
public static partial class VisionsReconstruction
{
    enum Mark{Tuft,Grass,Clover,Litter,Pebbles,Twigs,Cracks,Shade,Dust,Mud,Moss,Boots,Leaves,Roots,Ash,Puddle}
    static Texture2D Taken(string from,string name)
    {
        string to=Folder+"/"+Safe(name)+".png";if(!File.Exists(to)){Require(File.Exists(from),"Picture "+from);Require(AssetDatabase.CopyAsset(from,to),"Copied "+from);}return AssetDatabase.LoadAssetAtPath<Texture2D>(to);
    }
    static Material Flat(string name,Texture2D t,Color tint,int offset){var m=Material(name,tint);m.SetTexture("_BaseMap",t);ArcaneReconstruction.SeeThrough(m);m.SetFloat("_QueueOffset",offset);m.renderQueue=(int)RenderQueue.Transparent+offset;return m;}
    static readonly (float x,float z,float a,float b)[] Puddles=new[]{(12f,11f,3.6f,1.5f),(26f,8f,4.4f,1.6f),(40,20,4,1.4f),(56,8.6f,4,1.6f),(74,15,3.2f,1.8f),(80,30,2.4f,3.4f),(84,44,1.8f,3.6f),(22,56,2.4f,1.8f),(48.4f,60,2.6f,1.6f),(72,66,4,1.4f),(90,63,3.4f,1.5f),(110,57,4,1.5f),(122,63,2.8f,1.4f),(128,49,1.6f,3),(130.6f,34,1.8f,2.6f),(140,49,2,3.2f),(112,20,4.4f,1.5f),(120,9,4.8f,1.8f),(140,7,3.6f,1.4f),(158,8,5,1.5f),(152,24,2.4f,1.5f),(170,20,2.6f,1.4f),(166,46,3.6f,1.8f),(176,52,3,1.6f),(163,59,4,1.5f),(178,64,3,1.4f),(190,40,2,3.4f),(196,60,3,1.6f),(192,20,2,3.6f),(158,72,4,1.3f),(184,86,2,3.4f),(110,83,4.4f,1.6f),(139,85,1.4f,3.4f),(62,109,5,1.4f),(14,80,2,4)};
    static void Decals()
    {
        const string arcane="Assets/CampaignRedesign/ArcaneBreeze/";var luck=new System.Random(1313);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var root=Group("Ground decals",dressing);
        bool Free(float x,float z,float r){if(x<r||z<r+.4f||x>205-r||z>112.6f-r)return false;if(Within(x,z,X0-r,Z0-r,X1+r,Z1+r))return false;foreach(var (tx,tz,tr) in new[]{(34f,48f,10f),(62.6f,48f,10f),(42f,88.8f,17f),(80.8f,88.8f,17f)})if(new Vector2(x-tx,z-tz).magnitude<tr+r)return false;return true;}
        // Calm flat shapes: old stains, then water that shines.
        var water=Material("Puddle",new Color(.17f,.225f,.285f));water.SetFloat("_Smoothness",.95f);EditorUtility.SetDirty(water);
        var stains=Enumerable.Range(0,46).Select(_=>(U(6,200),U(4,110),U(2.6f,6.4f),U(1.6f,3.4f))).ToArray();var pale=Enumerable.Range(0,26).Select(_=>(U(6,200),U(4,110),U(2.4f,5.4f),U(1.6f,3f))).ToArray();
        foreach(var (name,m,at,lift) in new (string,Material,(float x,float z,float a,float b)[],float)[]{("Stains",Material("Old oil",new Color(.215f,.23f,.25f)),stains,.030f),("Worn",Material("Worn concrete",new Color(.33f,.355f,.375f)),pale,.034f),("Water",water,Puddles,.046f)})
        {
            if(name!="Water"){m.SetFloat("_Smoothness",.5f);EditorUtility.SetDirty(m);}var v=new List<Vector3>();var t=new List<int>();foreach(var (x,z,a,b) in at){if(!Free(x,z,.6f))continue;const int n=14;float turn=U(-.4f,.4f);var ring=Enumerable.Range(0,n).Select(i=>{float w=i*2*Mathf.PI/n,k=U(.76f,1.12f);float px=Mathf.Cos(w)*a*k,pz=Mathf.Sin(w)*b*k;return new Vector2(x+px*Mathf.Cos(turn)-pz*Mathf.Sin(turn),z+px*Mathf.Sin(turn)+pz*Mathf.Cos(turn));}).Select(q=>{for(int g=0;g<14&&!Free(q.x,q.y,.1f);g++)q=Vector2.Lerp(q,new Vector2(x,z),.2f);return q;}).ToArray();for(int i=0;i<n;i++){int k=v.Count;var p=ring[i];var q=ring[(i+1)%n];v.AddRange(new[]{new Vector3(x,lift,z),new Vector3(q.x,lift,q.y),new Vector3(p.x,lift,p.y)});t.AddRange(new[]{k,k+1,k+2});}}Shape("Patches "+name,root,v,t,m);
        }
        var sheet=Flat("Yard decals",Taken("Assets/CampaignRedesign/SilentWhirlwind/Forest decals.png","Yard decals"),new Color(.62f,.68f,.76f),-50);var chunks=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();
        void Down(float px,float pz,float size,Mark mark,float lift=.055f,Vector3? along=null,bool outside=false)
        {
            if(!outside&&!Free(px,pz,size*.42f))return;string key=Mathf.FloorToInt((px+120)/60)+" "+Mathf.FloorToInt((pz+120)/60);if(!chunks.TryGetValue(key,out var c))chunks[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var f=(along??Quaternion.Euler(0,U(0,360),0)*Vector3.forward).normalized;var x=Vector3.Cross(Vector3.up,f);int k=c.v.Count,m=(int)mark;bool flip=luck.Next(2)==0;
            foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(px,lift,pz)+(x*a+f*b)*size/2);c.uv.Add(new Vector2((m%4+(flip?-a:a)*.49f+.5f)/4,(m/4+b*.49f+.5f)/4));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        for(int i=0;i<150;i++)Down(U(3,203),U(3,110),U(5,9),i%2==0?Mark.Shade:Mark.Dust,.05f);for(int i=0;i<330;i++)Down(U(3,203),U(3,110),U(2.4f,4.6f),Mark.Cracks,.056f);
        // What the wind has gathered along the fence and under the pipes.
        for(int i=0;i<420;i++){bool edge=i%3>0;float x=U(1,205),z=edge?(luck.Next(2)==0?U(.8f,3.4f):U(108.6f,112)):U(1,112);if(edge&&i%5==0)x=luck.Next(2)==0?U(0,2.6f):U(202,205);int k=luck.Next(10);Down(x,z,U(1.2f,2.6f),k<3?Mark.Leaves:k<5?Mark.Moss:k<8?Mark.Pebbles:Mark.Litter,.06f);}
        for(int i=0;i<16;i++)Down(161+U(-6,6),27+U(-5,5),U(3,5),Mark.Ash,.058f);foreach(var (x,z) in new[]{(173f,34f),(153,38),(127.8f,72),(82,60)})for(int i=0;i<3;i++)Down(x+U(-3,3),z+U(-3,3),U(2.4f,4),Mark.Mud,.058f);
        for(int i=0;i<380;i++){float x=U(-60,270),z=U(-30,150);if(x>-3&&x<208&&z>-2&&z<115||Within(x,z,-140,16,0,28)||Within(x,z,205,51,340,63))continue;int k=luck.Next(8);Down(x,z,U(2.6f,5),k<3?Mark.Grass:k<5?Mark.Roots:k<7?Mark.Leaves:Mark.Pebbles,.02f,null,true);}
        foreach(var post in Posts)for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b);for(float d=1;d<n;d+=4.2f){var p=Vector3.Lerp(a,b,d/n);Down(p.x+U(-.5f,.5f),p.z+U(-.5f,.5f),1.8f,Mark.Boots,.062f,b-a);}}
        {var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();void Wheels(params float[] q){var l=Smooth(L(q),3);foreach(int e in new[]{-1,1}){float far=0;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);var c=l[i]+s*e*1.6f+Vector3.up*.066f;foreach(int w in new[]{-1,1}){v.Add(c+s*w*.32f);uv.Add(new Vector2(w<0?0:1,far/1.1f));}if(i>0){int k=v.Count-4;ix.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}}}
        Wheels(-60,20,40,20,90,20.4f,126,20,140,14,156,14,172,22,184,36);Wheels(-60,24,30,24,100,23.4f,130,22,143,26,160,42,176,52,190,56,230,57);Wheels(300,56,206,57,186,54,172,52,170,44,173.5f,34.5f);var g=MeshObject("Tyre marks",root,SaveMesh("VisionsTyres",v,new[]{ix},uv),Flat("Tyre marks",Taken(arcane+"Tyre tread.png","Tyre tread"),new Color(.30f,.33f,.37f,.6f),-46));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        foreach(var (key,c) in chunks.OrderBy(q=>q.Key)){var g=MeshObject("Decals "+key,root,SaveMesh("VisionsDecals "+key,c.v,new[]{c.t},c.uv),sheet);var r=g.GetComponent<Renderer>();g.isStatic=false;r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}
        File.WriteAllText(Evidence+"/decals.txt",chunks.Count+" meshes, "+chunks.Sum(c=>c.Value.t.Count/3)+" triangles");
    }
}
