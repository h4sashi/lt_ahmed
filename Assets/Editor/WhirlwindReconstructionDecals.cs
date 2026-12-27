using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Painted ground detail and surface textures for SILENT WHIRLWIND. Flat cards sharing one picture: no projectors, no colliders, no shadows.
public static partial class WhirlwindReconstruction
{
    const int Cell=256,Fine=2,Across=4;
    enum Mark{Tuft,Grass,Clover,Litter,Pebbles,Twigs,Cracks,Shade,Dust,Mud,Moss,Boots,Leaves,Roots,Ash,Puddle}
    // A small painter: flat shapes on a fine grid, averaged down.
    sealed class Easel
    {
        public readonly int w,h;public readonly Color[] px;public Easel(int w,int h){this.w=w;this.h=h;px=new Color[w*h];}
        public void Poly(Color c,params Vector2[] p)
        {
            int x0=Mathf.Max(0,(int)(p.Min(q=>q.x)*w)),x1=Mathf.Min(w-1,(int)(p.Max(q=>q.x)*w)+1),y0=Mathf.Max(0,(int)(p.Min(q=>q.y)*h)),y1=Mathf.Min(h-1,(int)(p.Max(q=>q.y)*h)+1);
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){float ax=(x+.5f)/w,ay=(y+.5f)/h;bool plus=false,minus=false;for(int i=0;i<p.Length;i++){var a=p[i];var b=p[(i+1)%p.Length];float s=(b.x-a.x)*(ay-a.y)-(b.y-a.y)*(ax-a.x);if(s>0)plus=true;else if(s<0)minus=true;}if(plus&&minus)continue;var o=px[y*w+x];float alpha=c.a+o.a*(1-c.a);var m=(c*c.a+o*o.a*(1-c.a))/Mathf.Max(.0001f,alpha);m.a=alpha;px[y*w+x]=m;}
        }
        // Empty pixels take the mean colour, so the small mip levels get no dark rim.
        public Color[] Down(){int a=w/Fine,b=h/Fine;var r=new Color[a*b];Color sum=default;float n=0;foreach(var c in px){sum+=c*c.a;n+=c.a;}var mean=sum/Mathf.Max(.001f,n);for(int y=0;y<b;y++)for(int x=0;x<a;x++){Color s=default;float k=0;for(int j=0;j<Fine;j++)for(int i=0;i<Fine;i++){var c=px[(y*Fine+j)*w+x*Fine+i];s+=c*c.a;k+=c.a;}var o=k>0?s/k:mean;o.a=k/(Fine*Fine);r[y*a+x]=o;}return r;}
    }
    static Texture2D Picture(string name,int w,int h,Color[] px,bool tile,int aniso=4)
    {
        string path=Folder+"/"+name+".png";var t=new Texture2D(w,h,TextureFormat.RGBA32,false);t.SetPixels(px);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var i=(TextureImporter)AssetImporter.GetAtPath(path);i.alphaIsTransparency=false;i.wrapMode=tile?TextureWrapMode.Repeat:TextureWrapMode.Clamp;i.mipmapEnabled=true;i.anisoLevel=aniso;i.maxTextureSize=1024;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Vector2 Dir(float a)=>new Vector2(Mathf.Sin(a),Mathf.Cos(a));
    static Texture2D DecalSheet()
    {
        var luck=new System.Random(1209);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());Color C(params Color[] c)=>c[luck.Next(c.Length)];var mid2=new Vector2(.5f,.5f);
        Color g1=new Color(.30f,.50f,.24f),g2=new Color(.23f,.42f,.22f),g3=new Color(.14f,.29f,.17f),g4=new Color(.42f,.58f,.28f),d1=new Color(.72f,.55f,.32f),d2=new Color(.56f,.38f,.24f),d3=new Color(.40f,.26f,.19f),dark=new Color(.13f,.09f,.09f),pale=new Color(.62f,.60f,.58f);
        var final=new Color[Cell*Across*Cell*Across];
        for(int cell=0;cell<16;cell++)
        {
            var e=new Easel(Cell*Fine,Cell*Fine);
            Vector2 Spot(float reach){float a=U(0,6.283f),r=reach*Mathf.Sqrt(U(0,1))*(1-.2f*Mathf.Sin(a*3+cell));return mid2+Dir(a)*r;}
            void Blade(Vector2 at,float a,float l,float wide,Color c){var d=Dir(a);var s=new Vector2(d.y,-d.x);e.Poly(c,at-s*wide/2,at+d*l+s*l*.16f,at+s*wide/2);}
            void Leaf(Vector2 at,float a,float l,float wide,Color c){var d=Dir(a);var s=new Vector2(d.y,-d.x);var belly=at+d*l*.42f;var tip=at+d*l;e.Poly(c,at,belly-s*wide/2,tip);var k=c*.78f;k.a=c.a;e.Poly(k,at,tip,belly+s*wide/2);}
            void Stroke(Vector2 a,Vector2 b,float wa,float wb,Color c){var d=(b-a).normalized;var s=new Vector2(d.y,-d.x);e.Poly(c,a-s*wa/2,b-s*wb/2,b+s*wb/2,a+s*wa/2);}
            void Blot(Vector2 at,float r,Color c,int n=9,float rough=.25f){var p=Enumerable.Range(0,n).Select(i=>at+Dir(i*6.283f/n)*r*U(1-rough,1+rough*.5f)).ToArray();for(int i=0;i<n;i++)e.Poly(c,at,p[i],p[(i+1)%n]);}
            void Shards(Color a,Color b,int n,float reach,float big){for(int i=0;i<n;i++){var at=Spot(reach);float t=U(0,6.283f),r=U(big*.45f,big);e.Poly(i%2==0?a:b,at+Dir(t)*r,at+Dir(t+U(1.7f,2.3f))*r*U(.7f,1),at+Dir(t+U(3.7f,4.6f))*r);}}
            void Branch(Vector2 at,float a,float l,float wide,Color c,int depth){for(int i=0;i<4;i++){var to=at+Dir(a)*l/4;Stroke(at,to,wide,wide*.8f,c);at=to;wide*=.8f;a+=U(-.45f,.45f);if(depth>0&&i>0)Branch(at,a+(luck.Next(2)==0?1:-1)*U(.5f,1),l*.5f,wide*.75f,c,depth-1);}}
            switch((Mark)cell)
            {
                case Mark.Tuft:for(int i=0;i<36;i++){float a=i*6.283f/36+U(-.12f,.12f);Blade(mid2+Dir(a)*U(0,.07f),a,U(.2f,.42f),U(.045f,.075f),i%3==0?g3:C(g1,g2,g4));}break;
                case Mark.Grass:for(int i=0;i<110;i++){var at=Spot(.36f);float a=U(-.6f,.6f);Blade(at,a,U(.07f,.13f),.026f,C(g1,g2,g3));Blade(at+new Vector2(.016f,0),a+U(.35f,.7f),U(.05f,.1f),.022f,C(g1,g4));}break;
                case Mark.Clover:for(int i=0;i<38;i++){var at=Spot(.38f);float a=U(0,6.283f),l=U(.05f,.085f);var c=C(g1,g2,g4);for(int k=0;k<3;k++)Leaf(at,a+k*2.094f,l,l*.95f,c);}break;
                case Mark.Litter:for(int i=0;i<75;i++)Leaf(Spot(.4f),U(0,6.283f),U(.06f,.12f),U(.035f,.06f),C(d1,d1,d2,d2,d3,g2));break;
                case Mark.Pebbles:for(int i=0;i<34;i++){var at=Spot(.38f);float r=U(.012f,.04f);Blot(at-new Vector2(-.006f,.01f),r*1.1f,new Color(.07f,.06f,.08f,.55f),7,.1f);Blot(at,r,C(pale,pale*.8f+new Color(0,0,0,.2f),new Color(.46f,.42f,.42f)),6,.2f);e.Poly(new Color(.78f,.77f,.76f),at+Dir(5.4f)*r*.8f,at+Dir(.3f)*r*.75f,at);}break;
                case Mark.Twigs:for(int i=0;i<9;i++)Branch(Spot(.3f),U(0,6.283f),U(.16f,.32f),.017f,C(d3,d2,new Color(.27f,.19f,.16f)),1);for(int i=0;i<10;i++)Leaf(Spot(.36f),U(0,6.283f),.07f,.035f,C(d1,d2));break;
                case Mark.Cracks:for(int i=0;i<7;i++)Branch(mid2+Dir(i*.9f)*U(0,.05f),i*.9f+U(-.2f,.2f),U(.3f,.44f),.016f,new Color(dark.r,dark.g,dark.b,.8f),2);break;
                case Mark.Shade:Shards(new Color(.05f,.05f,.09f,.22f),new Color(.09f,.12f,.11f,.22f),34,.3f,.17f);break;
                case Mark.Dust:Shards(new Color(.72f,.55f,.46f,.2f),new Color(.62f,.47f,.40f,.2f),34,.3f,.17f);break;
                case Mark.Mud:for(int i=0;i<4;i++)Blot(Spot(.14f),U(.13f,.24f),new Color(.17f,.095f,.08f,.62f),12,.3f);for(int i=0;i<26;i++)Blot(Spot(.44f),U(.006f,.026f),new Color(.17f,.095f,.08f,.75f),6);Blot(Spot(.08f),.09f,new Color(.26f,.16f,.14f,.7f),8);break;
                case Mark.Moss:Shards(new Color(.20f,.40f,.22f,.5f),new Color(.14f,.31f,.20f,.5f),40,.3f,.13f);for(int i=0;i<60;i++)Blot(Spot(.36f),U(.008f,.02f),C(g4,g1),5);break;
                case Mark.Boots:for(int i=0;i<4;i++){float s=i%2==0?-1:1;var at=new Vector2(.5f+s*.11f,.14f+i*.235f);var ink=new Color(.15f,.09f,.08f,.62f);for(int k=0;k<5;k++)Stroke(at+new Vector2(-.05f,.028f+k*.026f),at+new Vector2(.05f,.034f+k*.026f),.017f,.017f,ink);Stroke(at+new Vector2(0,-.055f),at+new Vector2(0,-.005f),.07f,.08f,ink);}break;
                case Mark.Leaves:foreach(var (ring,n) in new[]{(.27f,17),(.15f,12),(.02f,8)})for(int i=0;i<n;i++){float a=i*6.283f/n+U(-.2f,.2f);Leaf(mid2+Dir(a)*(ring+U(-.03f,.03f)),a+U(-.35f,.35f),U(.13f,.19f),U(.075f,.105f),C(g1,g2,g3,g4));}break;
                case Mark.Roots:for(int i=0;i<8;i++)Branch(mid2+Dir(i*.785f)*.06f,i*.785f+U(-.2f,.2f),U(.32f,.42f),.045f,C(new Color(.34f,.24f,.21f),new Color(.27f,.19f,.18f)),1);break;
                case Mark.Ash:Shards(new Color(.05f,.045f,.05f,.4f),new Color(.12f,.10f,.10f,.35f),46,.3f,.17f);for(int i=0;i<40;i++)Blot(Spot(.42f),U(.005f,.016f),C(new Color(.55f,.52f,.52f),new Color(.06f,.05f,.05f)),5);break;
                case Mark.Puddle:Blot(mid2,.36f,new Color(.12f,.075f,.07f,.6f),14,.16f);Blot(mid2,.29f,new Color(.13f,.19f,.32f,.9f),14,.14f);e.Poly(new Color(.42f,.55f,.78f,.7f),new Vector2(.36f,.6f),new Vector2(.6f,.67f),new Vector2(.52f,.62f));e.Poly(new Color(.42f,.55f,.78f,.5f),new Vector2(.42f,.42f),new Vector2(.64f,.46f),new Vector2(.55f,.42f));break;
            }
            var small=e.Down();for(int y=0;y<Cell;y++)Array.Copy(small,y*Cell,final,(cell/Across*Cell+y)*Cell*Across+cell%Across*Cell,Cell);
        }
        return Picture("Forest decals",Cell*Across,Cell*Across,final,false);
    }
    static void SeeThrough(Material m)
    {
        m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_SrcBlendAlpha",1);m.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);if(m.HasProperty("_BlendModePreserveSpecular"))m.SetFloat("_BlendModePreserveSpecular",0);m.DisableKeyword("_ALPHAPREMULTIPLY_ON");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetOverrideTag("RenderType","Transparent");m.renderQueue=(int)RenderQueue.Transparent;
        foreach(var pass in new[]{"DepthOnly","DepthNormals","ShadowCaster"})m.SetShaderPassEnabled(pass,false);EditorUtility.SetDirty(m);
    }
    // Drawn before the health bar and the markers. The Lit shader works its queue out from the offset.
    static Material Flat(string name,Texture2D t,Color tint,int offset){var m=Material(name,tint);m.SetTexture("_BaseMap",t);SeeThrough(m);m.SetFloat("_QueueOffset",offset);m.renderQueue=(int)RenderQueue.Transparent+offset;return m;}
    static Texture2D tread;static Texture2D Tread()
    {
        if(tread!=null)return tread;var e=new Easel(128*Fine,256*Fine);var luck=new System.Random(5);
        // Two shoulders and a chevron: the pattern closes on itself from top to bottom.
        var bed=new Color(.16f,.085f,.07f,.46f);var ink=new Color(.085f,.045f,.04f,.88f);e.Poly(bed,new Vector2(.05f,0),new Vector2(.95f,0),new Vector2(.95f,1),new Vector2(.05f,1));const int n=6;for(int i=-1;i<=n;i++){float y=i/(float)n,h=.085f;foreach(int s in new[]{-1,1}){float a=.5f+s*.03f,b=.5f+s*.27f;e.Poly(ink,new Vector2(a,y+.08f),new Vector2(b,y),new Vector2(b,y+h),new Vector2(a,y+h+.08f));e.Poly(ink,new Vector2(.5f+s*.32f,y+.03f),new Vector2(.5f+s*.46f,y+.03f),new Vector2(.5f+s*.46f,y+.12f),new Vector2(.5f+s*.32f,y+.12f));}}
        return tread=Picture("Tyre tread",128,256,e.Down(),true,8);
    }
    static Material TyreMaterial(bool fresh)=>Flat(fresh?"Tyre marks, fresh":"Tyre marks, old",Tread(),fresh?Color.white:new Color(1,1,1,.5f),fresh?-46:-48);
    static Material DustMaterial()
    {
        const int n=64;var px=new Color[n*n];for(int i=0;i<px.Length;i++){float d=Vector2.Distance(new Vector2(i%n+.5f,i/n+.5f),Vector2.one*n/2)/(n/2f);px[i]=new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d),1.6f));}var t=Picture("Dust puff",n,n,px,false,1);string path=Folder+"/Dust.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));AssetDatabase.CreateAsset(m,path);}m.SetTexture("_BaseMap",t);m.SetColor("_BaseColor",new Color(.62f,.62f,.72f,1));SeeThrough(m);return m;
    }

    static void Decals()
    {
        tread=null;var luck=new System.Random(909);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var sheet=Flat("Forest decals",DecalSheet(),Color.white,-50);var root=Group("Forest decals",Named("Ground picture"));var chunks=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();
        void Card(string kind,Vector3 at,Vector3 up,Vector3 along,float size,Mark mark)
        {
            string key=kind+" "+Mathf.FloorToInt((at.x+60)/52)+" "+Mathf.FloorToInt((at.z+60)/52);if(!chunks.TryGetValue(key,out var c))chunks[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var y=Vector3.ProjectOnPlane(along,up).normalized;var x=Vector3.Cross(up,y);int k=c.v.Count,m=(int)mark;bool flip=luck.Next(2)==0;
            foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(at+(x*a+y*b)*size/2);c.uv.Add(new Vector2((m%Across+(flip?-a:a)*.49f+.5f)/Across,(m/Across+b*.49f+.5f)/Across));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        Vector3 Any()=>Quaternion.Euler(0,U(0,360),0)*Vector3.forward;void Down(Vector3 p,float size,Mark mark,float y=.064f,Vector3? along=null)=>Card("Ground",new Vector3(p.x,y,p.z),Vector3.up,along??Any(),size,mark);
        var roads=Tracks.Select(t=>Smooth(t,2)).ToArray();var paths=Trails.Select(t=>Smooth(t,2)).ToArray();float Way(List<Vector3> l,Vector3 p){float best=1e9f;for(int i=1;i<l.Count;i++){var a=l[i-1];var d=l[i]-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude));best=Mathf.Min(best,(p-a-d*t).magnitude);}return best;}
        bool Bare(Vector3 p,float more)=>roads.Any(l=>Way(l,p)<3.4f+more)||paths.Any(l=>Way(l,p)<2.1f+more);
        // The woods: soft patches first, then what grows and lies on them.
        for(int i=0;i<520;i++){var p=new Vector3(U(-46,262),0,U(-24,112));Down(p,U(5,9.5f),i%5==0?Mark.Dust:i%2==0?Mark.Shade:Mark.Moss,.06f);}
        for(int i=0;i<1500;i++){var p=new Vector3(U(-46,215),0,U(-14,102));if(Bare(p,.5f))continue;bool camp=InCamp(p,-1);int k=luck.Next(20);var m=camp?(k<8?Mark.Grass:k<13?Mark.Pebbles:k<17?Mark.Litter:Mark.Cracks):k<6?Mark.Grass:k<9?Mark.Clover:k<14?Mark.Litter:k<16?Mark.Twigs:k<17?Mark.Pebbles:Mark.Tuft;Down(p,m==Mark.Tuft?U(1.2f,2.2f):U(2.4f,4.6f),m);}
        for(int i=0;i<500;i++){var p=new Vector3(U(-90,330),0,U(-60,160));if(p.x>-46&&p.x<215&&p.z>-14&&p.z<102||Bare(p,1))continue;Down(p,U(5,9),luck.Next(3)==0?Mark.Litter:Mark.Grass);}
        // Along every road and path: worn earth, stones, growth over the hard edge.
        void Along(List<Vector3> l,float half,float step,bool road)
        {
            float left=0;for(int i=1;i<l.Count;i++){float n=Vector3.Distance(l[i-1],l[i]);var f=(l[i]-l[i-1]).normalized;var s=Vector3.Cross(Vector3.up,f);for(;left<n;left+=step){var c=l[i-1]+f*left;
                foreach(int e in new[]{-1,1}){int k=luck.Next(8);Down(c+s*e*(half+U(-.35f,.5f))+f*U(-.6f,.6f),k<4?U(1.2f,2.1f):U(1.6f,2.6f),k<4?Mark.Tuft:k<6?Mark.Grass:k<7?Mark.Pebbles:Mark.Litter,.068f);}
                int q=luck.Next(10);var on=c+s*U(-half*.7f,half*.7f);if(road)Down(on,q<2?U(2.2f,3.4f):U(1.8f,3.2f),q<3?Mark.Mud:q<4?Mark.Puddle:q<6?Mark.Cracks:q<8?Mark.Pebbles:Mark.Dust,.066f);else if(q<8)Down(on,U(1.6f,2.8f),q<2?Mark.Litter:q<4?Mark.Pebbles:q<5?Mark.Cracks:q<6?Mark.Twigs:Mark.Dust,.066f);}
                left-=n;}
        }
        foreach(var l in roads)Along(l,3.4f,2.1f,true);foreach(var l in paths)Along(l,2.1f,2.3f,false);
        // Boot prints where the patrols walk, scorched ground round the fire, roots at the trunks.
        foreach(var post in Posts)for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b);for(float at=1;at<n;at+=2.7f)Down(Vector3.Lerp(a,b,at/n),2.1f,Mark.Boots,.07f,b-a);}
        for(int i=0;i<16;i++){var p=FireAt+Any()*U(1.5f,5.2f);Down(p,U(3,5),Mark.Ash,.066f);}foreach(var h in HideAt)for(int i=0;i<4;i++)Down(h+Any()*U(.6f,2),U(1.8f,2.6f),i%2==0?Mark.Litter:Mark.Twigs,.066f);
        foreach(var t in treeFeet)if(t.x>-50&&t.x<215&&t.z>-20&&t.z<108){Down(t,U(2.8f,4),Mark.Roots,.071f);if(luck.Next(2)==0)Down(t+Any()*U(.6f,1.2f),U(2.2f,3.4f),Mark.Litter,.072f);}
        // Leaves laid on the real surface of the bushes.
        int bushes=0;foreach(var f in world.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh!=null&&f.sharedMesh.name.StartsWith("SM_Env_Bush_0")).ToArray())
        {
            // The hides' own bushes fade out in the lenses, so they get none.
            if(covers.Any(c=>c!=null&&c.Contains(f.GetComponent<Renderer>())))continue;var b=f.GetComponent<Renderer>().bounds;bushes++;var v=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();var t=f.sharedMesh.triangles;float wide=Mathf.Max(b.size.x,b.size.z);var used=new List<Vector3>();for(int tries=0;tries<200&&used.Count<18;tries++){int i=luck.Next(t.Length/3)*3;Vector3 p=v[t[i]],q=v[t[i+1]],r=v[t[i+2]];var n=Vector3.Cross(q-p,r-p).normalized;var at=(p+q+r)/3;if(n.y<-.1f||Vector3.Dot(n,at-b.center)<0||used.Any(o=>Vector3.Distance(o,at)<wide*.18f))continue;used.Add(at);Card("Bush",at+n*.05f,n,Quaternion.AngleAxis(U(0,360),n)*Vector3.Cross(n,Mathf.Abs(n.y)>.9f?Vector3.right:Vector3.up),wide*U(.34f,.46f),Mark.Leaves);}
        }
        // The road's own old tyre marks: two worn pairs on every track.
        {var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();foreach(var l in roads)foreach(var (shift,wander) in new[]{(-.28f,.3f),(.42f,.45f)})foreach(int e in new[]{-1,1}){float far=0,phase=shift*20;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);var c=l[i]+s*(e*1.7f+shift+wander*Mathf.Sin(far*.13f+phase));c.y=.072f;foreach(int q in new[]{-1,1}){v.Add(c+s*q*.31f);uv.Add(new Vector2(q<0?0:1,far/1.1f));}if(i>0){int k=v.Count-4;ix.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}}
        var g=MeshObject("Old tyre marks",root,SaveMesh("WhirlwindOldMarks",v,new[]{ix},uv),TyreMaterial(false));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        foreach(var old in Directory.GetFiles(Folder,"WhirlwindDecals *.asset"))if(!chunks.ContainsKey(Path.GetFileNameWithoutExtension(old).Substring(16)))AssetDatabase.DeleteAsset(old);
        foreach(var (key,c) in chunks.OrderBy(x=>x.Key)){var g=MeshObject("Decals "+key,root,SaveMesh("WhirlwindDecals "+key,c.v,new[]{c.t},c.uv),sheet);g.isStatic=false;var r=g.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}
        File.WriteAllText(Evidence+"/decals.txt",chunks.Count+" meshes, "+chunks.Sum(c=>c.Value.t.Count/3)+" triangles, "+bushes+" bushes");
    }

    // ---- Surface textures. Quiet, near white, so every surface keeps the colour it had.
    static List<Vector2> FaceUv(List<Vector3> v,List<int>[] sets,float unit)
    {
        var uv=new Vector2[v.Count];foreach(var t in sets)for(int i=0;i<t.Count;i+=3){Vector3 a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];var n=Vector3.Cross(b-a,c-a).normalized;var x=Vector3.Cross(Mathf.Abs(n.y)>.95f?Vector3.forward:Vector3.up,n).normalized;var y=Vector3.Cross(n,x);for(int k=0;k<3;k++){var p=v[t[i+k]];uv[t[i+k]]=new Vector2(Vector3.Dot(p,x),Vector3.Dot(p,y))/unit;}}return uv.ToList();
    }
    // Flat broken facets that repeat without a seam, with darker joints and small specks.
    static Texture2D Facets(string name,int nx,int ny,float low,float joint,float jointWide,int specks,float speckLow,float speckHigh,int seed)
    {
        const int n=512;var luck=new System.Random(seed);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var seeds=new Vector2[nx*ny];var tone=new float[nx*ny];for(int i=0;i<seeds.Length;i++){seeds[i]=new Vector2(U(.08f,.92f),U(.08f,.92f));tone[i]=U(low,1);}var px=new float[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){float gx=x*nx/(float)n,gy=y*ny/(float)n;int cx=(int)gx,cy=(int)gy;float d1=9,d2=9;int who=0;for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){int k=(cy+j+ny)%ny*nx+(cx+i+nx)%nx;float ax=cx+i+seeds[k].x-gx,ay=cy+j+seeds[k].y-gy,d=ax*ax+ay*ay;if(d<d1){d2=d1;d1=d;who=k;}else if(d<d2)d2=d;}float edge=Mathf.Sqrt(d2)-Mathf.Sqrt(d1);px[y*n+x]=tone[who]*(edge<jointWide?joint:1);}
        for(int i=0;i<specks;i++){int cx=luck.Next(n),cy=luck.Next(n);float r=U(1.2f,3.6f),k=U(speckLow,speckHigh);for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++)if(Mathf.Abs(x)+Mathf.Abs(y*1.4f)<r)px[(cy+y+n)%n*n+(cx+x+n)%n]*=k;}
        return Picture(name,n,n,px.Select(p=>{p=Mathf.Clamp01(p);return new Color(p,p,p,1);}).ToArray(),true,6);
    }
    static void Textures()
    {
        var soil=Facets("Soil texture",17,17,.80f,.94f,.05f,1100,.72f,1.12f,11);var grit=Facets("Path texture",26,26,.86f,.95f,.05f,2300,.70f,1.12f,12);var bark=Facets("Bark texture",13,4,.70f,.55f,.09f,300,.7f,1.1f,13);var leaf=Facets("Leaf texture",15,15,.66f,.84f,.07f,200,.8f,1.1f,14);var cloth=Facets("Canvas texture",7,3,.93f,.95f,.03f,500,.86f,1.06f,15);
        void Put(Texture2D t,float tile,params string[] names){foreach(var n in names){var m=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/"+n+".mat");Require(m!=null,"Material "+n);m.SetTexture("_BaseMap",t);m.SetTextureScale("_BaseMap",Vector2.one*tile);EditorUtility.SetDirty(m);}}
        Put(soil,1,"Moss","Earth","Clearing");Put(grit,1.4f,"Track","Rut","Path");Put(bark,1,"Trunk 1","Trunk 2","Bark");Put(leaf,1,Enumerable.Range(1,4).Select(i=>(Autumn?"Autumn crown ":"Green crown ")+i).ToArray());Put(cloth,1,"Canvas","Canvas end");var floor=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Forest floor.mat");floor.SetTexture("_BaseMap",soil);floor.SetTextureScale("_BaseMap",new Vector2(700,560)/9);EditorUtility.SetDirty(floor);
    }
}
