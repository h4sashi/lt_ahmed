using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Painted detail on the green of VOICEBOX VALE: flat decals on the ground, leaf decals on the bushes.
// Plain meshes sharing one small picture. No decal projector, no colliders, no shadows, nothing that moves cover.
public static partial class VoiceReconstruction
{
    const int CellPixels=256,Fine=3,CellsX=4,CellsY=2;
    enum Leafage{Tuft,Grass,Clover,Flowers,Dry,Shards,BushLight,BushDark}
    static Texture2D DecalPicture()
    {
        // Its own dice: the level's shared ones must keep their order, or every bush after this would move.
        var luck=new System.Random(77);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());Color C(params Color[] c)=>c[luck.Next(c.Length)];
        int size=CellPixels*Fine;var final=new Color[CellPixels*CellsX*CellPixels*CellsY];
        Color high=new Color(.43f,.54f,.24f),mid=new Color(.36f,.49f,.205f),low=new Color(.185f,.295f,.12f),straw=new Color(.56f,.52f,.29f),straw2=new Color(.47f,.47f,.24f),white=new Color(.90f,.88f,.78f),yellow=new Color(.88f,.70f,.26f);
        for(int cell=0;cell<8;cell++)
        {
            var px=new Color[size*size];
            void Poly(Color c,params Vector2[] p)
            {
                int x0=Mathf.Max(0,(int)(p.Min(q=>q.x)*size)),x1=Mathf.Min(size-1,(int)(p.Max(q=>q.x)*size)+1),y0=Mathf.Max(0,(int)(p.Min(q=>q.y)*size)),y1=Mathf.Min(size-1,(int)(p.Max(q=>q.y)*size)+1);
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){var at=new Vector2((x+.5f)/size,(y+.5f)/size);bool plus=false,minus=false;for(int i=0;i<p.Length;i++){var a=p[i];var b=p[(i+1)%p.Length];float s=(b.x-a.x)*(at.y-a.y)-(b.y-a.y)*(at.x-a.x);if(s>0)plus=true;else if(s<0)minus=true;}
                    if(plus&&minus)continue;var o=px[y*size+x];float alpha=c.a+o.a*(1-c.a);var m=(c*c.a+o*o.a*(1-c.a))/alpha;m.a=alpha;px[y*size+x]=m;}
            }
            Vector2 Turn(float a)=>new Vector2(Mathf.Sin(a),Mathf.Cos(a));
            void Blade(Vector2 at,float turn,float length,float width,Color c){var d=Turn(turn);var s=new Vector2(d.y,-d.x);Poly(c,at-s*width/2,at+d*length+s*length*.16f,at+s*width/2);}
            // A leaf in two flat halves, like the low-poly art.
            void Leaf(Vector2 at,float turn,float length,float width,Color c){var d=Turn(turn);var s=new Vector2(d.y,-d.x);var belly=at+d*length*.42f;var tip=at+d*length;Poly(c,at,belly-s*width/2,tip);var dark=c*.82f;dark.a=c.a;Poly(dark,at,tip,belly+s*width/2);}
            Vector2 Spot(float reach){float a=U(0,6.283f),r=reach*Mathf.Sqrt(U(0,1));r*=1-.22f*Mathf.Sin(a*3+cell);return new Vector2(.5f,.5f)+Turn(a)*r;}
            switch((Leafage)cell)
            {
                case Leafage.Tuft:for(int i=0;i<34;i++){float a=i*6.283f/34+U(-.12f,.12f);Blade(new Vector2(.5f,.5f)+Turn(a)*U(0,.07f),a,U(.2f,.41f),U(.045f,.075f),i%3==0?low:C(mid,high,mid));}break;
                case Leafage.Grass:for(int i=0;i<95;i++){var at=Spot(.34f);float a=U(-.5f,.5f);Blade(at,a,U(.07f,.125f),.024f,C(low,mid,high));Blade(at+new Vector2(.016f,0),a+U(.35f,.7f),U(.05f,.095f),.022f,C(mid,high));}break;
                case Leafage.Clover:for(int i=0;i<34;i++){var at=Spot(.37f);float a=U(0,6.283f),l=U(.05f,.08f);var c=C(mid,high,new Color(.29f,.45f,.22f));for(int k=0;k<3;k++)Leaf(at,a+k*2.094f,l,l*.95f,c);}break;
                case Leafage.Flowers:for(int i=0;i<30;i++)Leaf(Spot(.36f),U(0,6.283f),U(.06f,.1f),.04f,C(low,mid,high));for(int i=0;i<15;i++){var at=Spot(.36f);float a=U(0,6.283f),l=U(.026f,.038f);var c=C(white,white,yellow);for(int k=0;k<5;k++)Leaf(at,a+k*1.2566f,l,l*.85f,c);Poly(yellow*.9f+new Color(0,0,0,.1f),at+Turn(0)*.01f,at+Turn(1.57f)*.01f,at+Turn(3.14f)*.01f,at+Turn(4.71f)*.01f);}break;
                case Leafage.Dry:for(int i=0;i<100;i++){var at=Spot(.35f);Blade(at,U(-1.1f,1.1f),U(.06f,.12f),.02f,C(straw,straw2,mid));}break;
                case Leafage.Shards:for(int i=0;i<30;i++){var at=Spot(.3f);float a=U(0,6.283f),r=U(.07f,.15f);var c=i%2==0?mid:low;c.a=.34f;Poly(c,at+Turn(a)*r,at+Turn(a+U(1.7f,2.3f))*r*U(.7f,1),at+Turn(a+U(3.7f,4.6f))*r);}break;
                default:bool light=cell==(int)Leafage.BushLight;var leaves=light?new[]{new Color(.44f,.52f,.27f),new Color(.38f,.47f,.23f),new Color(.50f,.57f,.31f)}:new[]{new Color(.24f,.33f,.16f),new Color(.29f,.38f,.19f),new Color(.34f,.43f,.21f)};
                    foreach(var (ring,count) in new[]{(.27f,17),(.15f,12),(.02f,8)})for(int i=0;i<count;i++){float a=i*6.283f/count+U(-.2f,.2f);Leaf(new Vector2(.5f,.5f)+Turn(a)*(ring+U(-.03f,.03f)),a+U(-.35f,.35f),U(.13f,.19f),U(.075f,.105f),C(leaves));}break;
            }
            // Average the fine pixels. Empty ones take the cell's mean colour, so small mip levels get no dark rim.
            Color sum=default;float weight=0;foreach(var c in px){sum+=c*c.a;weight+=c.a;}var mean=sum/weight;int cx=cell%CellsX*CellPixels,cy=cell/CellsX*CellPixels;
            for(int y=0;y<CellPixels;y++)for(int x=0;x<CellPixels;x++){Color s=default;float w=0;for(int j=0;j<Fine;j++)for(int i=0;i<Fine;i++){var c=px[(y*Fine+j)*size+x*Fine+i];s+=c*c.a;w+=c.a;}var o=w>0?s/w:mean;o.a=w/(Fine*Fine);final[(cy+y)*CellPixels*CellsX+cx+x]=o;}
        }
        string path=Folder+"/Greenery decals.png";var t=new Texture2D(CellPixels*CellsX,CellPixels*CellsY,TextureFormat.RGBA32,false);t.SetPixels(final);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.alphaIsTransparency=false;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=true;importer.mipMapsPreserveCoverage=false;importer.anisoLevel=4;importer.maxTextureSize=1024;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material DecalMaterial()
    {
        var m=Material("Greenery decals",Color.white);m.SetTexture("_BaseMap",DecalPicture());m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_SrcBlendAlpha",1);m.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);/* otherwise faint patches still add a full reflection and look like haze */m.SetFloat("_BlendModePreserveSpecular",0);m.DisableKeyword("_ALPHAPREMULTIPLY_ON");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetOverrideTag("RenderType","Transparent");
        // First of the see-through things, so before the health bar and the markers at 3000. The Lit
        // shader works its queue out again on load as 3000 plus this offset; a queue set alone is lost.
        m.SetFloat("_QueueOffset",-50);m.renderQueue=(int)RenderQueue.Transparent-50;m.SetShaderPassEnabled("DepthOnly",false);m.SetShaderPassEnabled("DepthNormals",false);m.SetShaderPassEnabled("ShadowCaster",false);EditorUtility.SetDirty(m);return m;
    }
    static void Decals()
    {
        var luck=new System.Random(4107);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());
        var material=DecalMaterial();var root=Group("Greenery decals",Named("Ground picture"));var chunks=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();
        void Card(string kind,Vector3 at,Vector3 normal,Vector3 along,float size,Leafage cell)
        {
            string key=kind+" "+Mathf.FloorToInt((at.x+16)/46)+" "+Mathf.FloorToInt(at.z/43);if(!chunks.TryGetValue(key,out var c))chunks[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());
            var t=Vector3.ProjectOnPlane(along,normal).normalized;var b=Vector3.Cross(t,normal);int k=c.v.Count;float h=size/2;int cx=(int)cell%CellsX,cy=(int)cell/CellsX;bool flip=luck.Next(2)==0;
            foreach(var (x,y) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(at+(t*x+b*y)*h);float u=(flip?-x:x)*.49f+.5f,v=y*.49f+.5f;c.uv.Add(new Vector2((cx+u)/CellsX,(cy+v)/CellsY));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        Vector3 Any(){float a=U(0,360);return Quaternion.Euler(0,a,0)*Vector3.right;}bool Wet(float x,float z,float size)=>Mathf.Abs(x-Mid(z))<Half+.4f+size*.5f;
        // The bare earth lies 3 mm above these, so it covers whatever reaches under a path and keeps its own edge.
        const float lift=.021f;
        for(int i=0;i<430;i++){float x=U(-14,166),z=U(1,86),s=U(4.2f,7.6f);if(!Wet(x,z,s))Card("Ground",new Vector3(x,lift,z),Vector3.up,Any(),s,Leafage.Shards);}
        for(int i=0;i<620;i++){float x=U(-14,166),z=U(1,86),s=U(2.6f,4.8f);if(!Wet(x,z,s))Card("Ground",new Vector3(x,lift,z),Vector3.up,Any(),s,i%9==0?Leafage.Dry:Leafage.Grass);}
        for(int i=0;i<620;i++){float x=U(-14,166),z=U(1,86);int k=luck.Next(10);var cell=k<5?Leafage.Tuft:k<8?Leafage.Clover:Leafage.Flowers;float s=cell==Leafage.Tuft?U(1,1.9f):U(1.7f,2.9f);if(!Wet(x,z,s))Card("Ground",new Vector3(x,lift,z),Vector3.up,Any(),s,cell);}
        // Beyond the rocks, seen only in the wide shots: fewer and larger.
        for(int i=0;i<420;i++){float x=U(-70,230),z=U(-50,120),s=U(7,13);if(x>-16&&x<168&&z>0&&z<87||Wet(x,z,s))continue;Card("Far",new Vector3(x,lift,z),Vector3.up,Any(),s,i%3==0?Leafage.Shards:Leafage.Grass);}
        // Grass growing over the hard edges of the earth.
        var earth=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/VoiceDirt.asset");var ev=earth.vertices;var et=earth.triangles;var near=new List<int>();for(int i=0;i<et.Length;i+=3){float x=ev[et[i]].x,z=ev[et[i]].z;if(x>-40&&x<190&&z>-20&&z<130)near.Add(i);}
        bool Earth(float x,float z){foreach(int i in near){Vector3 a=ev[et[i]],b=ev[et[i+1]],c=ev[et[i+2]];float s1=(b.x-a.x)*(z-a.z)-(b.z-a.z)*(x-a.x),s2=(c.x-b.x)*(z-b.z)-(c.z-b.z)*(x-b.x),s3=(a.x-c.x)*(z-c.z)-(a.z-c.z)*(x-c.x);if(s1>=0&&s2>=0&&s3>=0||s1<=0&&s2<=0&&s3<=0)return true;}return false;}
        int edge=0;for(int i=0;i<60000&&edge<420;i++){float x=U(-14,166),z=U(1,112),a=U(0,6.283f);if(Earth(x,z)||!Earth(x+Mathf.Sin(a)*.55f,z+Mathf.Cos(a)*.55f))continue;float s=U(.9f,1.7f);if(Wet(x,z,s))continue;Card("Edge",new Vector3(x,.031f,z),Vector3.up,Any(),s,luck.Next(3)==0?Leafage.Grass:Leafage.Tuft);edge++;}
        // Leaves on the bushes, laid on the real surface of each model.
        int bushes=0;foreach(var f in world.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh!=null&&System.Text.RegularExpressions.Regex.IsMatch(f.sharedMesh.name,"^SM_Env_Bush_0")&&f.GetComponent<Renderer>().enabled).ToArray())
        {
            var b=f.GetComponent<Renderer>().bounds;if(b.center.x<-16||b.center.x>168||b.center.z<0||b.center.z>112)continue;bushes++;var v=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();var t=f.sharedMesh.triangles;
            var faces=new List<(Vector3 at,Vector3 n,float area)>();for(int i=0;i<t.Length;i+=3){Vector3 p=v[t[i]],q=v[t[i+1]],r=v[t[i+2]];var n=Vector3.Cross(q-p,r-p);if(n.sqrMagnitude<1e-6f)continue;faces.Add(((p+q+r)/3,n.normalized,n.magnitude/2));}
            // Outward faces of the crown only.
            faces=faces.Where(x=>x.n.y>-.15f&&x.at.y>b.min.y+.3f&&Vector3.Dot(x.n,x.at-b.center)>0).ToList();if(faces.Count==0)continue;float total=faces.Sum(x=>x.area),width=Mathf.Max(b.size.x,b.size.z);var used=new List<Vector3>();
            for(int tries=0;tries<260&&used.Count<30;tries++){float pick=U(0,total);var face=faces[0];foreach(var x in faces){face=x;pick-=x.area;if(pick<=0)break;}if(used.Any(p=>Vector3.Distance(p,face.at)<width*.17f))continue;used.Add(face.at);var tangent=Quaternion.AngleAxis(U(0,360),face.n)*Vector3.Cross(face.n,Mathf.Abs(face.n.y)>.9f?Vector3.right:Vector3.up).normalized;Card("Leaves",face.at+face.n*.05f,face.n,tangent,width*U(.34f,.46f),luck.Next(5)<3?Leafage.BushLight:Leafage.BushDark);}
        }
        foreach(var old in Directory.GetFiles(Folder,"VoiceDecals *.asset"))if(!chunks.ContainsKey(Path.GetFileNameWithoutExtension(old).Substring(12)))AssetDatabase.DeleteAsset(old);
        foreach(var (key,c) in chunks.OrderBy(x=>x.Key)){var g=MeshObject("Decals "+key,root,SaveMesh("VoiceDecals "+key,c.v,new[]{c.t},c.uv),material);g.isStatic=false;var r=g.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}
        File.WriteAllText("Library/VoiceRecovery/decals.txt",chunks.Count+" meshes, "+chunks.Sum(c=>c.Value.t.Count/3)+" triangles, "+bushes+" bushes, "+edge+" edge tufts");
    }
}
