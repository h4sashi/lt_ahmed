using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Painted ground for KEYBOARD KAMIKAZE 1: jungle floor, trodden paths and the scar of the crash.
// Flat cards sharing one picture: no projectors, no colliders, no shadows. Bright orange is never used: it belongs to the cable.
public static partial class KeyboardReconstruction
{
    const int Cell=256,Fine=2,Across=4;
    enum Mark{Tuft,Clover,Frond,Litter,Pebbles,Cracks,Damp,Dust,Boots,Roots,Moss,Flowers,Furrow,Scorch,Oil,Scrap}
    static Vector2 Turn(float a)=>new Vector2(Mathf.Sin(a),Mathf.Cos(a));
    static Texture2D Picture(string name,int n,Color[] px,bool tile)
    {
        string path=Folder+"/"+name+".png";var t=new Texture2D(n,n,TextureFormat.RGBA32,false);t.SetPixels(px);t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var i=(TextureImporter)AssetImporter.GetAtPath(path);i.alphaIsTransparency=false;i.wrapMode=tile?TextureWrapMode.Repeat:TextureWrapMode.Clamp;i.mipmapEnabled=true;i.anisoLevel=tile?6:4;i.maxTextureSize=1024;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Texture2D DecalSheet()
    {
        var luck=new System.Random(909);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());Color C(params Color[] c)=>c[luck.Next(c.Length)];var mid=new Vector2(.5f,.5f);
        Color g1=new Color(.42f,.60f,.22f),g2=new Color(.31f,.49f,.17f),g3=new Color(.21f,.36f,.13f),g4=new Color(.54f,.68f,.28f),dry1=new Color(.62f,.55f,.27f),dry2=new Color(.50f,.40f,.20f),dry3=new Color(.38f,.28f,.16f),dark=new Color(.20f,.12f,.07f),stone=new Color(.60f,.55f,.46f),root=new Color(.34f,.22f,.14f);
        var final=new Color[Cell*Across*Cell*Across];
        for(int cell=0;cell<16;cell++)
        {
            var e=new ArcaneReconstruction.Easel(Cell*Fine,Cell*Fine);
            Vector2 Spot(float reach){float a=U(0,6.283f);return mid+Turn(a)*reach*Mathf.Sqrt(U(0,1))*(1-.2f*Mathf.Sin(a*3+cell));}
            void Blade(Vector2 at,float a,float l,float wide,Color c){var d=Turn(a);var s=new Vector2(d.y,-d.x);e.Poly(c,at-s*wide/2,at+d*l+s*l*.16f,at+s*wide/2);}
            void Leaf(Vector2 at,float a,float l,float wide,Color c){var d=Turn(a);var s=new Vector2(d.y,-d.x);var belly=at+d*l*.42f;var tip=at+d*l;e.Poly(c,at,belly-s*wide/2,tip);var k=c*.78f;k.a=c.a;e.Poly(k,at,tip,belly+s*wide/2);}
            void Stroke(Vector2 a,Vector2 b,float wa,float wb,Color c){var d=(b-a).normalized;var s=new Vector2(d.y,-d.x);e.Poly(c,a-s*wa/2,b-s*wb/2,b+s*wb/2,a+s*wa/2);}
            void Blot(Vector2 at,float r,Color c,int n=9,float rough=.25f){var p=Enumerable.Range(0,n).Select(i=>at+Turn(i*6.283f/n)*r*U(1-rough,1+rough*.5f)).ToArray();for(int i=0;i<n;i++)e.Poly(c,at,p[i],p[(i+1)%n]);}
            void Shards(Color a,Color b,int n,float reach,float big){for(int i=0;i<n;i++){var at=Spot(reach);float t=U(0,6.283f),r=U(big*.45f,big);e.Poly(i%2==0?a:b,at+Turn(t)*r,at+Turn(t+U(1.7f,2.3f))*r*U(.7f,1),at+Turn(t+U(3.7f,4.6f))*r);}}
            void Branch(Vector2 at,float a,float l,float wide,Color c,int depth){for(int i=0;i<4;i++){var to=at+Turn(a)*l/4;Stroke(at,to,wide,wide*.8f,c);at=to;wide*=.8f;a+=U(-.45f,.45f);if(depth>0&&i>0)Branch(at,a+(luck.Next(2)==0?1:-1)*U(.5f,1),l*.5f,wide*.75f,c,depth-1);}}
            switch((Mark)cell)
            {
                case Mark.Tuft:for(int i=0;i<40;i++){float a=i*6.283f/40+U(-.14f,.14f);Blade(mid+Turn(a)*U(0,.07f),a,U(.18f,.42f),U(.035f,.06f),i%3==0?g3:C(g1,g2,g4));}break;
                case Mark.Clover:for(int i=0;i<62;i++){var at=Spot(.36f);float a=U(0,6.283f),l=U(.035f,.06f);var c=C(g1,g2,g2,g4);for(int k=0;k<3;k++)Leaf(at,a+k*2.094f,l,l*.95f,c);}break;
                case Mark.Frond:{Vector2 Rib(float q)=>new Vector2(.5f+Mathf.Sin(q*2.6f)*.06f-.03f,.05f+q*.88f);for(int i=2;i<30;i++){float q=i/30f,l=.38f*Mathf.Sin(Mathf.PI*Mathf.Pow(q,.75f))+.04f;foreach(int s in new[]{-1,1})if(luck.Next(9)>0)Leaf(Rib(q),s*U(.75f,1.05f),l*U(.8f,1),.036f,C(dry1,dry1,dry2,new Color(.52f,.55f,.26f)));}for(int i=0;i<12;i++)Stroke(Rib(i/12f),Rib((i+1)/12f),.020f*(1-i/16f),.020f*(1-(i+1)/16f),dry3);}break;
                case Mark.Litter:for(int i=0;i<44;i++)Leaf(Spot(.38f),U(0,6.283f),U(.05f,.10f),U(.025f,.045f),C(dry1,dry2,dry3,g3,new Color(.46f,.30f,.17f)));break;
                case Mark.Pebbles:for(int i=0;i<36;i++){var at=Spot(.4f);float r=U(.010f,.036f);Blot(at-new Vector2(-.006f,.01f),r*1.1f,new Color(.15f,.10f,.06f,.5f),7,.1f);Blot(at,r,C(stone,new Color(.49f,.44f,.37f),new Color(.46f,.34f,.24f)),6,.2f);e.Poly(new Color(.76f,.71f,.60f),at+Turn(5.4f)*r*.8f,at+Turn(.3f)*r*.75f,at);}break;
                case Mark.Cracks:for(int i=0;i<8;i++)Branch(mid+Turn(i*.785f)*U(0,.05f),i*.785f+U(-.2f,.2f),U(.3f,.44f),.014f,new Color(dark.r,dark.g,dark.b,.55f),2);break;
                case Mark.Damp:Shards(new Color(.18f,.11f,.06f,.17f),new Color(.24f,.15f,.08f,.17f),34,.3f,.17f);break;
                case Mark.Dust:Shards(new Color(.86f,.67f,.44f,.17f),new Color(.78f,.59f,.37f,.17f),34,.3f,.17f);break;
                case Mark.Boots:for(int i=0;i<4;i++){float s=i%2==0?-1:1;var at=new Vector2(.5f+s*.11f,.14f+i*.235f);var ink=new Color(.24f,.14f,.08f,.58f);for(int k=0;k<5;k++)Stroke(at+new Vector2(-.05f,.028f+k*.026f),at+new Vector2(.05f,.034f+k*.026f),.017f,.017f,ink);Stroke(at+new Vector2(0,-.055f),at+new Vector2(0,-.005f),.07f,.08f,ink);}break;
                case Mark.Roots:for(int i=0;i<6;i++)Branch(new Vector2(U(.1f,.3f),U(.2f,.8f)),1.57f+U(-.5f,.5f),U(.4f,.6f),.026f,C(root,root*.8f+new Color(0,0,0,.2f),new Color(.42f,.29f,.18f)),1);break;
                case Mark.Moss:Shards(new Color(.16f,.30f,.09f,.22f),new Color(.40f,.55f,.18f,.20f),44,.3f,.16f);break;
                case Mark.Flowers:for(int i=0;i<30;i++)Blade(Spot(.34f),U(-.9f,.9f),U(.06f,.12f),.022f,C(g1,g2,g4));for(int i=0;i<17;i++){var at=Spot(.36f);var c=C(new Color(.93f,.92f,.84f),new Color(.94f,.86f,.48f),new Color(.80f,.66f,.84f));float a=U(0,6.283f);for(int k=0;k<5;k++)Leaf(at,a+k*1.257f,.026f,.020f,c);Blot(at,.008f,new Color(.75f,.60f,.22f),6,.1f);}break;
                case Mark.Furrow:for(int i=0;i<30;i++){float x=U(.12f,.88f),y=U(.06f,.4f),l=U(.25f,.55f),w=U(.012f,.032f),fade=1-Mathf.Abs(x-.5f)*1.5f;var p=new Vector2(x,y);var q=new Vector2(x+U(-.03f,.03f),y+l);Stroke(p,q,w,w*.3f,new Color(.17f,.10f,.06f,.42f*fade));Stroke(p+Vector2.right*w,q+Vector2.right*w*.6f,w*.6f,w*.2f,new Color(.60f,.42f,.27f,.36f*fade));}for(int i=0;i<26;i++)Blot(Spot(.38f),U(.008f,.028f),C(new Color(.30f,.18f,.11f),new Color(.50f,.33f,.21f)),6);break;
                case Mark.Scorch:Shards(new Color(.06f,.05f,.04f,.38f),new Color(.13f,.10f,.08f,.33f),46,.3f,.17f);for(int i=0;i<44;i++)Blot(Spot(.42f),U(.005f,.016f),C(new Color(.52f,.48f,.43f),new Color(.07f,.05f,.05f)),5);break;
                case Mark.Oil:for(int i=0;i<3;i++)Blot(Spot(.12f),U(.12f,.22f),new Color(.07f,.055f,.05f,.6f),12,.3f);for(int i=0;i<20;i++)Blot(Spot(.42f),U(.006f,.022f),new Color(.07f,.055f,.05f,.7f),6);e.Poly(new Color(.42f,.38f,.34f,.35f),new Vector2(.42f,.55f),new Vector2(.56f,.6f),new Vector2(.5f,.55f));break;
                case Mark.Scrap:for(int i=0;i<15;i++){var at=Spot(.38f);float a=U(0,6.283f),r=U(.02f,.055f);var c=C(new Color(.66f,.66f,.63f),new Color(.48f,.48f,.47f),new Color(.26f,.25f,.24f));Vector2 A=Turn(a)*r,B=Turn(a+U(1.6f,2.4f))*r*.8f,D=Turn(a+U(3.6f,4.6f))*r,drop=new Vector2(.008f,-.01f);e.Poly(new Color(.12f,.08f,.05f,.4f),at+A+drop,at+B+drop,at+D+drop);e.Poly(c,at+A,at+B,at+D);}break;
            }
            var small=e.Down();for(int y=0;y<Cell;y++)Array.Copy(small,y*Cell,final,(cell/Across*Cell+y)*Cell*Across+cell%Across*Cell,Cell);
        }
        return Picture("Jungle decals",Cell*Across,final,false);
    }
    // Quiet, near white pictures that repeat without a seam, so every surface keeps its own colour.
    static Texture2D Facets(string name,int cells,float low,float joint,int blades,int specks,int seed,float stretch=1)
    {
        const int n=512;var luck=new System.Random(seed);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());int ny=Mathf.Max(3,Mathf.RoundToInt(cells/stretch));var at=new Vector2[cells*ny];var tone=new float[cells*ny];for(int i=0;i<at.Length;i++){at[i]=new Vector2(U(.08f,.92f),U(.08f,.92f));tone[i]=U(low,1);}var px=new float[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){float gx=x*cells/(float)n,gy=y*ny/(float)n;int cx=(int)gx,cy=(int)gy;float d1=9,d2=9;int who=0;for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){int k=(cy+j+ny)%ny*cells+(cx+i+cells)%cells;float ax=cx+i+at[k].x-gx,ay=cy+j+at[k].y-gy,d=ax*ax+ay*ay;if(d<d1){d2=d1;d1=d;who=k;}else if(d<d2)d2=d;}px[y*n+x]=tone[who]*(Mathf.Sqrt(d2)-Mathf.Sqrt(d1)<.05f?joint:1);}
        // Blades of grass: short wedges, light over dark.
        for(int i=0;i<blades;i++){float x=U(0,n),y=U(0,n),a=U(-.9f,.9f),l=U(12,26),w=U(2,4.2f),k=Mathf.Lerp(.66f,1,(float)i/blades)*U(.92f,1);for(float s=0;s<l;s+=.6f){float half=w/2*(1-s/l);for(float o=-half;o<=half;o+=.6f){int cx=Mathf.FloorToInt(x+Mathf.Sin(a)*s+Mathf.Cos(a)*o),cy=Mathf.FloorToInt(y+Mathf.Cos(a)*s-Mathf.Sin(a)*o);px[(cy%n+n)%n*n+(cx%n+n)%n]=k;}}}
        for(int i=0;i<specks;i++){int cx=luck.Next(n),cy=luck.Next(n);float r=U(1.2f,3.6f),k=U(.72f,1.1f);for(int y=-4;y<=4;y++)for(int x=-4;x<=4;x++)if(Mathf.Abs(x)+Mathf.Abs(y*1.4f)<r)px[(cy+y+n)%n*n+(cx+x+n)%n]*=k;}
        return Picture(name,n,px.Select(p=>{p=Mathf.Clamp01(p);return new Color(p,p,p,1);}).ToArray(),true);
    }
    static Material Flat(string name,Texture2D t,Color tint,int offset){var m=Material(name,tint);m.SetTexture("_BaseMap",t);ArcaneReconstruction.SeeThrough(m);m.SetFloat("_QueueOffset",offset);m.renderQueue=(int)RenderQueue.Transparent+offset;return m;}
    // The smoothed line again, with points at even steps.
    static List<Vector3> Every(Vector3[] line,float step){var l=Smooth(line,2);var r=new List<Vector3>{l[0]};for(int i=1;i<l.Count;i++){int n=Mathf.Max(1,Mathf.RoundToInt((l[i]-l[i-1]).magnitude/step));for(int k=1;k<=n;k++)r.Add(Vector3.Lerp(l[i-1],l[i],k/(float)n));}return r;}
    static void Decals()
    {
        var luck=new System.Random(910);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());var root=Group("Jungle decals",dressing);var chunks=new Dictionary<string,(List<Vector3> v,List<Vector2> uv,List<int> t)>();int cards=0;
        // Within one mesh, later cards lie on top. Nothing hangs over the river bank.
        void Down(float px,float pz,float size,Mark mark,Vector3? along=null,float y=.071f)
        {
            if(Wet(new Vector3(px,0,pz),size*.62f+.5f))return;string key=Mathf.FloorToInt((px+60)/52)+" "+Mathf.FloorToInt((pz+60)/52);if(!chunks.TryGetValue(key,out var c))chunks[key]=c=(new List<Vector3>(),new List<Vector2>(),new List<int>());var f=(along??Quaternion.Euler(0,U(0,360),0)*Vector3.forward).normalized;var x=Vector3.Cross(Vector3.up,f);int k=c.v.Count,m=(int)mark;bool flip=luck.Next(2)==0;cards++;
            foreach(var (a,b) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)}){c.v.Add(new Vector3(px,y,pz)+(x*a+f*b)*size/2);c.uv.Add(new Vector2((m%Across+(flip?-a:a)*.49f+.5f)/Across,(m/Across+b*.49f+.5f)/Across));}c.t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        bool Scar(Vector3 p,float more)=>Mathf.Abs(p.z-61)<5.4f+more&&p.x<94||Mathf.Abs(p.z-54)<5.4f+more&&p.x>113&&p.x<170;Vector3 Any(float x0,float x1,float z0,float z1)=>new Vector3(U(x0,x1),0,U(z0,z1));
        // Large and soft first: moss and damp hollows in the green, worn light and dark on the earth.
        for(int i=0;i<620;i++){var p=Any(-30,236,-4,100);if(OnTrail(p,1.4f)||!OnTrail(p,17)||Scar(p,1))continue;Down(p.x,p.z,U(4.5f,8.5f),i%4==0?Mark.Damp:Mark.Moss);}
        for(int i=0;i<1500;i++){var p=Any(-6,216,14,94);if(!OnTrail(p,-1.1f))continue;Down(p.x,p.z,U(2.6f,5),i%2==0?Mark.Damp:Mark.Dust);}
        // The scar of the crash: furrows along it, burnt patches and pieces of the plane.
        foreach(var line in new[]{L(-70,61,0,62,40,61.5f,70,60,92,58.8f),L(115,56,135,54,156,52,167,50.4f)}){var l=Every(line,2.1f);for(int i=1;i<l.Count;i++){var d=l[i]-l[i-1];for(int k=0;k<4;k++){var p=l[i]+new Vector3(U(-1,1),0,U(-4.6f,4.6f));Down(p.x,p.z,U(3,5.4f),Mark.Furrow,Quaternion.Euler(0,U(-7,7),0)*d);}if(i%2==0){var p=l[i]+new Vector3(U(-1,1),0,U(-5,5));Down(p.x,p.z,U(2.4f,4.6f),luck.Next(3)==0?Mark.Scorch:luck.Next(2)==0?Mark.Scrap:Mark.Pebbles);}}}
        // Trodden earth.
        for(int i=0;i<3000;i++){var p=Any(-6,216,14,94);if(!OnTrail(p,-1.2f))continue;int k=luck.Next(20);var m=k<6?Mark.Pebbles:k<11?Mark.Litter:k<15?Mark.Cracks:k<18?Mark.Roots:Mark.Frond;Down(p.x,p.z,m==Mark.Frond?U(3,4.4f):m==Mark.Roots?U(2.2f,3.4f):U(1.7f,3.2f),m);}
        // Green creeps over every edge, so no path ends in a straight line.
        void Edge(Vector3 p,Vector3 away){int k=luck.Next(10);var q=p+away*U(-.35f,.7f);if(OnTrail(q,-1.5f)||Scar(q,-2))return;Down(q.x,q.z,k<6?U(1.5f,2.6f):U(1.8f,3),k<6?Mark.Tuft:k<8?Mark.Clover:k<9?Mark.Flowers:Mark.Litter,null,.0715f);}
        foreach(var line in Trails){var l=Smooth(line,2);for(int i=1;i<l.Count;i++){var d=l[i]-l[i-1];var s=Vector3.Cross(Vector3.up,d.normalized);int n=Mathf.Max(1,Mathf.RoundToInt(d.magnitude/1.15f));for(int k=0;k<n;k++)foreach(int e in new[]{-1,1})Edge(Vector3.Lerp(l[i-1],l[i],(k+U(0,1))/n)+s*e*2.35f,s*e);}}
        foreach(var c in Clearings){int n=Mathf.RoundToInt((c.rx+c.rz)*3.14f/1.1f);for(int i=0;i<n;i++){float a=i*6.283f/n;var o=new Vector3(Mathf.Sin(a)*c.rx,0,Mathf.Cos(a)*c.rz);Edge(c.c+o,o.normalized);}}
        foreach(var line in new[]{L(-30,61.6f,0,62,40,61.5f,70,60,92,58.8f),L(115,56,135,54,156,52,167,50.4f)}){var l=Every(line,2.4f);for(int i=1;i<l.Count;i++)foreach(int e in new[]{-1,1})for(int k=0;k<2;k++)Edge(l[i]+new Vector3(U(-1,1),0,e*5.4f),Vector3.forward*e);}
        // The jungle floor beside the paths.
        for(int i=0;i<2300;i++){var p=Any(-14,222,4,99);if(OnTrail(p,.6f)||!OnTrail(p,11)||Scar(p,.6f))continue;int k=luck.Next(20);var m=k<7?Mark.Tuft:k<11?Mark.Clover:k<14?Mark.Litter:k<16?Mark.Flowers:k<18?Mark.Frond:Mark.Roots;Down(p.x,p.z,m==Mark.Frond?U(3.4f,5.2f):U(1.7f,3.2f),m);}
        // Dead fronds and roots lie under the palms.
        foreach(var palm in dressing.Find("Palms").Cast<Transform>().Where(q=>OnTrail(q.position,9))){var p=palm.position;Down(p.x,p.z,U(3,4),Mark.Roots);for(int i=0;i<2;i++){float a=U(0,6.283f);var d=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));var q=p+d*U(1.6f,3);Down(q.x,q.z,U(3.2f,5),Mark.Frond,d);}}
        // Wet, stony earth along the river.
        for(float z=-20;z<98;z+=1.7f)foreach(int s in new[]{-1,1}){Down(RiverX(z)+s*U(11.4f,13),z,U(2.2f,3),luck.Next(3)==0?Mark.Pebbles:luck.Next(2)==0?Mark.Damp:Mark.Tuft);}
        // Fires, the engine, the generator and the truck.
        foreach(var (at,r) in new[]{(new Vector3(25,0,57),3f),(new Vector3(150.6f,0,58.6f),3f),(EngineAt,5.4f)})for(int i=0;i<12;i++){float a=U(0,6.283f),far=U(.3f,r);Down(at.x+Mathf.Sin(a)*far,at.z+Mathf.Cos(a)*far,U(2.6f,4.6f),i%5==4?Mark.Scrap:i%5==3?Mark.Oil:Mark.Scorch,null,.072f);}
        foreach(var at in new[]{Generator,new Vector3(176,0,69.4f)})for(int i=0;i<7;i++)Down(at.x+U(-3.4f,3.4f),at.z+U(-3,3),U(2,3.4f),i%3==0?Mark.Pebbles:Mark.Oil,null,.072f);
        // Boots, where the patrols really walk.
        foreach(var post in Posts)for(int i=1;i<post.route.Length;i++){Vector3 a=post.route[i-1],b=post.route[i];float n=Vector3.Distance(a,b);for(float k=1;k<n;k+=2.7f){var p=Vector3.Lerp(a,b,k/n);if(OnTrail(p,-.6f)&&!(p.x>80&&p.x<127&&p.z>48&&p.z<65))Down(p.x+U(-.5f,.5f),p.z+U(-.5f,.5f),2,Mark.Boots,b-a,.0725f);}}
        // The truck came in along the road that is also the way out.
        {var v=new List<Vector3>();var uv=new List<Vector2>();var ix=new List<int>();var l=Smooth(L(300,82,262,81.4f,230,80.3f,206,80.2f,190,80.2f,182,78.6f,177.6f,73),2);foreach(int e in new[]{-1,1}){float far=0;for(int i=0;i<l.Count;i++){if(i>0)far+=Vector3.Distance(l[i-1],l[i]);var f=(l[Mathf.Min(i+1,l.Count-1)]-l[Mathf.Max(i-1,0)]).normalized;var s=Vector3.Cross(Vector3.up,f);var c=l[i]+s*(e*1.5f+.12f*Mathf.Sin(far*.13f));c.y=.0735f;foreach(int q in new[]{-1,1}){v.Add(c+s*q*.31f);uv.Add(new Vector2(q<0?0:1,far/1.1f));}if(i>0){int k=v.Count-4;ix.AddRange(new[]{k,k+2,k+3,k,k+3,k+1});}}}
        var tread=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/CampaignRedesign/ArcaneBreeze/Tyre tread.png");Require(tread!=null,"Tyre tread picture");var g=MeshObject("Tyre marks",root,SaveMesh("KeyboardTyres",v,new[]{ix},uv),Flat("Tyre marks",tread,new Color(1,.94f,.86f,.6f),-46));g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        var sheet=Flat("Jungle decals",DecalSheet(),Color.white,-50);foreach(var old in Directory.GetFiles(Folder,"KeyboardDecals *.asset"))if(!chunks.ContainsKey(Path.GetFileNameWithoutExtension(old).Substring(15)))AssetDatabase.DeleteAsset(old);
        foreach(var (key,c) in chunks.OrderBy(q=>q.Key)){var g=MeshObject("Decals "+key,root,SaveMesh("KeyboardDecals "+key,c.v,new[]{c.t},c.uv),sheet);g.isStatic=false;var r=g.GetComponent<Renderer>();r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;}
        File.WriteAllText(Evidence+"/decals.txt",chunks.Count+" meshes, "+cards+" cards, "+chunks.Sum(c=>c.Value.t.Count/3)+" triangles");Surfaces();
    }
    static void Surfaces()
    {
        var grass=Facets("Grass texture",9,.90f,1,2600,0,31);var soil=Facets("Path texture",17,.84f,.92f,0,1500,32);var torn=Facets("Torn earth texture",22,.74f,.84f,0,2200,33,3);var stone=Facets("Stone texture",8,.80f,.80f,0,900,34);
        void Lay(Transform from,Func<Vector3,Vector2> place){foreach(var f in from.GetComponentsInChildren<MeshFilter>()){var m=f.sharedMesh;if(m==null||!AssetDatabase.GetAssetPath(m).StartsWith(Folder))continue;m.uv=m.vertices.Select(place).ToArray();EditorUtility.SetDirty(m);}}
        var ground=dressing.Find("Ground picture");Lay(ground,p=>new Vector2(p.x,p.z)/8);Lay(ground.Find("River bank"),p=>new Vector2(p.z,p.y*1.3f)/5);Lay(dressing.Find("Cliffs/Cliff"),p=>new Vector2(p.x,p.y+p.z*.7f)/16);
        var step=dressing.Find("River").GetComponentsInChildren<MeshFilter>().First(f=>f.name=="Stone").sharedMesh;step.uv=step.vertices.Select(p=>new Vector2(p.x,p.z+p.y)*.42f).ToArray();EditorUtility.SetDirty(step);
        // The pictures are a little darker than white: the colour makes up for it.
        void Put(Texture2D t,float lift,params string[] names){foreach(var n in names){var m=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/"+n+".mat");Require(m!=null,"Material "+n);m.SetTexture("_BaseMap",t);var c=m.color*lift;c.a=1;m.color=c;EditorUtility.SetDirty(m);}}
        Put(grass,1.16f,"Grass","Leafy","Light grass");Put(soil,1.08f,"Earth","Path");Put(torn,1.14f,"Scar","Dark scar","Bank");Put(stone,1.12f,"Stepping stone","Cliff light","Cliff dark","Cliff grass");
    }
}
