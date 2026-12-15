using System;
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
using UnityEngine.Timeline;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class ColdStatePaperTrailSetup
{
    public const string Folder="Assets/CampaignRedesign/PaperTrailProtocol1";
    static Transform world;
    static Material ink, amber, teal;
    static TMP_FontAsset font;
    public static void Build()
    {
        try {
            if(!File.Exists(Evidence+"/audit.done"))throw new Exception("Capture the baseline first.");
            var scene=EditorSceneManager.OpenScene(ScenePath);
            if(scene.GetRootGameObjects().Any(r=>r.name=="Cold State | Paper Trail"))throw new Exception("Already authored. Rebuild refuses to overwrite scene artwork.");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Component>(true)).Where(c=>c!=null).ToArray();
            var manager=all.OfType<GameManager>().Single();var player=all.OfType<PlayerScript>().Single();var flow=manager.authoredMission;
            var guards=all.OfType<NPCController>().ToArray();var first=flow.stages.First(s=>s.required).presentation;
            font=first.objectiveText.font;
            Capture("before-full-layout",new Vector3(27,55,-124),Quaternion.Euler(90,0,0),true,62);
            foreach(var trigger in all.OfType<CameraTrigger>())trigger.enabled=false;
            foreach(var director in all.OfType<PlayableDirector>()){director.playOnAwake=false;director.enabled=false;}
            foreach(var trigger in all.OfType<DialogueTrigger>())trigger.enabled=false;
            foreach(var dialogue in all.OfType<DialogueManager>()){dialogue.enabled=false;dialogue.gameObject.SetActive(false);}
            foreach(var score in all.OfType<ScoreSystem>()){score.textScore=null;score.eventTaskHandler=new UnityEvent();score.missionObjective=first;score.enabled=false;}
            foreach(var t in all.OfType<Transform>().Where(t=>t.name=="KillContainer"))t.gameObject.SetActive(false);
            foreach(var trigger in all.OfType<TriggerEvent>())if(trigger.gameObject.name.Contains("Score"))trigger.enabled=false;
            player.enabled=true;player.GetComponent<PlayerHealth>().enabled=true;player.GetComponent<NavMeshAgent>().enabled=true;
            foreach(var guard in guards){guard.gameObject.SetActive(true);guard.enabled=true;}
            foreach(var stage in flow.stages.Where(s=>!s.required)){if(stage.marker!=null)Object.DestroyImmediate(stage.marker);Object.DestroyImmediate(stage.presentation.gameObject);}
            first.onStart=new UnityEvent();first.onComplete=new UnityEvent();first.timer=12;
            first.Objectives="Recover the classified file in Records. Patrols are still present.\nMain floor: shorter, exposed. Service route: archive cover and optional D-17 memo.";
            flow.extractionBriefing.onStart=new UnityEvent();flow.extractionBriefing.onComplete=new UnityEvent();
            flow.extractionBriefing.Objectives="File recovered: the missing operative last reported from Genesis. Return to reception and extract.";
            flow.extractionBriefing.timer=12;
            flow.complications=Array.Empty<MissionComplication>();
            var root=new GameObject("Cold State | Paper Trail");world=new GameObject("Archive staging").transform;world.SetParent(root.transform,false);
            ink=Material("ArchiveInk",new Color(.045f,.075f,.085f));amber=Material("ArchiveAmber",new Color(.96f,.65f,.22f));teal=Material("ArchiveTeal",new Color(.12f,.50f,.49f));
            RenderSettings.fog=false;
            // The two recreation areas become covered archive lanes without moving walls or patrols.
            foreach(var t in all.OfType<Transform>().Where(t=>t!=null && t.name.StartsWith("Games Week Office")))
                foreach(Transform child in t)if(new[]{"PingPong","ArcadeMachine","Flags_","Sofa"}.Any(child.name.Contains))child.gameObject.SetActive(false);
            Props("Shelf4_C2",new Vector3(16,.21f,-77),90,2.6f);
            Props("Shelf4_C2",new Vector3(25,.21f,-77),90,2.6f);
            Props("Shelf4_C2",new Vector3(28,.21f,-82),90,2.6f);
            Props("Box_01",new Vector3(16,.21f,-81),0,2.6f);
            Props("Box_01",new Vector3(18,.21f,-81),12,2.6f);
            Props("CornerDesk1_C1",new Vector3(-16,.21f,-90),90,2.5f);
            Props("Shelf4_C2",new Vector3(50,.21f,-144),0,2.6f);
            Props("Shelf4_C2",new Vector3(50,.21f,-151),0,2.6f);
            Props("Shelf4_C2",new Vector3(59,.21f,-153),0,2.6f);
            Props("Shelf4_C2",new Vector3(59,.21f,-146),0,2.6f);
            Props("Desk2_C1",new Vector3(55,.21f,-155),0,2.5f);
            Props("Box_01",new Vector3(54,.21f,-141),0,2.6f);
            Props("Box_01",new Vector3(56,.21f,-141),8,2.6f);
            Sign("01 / RECEPTION\nADMINISTRATIVE ARCHIVE",new Vector3(-21,2.3f,-88),new Vector3(0,0,0),4.8f);
            Sign("SERVICE / 02\nD-17 TRANSFER RECORDS",new Vector3(21,2.3f,-73),new Vector3(0,0,0),4.8f);
            Sign("RECORDS / 03\nAUTHORIZED ACCESS",new Vector3(64,2.8f,-140),new Vector3(0,90,0),4.8f);
            Sign("GENESIS\nPERSONNEL / CLASSIFIED",new Vector3(55,2.4f,-156),new Vector3(0,0,0),3.3f);
            var file=Intel("Classified file / GENESIS",new Vector3(55,.3f,-154),2.0f);
            Props("Desk2_C1",new Vector3(26,.21f,-80.5f),0,2.5f);
            var memo=Intel("D-17 transfer memo",new Vector3(26,.3f,-79),2.0f);
            var route=new GameObject("Service route checkpoint");route.transform.SetParent(world);route.transform.position=new Vector3(21,.3f,-80);
            var optional=Objective(flow.transform,first,"Optional: recover the D-17 transfer memo in Service.");
            var routeBrief=Objective(flow.transform,first,"Optional: take the archive service route.");
            flow.stages=new[]{
                new MissionStage{objectiveId="classified-file",condition=MissionCondition.Interact,presentation=first,destination=file.transform,marker=file,radius=3.2f,actionLabel="TAKE FILE"},
                new MissionStage{objectiveId="d17-memo",required=false,condition=MissionCondition.Interact,presentation=optional,destination=memo.transform,marker=memo,radius=2.7f,actionLabel="READ D-17"},
                new MissionStage{objectiveId="service-route",required=false,condition=MissionCondition.Reach,presentation=routeBrief,destination=route.transform,radius=3}
            };
            var extraction=flow.extraction;extraction.gameObject.SetActive(true);
            for(var t=extraction.transform.parent;t!=null;t=t.parent)t.gameObject.SetActive(true);
            extraction.transform.position=new Vector3(-24,.5f,-94);
            extraction.GetComponent<Collider>().enabled=true;
            var box=extraction.GetComponent<BoxCollider>();if(box!=null){box.center=Vector3.zero;box.size=new Vector3(3,3,3);}
            manager.requiredObjectives=new[]{first};manager.missionDisplayName="PAPER TRAIL PROTOCOL";
            var cinematic=root.AddComponent<MissionCinematicController>();cinematic.manager=manager;cinematic.player=player;cinematic.guards=guards;manager.missionCinematic=cinematic;
            var mastery=root.AddComponent<MissionMasteryTracker>();mastery.flow=flow;mastery.cinematic=cinematic;mastery.guards=guards;manager.missionMastery=mastery;
            BuildCinematic(root.transform,cinematic);
            var readout=root.AddComponent<EnvironmentalIntel>();readout.flow=flow;
            var readCanvas=Canvas("Recovered intelligence",root.transform,70);readout.canvas=readCanvas;
            var panel=Panel(readCanvas.transform,"Readout",new Vector2(.2f,.72f),new Vector2(.8f,.94f),new Color(.025f,.045f,.05f,.97f));
            readout.label=Text(panel.transform,"Intel text","",24,TextAlignmentOptions.Center);readCanvas.gameObject.SetActive(false);
            // Keep scene-specific navigation data isolated from every other mission.
            var surfaces=all.OfType<NavMeshSurface>().Where(s=>s.isActiveAndEnabled).ToArray();
            foreach(var surface in surfaces){surface.collectObjects=CollectObjects.All;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.BuildNavMesh();var data=surface.navMeshData;if(data==null)throw new Exception("NavMesh bake failed");AssetDatabase.CreateAsset(data,Folder+"/ArchiveNavigation-"+surface.GetInstanceID()+".asset");EditorUtility.SetDirty(surface);}
            flow.ValidatePlan();
            var catalog=Resources.Load<MissionCatalog>(CampaignProgressionManager.CatalogResource);catalog.Find("LTA_001").description="Recover the classified archive file and extract. Optional: D-17 memo and service route.";EditorUtility.SetDirty(catalog);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Capture("after-layout",new Vector3(27,55,-124),Quaternion.Euler(90,0,0),true,62);
            foreach(var shot in cinematic.shots)Capture("shot-"+shot.name,shot.transform.position,shot.transform.rotation);
            File.WriteAllText(Evidence+"/build.done","Authored through Unity Editor APIs; navigation baked.\n");Polish();
        }catch(Exception e){Debug.LogException(e);File.WriteAllText(Evidence+"/build.error",e.ToString());EditorApplication.Exit(1);}
    }
    static Material Material(string name,Color color){var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;AssetDatabase.CreateAsset(m,path);}m.color=color;EditorUtility.SetDirty(m);return m;}
    static GameObject Props(string name,Vector3 p,float yaw,float scale)
    {
        string path=AssetDatabase.FindAssets(name+" t:Prefab",new[]{"Assets/LowPolyOfficeInterior"}).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(pth=>Path.GetFileNameWithoutExtension(pth)==name);
        if(path==null)throw new Exception("Verified prefab missing: "+name);
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),world);go.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));go.transform.localScale=Vector3.one*scale;
        // Existing office furniture meshes lack colliders in some variants. Bounds become local cover.
        if(go.GetComponentsInChildren<Collider>().Length==0){var b=new Bounds();bool first=true;foreach(var r in go.GetComponentsInChildren<Renderer>()){if(first){b=r.bounds;first=false;}else b.Encapsulate(r.bounds);}var local=new Bounds(go.transform.InverseTransformPoint(b.center),Vector3.zero);for(int i=0;i<8;i++)local.Encapsulate(go.transform.InverseTransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));var c=go.AddComponent<BoxCollider>();c.center=local.center;c.size=local.size;}
        return go;
    }
    static GameObject Intel(string name,Vector3 floor,float visualHeight)
    {
        var root=new GameObject(name);root.transform.SetParent(world);root.transform.position=floor;
        var visual=Props("MagazineFile_01",floor+Vector3.up*visualHeight,0,1.8f);visual.transform.SetParent(root.transform,true);
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.name="Dossier cover";cube.transform.SetParent(root.transform,false);cube.transform.localPosition=new Vector3(0,visualHeight,0);cube.transform.localScale=new Vector3(.7f,.08f,.95f);cube.GetComponent<Renderer>().sharedMaterial=amber;Object.DestroyImmediate(cube.GetComponent<Collider>());
        return root;
    }
    static MissionObjective Objective(Transform parent,MissionObjective source,string text){var go=new GameObject(text);go.transform.SetParent(parent);var o=go.AddComponent<MissionObjective>();o.Objectives=text;o.objectiveText=source.objectiveText;o.presentation=source.presentation;o.timer=9;o.onStart=new UnityEvent();o.onComplete=new UnityEvent();return o;}
    static void Sign(string text,Vector3 p,Vector3 rotation,float width)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=text.Replace('\n',' ');go.transform.SetParent(world);go.transform.SetPositionAndRotation(p,Quaternion.Euler(rotation));go.transform.localScale=new Vector3(width,1.3f,.12f);go.GetComponent<Renderer>().sharedMaterial=ink;Object.DestroyImmediate(go.GetComponent<Collider>());
        var label=new GameObject("Archive wayfinding",typeof(TextMeshPro));label.transform.SetParent(world);label.transform.SetPositionAndRotation(p+Quaternion.Euler(rotation)*new Vector3(0,0,-.08f),Quaternion.Euler(rotation));var tmp=label.GetComponent<TextMeshPro>();tmp.font=font;tmp.text=text;tmp.fontSize=3.5f;tmp.color=new Color(1,.8f,.4f);tmp.alignment=TextAlignmentOptions.Center;tmp.rectTransform.sizeDelta=new Vector2(width-.2f,1.2f);
    }
    static Canvas Canvas(string name,Transform parent,int order){var go=new GameObject(name,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));go.transform.SetParent(parent,false);var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=order;var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;return c;}
    static GameObject Panel(Transform parent,string name,Vector2 min,Vector2 max,Color color){var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var rt=(RectTransform)go.transform;rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=rt.offsetMax=Vector2.zero;go.GetComponent<Image>().color=color;go.GetComponent<Image>().raycastTarget=false;return go;}
    static TMP_Text Text(Transform parent,string name,string text,float size,TextAlignmentOptions align){var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);var t=go.GetComponent<TMP_Text>();t.font=font;t.text=text;t.fontSize=size;t.color=new Color(.95f,.94f,.88f);t.alignment=align;t.raycastTarget=false;var rt=t.rectTransform;rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=new Vector2(24,8);rt.offsetMax=new Vector2(-24,-8);return t;}
}
