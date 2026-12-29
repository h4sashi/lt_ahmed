using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Painted ground for ALVEOLI ABYSS: wet gravel, puddles, wheels and boots. Flat cards sharing one picture, as in the levels before it.
public static partial class AlveoliReconstruction
{
    enum Mark{Tuft,Grass,Clover,Litter,Pebbles,Twigs,Cracks,Shade,Dust,Mud,Moss,Boots,Leaves,Roots,Ash,Puddle}
    static Texture2D Taken(string from,string name,bool tile)
    {
        string to=Folder+"/"+name+".png";if(!File.Exists(to)){Require(File.Exists(from),"Picture "+from);Require(AssetDatabase.CopyAsset(from,to),"Copied "+from);}return AssetDatabase.LoadAssetAtPath<Texture2D>(to);
    }
    static Material Flat(string name,Texture2D t,Color tint,int offset){var m=Material(name,tint);m.SetTexture("_BaseMap",t);ArcaneReconstruction.SeeThrough(m);m.SetFloat("_QueueOffset",offset);m.renderQueue=(int)RenderQueue.Transparent+offset;return m;}
    // Calm, flat shapes as in the pictures: water, pale and dark earth, moss, the path and the road, and warm light under every lamp.
    delegate bool Fits(float x,float z,float r,out float y);
    static readonly (float x,float z,float a,float b)[] Puddles=new[]{(27f,28.4f,4.2f,1.7f),(83f,86f,5,1.4f),(63,62,3.8f,1.6f),(52,56.4f,3,1.4f),(100,64.4f,3,1.5f),(68,41,4.2f,1.8f),(107,33,3.4f,1.7f),(72,6,5.4f,1.6f),(108,3.6f,4.6f,1.4f),(141,26,3.4f,2),(140,71.4f,3,1.8f),(44,18.6f,2.4f,1.2f),(122,68,2.4f,1.4f),(36,76,2.4f,1.4f),(60,36,3.2f,1.5f),(92,30,3.6f,1.6f),(112,46,3,1.5f),(78,58,3.4f,1.4f),(47,66,2.6f,1.4f),(120,58,2.6f,1.5f),(36,24,3,1.4f),(92,9,3.6f,1.3f),(132,14,3,1.5f),(24,62,3,1.5f),(60,82,3.4f,1.4f),(116,82,3.2f,1.4f)};
    static void Patches(Transform root,System.Random luck,Fits fits)
    {
        float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var water=Material("Puddle",new Color(.27f,.36f,.43f));water.SetFloat("_Smoothness",.82f);var kinds=new (string name,Material m,(float x,float z,float a,float b)[] at,float lift)[]{
            ("Dark stone",Material("Stone patch",new Color(.375f,.38f,.375f)),new[]{(68f,63f,9f,3.2f),(103f,52f,7,3),(60,48,8,4.4f),(112,31,6.4f,3),(84,24,7,2.4f),(50,28,5,3),(118,64,5,2.4f)},.028f),
            ("Pale gravel",Material("Pale patch",new Color(.61f,.555f,.445f)),new[]{(32f,24f,6f,2.6f),(26f,40f,5,2.6f),(146,28,5,3),(20,70,4,3),(54,88,6,2),(114,87,7,2.4f),(142,66,4,3.4f),(96,4,6,1.6f),(12,20,4,2.4f)},.028f),
            ("Dark gravel",Material("Dark patch",new Color(.455f,.41f,.335f)),new[]{(28f,34f,6.6f,2.4f),(106f,81f,6,2),(66,86,6,2.4f),(140,14,5,3),(118,10,5,2),(36,10,5,2.6f),(150,48,3,4)},.034f),
            ("Moss",Material("Moss patch",new Color(.29f,.38f,.24f)),new[]{(30f,3f,5f,2f),(144f,79f,6,2.4f),(148,60,4,2),(147,22,4.4f,2.4f),(18,80,4,2.6f),(122,1.6f,4,1.4f),(44,68,2.6f,1.8f)},.04f),
            ("Water",water,Puddles,.052f)};
        foreach(var (name,m,at,lift) in kinds){var v=new List<Vector3>();var t=new List<int>();foreach(var (x,z,a,b) in at){float y=H(x,z);const int n=11;float turn=U(-.3f,.3f);var ring=Enumerable.Range(0,n).Select(i=>{float w=i*2*Mathf.PI/n,k=U(.78f,1.12f);float px=Mathf.Cos(w)*a*k,pz=Mathf.Sin(w)*b*k;return new Vector2(x+px*Mathf.Cos(turn)-pz*Mathf.Sin(turn),z+px*Mathf.Sin(turn)+pz*Mathf.Cos(turn));}).Select(q=>{for(int g=0;g<12&&(!fits(q.x,q.y,.5f,out float qy)||Mathf.Abs(qy-y)>.01f);g++)q=Vector2.Lerp(q,new Vector2(x,z),.2f);return q;}).ToArray();for(int i=0;i<n;i++){int k=v.Count;var p=ring[i];var q=ring[(i+1)%n];v.AddRange(new[]{new Vector3(x,y+lift,z),new Vector3(q.x,y+lift,q.y),new Vector3(p.x,y+lift,p.y)});t.AddRange(new[]{k,k+1,k+2});}}Shape("Patches "+name,root,v,t,m);}
        // The path through the forest and the road at the gate.
        void Strip(string name,Vector3[] line,float half,Material m,float lift){var l=Smooth(line,3);var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<l.Count;i++){var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);v.Add(l[i]-s*(half+U(-.35f,.35f))+Vector3.up*lift);v.Add(l[i]+s*(half+U(-.35f,.35f))+Vector3.up*lift);if(i>0){int k=v.Count-4;t.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}Shape(name,root,v,t,m);}
        var worn=Material("Worn path",new Color(.37f,.42f,.32f));Strip("Forest path",L(-90,30,-60,24,-33,13.4f,-10,3,12.8f,-7.5f,30.4f,-11.4f,42,-10.6f,47,-6,47,-2.2f),2.3f,worn,.03f);Strip("Gate road",L(-120,40,-70,46,-40,48,-10,48,3,48),4.2f,Material("Mud road",new Color(.40f,.38f,.31f)),.03f);
        // Light pools: one soft warm picture. Real lights would cost a phone far more.
        const int side=128;string path=Folder+"/Light pool.png";if(!File.Exists(path)){var pic=new Texture2D(side,side,TextureFormat.RGBA32,false);for(int py=0;py<side;py++)for(int px=0;px<side;px++){float r=new Vector2((px+.5f)/side-.5f,(py+.5f)/side-.5f).magnitude*2;pic.SetPixel(px,py,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-r),1.7f)));}pic.Apply();File.WriteAllBytes(path,pic.EncodeToPNG());UnityEngine.Object.DestroyImmediate(pic);AssetDatabase.ImportAsset(path);var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.wrapMode=TextureWrapMode.Clamp;imp.mipmapEnabled=true;imp.SaveAndReimport();}
        var glow=Material("Light pool",new Color(1,.80f,.48f,.40f),true);glow.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));ArcaneReconstruction.SeeThrough(glow);glow.SetFloat("_DstBlend",(float)BlendMode.One);glow.SetFloat("_QueueOffset",-40);glow.renderQueue=(int)RenderQueue.Transparent-40;EditorUtility.SetDirty(glow);
        var lv=new List<Vector3>();var luv=new List<Vector2>();var lt=new List<int>();void Quad4(Vector3 c,Vector3 x,Vector3 y){int k=lv.Count;foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){lv.Add(c+x*a+y*b);luv.Add(new Vector2(a*.5f+.5f,b*.5f+.5f));}lt.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
        // A pool never hangs over an edge: it shrinks until it lies on one level.
        void Pool(float x,float z,float rx,float rz){float y=H(x,z);for(int g=0;g<14;g++){bool flat=true;for(int i=0;i<16;i++){float w=i*Mathf.PI/8;if(Mathf.Abs(H(x+Mathf.Cos(w)*rx*.8f,z+Mathf.Sin(w)*rz*.8f)-y)>.01f)flat=false;}if(flat)break;rx*=.88f;rz*=.88f;}Quad4(new Vector3(x,y+.085f,z),Vector3.right*rx,Vector3.forward*rz);}
        foreach(var (x,z) in Posts1)Pool(x,z-.4f,7,7);for(int i=0;i<6;i++)Pool(DoorX[i],66.6f,4.8f,3.8f);foreach(int i in new[]{0,2,4})Pool(UpperX[i],89.6f,4.8f,3.8f);foreach(var (x,z) in new[]{(24f,70.4f),(139.8f,37f),(134.7f,75.4f)})Pool(x,z,4.6f,3);
        // The doors themselves catch the light too.
        for(int i=0;i<6;i++)Quad4(new Vector3(DoorX[i],FloorY+3.2f,70.12f),Vector3.right*3.2f,Vector3.up*3);foreach(int i in new[]{0,4})Quad4(new Vector3(UpperX[i],LedgeY+3.2f,93.12f),Vector3.right*3.2f,Vector3.up*3);
        var lit=MeshObject("Light pools",root,SaveMesh("AlveoliLightPools",lv,new[]{lt},luv),glow);lit.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
    }
    static void Decals()
    {
        const string arcane="Assets/CampaignRedesign/ArcaneBreeze/";var luck=new System.Random(1111);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var sheet=Flat("Pit decals",Taken("Assets/CampaignRedesign/SilentWhirlwind/Forest decals.png","Forest decals",false),new Color(.92f,.96f,1),-50);var root=Group("Ground decals",dressing);var chunks=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();
        // A card lies wholly on one level or it is not laid at all, and never where the ground comes away for the camera.
        bool Level(float x,float z,float r,out float y){y=H(x,z);if(Within(x,z,81,69.4f,95,82)&&y<-8||Within(x,z,126,31,143,40)&&y<-8)return false;foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1),(0,-1),(0,1),(1,0),(-1,0)})if(Mathf.Abs(H(x+a*r,z+b*r)-y)>.01f)return false;if(y>-1){if(Outer(x,z)<r+(z<20?4.6f:0))return false;}else if(y>-8){if(Inner(x,z)<r+(z<30?4.6f:0))return false;}else if(new Vector2(x-Shaft.x,z-Shaft.z).magnitude<9.4f+r)return false;return true;}
        void Down(float px,float pz,float size,Mark mark,float lift=.03f,Vector3? along=null)
        {
            if(!Level(px,pz,size*.42f,out float y))return;string key=Mathf.FloorToInt((px+60)/60)+" "+Mathf.FloorToInt((pz+60)/60)+" "+Mathf.RoundToInt(-y);if(!chunks.TryGetValue(key,out var c))chunks[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var f=(along??Quaternion.Euler(0,U(0,360),0)*Vector3.forward).normalized;var x=Vector3.Cross(Vector3.up,f);int k=c.v.Count,m=(int)mark;bool flip=luck.Next(2)==0;
            foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(px,y+lift,pz)+(x*a+f*b)*size/2);c.uv.Add(new Vector2((m%4+(flip?-a:a)*.49f+.5f)/4,(m/4+b*.49f+.5f)/4));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        bool OnLedge(float x,float z)=>Outer(x,z)<0&&Inner(x,z)>0;
        Patches(root,luck,Level);
        // A little of what lies about, thickest along the walls.
        for(int i=0;i<90;i++){float x=U(5,155),z=U(-1,93);Down(x,z,U(5,9),i%2==0?Mark.Shade:Mark.Dust,.062f);}
        for(int i=0;i<620;i++){float x=U(5,155),z=U(-1,93);bool ledge=OnLedge(x,z);bool rock=ledge?Outer(x,z)>-3.4f||Inner(x,z)<1.6f:Inner(x,z)>-3.4f;int k=luck.Next(12);if(!rock&&i%2==0)continue;var m=rock?(k<5?Mark.Pebbles:k<8?Mark.Moss:k<10?Mark.Tuft:Mark.Litter):ledge?(k<7?Mark.Pebbles:k<10?Mark.Cracks:Mark.Tuft):(k<7?Mark.Pebbles:Mark.Cracks);Down(x,z,m==Mark.Tuft?U(1.1f,1.7f):U(1.8f,3.2f),m,.07f);}
        // The forest: roots, leaves and moss, and the trodden path of the way in.
        for(int i=0;i<420;i++){float x=U(-60,180),z=U(-34,130);int k=luck.Next(8);Down(x,z,U(2.4f,4.8f),k<3?Mark.Moss:k<4?Mark.Leaves:k<5?Mark.Roots:k<7?Mark.Grass:Mark.Clover,.05f);}
        var way=L(-33,13.4f,12.8f,-7.5f,30.4f,-11.4f,42.6f,-10.4f,47,-6);for(int i=1;i<way.Length;i++){var a=way[i-1];var b=way[i];float n=Vector3.Distance(a,b);for(float d=0;d<n;d+=2.2f){var p=Vector3.Lerp(a,b,d/n);Down(p.x+U(-.6f,.6f),p.z+U(-.6f,.6f),1.9f,luck.Next(3)>0?Mark.Boots:Mark.Pebbles,.07f,b-a);}}
        // Boots where the patrols walk, oil by the machines, mud at the foot of every way down.
        foreach(var post in Posts)for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b);for(float d=1;d<n;d+=4.6f){var p=Vector3.Lerp(a,b,d/n);Down(p.x+U(-.5f,.5f),p.z+U(-.5f,.5f),1.8f,Mark.Boots,.07f,b-a);}}
        foreach(var (x,z) in new[]{(16.6f,55f),(12.6f,65f),(30f,48f),(63f,36f),(112f,53f),(47f,13f),(76f,46f),(88f,67f)})for(int i=0;i<3;i++)Down(x+U(-2.4f,2.4f),z+U(-2.4f,2.4f),U(2.4f,4),i%3==0?Mark.Mud:Mark.Pebbles,.066f);
        // Wheels: in at the gate, along the west side and down to the crane.
        {var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();void Wheels(params Vector3[] line){var l=Smooth(line,3);foreach(int e in new[]{-1,1}){float far=0;bool joined=false;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);var c=l[i]+s*e*1.5f;c.y=H(c.x,c.z)+.075f;foreach(int q in new[]{-1,1}){v.Add(c+s*q*.3f);uv.Add(new Vector2(q<0?0:1,far/1.1f));}if(joined&&Mathf.Abs(v[v.Count-1].y-v[v.Count-3].y)<.01f){int k=v.Count-4;ix.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}joined=true;}}}
        Vector3[] Fine(params float[] q){var p=L(q);var o=new List<Vector3>();for(int i=1;i<p.Length;i++)for(int k=0;k<8;k++)o.Add(Vector3.Lerp(p[i-1],p[i],k/8f));o.Add(p[p.Length-1]);return o.ToArray();}
        Wheels(Fine(-60,47.6f,2,47.8f));Wheels(Fine(-60,48.8f,2,48.4f));Wheels(Fine(28,48,33,46,34,40,33.6f,36.4f));Wheels(Fine(28,48.4f,31,54,31,64,27,69));Wheels(Fine(61,36,70,33,74,26.6f,86,25,98,28,101,36));Wheels(Fine(61,36.6f,68,42,72,50,77,61,88,66));
        var g=MeshObject("Tyre marks",root,SaveMesh("AlveoliTyres",v,new[]{ix},uv),Flat("Tyre marks",Taken(arcane+"Tyre tread.png","Tyre tread",true),new Color(.60f,.64f,.64f,.55f),-46));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        foreach(var (key,c) in chunks.OrderBy(q=>q.Key)){var g=MeshObject("Decals "+key,root,SaveMesh("AlveoliDecals "+key,c.v,new[]{c.t},c.uv),sheet);var r=g.GetComponent<Renderer>();g.isStatic=false;r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}
        foreach(var old in Directory.GetFiles(Folder,"AlveoliDecals *.asset"))if(!chunks.ContainsKey(Path.GetFileNameWithoutExtension(old).Substring(14)))AssetDatabase.DeleteAsset(old);
        File.WriteAllText(Evidence+"/decals.txt",chunks.Count+" meshes, "+chunks.Sum(c=>c.Value.t.Count/3)+" triangles");
        // Quiet textures on the big surfaces: the colours stay as they are.
        var soil=Taken(arcane+"Dry soil texture.png","Soil texture",true);var grit=Taken(arcane+"Grit texture.png","Grit texture",true);
        foreach(var f in dressing.Find("Ground picture").GetComponentsInChildren<MeshFilter>()){var m=f.sharedMesh;if(m==null||!AssetDatabase.GetAssetPath(m).StartsWith(Folder))continue;bool side=f.name.Contains("ock")||f.name=="Shaft";m.uv=m.vertices.Select(p=>side?new Vector2(p.x+p.z,p.y*1.2f)/9:new Vector2(p.x,p.z)/9).ToArray();EditorUtility.SetDirty(m);}
        foreach(var (t,tile,names) in new[]{(soil,1f,new[]{"Forest floor","Pit floor","Rock light","Rock dark"}),(grit,1.3f,new[]{"Ledge gravel"})})foreach(var n in names){var m=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/"+n+".mat");Require(m!=null,"Material "+n);m.SetTexture("_BaseMap",t);m.SetTextureScale("_BaseMap",Vector2.one*tile);EditorUtility.SetDirty(m);}
    }
}
