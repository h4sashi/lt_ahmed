using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using LtAhmed.Missions;
using LtAhmed.Progression;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// Building blocks shared by the parts of this builder: meshes, props, cutscene tracks, navigation and test helpers.
public static partial class VeinReconstruction
{
    const float F=1.9f;
    const string Shared="Assets/CampaignRedesign/LarynxLabyrinth/";

    // ---- Small building blocks
    static Material Material(string name,Color color,bool unlit=false,bool twoSided=false,float glow=0)
    {
        var path=Folder+"/"+Safe(name)+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.08f);if(twoSided)m.SetFloat("_Cull",0);if(glow>0){m.EnableKeyword("_EMISSION");m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;m.SetColor("_EmissionColor",color*glow);}EditorUtility.SetDirty(m);return m;
    }
    static Material SharedMaterial(string name){var m=AssetDatabase.LoadAssetAtPath<Material>(Shared+name+".mat");Require(m!=null,"Shared material "+name);return m;}
    static Mesh SharedMesh(string name){var m=AssetDatabase.LoadAssetAtPath<Mesh>(Shared+name+".asset");Require(m!=null,"Shared mesh "+name);return m;}
    static Mesh SaveMesh(string name,List<Vector3> vs,List<int>[] ts,List<Vector2> uv=null)
    {
        var path=Folder+"/"+Safe(name)+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);bool create=saved==null;if(create)saved=new Mesh{name=name};
        saved.Clear();saved.indexFormat=vs.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;saved.SetVertices(vs);if(uv!=null)saved.SetUVs(0,uv);saved.subMeshCount=ts.Length;for(int i=0;i<ts.Length;i++)saved.SetTriangles(ts[i],i);saved.RecalculateNormals();saved.RecalculateBounds();saved.UploadMeshData(false);
        if(create)AssetDatabase.CreateAsset(saved,path);else EditorUtility.SetDirty(saved);return saved;
    }
    static GameObject MeshObject(string name,Transform parent,Mesh mesh,params Material[] materials){var go=Group(name,parent).gameObject;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterials=materials;go.isStatic=true;return go;}
    static GameObject Box(string name,Transform parent,Vector3 center,Vector3 size,Material material,bool collide=false,float yaw=0)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=center;go.transform.localScale=size;go.transform.localRotation=Quaternion.Euler(0,yaw,0);go.GetComponent<Renderer>().sharedMaterial=material;if(!collide)Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;return go;
    }
    // Faces outwards, so slabs are lit from above.
    static void Cube(List<Vector3> v,List<int> t,Vector3 c,Vector3 s)
    {
        foreach(var n in new[]{Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back}){var a=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up;var b=Vector3.Cross(n,a);int k=v.Count;foreach(var (x,y) in new[]{(-1,-1),(-1,1),(1,1),(1,-1)})v.Add(c+Vector3.Scale(n+a*x+b*y,s*.5f));t.AddRange(new[]{k,k+2,k+1,k,k+3,k+2});}
    }
    static TextMeshPro Words(string text,Transform parent,Vector3 position,Quaternion rotation,Vector2 size,float fontSize,Color color)
    {
        var go=Group("Text / "+text.Split('\n')[0],parent);var t=go.gameObject.AddComponent<TextMeshPro>();t.font=font;t.text=text;t.fontSize=fontSize;t.alignment=TextAlignmentOptions.Center;t.color=color;t.fontStyle=FontStyles.Bold;t.rectTransform.sizeDelta=size;t.enableWordWrapping=false;t.transform.SetPositionAndRotation(position,rotation);return t;
    }
    static readonly List<MissionOccluders.Entry> occluders=new List<MissionOccluders.Entry>();
    static MissionOccluders.Entry Occlude(Transform space,Bounds volume,IEnumerable<Renderer> shell,GameObject outline)
    {
        var rs=shell.Where(r=>r!=null).ToArray();foreach(var r in rs)r.gameObject.isStatic=false;var e=new MissionOccluders.Entry{space=space,volume=volume,shell=rs,outline=outline};occluders.Add(e);return e;
    }
    static GameObject Low(Transform root,Material m,params (Vector3 c,Vector3 s)[] parts)
    {
        var low=Group("Low outline while the camera looks through",root);foreach(var (c,s) in parts){var b=Box("Edge",low,c,s,m);b.isStatic=false;b.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}low.gameObject.SetActive(false);return low.gameObject;
    }
    const string BaseScene="Library/VeinRecovery/user-base.unity",BuiltHash="Library/VeinRecovery/last-build.sha";
    static string Hash(string path){using var s=System.Security.Cryptography.SHA256.Create();return BitConverter.ToString(s.ComputeHash(File.ReadAllBytes(path)));}
    // Every build starts again from the scene as the user left it, and refuses if anyone else changed the file since.
    static void RestoreBase()
    {
        var now=Hash(ScenePath);Require(now==Hash(BaseScene)||File.Exists(BuiltHash)&&File.ReadAllText(BuiltHash)==now,"The Vein Voyage scene was changed outside this builder; nothing was overwritten.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);File.Copy(BaseScene,ScenePath,true);AssetDatabase.ImportAsset(ScenePath,ImportAssetOptions.ForceUpdate);Open();
    }
    static Transform Named(string name)=>All<Transform>().Where(t=>t.name==name).OrderBy(t=>t.childCount).Last();
    static readonly List<NPCController> crew=new List<NPCController>();
    static Transform missionRoot;
    static Transform environment,legacy,walls,veils;
    static float ToLine(Vector3 p,Vector3[] line){float best=1e9f;for(int i=1;i<line.Length;i++){var a=line[i-1];var d=line[i]-a;float t=Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);best=Mathf.Min(best,Vector3.Distance(p,a+d*t));}return best;}
    static List<Vector3> Smooth(Vector3[] p,int times){var q=p.ToList();for(int k=0;k<times;k++){var next=new List<Vector3>{q[0]};for(int i=0;i+1<q.Count;i++){next.Add(Vector3.Lerp(q[i],q[i+1],.25f));next.Add(Vector3.Lerp(q[i],q[i+1],.75f));}next.Add(q[q.Count-1]);q=next;}return q;}
    static Material Glow(string name,Color c,float k){var m=Material(name,c,true);m.SetColor("_BaseColor",c*k);return m;}
    static Transform LogAcross(Vector3 at,float length,float yaw,float thick,bool collide=true)
    {
        var v=new List<Vector3>();var t=new[]{new List<int>(),new List<int>()};int n=7;Vector3 P0(int j,float x){float a=j*2*Mathf.PI/n;return new Vector3(x,thick/2+Mathf.Cos(a)*thick/2,Mathf.Sin(a)*thick/2);}void Tri(int s,Vector3 a,Vector3 b,Vector3 c){int k=v.Count;v.Add(a);v.Add(b);v.Add(c);t[s].AddRange(new[]{k,k+1,k+2});}
        for(int j=0;j<n;j++){Vector3 a=P0(j,-length/2),b=P0(j+1,-length/2),c=P0(j,length/2),d=P0(j+1,length/2);Tri(0,a,c,d);Tri(0,a,d,b);Tri(1,new Vector3(-length/2,thick/2,0),a,b);Tri(1,new Vector3(length/2,thick/2,0),d,c);}
        var root=Group("Fallen log",solid);root.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));MeshObject("Log",root,SaveMesh("VeinLog"+length+"x"+thick,v,t),Material("Bark",new Color(.30f,.20f,.16f),false,true),Material("Cut wood",new Color(.62f,.47f,.31f),false,true));if(collide){var c=root.gameObject.AddComponent<BoxCollider>();c.center=Vector3.up*thick/2;c.size=new Vector3(length,thick,thick);}return root;
    }
    static GameObject Stone(Vector3 at,float s,bool collide,Color color)
    {
        var g=Prop(Pick("Military/SM_Env_Rock_03","Military/SM_Env_Rock_05","Military/SM_Env_Rock_06"),collide?solid:dressing,at,dice.Next(360),1,false);var b=Bounds(g);float k=s/Mathf.Max(b.size.x,b.size.z);g.transform.localScale=new Vector3(k,k*R(.8f,1.1f),k);b=Bounds(g);g.transform.position+=new Vector3(at.x-b.center.x,at.y-.1f*s-b.min.y,at.z-b.center.z);foreach(var q in g.GetComponentsInChildren<Renderer>())q.sharedMaterials=q.sharedMaterials.Select(_=>Material("Stone "+ColorUtility.ToHtmlStringRGB(color),color)).ToArray();if(collide){var box=g.AddComponent<BoxCollider>();b=Bounds(g);box.center=g.transform.InverseTransformPoint(b.center);box.size=Vector3.one*s*.72f/k;}return g;
    }
    static Vector3[] ball;static int[] ballFaces;
    static void Sphere()
    {
        float g=(1+Mathf.Sqrt(5))/2;var v=new List<Vector3>();foreach(var (x,y,z) in new[]{(-1f,g,0f),(1,g,0),(-1,-g,0),(1,-g,0),(0,-1,g),(0,1,g),(0,-1,-g),(0,1,-g),(g,0,-1),(g,0,1),(-g,0,-1),(-g,0,1)})v.Add(new Vector3(x,y,z).normalized);var f=new[]{0,11,5,0,5,1,0,1,7,0,7,10,0,10,11,1,5,9,5,11,4,11,10,2,10,7,6,7,1,8,3,9,4,3,4,2,3,2,6,3,6,8,3,8,9,4,9,5,2,4,11,6,2,10,8,6,7,9,8,1};
        var o=new List<int>();var known=new Dictionary<(int,int),int>();int Mid(int a,int b){var k=(Mathf.Min(a,b),Mathf.Max(a,b));if(known.TryGetValue(k,out int m))return m;v.Add(((v[a]+v[b])/2).normalized);return known[k]=v.Count-1;}for(int i=0;i<60;i+=3){int a=f[i],b=f[i+1],c=f[i+2],d=Mid(a,b),e=Mid(b,c),h=Mid(c,a);o.AddRange(new[]{a,d,h,b,e,d,c,h,e,d,e,h});}ball=v.ToArray();ballFaces=o.ToArray();
    }
    // ---- Moonlight everywhere; warm light only where people are.
    static GameObject P(string name,float x,float z,float yaw=0,float scale=F,bool collide=true)
    {
        // Centred on its own bounds, because several of these models have a pivot at one end.
        var g=Prop(name,collide?solid:dressing,Vector3.zero,0,scale,collide);var b=Bounds(g);var turn=Quaternion.Euler(0,yaw,0);var o=g.transform.position-new Vector3(b.center.x,0,b.center.z);g.transform.SetPositionAndRotation(new Vector3(x,H(x,z),z)+turn*o,turn*g.transform.rotation);
        if(name.Contains("Satelite_Dish")){var c=g.GetComponent<BoxCollider>();c.size=new Vector3(c.size.x*.5f,c.size.y,c.size.z);b.size=new Vector3(b.size.x*.5f,b.size.y,b.size.z);}if(collide&&b.size.y>3.4f){bool thin=name.Contains("LightPole");var root=Group("Camera volume / "+name,veils);root.SetPositionAndRotation(new Vector3(x,H(x,z),z),turn);if(!thin)Occlude(root,new Bounds(new Vector3(0,b.size.y/2,0),b.size),g.GetComponentsInChildren<Renderer>(),Low(root,Material("Cut prop",new Color(.36f,.31f,.29f)),(new Vector3(0,.35f,0),new Vector3(b.size.x,.7f,b.size.z))));}
        if(name.Contains("LightPole")){var c=g.GetComponent<BoxCollider>();c.size=new Vector3(.6f,c.size.y,.6f);c.center=g.transform.InverseTransformPoint(new Vector3(x,H(x,z)+c.size.y/2,z));}
        return g;
    }
    static GameObject On(string name,GameObject under,Vector2 offset,float yaw=0,float scale=F){var b=Bounds(under);return Prop(name,dressing,new Vector3(b.center.x+offset.x,b.max.y+.005f,b.center.z+offset.y),yaw,scale,false);}
    static void Veil(GameObject g){var b=Bounds(g);var root=Group("Camera volume / "+g.name,veils);root.position=new Vector3(b.center.x,b.min.y,b.center.z);Occlude(root,new Bounds(Vector3.up*b.size.y/2,b.size),g.GetComponentsInChildren<Renderer>(),null);}
    static readonly System.Random dice=new System.Random(41);static float R(float a,float b)=>Mathf.Lerp(a,b,(float)dice.NextDouble());static T Pick<T>(params T[] a)=>a[dice.Next(a.Length)];
    static Light Lamp(string name,Vector3 at,Color color,float intensity,float range,bool spot=false,float angle=110)
    {
        var l=Group(name,world).gameObject.AddComponent<Light>();l.transform.position=at;l.type=spot?LightType.Spot:LightType.Point;if(spot){l.transform.rotation=Quaternion.Euler(90,0,0);l.spotAngle=angle;l.innerSpotAngle=angle*.35f;}l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;return l;
    }
    static void Bulb(Vector3 at,float power,float range){Box("Lamp pole",dressing,new Vector3(at.x,at.y/2,at.z),new Vector3(.16f,at.y,.16f),Material("Lamp pole",new Color(.25f,.20f,.18f)));Box("Lamp",dressing,at,new Vector3(.5f,.35f,.5f),Glow("Lamp",new Color(1,.80f,.46f),3));Lamp("Camp lamp",at-Vector3.up*.5f,new Color(1,.66f,.32f),power,range);}
    static void Bake()
    {
        Physics.SyncTransforms();var surface=environment.GetComponent<NavMeshSurface>();surface.RemoveData();surface.enabled=true;foreach(var s in environment.GetComponents<NavMeshSurface>().Where(s=>s!=surface))s.enabled=false;
        foreach(var t in solid.Cast<Transform>().Concat(walls.Cast<Transform>()).Concat(decks.Cast<Transform>()).Where(t=>!t.name.StartsWith("Ground /"))){var m=t.gameObject.AddComponent<NavMeshModifier>();m.overrideArea=true;m.area=NavMesh.GetAreaFromName("Not Walkable");}
        surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideTileSize=true;surface.tileSize=128;surface.overrideVoxelSize=true;surface.voxelSize=.12f;surface.layerMask=~((1<<2)|(1<<9)|(1<<16));surface.BuildNavMesh();Require(surface.navMeshData!=null,"Vein Voyage NavMesh bake required.");
        var data=surface.navMeshData;var path=Folder+"/VeinNavigation.asset";var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.RemoveData();if(saved==null){saved=data;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(data,saved);Object.DestroyImmediate(data);EditorUtility.SetDirty(saved);}surface.navMeshData=saved;surface.AddData();
        var v=NavMesh.CalculateTriangulation().vertices;File.WriteAllText(Evidence+"/navigation.txt","vertices "+v.Length+" y "+v.Min(p=>p.y)+".."+v.Max(p=>p.y)+"\n");
        foreach(var (n,p) in Checks.Concat(HidingPlaces.Select((h,i)=>("body "+(i+1),h.at+h.step)))){string at;try{at=Floor(p).ToString("F2");}catch(Exception e){at="NONE "+e.Message;}File.AppendAllText(Evidence+"/navigation.txt",n+" "+p.ToString("F1")+" → "+at+"\n");}
    }
    // The plan position alone decides the height: ground, goods platform or train.
    static Vector3 Floor(Vector3 p)
    {
        // The yard and the train are two islands: a place belongs to one of them.
        bool aboard=OnTrain(p.x,p.z);var home=aboard?new Vector3(20,Deck,48.6f):Start;Require(NavMesh.SamplePosition(home,out var start,2.5f,NavMesh.AllAreas),"The start must stand on open ground");var path=new NavMeshPath();
        foreach(float r in new[]{0f,.6f,1.2f,2f})for(int i=0;i<(r==0?1:12);i++){var c=new Vector3(p.x+Mathf.Cos(i*Mathf.PI/6)*r,0,p.z+Mathf.Sin(i*Mathf.PI/6)*r);c.y=H(c.x,c.z);if(OnTrain(c.x,c.z)==aboard&&NavMesh.SamplePosition(c,out var hit,.9f,NavMesh.AllAreas)&&(Application.isPlaying||NavMesh.CalculatePath(start.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete))return hit.position;}
        throw new InvalidOperationException("Missing connected ground at "+p);
    }
    const string Cinematics="Assets/Animation/Cinematics/",Stealth="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/",Idle=Stealth+"H2H_Stealth_Idle.FBX",Creep=Stealth+"H2H_Stealth_WalkForward.FBX",Stand=Cinematics+"Listening Idle.fbx",Talk=Cinematics+"Talking.fbx",Phone=Cinematics+"TalkingOnPhone.fbx",Sprint="Assets/Model/Humanoid/Running.fbx";
    static Animator Actor(string id,Transform parent,Vector3 position,float yaw)
    {
        var entry=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters.FirstOrDefault(c=>c.id==id);var source=entry!=null?entry.model:AssetDatabase.LoadAssetAtPath<GameObject>(Resolve(id));var go=(GameObject)PrefabUtility.InstantiatePrefab(source,parent);assets.Add(AssetDatabase.GetAssetPath(source));var a=go.GetComponentInChildren<Animator>();Require(a!=null&&a.isHuman&&a.avatar.isValid,"Valid humanoid "+id);a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;CharacterVisualScale.FitStanding(go.transform,a,go.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);go.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;foreach(var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()){s.updateWhenOffscreen=true;s.localBounds=new Bounds(Vector3.up,new Vector3(5,6,5));}foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;return a;
    }
    static TimelineAsset Timeline(string name,double duration){var path=Folder+"/"+Safe(name)+".playable";var t=AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);if(t==null){t=ScriptableObject.CreateInstance<TimelineAsset>();AssetDatabase.CreateAsset(t,path);}else foreach(var track in t.GetOutputTracks().ToArray())t.DeleteTrack(track);t.durationMode=TimelineAsset.DurationMode.FixedLength;t.fixedDuration=duration;return t;}
    static void Motion(PlayableDirector d,Animator actor,params (string path,double start,double length)[] motions)
    {
        var track=((TimelineAsset)d.playableAsset).CreateTrack<AnimationTrack>(null,actor.name+" / performance");track.trackOffset=TrackOffset.ApplyTransformOffsets;d.SetGenericBinding(track,actor);
        foreach(var (path,start,length) in motions){var a=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c=>!c.name.StartsWith("__preview__"));Require(a!=null&&a.isHumanMotion,"Verified motion: "+path);assets.Add(path);var c=track.CreateClip(a);c.start=start;c.duration=length;var p=(AnimationPlayableAsset)c.asset;p.removeStartOffset=true;p.applyFootIK=true;p.loop=AnimationPlayableAsset.LoopMode.On;}
    }
    static CinemachineVirtualCamera Shot(PlayableDirector d,string name,Vector3 position,Vector3 target,double start,double length,float fov)
    {
        var timeline=(TimelineAsset)d.playableAsset;var track=timeline.GetOutputTracks().OfType<CinemachineTrack>().FirstOrDefault()??timeline.CreateTrack<CinemachineTrack>(null,"Shots");d.SetGenericBinding(track,Camera.main.GetComponent<CinemachineBrain>()??Camera.main.gameObject.AddComponent<CinemachineBrain>());
        var go=Group(name,d.transform);go.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));var cam=go.gameObject.AddComponent<CinemachineVirtualCamera>();cam.Priority=-100;cam.m_Lens.FieldOfView=fov;cam.m_Lens.NearClipPlane=.08f;cam.m_Lens.FarClipPlane=1000;
        var clip=track.CreateClip<CinemachineShot>();clip.start=start;clip.duration=length;clip.displayName=name;var asset=(CinemachineShot)clip.asset;asset.VirtualCamera.exposedName=new PropertyName(timeline.name+name);d.SetReferenceValue(asset.VirtualCamera.exposedName,cam);return cam;
    }
    // Move one shot along a straight rail. The Animator sits on the rail, so its child camera needs no root motion.
    static void Dolly(PlayableDirector d,CinemachineVirtualCamera cam,string name,Vector3 to,double start,double length,bool linear=false)
    {
        var rail=Group("Rail / "+cam.name,cam.transform.parent);var from=cam.transform.position;cam.transform.SetParent(rail,true);var animator=rail.gameObject.AddComponent<Animator>();animator.applyRootMotion=false;
        string path=Folder+"/"+Safe(name)+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(clip==null){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.ClearCurves();
        for(int i=0;i<3;i++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(cam.name,typeof(Transform),"m_LocalPosition."+"xyz"[i]),linear?AnimationCurve.Linear(0,from[i],(float)length,to[i]):AnimationCurve.EaseInOut(0,from[i],(float)length,to[i]));EditorUtility.SetDirty(clip);
        var track=((TimelineAsset)d.playableAsset).CreateTrack<AnimationTrack>(null,"Camera move / "+cam.name);d.SetGenericBinding(track,animator);var c=track.CreateClip(clip);c.start=start;c.duration=length;((AnimationPlayableAsset)c.asset).removeStartOffset=false;
    }
    static void Say(PlayableDirector d,TMP_Text label,params (double start,double length,string words)[] lines)
    {
        var track=((TimelineAsset)d.playableAsset).CreateTrack<MissionSubtitleTrack>(null,"Speaker labelled subtitles / voice slots not recorded");d.SetGenericBinding(track,label);
        foreach(var (start,length,words) in lines){var c=track.CreateClip<MissionSubtitleClip>();c.start=start;c.duration=length;c.displayName=words.Split('\n')[0];((MissionSubtitleClip)c.asset).subtitle=words;}
    }
    static MissionCinematicController.StagedActor Place(Animator a,Vector3 start,Vector3 end,float from,float to,float yaw,float height)=>new MissionCinematicController.StagedActor{animator=a,start=new Vector3(start.x,height,start.z),end=new Vector3(end.x,height,end.z),moveStart=from,moveEnd=to,euler=new Vector3(0,yaw,0),groundFeet=true};
    static MissionCinematicController.StagedActor Still(Animator a,Vector3 at,float yaw,float height)=>Place(a,at,at,0,1,yaw,height);
    static Canvas Overlay(string name,Transform parent,out TMP_Text text,UnityAction skip)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(parent,false);var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=100;var s=go.GetComponent<CanvasScaler>();s.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;s.referenceResolution=new Vector2(1600,900);s.matchWidthOrHeight=.5f;
        GameObject Panel(string title,Vector2 min,Vector2 max){var p=new GameObject(title,typeof(RectTransform),typeof(Image));p.transform.SetParent(go.transform,false);var r=(RectTransform)p.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;p.GetComponent<Image>().color=new Color(.025f,.05f,.07f,.9f);return p;}
        TMP_Text Text(GameObject p,string content){var child=new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI));child.transform.SetParent(p.transform,false);var l=child.GetComponent<TMP_Text>();l.font=font;l.fontSize=27;l.alignment=TextAlignmentOptions.Center;l.color=new Color(.96f,.92f,.8f);l.text=content;l.raycastTarget=false;l.rectTransform.anchorMin=Vector2.zero;l.rectTransform.anchorMax=Vector2.one;l.rectTransform.offsetMin=new Vector2(25,8);l.rectTransform.offsetMax=new Vector2(-25,-8);return l;}
        text=Text(Panel("Subtitle",Vector2.zero,new Vector2(1,.2f)),"");if(skip!=null){Panel("Matte",new Vector2(0,.94f),Vector2.one);var p=Panel("Skip",new Vector2(.83f,.83f),new Vector2(.96f,.91f));var b=p.AddComponent<Button>();b.targetGraphic=p.GetComponent<Image>();UnityEventTools.AddPersistentListener(b.onClick,skip);Text(p,"SKIP  ›");}return c;
    }
    static List<int> Land(NavMeshTriangulation n,bool train){var o=new List<int>();for(int i=0;i<n.indices.Length;i+=3){var c=(n.vertices[n.indices[i]]+n.vertices[n.indices[i+1]]+n.vertices[n.indices[i+2]])/3;if(OnTrain(c.x,c.z)!=train)continue;o.Add(n.indices[i]);o.Add(n.indices[i+1]);o.Add(n.indices[i+2]);}return o;}
    static void ConfigureGameplayCamera(VeinSite site)
    {
        var player=All<PlayerScript>().Single();var zoom=player.GetComponent<CameraZoom>();Require(zoom!=null,"The player keeps its zoom");if(zoom.cam==null){var made=Group("Gameplay camera",null).gameObject.AddComponent<CinemachineVirtualCamera>();zoom.cam=made;PrefabUtility.RecordPrefabInstancePropertyModifications(zoom);}var gameplay=zoom.cam;var flow=All<MissionFlowController>().Single();
        var staged=flow.manager.missionCinematic.shots.Concat(flow.interludes.Concat(new[]{flow.closing}).SelectMany(s=>s.cameras)).ToArray();
        gameplay.transform.SetParent(null,true);gameplay.name="Vein Voyage gameplay camera / retained zoom binding";
        foreach(var camera in All<CinemachineVirtualCameraBase>())if(camera!=gameplay&&!staged.Contains(camera)&&!camera.transform.IsChildOf(player.transform))camera.enabled=false;
        gameplay.gameObject.SetActive(true);gameplay.enabled=true;gameplay.Priority=10;gameplay.Follow=gameplay.LookAt=player.transform;foreach(var e in gameplay.GetComponents<CinemachineExtension>())e.enabled=false;
        var body=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Body);if(body!=null&&!(body is CinemachineTransposer))Object.DestroyImmediate(body);var follow=gameplay.GetCinemachineComponent<CinemachineTransposer>()??gameplay.AddCinemachineComponent<CinemachineTransposer>();follow.m_BindingMode=CinemachineTransposer.BindingMode.WorldSpace;follow.m_FollowOffset=new Vector3(0,16.6f,-10.6f);follow.m_XDamping=follow.m_YDamping=follow.m_ZDamping=.15f;
        var aim=gameplay.GetCinemachineComponent(CinemachineCore.Stage.Aim);if(aim!=null&&!(aim is CinemachineComposer))Object.DestroyImmediate(aim);var compose=gameplay.GetCinemachineComponent<CinemachineComposer>()??gameplay.AddCinemachineComponent<CinemachineComposer>();compose.m_TrackedObjectOffset=new Vector3(0,1.4f,0);compose.m_ScreenX=.5f;compose.m_ScreenY=.48f;compose.m_HorizontalDamping=compose.m_VerticalDamping=.1f;
        gameplay.m_Lens.FieldOfView=58;gameplay.m_Lens.NearClipPlane=.15f;gameplay.m_Lens.FarClipPlane=1000;gameplay.PreviousStateIsValid=false;foreach(var orbit in All<PlayerCameraOrbit>()){var so=new SerializedObject(orbit);var list=so.FindProperty("cameraDriversToSuspend");var brain=orbit.GetComponent<CinemachineBrain>();bool has=false;for(int i=0;i<list.arraySize;i++)has|=list.GetArrayElementAtIndex(i).objectReferenceValue==brain;if(brain!=null&&!has){list.arraySize++;list.GetArrayElementAtIndex(list.arraySize-1).objectReferenceValue=brain;}so.ApplyModifiedPropertiesWithoutUndo();}gameplay.InternalUpdateCameraState(Vector3.up,-1);zoom.enabled=true;
        var main=Camera.main;main.clearFlags=CameraClearFlags.Skybox;main.backgroundColor=RenderSettings.fogColor;main.farClipPlane=1000;main.transform.SetPositionAndRotation(gameplay.State.FinalPosition,gameplay.State.FinalOrientation);main.fieldOfView=58;
        var navigation=NavMesh.CalculateTriangulation();var floor=MeshObject("Minimap / walkable floor",world,SaveMesh("VeinMinimapFloor",navigation.vertices.Select(p=>new Vector3(p.x,-20,p.z)).ToList(),new[]{Land(navigation,false)}),Material("Minimap walkable floor",new Color(.23f,.29f,.31f),true));TacticalMapRendering.Assign(floor);floor.isStatic=false;site.mapFloor=floor.GetComponent<MeshFilter>();site.mapTrain=SaveMesh("VeinMinimapTrain",navigation.vertices.Select(p=>new Vector3(p.x,-20,p.z)).ToList(),new[]{Land(navigation,true)});
        foreach(var map in All<MinimapFollow>()){var view=map.GetComponent<Camera>();view.orthographic=true;view.orthographicSize=40.6f;view.cullingMask=1<<9|1<<TacticalMapRendering.Layer;view.clearFlags=CameraClearFlags.SolidColor;view.backgroundColor=Color.black;map.yOffset=73.24f;}main.cullingMask&=~(1<<TacticalMapRendering.Layer);
        // The tactical map lists every extraction guide it finds, so only the real exit may keep one.
        var current=flow.extraction.GetComponent<ArrowTrigger>();foreach(var guide in All<ArrowTrigger>().Where(g=>g!=current))Object.DestroyImmediate(guide);
    }
    static readonly List<string> missing=new List<string>();
    static Waypoint[] Route(string name,Vector3[] points,Transform group,float pause){var ws=new List<Waypoint>();foreach(var p in points){var t=Group(name,group);try{t.position=Floor(p);}catch(InvalidOperationException){missing.Add(name+" "+p);t.position=p;}var w=t.gameObject.AddComponent<Waypoint>();w.idleDuration=pause;ws.Add(w);}return ws.ToArray();}
    static Vector3[] L(params float[] v)=>Enumerable.Range(0,v.Length/2).Select(i=>new Vector3(v[i*2],0,v[i*2+1])).ToArray();
    static readonly List<GuardLookouts.Look> looks=new List<GuardLookouts.Look>();
    static Waypoint[] Beat(string name,Vector3[] line,Transform group,float pause)
    {
        var points=line.Concat(line.Reverse().Skip(1).Take(Mathf.Max(0,line.Length-2))).ToArray();var ws=Route(name,points,group,0);ws[0].idleDuration=pause;if(line.Length>1)ws[line.Length-1].idleDuration=pause;return ws;
    }
    static AudioSource Noise(Transform root,string name,string path,float volume,float reach)
    {
        var a=Group(name,root).gameObject.AddComponent<AudioSource>();a.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/"+path);Require(a.clip!=null,"Sound "+path);assets.Add("Assets/Sound/"+path);a.playOnAwake=false;a.volume=volume;a.spatialBlend=reach>0?.75f:0;a.minDistance=reach*.4f+1;a.maxDistance=reach*2+2;a.rolloffMode=AudioRolloffMode.Linear;return a;
    }
    static void Finish(CinemachineVirtualCamera[] cams){foreach(var c in cams)c.gameObject.SetActive(false);}
    static void Between(PlayableDirector d,GameObject what,double start,double length){var track=((TimelineAsset)d.playableAsset).CreateTrack<ActivationTrack>(null,"Shown / "+what.name);track.postPlaybackState=ActivationTrack.PostPlaybackState.Inactive;d.SetGenericBinding(track,what);var c=track.CreateDefaultClip();c.start=start;c.duration=length;}
    static readonly StringBuilder validation=new StringBuilder();static int checks;
    // Asset files cannot have a slash in their name.
    static string Safe(string name)=>name.Replace(" / "," - ").Replace("/","-");
    static void Check(bool pass,string message){validation.AppendLine((pass?"PASS: ":"FAIL: ")+message);checks++;File.WriteAllText(Evidence+"/validation-progress.txt",validation.ToString());Require(pass,message);}
    static float Flat(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
    static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();static bool finished,oldOptionsEnabled,oldBackground;static EnterPlayModeOptions oldOptions;static double deadline;static readonly List<string> runtimeErrors=new List<string>();static readonly List<float> frameTimes=new List<float>();static float cooldown;
    static void PlayChanged(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode){oldBackground=Application.runInBackground;Application.runInBackground=true;var g=new GameObject("Vein Voyage validation fixture");Object.DontDestroyOnLoad(g);g.AddComponent<ControlLayoutValidationDriver>().run=Step;}
        else if(state==PlayModeStateChange.EnteredEditMode){Cast(null);EditorApplication.playModeStateChanged-=PlayChanged;EditorApplication.update-=PlayTick;Application.logMessageReceived-=RuntimeLog;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=oldOptionsEnabled;EditorSettings.enterPlayModeOptions=oldOptions;Application.runInBackground=oldBackground;EditorApplication.delayCall+=Open;}
    }
    static void PlayTick(){if(finished)return;if(EditorApplication.timeSinceStartup>deadline)Finish(new Exception("Vein Voyage validation timed out"));else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Step(){if(finished)return;if(Time.timeScale==1&&Time.realtimeSinceStartup>cooldown)frameTimes.Add(Time.unscaledDeltaTime*1000);try{while(stack.Count>0){var s=stack.Peek();if(!s.MoveNext()){stack.Pop();continue;}if(s.Current is IEnumerator child){stack.Push(child);continue;}return;}Finish((Exception)null);}catch(Exception e){Finish(e);}}
    static void RuntimeLog(string message,string trace,LogType type){if(Application.isPlaying&&trace.Contains("Assets/")&&!trace.Contains("Assets/Editor/")&&(type==LogType.Error||type==LogType.Exception))runtimeErrors.Add(message+"\n"+trace);}
    static void Finish(Exception e)
    {
        if(finished)return;finished=true;Time.timeScale=1;if(runtimeErrors.Count>0)e=new Exception(string.Join("\n",runtimeErrors.Take(4))+"\n"+e);var times=frameTimes.OrderBy(t=>t).ToArray();if(times.Length>0)validation.AppendLine("INFO: Editor frame time median "+times[times.Length/2].ToString("F1")+" ms, 95th percentile "+times[(int)(times.Length*.95f)].ToString("F1")+" ms; not a device measurement");
        validation.AppendLine(e==null?"PASS: "+checks+" Play Mode checks; temporary save profile.":"FAIL: "+e);File.WriteAllText(Evidence+"/runtime-"+scenarioName+".txt",validation.ToString());File.WriteAllText(Evidence+"/playtest.result",(e==null?"PASS "+checks+"\n"+string.Join("\n",validation.ToString().Split('\n').Where(l=>l.StartsWith("INFO"))):"FAIL "+e));EditorApplication.isPlaying=false;
    }
    static IEnumerator Wait(float n){float until=Time.time+n;while(Time.time<until)yield return null;}
    static IEnumerator Reload(){EditorSceneManager.LoadSceneInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return Wait(.5f);}
    static void SuspendGuards(){foreach(var g in All<NPCController>().Where(g=>g.gameObject.activeInHierarchy)){g.SetInvestigationPaused(true);g.enabled=false;var a=g.GetComponent<NavMeshAgent>();if(a.enabled&&a.isOnNavMesh)a.isStopped=true;foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView||b is TriggerSound||b is Weapon)b.enabled=false;}}
    static IEnumerator Warp(PlayerScript p,Vector3 point){Require(p.GetComponent<NavMeshAgent>().Warp(Floor(point)),"Warp to "+point);Physics.SyncTransforms();yield return Wait(.3f);}
    static IEnumerator WalkUntil(PlayerScript p,Vector3 point,Func<bool> done,string what){var a=p.GetComponent<NavMeshAgent>();p.SetClickToMove(true);a.isStopped=false;Require(a.SetDestination(Floor(point)),"Walk destination accepted");float end=Time.time+90;while(Time.time<end&&!done())yield return null;Check(done(),what);}
    static bool Card(MissionFlowController f,string words){var i=f.GetComponent<EnvironmentalIntel>();return i.canvas.isActiveAndEnabled&&i.label.text.Contains(words);}
    static void RuntimeCapture(string name,int width=1600,int height=900)
    {
        var main=Camera.main;var canvases=All<Canvas>().Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();var original=main.targetTexture;float aspect=main.aspect;var old=RenderTexture.active;var rt=new RenderTexture(width,height,24);
        void Layout(){foreach(var scaler in All<UnityEngine.UI.CanvasScaler>().Where(c=>c.isActiveAndEnabled))scaler.SendMessage("Update",SendMessageOptions.DontRequireReceiver);Canvas.ForceUpdateCanvases();}
        try{rt.Create();main.targetTexture=rt;main.aspect=(float)width/height;for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=main;canvases[i].planeDistance=main.nearClipPlane+1;}Layout();RenderPipeline.SubmitRenderRequest(main,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());Object.Destroy(tex);}
        finally{for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}main.targetTexture=original;main.aspect=aspect;Layout();RenderTexture.active=old;Object.Destroy(rt);cooldown=Time.realtimeSinceStartup+2;}
    }
    static string scenarioName="";
    // What the player has really finished is put back after every test, however it ends.

    static IEnumerator Fresh(){yield return Reload();All<GameManager>().Single().missionCinematic.SkipAll();yield return Wait(.4f);SuspendGuards();}
    static void Begin(string name,IEnumerator scenario)
    {
        Open();scenarioName=name;font=All<TMPro.TMP_Text>().First(t=>t.font!=null).font;validation.Clear();checks=0;runtimeErrors.Clear();frameTimes.Clear();finished=false;File.Delete(Evidence+"/playtest.result");CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"vein-"+Guid.NewGuid().ToString("N")),"Vein Voyage");oldOptionsEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;stack.Clear();stack.Push(scenario);deadline=(name.StartsWith("fight")?240:0)+EditorApplication.timeSinceStartup+(name=="length"?1700:name=="watch"?1000:300);EditorApplication.playModeStateChanged+=PlayChanged;EditorApplication.update+=PlayTick;Application.logMessageReceived+=RuntimeLog;EditorApplication.isPlaying=true;
    }
}
