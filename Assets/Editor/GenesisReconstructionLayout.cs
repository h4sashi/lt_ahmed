using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    const string LayoutName="GENESIS / reconstructed forward station";
    static Transform layout,architecture,roofs,furnishings;
    static TMP_FontAsset font;
    static NavMeshSurface surface;
    static readonly List<string> assetUse=new List<string>();
    struct Wing {
        public string name;public float x,z,w,d;
        public Wing(string n,float a,float b,float c,float e){name=n;x=a;z=b;w=c;d=e;}
        public Vector3 Centre=>new Vector3(x+w/2,0,z+d/2);
    }
    static readonly Wing[] Wings={
        new Wing("Security screening",-26,-8,16,10),
        new Wing("Listening post",-28,-38,20,24),
        new Wing("Service records",-28,-48,12,10),
        new Wing("Workshop and stores",10,-34,20,20),
        new Wing("Signal relay",-28,-76,14,18),
        new Wing("Operations and evidence",-10,-72,36,20)
    };
    static readonly Vector3[][] Patrols={
        new[]{new Vector3(-6,0,-5),new Vector3(6,0,-5),new Vector3(6,0,2),new Vector3(-6,0,2)},
        new[]{new Vector3(-23,0,-19),new Vector3(-12,0,-19),new Vector3(-12,0,-33),new Vector3(-23,0,-33)},
        new[]{new Vector3(14,0,-18),new Vector3(26,0,-18),new Vector3(26,0,-30),new Vector3(14,0,-30)},
        new[]{new Vector3(2,0,-18),new Vector3(2,0,-44),new Vector3(8,0,-44),new Vector3(8,0,-28)},
        new[]{new Vector3(-4,0,-56),new Vector3(20,0,-56),new Vector3(20,0,-68),new Vector3(-4,0,-68)},
        new[]{new Vector3(-24,0,-62),new Vector3(-18,0,-62),new Vector3(-18,0,-71),new Vector3(-24,0,-71)}
    };
    static Transform Group(string name,Transform parent){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
    static partial void Build()
    {
        Require(File.Exists(Evidence+"/verified-prefabs.txt"),"Inspect the native architecture audit first.");Open();Directory.CreateDirectory(Folder);assetUse.Clear();
        var oldLayout=All<Transform>().FirstOrDefault(t=>t.name==LayoutName);if(oldLayout!=null)Object.DestroyImmediate(oldLayout.gameObject);
        var previous=All<NavMeshSurface>().First(s=>s.name!=LayoutName);int agentType=previous.agentTypeID;
        var oldWorld=All<Transform>().FirstOrDefault(t=>t.parent==null&&(t.name=="Environment"||t.name=="Legacy Genesis environment / preserved"));
        Require(oldWorld!=null,"Preserve the original environment as a disabled scene-local backup.");oldWorld.name="Legacy Genesis environment / preserved";oldWorld.gameObject.SetActive(false);
        foreach(var hiding in All<BodyHidingSpot>())hiding.gameObject.SetActive(false);
        // Retire only callbacks to this scene's removed legacy ability UI.
        foreach(var dialogue in All<DialogueManager>())for(int i=0;i<dialogue.dialogueOnEnd.GetPersistentEventCount();i++){
            var target=dialogue.dialogueOnEnd.GetPersistentTarget(i);
            bool unbound=target is StealthAbility stealth&&stealth.stealthButton==null||target is RampageAbility rampage&&rampage.rampageButton==null;
            if(unbound&&dialogue.dialogueOnEnd.GetPersistentMethodName(i)=="set_enabled")dialogue.dialogueOnEnd.SetPersistentListenerState(i,UnityEngine.Events.UnityEventCallState.Off);
        }
        var legacyRoomCameras=All<Transform>().FirstOrDefault(t=>t.parent==null&&t.name=="CameraTriggerParent");
        if(legacyRoomCameras!=null)foreach(var trigger in legacyRoomCameras.GetComponentsInChildren<TriggerEvent>(true))trigger.enabled=false;
        var oldLighting=All<Transform>().FirstOrDefault(t=>t.parent==null&&t.name=="Lighting");if(oldLighting!=null)oldLighting.gameObject.SetActive(false);
        layout=Group(LayoutName,null);architecture=Group("Architecture / new floor plan",layout);roofs=Group("Roof silhouette / gameplay cutaway",layout);furnishings=Group("Functional furniture and equipment",layout);
        font=All<TMP_Text>().Select(t=>t.font).FirstOrDefault(f=>f!=null)??TMP_Settings.defaultFontAsset;
        // A new 64 x 108 metre compound replaces the old long, narrow courtyard.
        var site=Group("New site grading / perimeter apron",layout);Fit("SM_Env_Ground_Square_02",site,new Vector3(0,-.7f,-34),new Vector3(84,1,128),0,false);
        var ground=Group("Continuous paved foundation",architecture);
        for(int x=-32;x<32;x+=8)for(int z=-88;z<20;z+=8){float length=Mathf.Min(8,20-z);var tile=Fit("Ceiling2_01",ground,new Vector3(x+4,-.12f,z+length*.5f),new Vector3(8,.24f,length),0,false);var paving=AssetDatabase.LoadAssetAtPath<Material>("Assets/CampaignRedesign/PaperTrailProtocol1/Opening_Asphalt.mat");foreach(var renderer in tile.GetComponentsInChildren<MeshRenderer>())renderer.sharedMaterial=paving;}
        assetUse.Add("Assets/CampaignRedesign/PaperTrailProtocol1/Opening_Asphalt.mat");
        Combine(ground,"GenesisFoundation");ground.gameObject.layer=LayerMask.NameToLayer("Clickable");var foundation=ground.gameObject.AddComponent<BoxCollider>();foundation.center=new Vector3(0,-.12f,-34);foundation.size=new Vector3(64,.24f,108);
        var perimeter=Group("Fortified perimeter / continuous containment",architecture);
        Wall(perimeter,true,20,-32,32);Wall(perimeter,true,-88,-32,32);Wall(perimeter,false,-32,-88,20);Wall(perimeter,false,32,-88,20);
        foreach(var wing in Wings)Building(wing);
        // Listening-post subdivision: radio room, abandoned duty desk, staff room and files.
        var west=Group("Listening wing internal rooms",architecture);Wall(west,true,-26,-28,-8,-18);Wall(west,false,-18,-38,-14,-20,-32);
        // Workshop has two bays; a wide central doorway links equipment and stock.
        Wall(architecture,false,20,-34,-14,-24);
        // Operations bar has an offset briefing room, archive and concealed records corner.
        Wall(architecture,false,8,-72,-52,-58);Wall(architecture,true,-62,8,26,18);
        DressSecurity();DressListeningPost();DressWorkshop();DressRelay();DressOperations();DressCourts();
        AddAreas();LightScene();
        surface=layout.gameObject.AddComponent<NavMeshSurface>();surface.agentTypeID=agentType;surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        var roofFilter=roofs.gameObject.AddComponent<NavMeshModifier>();roofFilter.ignoreFromBuild=true;
        AddHidingSpots();BakeLayout();PlacePatrols();
        var presentation=layout.gameObject.AddComponent<PaperTrailArchitecturalPresentation>();presentation.enclosedVisuals=roofs.GetComponentsInChildren<Renderer>(true);presentation.SetEnclosed(false);
        Save();File.WriteAllText(Evidence+"/layout-assets.txt",string.Join("\n",assetUse.Distinct().OrderBy(s=>s)));
        CaptureLayout();Validate();
    }
    static void Building(Wing wing)
    {
        var group=Group(wing.name,architecture);
        Fit("Floor2_01",group,wing.Centre-Vector3.up*.1f,new Vector3(wing.w,.2f,wing.d),0,false);
        // Door gaps connect each block to a courtyard and a second service approach.
        Wall(group,true,wing.z,wing.x,wing.x+wing.w,wing.x+wing.w*.5f);
        Wall(group,true,wing.z+wing.d,wing.x,wing.x+wing.w,wing.x+wing.w*.5f);
        Wall(group,false,wing.x,wing.z,wing.z+wing.d,wing.z+wing.d*.5f);
        Wall(group,false,wing.x+wing.w,wing.z,wing.z+wing.d,wing.z+wing.d*.5f);
        foreach(float x in new[]{wing.x,wing.x+wing.w})foreach(float z in new[]{wing.z,wing.z+wing.d})
            Fit("Wall2_01",group,new Vector3(x,2.65f,z),new Vector3(.65f,5.3f,.65f),0,true);
        var roof=Group(wing.name+" / roof and clerestory",roofs);
        Fit("Roof_02",roof,wing.Centre+Vector3.up*5.1f,new Vector3(wing.w+.8f,.45f,wing.d+.8f),0,false);
        if(wing.name.Contains("Operations"))Fit("Roof_02",roof,wing.Centre+new Vector3(0,5.7f,0),new Vector3(wing.w*.55f,.8f,wing.d*.45f),0,false);
        // Production ceiling beams remain at the perimeter beneath the cutaway roof.
        foreach(float z in new[]{wing.z+.8f,wing.z+wing.d-.8f})Fit("Ceiling2_01",group,new Vector3(wing.x+wing.w/2,4.6f,z),new Vector3(wing.w,.18f,.45f),0,false);
        Sign(group,wing.name.ToUpperInvariant(),new Vector3(wing.x+wing.w/2,3.7f,wing.z+wing.d+.3f),0,wing.w*.6f);
    }
    static void Wall(Transform parent,bool horizontal,float fixedAt,float low,float high,params float[] doors)
    {
        float start=low;foreach(float door in doors.OrderBy(v=>v)){Segment(start,door-2);Frame(door);start=door+2;}Segment(start,high);
        void Segment(float a,float b){if(b-a<.05f)return;int pieces=Mathf.CeilToInt((b-a)/4);for(int i=0;i<pieces;i++){
            float length=(b-a)/pieces;var point=horizontal?new Vector3(a+(i+.5f)*length,2.6f,fixedAt):new Vector3(fixedAt,2.6f,a+(i+.5f)*length);
            bool window=Wings.Any(w=>w.name==parent.name)&&length>2;
            Fit(window?"Wall2_03":"Wall2_01",parent,point,horizontal?new Vector3(length,5.2f,.4f):new Vector3(.4f,5.2f,length),horizontal?0:90,true);
            if(window)Fit("Window2_01",parent,point+Vector3.down*.02f,horizontal?new Vector3(length*.44f,2.3f,.42f):new Vector3(.42f,2.3f,length*.44f),horizontal?0:90,false);
        }}
        void Frame(float door){
            var centre=horizontal?new Vector3(door,1.75f,fixedAt):new Vector3(fixedAt,1.75f,door);
            Fit("StreetDoorFrame_01",parent,centre,horizontal?new Vector3(4,3.5f,.55f):new Vector3(.55f,3.5f,4),horizontal?0:90,false);
            Fit("Wall2_01",parent,centre+Vector3.up*2.6f,horizontal?new Vector3(4,1.7f,.4f):new Vector3(.4f,1.7f,4),horizontal?0:90,true);
        }
    }
    static GameObject Fit(string name,Transform parent,Vector3 centre,Vector3 size,float yaw,bool solid)
    {
        var path=Resolve(name);assetUse.Add(path);var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent);go.transform.localPosition=Vector3.zero;go.transform.localRotation=Quaternion.identity;
        if(name=="StreetDoorFrame_01")foreach(var child in go.GetComponentsInChildren<Transform>(true))if(child!=go.transform&&(child.name.StartsWith("Door1_")||child.name.StartsWith("DoorHandle")))child.gameObject.SetActive(false);
        var rs=go.GetComponentsInChildren<Renderer>().Where(r=>!(r is ParticleSystemRenderer)).ToArray();Require(rs.Length>0,"No geometry: "+name);var bounds=rs[0].bounds;foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);
        var localSize=Mathf.Abs(Mathf.Sin(yaw*Mathf.Deg2Rad))>.5f?new Vector3(size.z,size.y,size.x):size;
        go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(localSize.x/Mathf.Max(.001f,bounds.size.x),localSize.y/Mathf.Max(.001f,bounds.size.y),localSize.z/Mathf.Max(.001f,bounds.size.z)));go.transform.rotation=Quaternion.Euler(0,yaw,0);
        bounds=rs[0].bounds;foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);go.transform.position+=centre-bounds.center;
        foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;
        if(solid&&name=="Wall2_03"){
            // Match the production window aperture instead of blocking it with an invisible box.
            foreach(var filter in go.GetComponentsInChildren<MeshFilter>())if(filter.sharedMesh!=null){var collider=filter.GetComponent<MeshCollider>()??filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;collider.enabled=true;}
        }
        else if(solid){var box=go.AddComponent<BoxCollider>();box.center=go.transform.InverseTransformPoint(centre);var delta=go.transform.InverseTransformVector(size);box.size=new Vector3(Mathf.Abs(delta.x),Mathf.Abs(delta.y),Mathf.Abs(delta.z));}
        if(name.StartsWith("Wall2_")){
            string palette=parent.name.Contains("Fortified")?"Production_Limestone":parent.name.Contains("Workshop")?"Production_Slate":"Production_Sage";
            var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/CampaignRedesign/PaperTrailProtocol1/"+palette+".mat");
            if(material!=null){foreach(var r in rs)r.sharedMaterials=r.sharedMaterials.Select(_=>material).ToArray();assetUse.Add(AssetDatabase.GetAssetPath(material));}
        }
        go.isStatic=true;foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;return go;
    }
    static GameObject Prop(string name,Transform parent,Vector3 floor,float yaw=0,float scale=1,bool solid=true)
    {
        var path=Resolve(name);assetUse.Add(path);var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent);go.transform.SetPositionAndRotation(floor,Quaternion.Euler(0,yaw,0));go.transform.localScale=Vector3.one*scale;
        var rs=go.GetComponentsInChildren<Renderer>().Where(r=>!(r is ParticleSystemRenderer)).ToArray();var bounds=rs[0].bounds;foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);go.transform.position+=Vector3.up*(floor.y-bounds.min.y);
        foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;
        if(solid){bounds=rs[0].bounds;foreach(var r in rs.Skip(1))bounds.Encapsulate(r.bounds);var box=go.AddComponent<BoxCollider>();box.center=go.transform.InverseTransformPoint(bounds.center);var size=go.transform.InverseTransformVector(bounds.size);box.size=new Vector3(Mathf.Abs(size.x),Mathf.Abs(size.y),Mathf.Abs(size.z));}
        foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;return go;
    }
    static void Desk(Transform parent,Vector3 floor,float yaw,bool disturbed=false)
    {
        Prop("SM_Prop_Desk_01",parent,floor,yaw,1.1f);Prop("SM_Prop_Radio_01",parent,floor+new Vector3(.65f,1.04f,0),yaw+12,1,false);
        Prop("SM_Prop_Book_Open_01",parent,floor+new Vector3(-.4f,1.04f,.1f),yaw-10,1,false);Prop("DeskLamp_01",parent,floor+new Vector3(-.8f,1.04f,-.25f),yaw,1.1f,false);
        Prop("WorkChair1_C1",parent,floor+Quaternion.Euler(0,yaw,0)*new Vector3(.2f,0,disturbed?1.7f:1.15f),yaw+(disturbed?38:180),1.1f);
        Prop("Notebook1_C1",parent,floor+new Vector3(.1f,1.04f,.2f),yaw+12,1.9f,false);
        if(disturbed)Prop("SM_Prop_Rubbish_Papers_01",parent,floor+new Vector3(-.2f,.02f,1),22,.8f,false);
        TaskLight(parent,floor+Vector3.up*2.4f,false);
    }
    static void Crates(Transform parent,Vector3 point,int count,float yaw=0)
    {
        for(int i=0;i<count;i++)Prop("SM_Prop_Crate_Large_01",parent,point+new Vector3((i%3)*1.05f,(i/3)*.95f,0),yaw+(i%2)*8,1.2f);
    }
    static void DressSecurity()
    {
        var room=Group("Security / arrival screening",furnishings);Desk(room,new Vector3(-21,0,-3),180);Prop("Cabinet1_C1",room,new Vector3(-24,0,-6),0,1.1f);Prop("Sofa1_C1",room,new Vector3(-12,0,-5),90,1.2f);Crates(room,new Vector3(-24,0,0),3);
        Sign(room,"GENESIS STATION\nOPERATIONS / AUTHORISED PERSONNEL",new Vector3(-18,3.5f,2.35f),0,12);
    }
    static void DressListeningPost()
    {
        var room=Group("Listening wing / operational and abandoned workspaces",furnishings);
        foreach(var p in new[]{new Vector3(-24,0,-17),new Vector3(-21,0,-23),new Vector3(-12,0,-17),new Vector3(-12,0,-30),new Vector3(-24,0,-30)})Desk(room,p,180,p.z<-28);
        foreach(var p in new[]{new Vector3(-27,0,-22),new Vector3(-27,0,-35),new Vector3(-9,0,-35)}){Prop("BookCase1_C1",room,p,90,1.2f);Crates(room,p+Vector3.forward*2,3);}
        Prop("Sofa1_C1",room,new Vector3(-12,0,-23),90,1.3f);Prop("Cabinet1_C1",room,new Vector3(-20,0,-36),0,1.2f);
        var records=Group("Service records / concealed evidence location",furnishings);Desk(records,new Vector3(-24,0,-45),180,true);Crates(records,new Vector3(-20,0,-46),6);Prop("Cabinet1_C1",records,new Vector3(-27,0,-41),90,1.3f);
        Sign(room,"DUTY POST\nLAST CHECK-IN 03:15",new Vector3(-23,2.4f,-37.6f),0,7);
    }
    static void DressWorkshop()
    {
        var room=Group("Workshop / electrical repair and stores",furnishings);Desk(room,new Vector3(14,0,-18),180);Desk(room,new Vector3(25,0,-18),180);Desk(room,new Vector3(14,0,-30),0,true);
        Prop("SM_Prop_Generator_Small_01",room,new Vector3(25,0,-30),0,1.3f);Prop("SM_Prop_Cable_01",room,new Vector3(23,.03f,-28),0,1,false);Prop("SM_Prop_Light_Portable_01",room,new Vector3(27,0,-24),270,1,false);Crates(room,new Vector3(21,0,-32),6);Crates(room,new Vector3(11.5f,0,-24),3);
        foreach(var p in new[]{new Vector3(18,0,-15),new Vector3(29,0,-20)})Prop("Cabinet1_C1",room,p,90,1.2f);
    }
    static void DressRelay()
    {
        var room=Group("Signal relay / severed communications",furnishings);Desk(room,new Vector3(-24,0,-61),180,true);Desk(room,new Vector3(-18,0,-70),0);Prop("SM_Prop_Generator_Small_01",room,new Vector3(-26,0,-72),0,1.2f);Crates(room,new Vector3(-27,0,-66),3);Prop("SM_Prop_Cable_01",room,new Vector3(-23,.03f,-66),12,1.1f,false);TaskLight(room,new Vector3(-20,3,-67),true);
        Sign(room,"SIGNAL RELAY\nLINK LOST / NO DEPARTURE LOGGED",new Vector3(-21,2.5f,-75.5f),0,10);
    }
    static void DressOperations()
    {
        var room=Group("Operations / records and coordination",furnishings);
        foreach(var p in new[]{new Vector3(-6,0,-55),new Vector3(3,0,-55),new Vector3(-6,0,-68),new Vector3(3,0,-68),new Vector3(12,0,-55),new Vector3(22,0,-55)})Desk(room,p,180);
        Prop("Sofa1_C1",room,new Vector3(-8,0,-61),90,1.3f);foreach(var p in new[]{new Vector3(11,0,-68),new Vector3(16,0,-68),new Vector3(24,0,-68)}){Prop("BookCase1_C1",room,p,0,1.3f);Crates(room,p+Vector3.forward*2,3);}
        Desk(room,new Vector3(16,0,-65),0,true);Sign(room,"EXCHANGE SCHEDULE\nD-17 / FIRST LIGHT",new Vector3(18,2.4f,-71.6f),0,9);
    }
    static void DressCourts()
    {
        var yard=Group("Courtyards / route cover and rear logistics",furnishings);
        foreach(var p in new[]{new Vector3(-4,0,-15),new Vector3(6,0,-30),new Vector3(-5,0,-42),new Vector3(18,0,-43),new Vector3(-18,0,-81),new Vector3(11,0,-80)}){Crates(yard,p,6);Prop("SM_Prop_Barricade_01",yard,p+new Vector3(0,0,-2),90,1.1f);}
        Prop("SM_Prop_Generator_Small_01",yard,new Vector3(25,0,-82),180,1.5f);Prop("SM_Prop_Light_Portable_01",yard,new Vector3(-5,0,-80),0,1.1f,false);
        Sign(yard,"EXFIL / INSERTION COURT",new Vector3(-3.5f,2.5f,18),180,14);
        Sign(yard,"COVERED SERVICE ROUTE",new Vector3(30,2.2f,-8),90,9);
    }
    static void Sign(Transform parent,string text,Vector3 point,float yaw,float width)
    {
        var t=Group("Wall sign / "+text.Split('\n')[0],parent);t.SetPositionAndRotation(point,Quaternion.Euler(0,yaw,0));var label=t.gameObject.AddComponent<TextMeshPro>();label.font=font;label.text=text;label.fontSize=3.1f;label.color=new Color(.88f,.83f,.65f);label.alignment=TextAlignmentOptions.Center;label.rectTransform.sizeDelta=new Vector2(width,1.2f);label.raycastTarget=false;
    }
    static void AddAreas()
    {
        foreach(var w in Wings){var t=Group("Map / "+w.name,layout);t.position=w.Centre;var a=t.gameObject.AddComponent<TacticalMapArea>();a.title=w.name;a.size=new Vector2(w.w,w.d);}
        foreach(var pair in new[]{("Insertion / Exfil",new Vector3(-3,0,12)),("Central courtyard",new Vector3(1,0,-28)),("Covered service",new Vector3(29,0,-44)),("Rear service yard",new Vector3(4,0,-81))}){
            var t=Group("Map / "+pair.Item1,layout);t.position=pair.Item2;var a=t.gameObject.AddComponent<TacticalMapArea>();a.title=pair.Item1;a.size=new Vector2(12,12);
        }
    }
    static void TaskLight(Transform parent,Vector3 point,bool flicker)
    {
        var t=Group("Localized task illumination",parent);t.position=point;var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.range=8;l.intensity=20;l.color=flicker?new Color(.53f,.7f,.8f):new Color(1,.73f,.42f);l.shadows=LightShadows.None;if(flicker){var f=t.gameObject.AddComponent<LightFlickerEffect>();f.variation=.035f;f.speed=2;}
    }
    static void LightScene()
    {
        foreach(var l in All<Light>().Where(l=>l.type==LightType.Directional)){l.intensity=.38f;l.color=new Color(.58f,.68f,.85f);l.shadows=LightShadows.Soft;}
        foreach(var p in new[]{new Vector3(0,4,8),new Vector3(1,4,-20),new Vector3(1,4,-43),new Vector3(29,4,-49),new Vector3(-29,4,-53),new Vector3(0,4,-79)})TaskLight(layout,p,false);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.29f,.33f,.39f);RenderSettings.fog=false;
    }
    static void AddHidingSpots()
    {
        foreach(var p in new[]{new Vector3(-29.5f,0,0),new Vector3(-26,0,-46),new Vector3(27,0,-32),new Vector3(-17,0,-74),new Vector3(0,0,-69),new Vector3(-4,0,-47),new Vector3(28,0,-82)}){
            var path=Resolve("BodyHideSupplyCrate");assetUse.Add(path);var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),layout);go.name="Concealment / supply container";go.transform.position=p;
            const string interaction="Assets/Prefabs/BodyHidingSpot.prefab";assetUse.Add(interaction);var marker=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(interaction),go.transform);marker.transform.localPosition=Vector3.zero;marker.name="Genesis concealment / "+p.x+" / "+p.z;
            var spot=marker.GetComponent<BodyHidingSpot>();var settings=new SerializedObject(spot);settings.FindProperty("concealer").objectReferenceValue=go.transform;
            var storage=(Transform)settings.FindProperty("storageAnchor").objectReferenceValue;var removal=(Transform)settings.FindProperty("removalAnchor").objectReferenceValue;storage.localPosition=new Vector3(0,.288f,0);removal.localPosition=new Vector3(0,.288f,2);settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    static void BakeLayout()
    {
        Physics.SyncTransforms();surface.BuildNavMesh();Require(surface.navMeshData!=null,"Reconstructed layout must have a native navigation bake.");var data=surface.navMeshData;string path=Folder+"/GenesisLayoutNavigation.asset";var saved=AssetDatabase.LoadAssetAtPath<NavMeshData>(path);surface.RemoveData();
        if(saved==null){saved=data;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(data,saved);Object.DestroyImmediate(data);EditorUtility.SetDirty(saved);}surface.navMeshData=saved;surface.AddData();
    }
    static Vector3 Floor(Vector3 point,float distance=2){Require(NavMesh.SamplePosition(point,out var hit,distance,NavMesh.AllAreas),"No floor at "+point);return hit.position;}
    static void PlacePatrols()
    {
        var manager=All<WaypointManager>().FirstOrDefault();if(manager!=null)foreach(Transform t in manager.transform.Cast<Transform>().ToArray())t.gameObject.SetActive(false);
        var routes=Group("New patrol circuits / existing AI",layout);var guards=All<NPCController>();Require(guards.Length==6,"Preserve the six existing enemy identities.");
        for(int g=0;g<guards.Length;g++){
            var route=Group("Patrol "+(g+1),routes);var points=new List<Waypoint>();foreach(var p in Patrols[g]){var t=Group("Patrol waypoint",route);t.position=Floor(p,3);var w=t.gameObject.AddComponent<Waypoint>();w.idleDuration=3+(g%3);points.Add(w);}guards[g].waypoints=points.ToArray();var sight=guards[g].GetComponent<FieldOfView>();if(sight!=null){sight.obstacleMask=sight.obstacleMask.value|1;sight.sightHeight=1.6f;}var agent=guards[g].GetComponent<NavMeshAgent>();guards[g].transform.position=points[0].transform.position+Vector3.up*agent.baseOffset*Mathf.Abs(agent.transform.lossyScale.y);guards[g].transform.rotation=Quaternion.LookRotation(points[1].transform.position-points[0].transform.position);
        }
        var player=All<PlayerScript>().Single();var nav=player.GetComponent<NavMeshAgent>();var floor=Floor(new Vector3(-2.18f,0,14.07f));player.transform.position=floor+Vector3.up*nav.baseOffset*Mathf.Abs(nav.transform.lossyScale.y);
    }
    static void Combine(Transform group,string name)
    {
        var filters=group.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh!=null&&f.GetComponent<MeshRenderer>()!=null).ToArray();var materials=filters.SelectMany(f=>f.GetComponent<MeshRenderer>().sharedMaterials).Distinct().ToArray();int index=0;
        foreach(var material in materials){var items=new List<CombineInstance>();foreach(var f in filters){var ms=f.GetComponent<MeshRenderer>().sharedMaterials;for(int sub=0;sub<Math.Min(ms.Length,f.sharedMesh.subMeshCount);sub++)if(ms[sub]==material)items.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=sub,transform=group.worldToLocalMatrix*f.transform.localToWorldMatrix});}
            if(items.Count==0)continue;var mesh=new Mesh{name=name+" / verified modular floor"};mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.CombineMeshes(items.ToArray(),true,true);string path=Folder+"/"+name+"-"+(index++)+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(saved==null){saved=mesh;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);}var part=Group("Batched production floor / "+material.name,group);part.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;part.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        foreach(Transform child in group.Cast<Transform>().Where(t=>!t.name.StartsWith("Batched production floor")).ToArray())Object.DestroyImmediate(child.gameObject);
    }
    static void CaptureLayout()
    {
        Open();layout=All<Transform>().Single(t=>t.name==LayoutName);var p=layout.GetComponent<PaperTrailArchitecturalPresentation>();p.SetEnclosed(false);
        Capture("layout-overview",new Vector3(70,112,82),new Vector3(0,0,-34),true,64);
        Capture("layout-listening-wing",new Vector3(-2,24,-4),new Vector3(-18,0,-29));
        Capture("layout-workshop",new Vector3(3,19,-2),new Vector3(21,0,-25));
        Capture("layout-operations",new Vector3(30,23,-35),new Vector3(7,0,-63));
        Capture("layout-relay",new Vector3(-8,15,-48),new Vector3(-21,0,-68));
        Capture("layout-central-court",new Vector3(8,3,-9),new Vector3(0,1,-48));
        p.SetEnclosed(true);Capture("layout-exterior",new Vector3(36,15,32),new Vector3(-3,2,-16));p.SetEnclosed(false);
    }
}
