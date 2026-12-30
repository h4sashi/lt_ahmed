using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using LtAhmed.Progression;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// Drawing helpers of the PERFORMANCE REVIEW PANIC builder, the same as in the level before it.
public static partial class PanicReconstruction
{
    static Material poolLight,beam;static Mesh coneMesh,cardMesh;const string March="Assets/Model/Y Bot@Walk With Rifle.fbx";
    static bool Within(float x,float z,float x0,float z0,float x1,float z1)=>x>=x0&&x<=x1&&z>=z0&&z<=z1;
    static void Missing()
    {
        var told=new System.Text.StringBuilder();int found=0;foreach(var t in All<Transform>()){int n=GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);if(n==0)continue;found+=n;told.AppendLine(n+" "+Hierarchy(t));GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);}File.WriteAllText(Evidence+"/missing-components.txt",found+" missing scripts taken off\n"+told);
    }
    static Material Steel()=>Material("Dark steel",new Color(.23f,.26f,.30f));
    static Material Concrete()=>Material("Pale concrete",new Color(.47f,.50f,.50f));
    static GameObject Shape(string name,Transform parent,List<Vector3> v,List<int> t,Material m,List<Vector2> uv=null,bool shadows=false){var g=MeshObject(name,parent,SaveMesh("Panic "+name,v,new[]{t},uv),m);if(!shadows)g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return g;}
    static Transform Hard(string name,Vector3 centre,Vector3 size,float yaw=0,Transform parent=null){var g=Group(name,parent??solid);g.SetPositionAndRotation(centre,Quaternion.Euler(0,yaw,0));g.gameObject.AddComponent<BoxCollider>().size=size;return g;}
    static Transform Round(string name,float x,float z,float r){var g=Group(name,solid);g.position=new Vector3(x,0,z);var c=g.gameObject.AddComponent<CapsuleCollider>();c.radius=r;c.height=60;return g;}
    static void Quad(List<Vector3> v,List<int> t,List<Vector2> uv,float x0,float z0,float x1,float z1,float y,float tile){int k=v.Count;foreach(var (x,z) in new[]{(x0,z0),(x0,z1),(x1,z1),(x1,z0)}){v.Add(new Vector3(x,y,z));uv?.Add(new Vector2(x,z)/tile);}t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});}
    static GameObject Slab(string name,float x0,float z0,float x1,float z1,float y,float tile,Material m){var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();Quad(v,t,uv,x0,z0,x1,z1,y,tile);return Shape(name,dressing,v,t,m,uv);}
    static void RoundVeil(string name,float x,float z,float r,float high,IEnumerable<Renderer> rs){var s=Group("Camera volume / "+name,world);s.position=new Vector3(x,0,z);var e=Occlude(s,new Bounds(Vector3.up*high/2,new Vector3(r*2,high,r*2)),rs,null);e.parts=new[]{(.96f,.36f),(.72f,.72f),(.36f,.96f)}.Select(p=>new Bounds(Vector3.up*high/2,new Vector3(p.Item1*r*2,high,p.Item2*r*2))).ToArray();}
    static GameObject Centred(string prefab,float x,float z,float yaw,float scale){var g=Prop(prefab,dressing,Vector3.zero,yaw,scale,false);var b=Bounds(g);g.transform.position+=new Vector3(x-b.center.x,-b.min.y,z-b.center.z);return g;}
    static Texture2D Mottled(string name,Color a,Color b,float joints,int seed)
    {
        const int n=512;string path=Folder+"/"+Safe(name)+".png";
        // The picture depends only on these values: the same values, the same file.
        string note="Library/PanicRecovery/"+Safe(name)+".key",key=a+"|"+b+"|"+joints+"|"+seed;if(File.Exists(path)&&File.Exists(note)&&File.ReadAllText(note)==key){var made=AssetDatabase.LoadAssetAtPath<Texture2D>(path);if(made!=null)return made;}
        var t=new Texture2D(n,n,TextureFormat.RGB24,false);float N(float x,float y,int f){float u=x*f,w=y*f;int i=(int)u,j=(int)w;float s=u-i,q=w-j;s=s*s*(3-2*s);q=q*q*(3-2*q);float R0(int p,int r){p=(p%f+f)%f;r=(r%f+f)%f;return Mathf.Repeat(Mathf.Sin((p*127.1f+r*311.7f+seed*17.3f+f*3.1f))*43758.55f,1);}return Mathf.Lerp(Mathf.Lerp(R0(i,j),R0(i+1,j),s),Mathf.Lerp(R0(i,j+1),R0(i+1,j+1),s),q);}
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){float u=x/(float)n,w=y/(float)n;float k=N(u,w,5)*.45f+N(u,w,11)*.3f+N(u,w,29)*.15f+N(u,w,90)*.1f;k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,.72f,k));var c=Color.Lerp(a,b,k);if(joints>0){float g=Mathf.Min(Mathf.Repeat(u*joints,1),Mathf.Repeat(w*joints,1));if(g<.018f)c*=.62f;}t.SetPixel(x,y,c);}
        t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var i2=(TextureImporter)AssetImporter.GetAtPath(path);i2.wrapMode=TextureWrapMode.Repeat;i2.anisoLevel=4;i2.mipmapEnabled=true;i2.SaveAndReimport();File.WriteAllText(note,key);return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Wet(string name,Texture2D t,float shine,Color? tint=null){var m=Material(name,tint??Color.white);m.SetTexture("_BaseMap",t);m.SetFloat("_Smoothness",shine);EditorUtility.SetDirty(m);return m;}
    static Transform Spot(string name,Vector3 at){var t=Group("Light place / "+name,world);t.position=at;return t;}
    static LightZone Zone(string name,Vector3 at,float r){var g=Group("Light zone / "+name,world);g.position=at;g.gameObject.layer=2;var c=g.gameObject.AddComponent<SphereCollider>();c.radius=r;c.isTrigger=true;return g.gameObject.AddComponent<LightZone>();}
    static LightZone BoxZone(string name,Vector3 at,Vector2 size,float yaw){var g=Group("Light zone / "+name,world);g.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));g.gameObject.layer=2;var c=g.gameObject.AddComponent<BoxCollider>();c.size=new Vector3(size.x,2,size.y);c.isTrigger=true;return g.gameObject.AddComponent<LightZone>();}
    static Material Additive(string name,Texture2D t,Color c){var m=Material(name,c,true,true);m.SetTexture("_BaseMap",t);ArcaneReconstruction.SeeThrough(m);m.SetFloat("_Blend",2);m.SetFloat("_DstBlend",(float)BlendMode.One);m.SetFloat("_QueueOffset",-30);m.renderQueue=(int)RenderQueue.Transparent-30;EditorUtility.SetDirty(m);return m;}
    static void LightPictures()
    {
        poolLight=Additive("Light pool",Painted("Light pool",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),.9f)*Mathf.Clamp01((1-r)*5);}),new Color(1,.70f,.34f,.42f));beam=Additive("Light beam",Painted("Light beam",8,64,(x,y)=>Mathf.Pow(y,1.6f)*Mathf.Clamp01((1-y)*12+.4f)),new Color(1,.78f,.46f,.16f));
        var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();for(int i=0;i<=20;i++){float a=i*Mathf.PI/10;v.Add(new Vector3(Mathf.Sin(a),0,Mathf.Cos(a)));uv.Add(new Vector2(.5f,0));v.Add(new Vector3(Mathf.Sin(a)*.07f,1,Mathf.Cos(a)*.07f));uv.Add(new Vector2(.5f,1));if(i>0){int k=i*2;t.AddRange(new[]{k-2,k-1,k+1,k-2,k+1,k});}}coneMesh=SaveMesh("PanicLightCone",v,new[]{t},uv);cardMesh=SaveMesh("PanicCard",new List<Vector3>{new Vector3(-1,0,-1),new Vector3(-1,0,1),new Vector3(1,0,1),new Vector3(1,0,-1)},new[]{new List<int>{0,1,2,0,2,3}},new List<Vector2>{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
    }
    static GameObject PoolAt(Transform root,Vector3 at,float rx,float rz,Material m=null,float yaw=0){var g=MeshObject("Light pool",root,cardMesh,m??poolLight);g.transform.SetPositionAndRotation(new Vector3(at.x,.075f,at.z),Quaternion.Euler(0,yaw,0));g.transform.localScale=new Vector3(rx,1,rz);g.isStatic=false;g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;return g;}
    static void Note(string name,Vector3 at,Vector2 size,float yaw,string words,float letters,Color paper){Box(name,dressing,at,new Vector3(size.x,.03f,size.y),Material("Paper "+ColorUtility.ToHtmlStringRGB(paper),paper),false,yaw);if(words!=null)Words(words,dressing,at+Vector3.up*.03f,Quaternion.Euler(90,yaw,0),size*.94f,letters,new Color(.15f,.12f,.1f));}
    static Texture2D Painted(string name,int w,int h,Func<float,float,float> alpha)
    {
        string path=Folder+"/"+Safe(name)+".png";var t=new Texture2D(w,h,TextureFormat.RGBA32,false);for(int y=0;y<h;y++)for(int x=0;x<w;x++)t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(alpha((x+.5f)/w,(y+.5f)/h))));t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
        var i=(TextureImporter)AssetImporter.GetAtPath(path);i.wrapMode=TextureWrapMode.Clamp;i.alphaIsTransparency=true;i.mipmapEnabled=true;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Water(string name,Texture2D picture)
    {
        string path=Folder+"/"+Safe(name)+".mat";var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");Require(shader!=null,"Particle shader");var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;m.SetTexture("_BaseMap",picture);m.SetColor("_BaseColor",Color.white);m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_SrcBlendAlpha",1);m.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);m.SetOverrideTag("RenderType","Transparent");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=(int)RenderQueue.Transparent;EditorUtility.SetDirty(m);return m;
    }
    static ParticleSystem Drops(string name,Transform root,Material m,int most,Color color,float grow)
    {
        var p=Group(name,root).gameObject.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=p.main;main.loop=true;main.startSpeed=0;main.maxParticles=most;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=color;main.playOnAwake=true;var e=p.emission;e.enabled=false;var s=p.shape;s.enabled=false;
        var size=p.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,grow),new Keyframe(.5f,.8f),new Keyframe(1,1)));var fade=p.colorOverLifetime;fade.enabled=true;var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.75f,.35f),new GradientAlphaKey(0,1)});fade.color=g;
        var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return p;
    }
    static Texture2D Taken(string from,string name)
    {
        string to=Folder+"/"+Safe(name)+".png";if(!File.Exists(to)){Require(File.Exists(from),"Picture "+from);Require(AssetDatabase.CopyAsset(from,to),"Copied "+from);}return AssetDatabase.LoadAssetAtPath<Texture2D>(to);
    }
    static Material Flat(string name,Texture2D t,Color tint,int offset){var m=Material(name,tint);m.SetTexture("_BaseMap",t);ArcaneReconstruction.SeeThrough(m);m.SetFloat("_QueueOffset",offset);m.renderQueue=(int)RenderQueue.Transparent+offset;return m;}
    static readonly Color PaperC=new Color(.886f,.855f,.776f),InkC=new Color(.15f,.14f,.14f),SoftInk=new Color(.44f,.41f,.36f),RedInk=new Color(.58f,.15f,.09f),PatchGreen=new Color(.18f,.227f,.20f),PatchGold=new Color(.77f,.69f,.49f),PatchPale=new Color(.89f,.84f,.68f);
    static RectTransform Card(Transform parent,string name,Vector2 min,Vector2 max,Color color,float turn=0){var g=new GameObject(name,typeof(RectTransform),typeof(Image));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;r.localRotation=Quaternion.Euler(0,0,turn);var i=g.GetComponent<Image>();i.color=color;i.raycastTarget=false;return r;}
    static TMP_Text Line(Transform parent,string text,Vector2 min,Vector2 max,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.Left){var g=new GameObject("Text / "+text.Split('\n')[0],typeof(RectTransform),typeof(TextMeshProUGUI));g.transform.SetParent(parent,false);var l=g.GetComponent<TMP_Text>();l.font=font;l.fontSize=size;l.text=text;l.color=color;l.alignment=align;l.raycastTarget=false;l.fontStyle=FontStyles.Bold;l.enableWordWrapping=false;l.rectTransform.anchorMin=min;l.rectTransform.anchorMax=max;l.rectTransform.offsetMin=l.rectTransform.offsetMax=Vector2.zero;return l;}
    static void Stroke(Transform parent,Vector2 size,Vector2 a,Vector2 b,float w,Color c){var r=Card(parent,"Stroke",Vector2.zero,Vector2.zero,c);var pa=Vector2.Scale(a,size);var pb=Vector2.Scale(b,size);r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=(pa+pb)/2;r.sizeDelta=new Vector2((pb-pa).magnitude+w*.6f,w);r.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(pb.y-pa.y,pb.x-pa.x)*Mathf.Rad2Deg);}
    static RawImage Picture(Transform parent,string name,Texture t,Vector2 min,Vector2 max){var g=new GameObject(name,typeof(RectTransform),typeof(RawImage));g.transform.SetParent(parent,false);var r=(RectTransform)g.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var i=g.GetComponent<RawImage>();i.texture=t;i.raycastTarget=false;return i;}
    static Texture2D Store(string name,Texture2D t){string path=Folder+"/"+Safe(name)+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);var i=(TextureImporter)AssetImporter.GetAtPath(path);i.wrapMode=TextureWrapMode.Clamp;i.alphaIsTransparency=true;i.mipmapEnabled=true;i.npotScale=TextureImporterNPOTScale.None;i.maxTextureSize=1024;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
    static Color Aged(float x,float y,Color c,int seed){var luck=new System.Random(seed);float k=1;for(int i=0;i<16;i++){float sx=(float)luck.NextDouble(),sy=(float)luck.NextDouble(),r=.02f+(float)luck.NextDouble()*.04f;if(new Vector2(x-sx,(y-sy)*.8f).magnitude<r)k*=.965f;}c.r*=k;c.g*=k;c.b*=k;return c;}
    static GameObject Torch(NPCController g)
    {
        var light=Additive("Torch beam",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light beam.png"),new Color(1,.93f,.72f,.34f));var spot=Additive("Torch pool",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png"),new Color(1,.92f,.70f,.42f));
        var root=Group("Torch",g.transform);root.position=g.transform.position;root.rotation=g.transform.rotation;float s=1/g.transform.lossyScale.y;root.localScale=Vector3.one*s;var hand=new Vector3(.45f,2.1f,.7f);var end=new Vector3(0,.35f,9.4f);var cone=MeshObject("Beam",root,coneMesh,light);cone.transform.localPosition=end;cone.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(hand-end).normalized);cone.transform.localScale=new Vector3(2.5f,(hand-end).magnitude,1.5f);
        var pool=MeshObject("Pool",root,cardMesh,spot);pool.transform.localPosition=new Vector3(0,.09f,7);pool.transform.localScale=new Vector3(3,1,4.2f);var head=Box("Lens",root,hand,new Vector3(.2f,.2f,.3f),Glow("Headlight",new Color(1,.96f,.82f),3.4f));foreach(var r in root.GetComponentsInChildren<Renderer>()){r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.gameObject.isStatic=false;}return root.gameObject;
    }
    static void BuildEye(Transform root,PanicSite site)
    {
        float Lid(float x,float k)=>k*(1-Mathf.Pow(Mathf.Abs(x-.5f)/.44f,2));float Edge(float d)=>Mathf.Clamp01(1-Mathf.Abs(d)*26);
        var open=Painted("Eye open",128,128,(x,y)=>{float d=y-.5f,l=Lid(x,.24f);if(l<-.01f)return 0;float r=new Vector2(x-.5f,d).magnitude;return Mathf.Max(Mathf.Max(Edge(d-l),Edge(d+l)),Mathf.Abs(d)<l?Mathf.Clamp01((.15f-r)*40)*(1-Mathf.Clamp01((.055f-r)*60)):0);});var shut=Painted("Eye shut",128,128,(x,y)=>{float d=y-.5f,l=Lid(x,.17f),a=l>-.01f?Edge(d+l):0;foreach(float q in new[]{.22f,.36f,.5f,.64f,.78f}){float ly=.5f-Lid(q,.17f);var from=new Vector2(q,ly);var to=from+new Vector2((q-.5f)*.32f,-.13f);var e=to-from;float k=Mathf.Clamp01(Vector2.Dot(new Vector2(x,y)-from,e)/e.sqrMagnitude);a=Mathf.Max(a,Mathf.Clamp01(1.4f-(new Vector2(x,y)-from-e*k).magnitude*36));}return a;});
        var c=Overlay("Light and dark / eye",root,out var unused,null);Object.DestroyImmediate(unused.transform.parent.gameObject);c.sortingOrder=58;var plate=Card(c.transform,"Plate",new Vector2(.018f,.60f),new Vector2(.074f,.70f),new Color(.03f,.055f,.08f,.62f));var fit=Picture(plate,"Eye",open,new Vector2(.06f,.06f),new Vector2(.94f,.94f));foreach(var g in c.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;site.eyeCanvas=c;site.eye=fit;site.eyeOpen=open;site.eyeShut=shut;c.gameObject.SetActive(false);
    }
    static RectTransform Insert(MissionClosingSequence s,string name,Vector2 min,Vector2 max,string text,double start,double length)
    {
        var p=new GameObject(name,typeof(RectTransform),typeof(Image));p.transform.SetParent(s.overlay.transform,false);var r=(RectTransform)p.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;var back=p.GetComponent<Image>();back.color=new Color(.03f,.12f,.15f,.95f);back.raycastTarget=false;
        if(text!=null){var c=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));c.transform.SetParent(p.transform,false);var l=c.GetComponent<TMP_Text>();l.font=font;l.fontSize=36;l.text=text;l.color=new Color(.62f,.94f,1);l.alignment=TextAlignmentOptions.Center;l.raycastTarget=false;l.rectTransform.anchorMin=Vector2.zero;l.rectTransform.anchorMax=Vector2.one;l.rectTransform.offsetMin=new Vector2(20,12);l.rectTransform.offsetMax=new Vector2(-20,-12);}
        if(length>0)Between(s.director,p,start,length);return r;
    }
    static Animator Soldier(int n,Transform parent,Vector3 at,float yaw)
    {
        var models=Resources.Load<EnemyModelCatalog>(EnemyModelCatalog.ResourcePath).models.Where(m=>m!=null&&m.model!=null).ToArray();var source=models[n%models.Length].model;var go=(GameObject)PrefabUtility.InstantiatePrefab(source,parent)??Object.Instantiate(source,parent);assets.Add(AssetDatabase.GetAssetPath(source));var a=go.GetComponentInChildren<Animator>();a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;CharacterVisualScale.FitStanding(go.transform,a,go.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);go.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));go.name="Soldier "+(n+1);var held=crew[0].GetComponent<Weapon>().origin.parent;var grip=models[n%models.Length];var rifle=Object.Instantiate(held.gameObject,a.GetBoneTransform(HumanBodyBones.RightHand),false).transform;rifle.name="Rifle";rifle.localPosition=grip.riflePosition;rifle.localRotation=grip.rifleRotation;rifle.localScale=grip.rifleScale;rifle.gameObject.SetActive(true);foreach(var q in rifle.GetComponentsInChildren<Behaviour>(true))if(!(q is Animator))q.enabled=false;foreach(var q in rifle.GetComponentsInChildren<ParticleSystem>(true))q.gameObject.SetActive(false);foreach(var q in go.GetComponentsInChildren<Transform>(true))q.gameObject.layer=0;foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var s in go.GetComponentsInChildren<SkinnedMeshRenderer>())s.updateWhenOffscreen=true;return a;
    }
    static float Pace(Animator hero,string path)
    {
        var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));var copy=Object.Instantiate(hero.gameObject);var a=copy.GetComponent<Animator>();copy.SetActive(true);var graph=PlayableGraph.Create("Pace");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var play=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);play.SetApplyFootIK(true);UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Pace",a).SetSourcePlayable(play);a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;var bones=new[]{a.GetBoneTransform(HumanBodyBones.LeftFoot),a.GetBoneTransform(HumanBodyBones.RightFoot)};
        const int n=120;float dt=clip.length/n;var last=new Vector3[2];var speeds=new List<float>();for(int i=0;i<=n;i++){play.SetTime(i*dt);graph.Evaluate();var at=bones.Select(b=>copy.transform.InverseTransformPoint(b.position)*copy.transform.lossyScale.y).ToArray();if(i>0){int k=at[0].y<at[1].y?0:1;speeds.Add((last[k].z-at[k].z)/dt);}last=at;}
        graph.Destroy();Object.DestroyImmediate(copy);speeds.Sort();float mid=speeds[speeds.Count/2];Require(mid>.1f,"The walk clip shows no pace: "+mid);File.WriteAllText(Evidence+"/pace.txt",clip.length+" s; "+string.Join(" ",speeds.Where((_,i)=>i%10==0).Select(q=>q.ToString("F2"))));return mid/(hero.humanScale*hero.transform.lossyScale.y);
    }
    static PlayableCharacterCatalog.Entry[] roster;
    static void Cast(string id){var c=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);if(id==null){if(roster!=null)c.characters=roster;roster=null;return;}roster??=c.characters;c.characters=roster.Where(q=>q.id==id).ToArray();Require(c.characters.Length==1,"Character "+id);}
    static float Seen(Vector3 at)
    {
        float top=0;string what="";foreach(var f in world.GetComponentsInChildren<MeshFilter>())
        {
            var r=f.GetComponent<Renderer>();if(f.sharedMesh==null||r==null||!r.enabled||f.name=="Light pool"||f.name=="Papers"||r.bounds.min.y>.2f)continue;var b=r.bounds;if(at.x<b.min.x-.3f||at.x>b.max.x+.3f||at.z<b.min.z-.3f||at.z>b.max.z+.3f)continue;var v=f.sharedMesh.vertices.Select(q=>f.transform.TransformPoint(q)).ToArray();var t=f.sharedMesh.triangles;
            foreach(var o in new[]{Vector2.zero,new Vector2(.25f,0),new Vector2(-.25f,0),new Vector2(0,.25f),new Vector2(0,-.25f)}){var p=new Vector2(at.x,at.z)+o;for(int i=0;i<t.Length;i+=3){var A=v[t[i]];var B=v[t[i+1]];var C=v[t[i+2]];float d=(B.z-C.z)*(A.x-C.x)+(C.x-B.x)*(A.z-C.z);if(Mathf.Abs(d)<1e-7f)continue;float a=((B.z-C.z)*(p.x-C.x)+(C.x-B.x)*(p.y-C.z))/d,c=((C.z-A.z)*(p.x-C.x)+(A.x-C.x)*(p.y-C.z))/d;if(a<0||c<0||a+c>1)continue;float y=a*A.y+c*B.y+(1-a-c)*C.y;if(y<.2f&&y>top){top=y;what=f.name;}}}
        }
        File.AppendAllText(Evidence+"/feet.txt",at.ToString("F1")+" stands on "+what+" at "+top.ToString("F3")+"\n");return top+.004f;
    }
}
