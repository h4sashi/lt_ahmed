using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Painted ground for ARCANE BREEZE: dry earth, wind, wheels and boots. Flat cards sharing one picture: no projectors, no colliders, no shadows.
// Blue and orange are never used here. They belong to the trail and to the crosses.
public static partial class ArcaneReconstruction
{
    const int Cell=256,Fine=2,Across=4;
    enum Mark{DryTuft,Straw,Cracks,Pebbles,Shade,Dust,Boots,Twigs,Ripples,Rust,Oil,Scorch,Weeds,SlabCrack,Drift,Scraps}
    // A small painter: flat shapes on a fine grid, averaged down.
    internal sealed class Easel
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
        var luck=new System.Random(1010);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());Color C(params Color[] c)=>c[luck.Next(c.Length)];var mid2=new Vector2(.5f,.5f);
        Color g1=new Color(.82f,.66f,.33f),g2=new Color(.70f,.53f,.26f),g3=new Color(.52f,.37f,.19f),g4=new Color(.90f,.77f,.46f),w1=new Color(.47f,.52f,.25f),w2=new Color(.35f,.42f,.20f),d3=new Color(.36f,.24f,.17f),dark=new Color(.20f,.11f,.075f),stone=new Color(.66f,.54f,.44f);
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
                case Mark.DryTuft:for(int i=0;i<34;i++){float a=i*6.283f/34+U(-.14f,.14f);Blade(mid2+Dir(a)*U(0,.06f),a,U(.18f,.42f),U(.03f,.055f),i%3==0?g3:C(g1,g2,g4));}break;
                case Mark.Straw:for(int i=0;i<95;i++){var at=Spot(.4f);float a=U(.2f,1.9f);Stroke(at,at+Dir(a)*U(.05f,.13f),.010f,.005f,C(g1,g2,g4,g3));}break;
                case Mark.Cracks:for(int i=0;i<8;i++)Branch(mid2+Dir(i*.785f)*U(0,.05f),i*.785f+U(-.2f,.2f),U(.3f,.44f),.015f,new Color(dark.r,dark.g,dark.b,.72f),2);break;
                case Mark.Pebbles:for(int i=0;i<36;i++){var at=Spot(.4f);float r=U(.010f,.036f);Blot(at-new Vector2(-.006f,.01f),r*1.1f,new Color(.16f,.09f,.06f,.5f),7,.1f);Blot(at,r,C(stone,stone*.82f+new Color(0,0,0,.18f),new Color(.52f,.36f,.27f)),6,.2f);e.Poly(new Color(.82f,.71f,.58f),at+Dir(5.4f)*r*.8f,at+Dir(.3f)*r*.75f,at);}break;
                case Mark.Shade:Shards(new Color(.27f,.13f,.08f,.17f),new Color(.34f,.17f,.10f,.17f),34,.3f,.17f);break;
                case Mark.Dust:Shards(new Color(.88f,.68f,.49f,.17f),new Color(.80f,.58f,.40f,.17f),34,.3f,.17f);break;
                case Mark.Boots:for(int i=0;i<4;i++){float s=i%2==0?-1:1;var at=new Vector2(.5f+s*.11f,.14f+i*.235f);var ink=new Color(.27f,.15f,.10f,.55f);for(int k=0;k<5;k++)Stroke(at+new Vector2(-.05f,.028f+k*.026f),at+new Vector2(.05f,.034f+k*.026f),.017f,.017f,ink);Stroke(at+new Vector2(0,-.055f),at+new Vector2(0,-.005f),.07f,.08f,ink);}break;
                case Mark.Twigs:for(int i=0;i<8;i++)Branch(Spot(.3f),U(0,6.283f),U(.16f,.3f),.016f,C(d3,new Color(.45f,.32f,.24f),new Color(.30f,.20f,.15f)),1);break;
                case Mark.Ripples:for(int i=0;i<13;i++){float y=.10f+i*.066f,x=U(.06f,.2f),end=U(.78f,.95f),bow=U(0,6.283f);while(x<end){float n=x+.055f;Vector2 P(float q)=>new Vector2(q,y+Mathf.Sin(q*9+bow)*.014f);float dx=(x+n-1)/.86f,dy=(y-.5f)/.43f,fade=Mathf.Clamp01((1-dx*dx-dy*dy)*1.6f);Stroke(P(x),P(n),.017f,.017f,new Color(.33f,.18f,.11f,.24f*fade));Stroke(P(x)+Vector2.up*.017f,P(n)+Vector2.up*.017f,.015f,.015f,new Color(.88f,.66f,.47f,.22f*fade));x=n;}}break;
                case Mark.Rust:Shards(new Color(.35f,.14f,.07f,.30f),new Color(.26f,.10f,.06f,.28f),38,.26f,.15f);for(int i=0;i<34;i++)Blot(Spot(.4f),U(.005f,.02f),C(new Color(.38f,.16f,.08f,.9f),new Color(.22f,.10f,.07f,.9f)),5);break;
                case Mark.Oil:for(int i=0;i<3;i++)Blot(Spot(.12f),U(.12f,.22f),new Color(.075f,.055f,.05f,.62f),12,.3f);for(int i=0;i<20;i++)Blot(Spot(.42f),U(.006f,.022f),new Color(.075f,.055f,.05f,.7f),6);e.Poly(new Color(.42f,.36f,.32f,.35f),new Vector2(.42f,.55f),new Vector2(.56f,.6f),new Vector2(.5f,.55f));break;
                case Mark.Scorch:Shards(new Color(.07f,.055f,.05f,.38f),new Color(.14f,.10f,.085f,.33f),46,.3f,.17f);for(int i=0;i<44;i++)Blot(Spot(.42f),U(.005f,.016f),C(new Color(.55f,.48f,.43f),new Color(.07f,.05f,.05f)),5);break;
                case Mark.Weeds:for(int i=0;i<80;i++){var at=Spot(.37f);float a=U(-.8f,.8f);Blade(at,a,U(.06f,.12f),.024f,C(w1,w2,g2));Blade(at+new Vector2(.014f,0),a+U(.35f,.8f),U(.05f,.09f),.02f,C(w1,g1));}break;
                case Mark.SlabCrack:Branch(new Vector2(.08f,.42f),1.45f,.84f,.013f,new Color(.24f,.21f,.18f,.8f),2);Branch(new Vector2(.5f,.5f),.3f,.36f,.010f,new Color(.24f,.21f,.18f,.7f),1);break;
                case Mark.Drift:for(int i=0;i<30;i++){float a=U(0,6.283f),r=Mathf.Sqrt(U(0,1));var at=mid2+new Vector2(Mathf.Sin(a)*.34f,Mathf.Cos(a)*.14f)*r;float t=U(0,6.283f),k=U(.05f,.12f);var c=C(new Color(.86f,.65f,.46f,.30f),new Color(.79f,.56f,.38f,.30f));Vector2 Q(float q)=>at+new Vector2(Mathf.Sin(q)*k*1.5f,Mathf.Cos(q)*k*.6f);e.Poly(c,Q(t),Q(t+2),Q(t+4.1f));}break;
                case Mark.Scraps:for(int i=0;i<9;i++){var at=Spot(.36f);float a=U(0,6.283f),r=U(.035f,.06f);var c=C(new Color(.90f,.84f,.70f),new Color(.80f,.72f,.58f),new Color(.68f,.58f,.46f));e.Poly(new Color(.2f,.1f,.07f,.35f),at+Dir(a)*r+new Vector2(.008f,-.01f),at+Dir(a+1.2f)*r+new Vector2(.008f,-.01f),at+Dir(a+3.14f)*r+new Vector2(.008f,-.01f),at+Dir(a+4.34f)*r+new Vector2(.008f,-.01f));e.Poly(c,at+Dir(a)*r,at+Dir(a+1.2f)*r,at+Dir(a+3.14f)*r,at+Dir(a+4.34f)*r);}break;
            }
            var small=e.Down();for(int y=0;y<Cell;y++)Array.Copy(small,y*Cell,final,(cell/Across*Cell+y)*Cell*Across+cell%Across*Cell,Cell);
        }
        return Picture("Savanna decals",Cell*Across,Cell*Across,final,false);
    }
    internal static void SeeThrough(Material m)
    {
        m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_SrcBlendAlpha",1);m.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);if(m.HasProperty("_BlendModePreserveSpecular"))m.SetFloat("_BlendModePreserveSpecular",0);m.DisableKeyword("_ALPHAPREMULTIPLY_ON");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetOverrideTag("RenderType","Transparent");m.renderQueue=(int)RenderQueue.Transparent;
        foreach(var pass in new[]{"DepthOnly","DepthNormals","ShadowCaster"})m.SetShaderPassEnabled(pass,false);EditorUtility.SetDirty(m);
    }
    static Material Flat(string name,Texture2D t,Color tint,int offset){var m=Material(name,tint);m.SetTexture("_BaseMap",t);SeeThrough(m);m.SetFloat("_QueueOffset",offset);m.renderQueue=(int)RenderQueue.Transparent+offset;return m;}
    static Texture2D tread;static Texture2D Tread()
    {
        if(tread!=null)return tread;var e=new Easel(128*Fine,256*Fine);var luck=new System.Random(5);
        // Two shoulders and a chevron: the pattern closes on itself from top to bottom.
        var bed=new Color(.16f,.085f,.07f,.46f);var ink=new Color(.085f,.045f,.04f,.88f);e.Poly(bed,new Vector2(.05f,0),new Vector2(.95f,0),new Vector2(.95f,1),new Vector2(.05f,1));const int n=6;for(int i=-1;i<=n;i++){float y=i/(float)n,h=.085f;foreach(int s in new[]{-1,1}){float a=.5f+s*.03f,b=.5f+s*.27f;e.Poly(ink,new Vector2(a,y+.08f),new Vector2(b,y),new Vector2(b,y+h),new Vector2(a,y+h+.08f));e.Poly(ink,new Vector2(.5f+s*.32f,y+.03f),new Vector2(.5f+s*.46f,y+.03f),new Vector2(.5f+s*.46f,y+.12f),new Vector2(.5f+s*.32f,y+.12f));}}
        return tread=Picture("Tyre tread",128,256,e.Down(),true,8);
    }
    // Flat broken facets that repeat without a seam, with darker joints and small specks.
    static Texture2D Facets(string name,int nx,int ny,float low,float joint,float jointWide,int specks,float speckLow,float speckHigh,int seed)
    {
        const int n=512;var luck=new System.Random(seed);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var seeds=new Vector2[nx*ny];var tone=new float[nx*ny];for(int i=0;i<seeds.Length;i++){seeds[i]=new Vector2(U(.08f,.92f),U(.08f,.92f));tone[i]=U(low,1);}var px=new float[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){float gx=x*nx/(float)n,gy=y*ny/(float)n;int cx=(int)gx,cy=(int)gy;float d1=9,d2=9;int who=0;for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){int k=(cy+j+ny)%ny*nx+(cx+i+nx)%nx;float ax=cx+i+seeds[k].x-gx,ay=cy+j+seeds[k].y-gy,d=ax*ax+ay*ay;if(d<d1){d2=d1;d1=d;who=k;}else if(d<d2)d2=d;}float edge=Mathf.Sqrt(d2)-Mathf.Sqrt(d1);px[y*n+x]=tone[who]*(edge<jointWide?joint:1);}
        for(int i=0;i<specks;i++){int cx=luck.Next(n),cy=luck.Next(n);float r=U(1.2f,3.6f),k=U(speckLow,speckHigh);for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++)if(Mathf.Abs(x)+Mathf.Abs(y*1.4f)<r)px[(cy+y+n)%n*n+(cx+x+n)%n]*=k;}
        return Picture(name,n,n,px.Select(p=>{p=Mathf.Clamp01(p);return new Color(p,p,p,1);}).ToArray(),true,6);
    }
    static void Decals()
    {
        tread=null;var luck=new System.Random(1011);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var sheet=Flat("Savanna decals",DecalSheet(),Color.white,-50);var root=Group("Savanna decals",dressing);var chunks=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();
        // Cards are laid largest and softest first; within one mesh, later ones lie on top.
        void Down(float px,float pz,float size,Mark mark,float y=.063f,Vector3? along=null)
        {
            string key=Mathf.FloorToInt((px+60)/52)+" "+Mathf.FloorToInt((pz+60)/52)+(y<-1?" low":"");if(!chunks.TryGetValue(key,out var c))chunks[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var f=(along??Quaternion.Euler(0,U(0,360),0)*Vector3.forward).normalized;var x=Vector3.Cross(Vector3.up,f);int k=c.v.Count,m=(int)mark;bool flip=luck.Next(2)==0;
            foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(px,y,pz)+(x*a+f*b)*size/2);c.uv.Add(new Vector2((m%Across+(flip?-a:a)*.49f+.5f)/Across,(m/Across+b*.49f+.5f)/Across));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        // The wind comes from the west: ripples and drifts all lie across it.
        Vector3 Wind()=>Quaternion.Euler(0,90+U(-14,14),0)*Vector3.forward;Vector3 Cross()=>Quaternion.Euler(0,U(-14,14),0)*Vector3.forward;
        bool Way(float z,float more)=>Mathf.Abs(z-39.6f)<4.6f+more||Mathf.Abs(z-18)<2.6f+more||Mathf.Abs(z-60.4f)<2.6f+more||Mathf.Abs(z-80.6f)<2.6f+more;bool Trail(float x,float z)=>x>22&&x<49&&z>76&&z<86;bool Slab(float x,float z)=>x>106&&Mathf.Abs(z-40)<5.4f||Mathf.Abs(x-137.4f)<12&&Mathf.Abs(z-63.6f)<12;
        // The deserted half.
        for(int i=0;i<230;i++)Down(U(-40,86),U(-3,94),U(5,9.5f),i%2==0?Mark.Shade:Mark.Dust,.0605f);
        for(int i=0;i<150;i++){float x=U(-34,86),z=U(-3,93);if(Trail(x,z))continue;Down(x,z,U(4,7),Mark.Ripples,.0615f,Wind());}
        for(int i=0;i<780;i++){float x=U(-30,87),z=U(-3,93);if(Trail(x,z))continue;bool lane=Way(z,0);int k=luck.Next(20);var m=lane?(k<8?Mark.Pebbles:k<13?Mark.Cracks:k<17?Mark.Straw:Mark.Scraps):k<5?Mark.Straw:k<9?Mark.Pebbles:k<13?Mark.Cracks:k<18?Mark.DryTuft:k<19?Mark.Twigs:Mark.Scraps;Down(x,z,m==Mark.DryTuft?U(1.3f,2.4f):m==Mark.Scraps?U(1.8f,2.8f):U(2.2f,4.4f),m);}
        // Sand piled against the fence, the containers and the wrecks.
        for(float x=3;x<87;x+=4.6f)foreach(float z in new[]{-2f,92.4f})Down(x+U(-1,1),z,U(4,6.4f),Mark.Drift,.065f,Vector3.forward);for(float z=0;z<92;z+=4.4f)if(z<30||z>47)Down(2.2f,z,U(4,6),Mark.Drift,.065f,Vector3.right);
        foreach(var t in solid.Cast<Transform>().Where(t=>t.name.Contains("container")||t.name=="The hideout"))foreach(int s in new[]{-1,1})for(float k=-5;k<=5;k+=3.4f){var p=t.position+t.right*s*(CW/2+.5f)+t.forward*(k+U(-.8f,.8f));if(p.x>89||Trail(p.x,p.z))continue;Down(p.x,p.z,U(3,5),p.x<89&&luck.Next(3)>0?Mark.Drift:p.x<89?Mark.DryTuft:Mark.Weeds,.066f,t.right);}
        // Rust and oil under the wrecks, scorched earth round the burnt helicopter.
        foreach(var (x,z) in new[]{(38.6f,52.4f),(13f,29.6f),(19.6f,52f),(60f,9.4f),(15f,48.8f),(64f,29f)})for(int i=0;i<7;i++){float a=U(0,6.283f),r=U(1,4.2f);Down(x+Mathf.Sin(a)*r,z+Mathf.Cos(a)*r,U(2.4f,4),i%3==0?Mark.Oil:i%3==1?Mark.Rust:Mark.Pebbles,.0665f);}
        for(int i=0;i<20;i++){float a=U(0,6.283f),r=U(.5f,6);Down(HeliAt.x+1+Mathf.Sin(a)*r,HeliAt.z+1.4f+Mathf.Cos(a)*r,U(3,5.4f),i%5==4?Mark.Oil:Mark.Scorch,.0665f);}
        // Rusty water has run from the open containers for years.
        foreach(var d in Doors)for(int i=0;i<2;i++)Down(d.x+U(-2,2),d.z-U(.2f,1),U(2,3),i==0?Mark.Rust:Mark.Pebbles,.066f);
        // The working half: swept earth, weeds at the edges, clean concrete with fine cracks and oil where things are parked.
        for(int i=0;i<90;i++){float x=U(107,178),z=U(-2,93);if(!Slab(x,z))Down(x,z,U(4,8),i%2==0?Mark.Shade:Mark.Dust,.0605f);}
        for(int i=0;i<300;i++){float x=U(107,164),z=i%2==0?Pick2(U(-2,8),U(83,92)):U(8,83);if(Slab(x,z))continue;int k=luck.Next(10);bool edge=z<8||z>83;Down(x,z,U(1.8f,3.6f),edge?(k<6?Mark.Weeds:k<8?Mark.Twigs:Mark.Pebbles):k<5?Mark.Pebbles:k<7?Mark.Weeds:Mark.Cracks);}float Pick2(float a,float b)=>luck.Next(2)==0?a:b;
        for(float x=92;x<184;x+=5.4f){Down(x+U(-1.5f,1.5f),40+U(-3,3),U(2.6f,4.2f),luck.Next(4)==0?Mark.Oil:Mark.SlabCrack,.073f);foreach(int s in new[]{-1,1})if(x>108)Down(x+U(-2,2),40+s*4.9f,U(1.8f,3),luck.Next(3)==0?Mark.Weeds:Mark.Drift,.074f,Vector3.forward);}
        for(float x=88;x<107;x+=3.4f)foreach(int s in new[]{-1,1})Down(x,40+s*3.7f,U(2.6f,3.6f),Mark.Drift,.074f,Vector3.forward);
        foreach(var (x,z) in new[]{(134f,49.4f),(148.4f,49.6f),(124.6f,49.6f)})for(int i=0;i<4;i++)Down(x+U(-2.4f,2.4f),z+U(-1.4f,1.4f),U(1.8f,3),i%2==0?Mark.Oil:Mark.Pebbles,.067f);
        // Boot prints where the patrols really walk. None near the wet footprints of the trail.
        foreach(var post in Posts.Take(8))for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b);for(float at=1;at<n;at+=2.8f){var p=Vector3.Lerp(a,b,at/n);if(!Slab(p.x,p.z)&&!(p.x>88&&p.x<106))Down(p.x+U(-.5f,.5f),p.z+U(-.5f,.5f),2,Mark.Boots,.069f,b-a);}}
        // Outside the fence.
        for(int i=0;i<210;i++){float x=U(-60,230),z=i%4==0?U(-50,-14):U(106,170);int k=luck.Next(6);Down(x,z,U(5,10),k<2?Mark.Ripples:k<4?Mark.DryTuft:k<5?Mark.Straw:Mark.Pebbles,PlainY+.17f,k<2?Wind():(Vector3?)null);}for(int i=0;i<34;i++)Down(97+U(-3,3),U(-6,98),U(3,5),i%3==0?Mark.Pebbles:i%3==1?Mark.Ripples:Mark.Cracks,PlainY+.17f,i%3==1?Cross():(Vector3?)null);
        // Wheels: worn pairs along the road, and older ones that turn off to the shed, the stores and the wrecks.
        {var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();void Wheels(float y,params Vector3[] line){var l=new List<Vector3>();for(int i=1;i<line.Length;i++){Vector3 a=line[Mathf.Max(0,i-2)],b=line[i-1],c=line[i],d=line[Mathf.Min(line.Length-1,i+1)];int n=Mathf.CeilToInt(Vector3.Distance(b,c)/1.6f);for(int k=0;k<n+(i==line.Length-1?1:0);k++){float t=k/(float)n;l.Add(.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t));}}foreach(int e in new[]{-1,1}){float far=0;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);var c=l[i]+s*(e*1.6f+.22f*Mathf.Sin(far*.13f));c.y=y;foreach(int q in new[]{-1,1}){v.Add(c+s*q*.31f);uv.Add(new Vector2(q<0?0:1,far/1.1f));}if(i>0){int k=v.Count-4;ix.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}}}
        Wheels(.0705f,L(-44,39.2f,0,39.4f,30,40.2f,60,39.1f,86,39.8f));Wheels(.0705f,L(-44,40.4f,-8,39.9f,24,38.8f,56,40.4f,86,39.4f));Wheels(.070f,L(20,39.4f,30,36,36.6f,26,38,16.4f));Wheels(.070f,L(58,39.6f,66,36,70,26,73.4f,16.6f));Wheels(.070f,L(28,40,24,45,20.4f,50));Wheels(.070f,L(86,39.4f,80.4f,44,79.6f,54,82,62));Wheels(.0705f,L(122,44.6f,128,46.8f,134,49));Wheels(.0705f,L(158,44.6f,154,47.4f,148.6f,49.4f));
        var g=MeshObject("Tyre marks",root,SaveMesh("ArcaneTyres",v,new[]{ix},uv),Flat("Tyre marks",Tread(),new Color(1,.92f,.86f,.5f),-46));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        foreach(var old in Directory.GetFiles(Folder,"ArcaneDecals *.asset"))if(!chunks.ContainsKey(Path.GetFileNameWithoutExtension(old).Substring(13)))AssetDatabase.DeleteAsset(old);
        foreach(var (key,c) in chunks.OrderBy(q=>q.Key)){var g=MeshObject("Decals "+key,root,SaveMesh("ArcaneDecals "+key,c.v,new[]{c.t},c.uv),sheet);var r=g.GetComponent<Renderer>();g.isStatic=false;r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}
        File.WriteAllText(Evidence+"/decals.txt",chunks.Count+" meshes, "+chunks.Sum(c=>c.Value.t.Count/3)+" triangles");Surfaces();
    }
    // Quiet, near white textures, so every surface keeps the colour it had. The ground meshes get their UVs from the map.
    static void Surfaces()
    {
        var soil=Facets("Dry soil texture",17,17,.84f,.92f,.05f,1500,.74f,1.10f,21);var grit=Facets("Grit texture",26,26,.88f,.95f,.05f,2600,.72f,1.10f,22);
        foreach(var f in dressing.Find("Ground picture").GetComponentsInChildren<MeshFilter>()){var m=f.sharedMesh;if(m==null||!AssetDatabase.GetAssetPath(m).StartsWith(Folder))continue;bool side=f.name=="Earth sides";m.uv=m.vertices.Select(p=>side?new Vector2(p.x+p.z,p.y*1.3f)/8:new Vector2(p.x,p.z)/9).ToArray();EditorUtility.SetDirty(m);}
        void Put(Texture2D t,float tile,params string[] names){foreach(var n in names){var m=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/"+n+".mat");Require(m!=null,"Material "+n);m.SetTexture("_BaseMap",t);m.SetTextureScale("_BaseMap",Vector2.one*tile);EditorUtility.SetDirty(m);}}
        Put(soil,1,"Red earth","Earth dark","Earth light","Earth side light","Earth side dark","Green patch");Put(grit,1.4f,"Swept","Track","Sand","Sand dark","Sand base");
    }
}
