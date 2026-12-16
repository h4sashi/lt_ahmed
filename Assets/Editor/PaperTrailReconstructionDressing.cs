using System;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using Object=UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    static TMP_FontAsset font;
    static Material charcoal, brass, document;
    static Transform props;
    static partial void Dress()
    {
        Require(File.Exists(Evidence+"/blockout-validation.txt"),"Spatial validation must pass before final dressing.");
        Open();Require(world!=null && world.Find("Final furnishings")==null,"Missing blockout or final environment already authored.");
        var flow=All<MissionFlowController>().Single();font=flow.stages.First().presentation.objectiveText.font;
        charcoal=NewMaterial("FacilityCharcoal",new Color(.045f,.075f,.085f));brass=NewMaterial("FacilityBrass",new Color(.83f,.55f,.22f));document=NewMaterial("FacilityPaper",new Color(.86f,.82f,.66f));
        // Replace the validated blockout shell with tiled native modular assets.
        var wallRoot=world.Cast<Transform>().Single(t=>t.name=="Architecture / independent partitions");
        foreach(Transform old in wallRoot.Cast<Transform>().ToArray()){
            var p=old.position;var s=old.lossyScale;bool ns=s.z>s.x;float length=ns?s.z:s.x;int count=Mathf.CeilToInt(length/5f);float step=length/count;
            for(int i=0;i<count;i++){
                var center=p+(ns?Vector3.forward:Vector3.right)*(-length/2+step*(i+.5f));
                Fit(Office+"Ext_Walls/Wall1_01.prefab",center-Vector3.up*2.4f,new Vector3(step,4.8f,.55f),ns?90:0,wallRoot,true);
            }
            Object.DestroyImmediate(old.gameObject);
        }
        foreach(var room in Rooms){
            var parent=world.Find(room.name);var old=parent.Find("Blockout floor");if(old!=null)Object.DestroyImmediate(old.gameObject);
            for(float x=room.x;x<room.x+room.w-.01f;x+=5)for(float z=room.z;z<room.z+room.d-.01f;z+=5){float w=Mathf.Min(5,room.x+room.w-x),d=Mathf.Min(5,room.z+room.d-z);Fit(Office+"Ext_Floor/Floor"+room.finish+"_01.prefab",new Vector3(x+w/2,-.3f,z+d/2),new Vector3(w,.3f,d),0,parent,true);}
        }
        props=new GameObject("Final furnishings").transform;props.SetParent(world,false);
        // Door frames are architectural openings, not invisible gates. The entrance leaf is staged later.
        foreach(var spec in new[]{new Vector3(12,0,0),new Vector3(10,0,20),new Vector3(42,0,20),new Vector3(60,0,20),new Vector3(10,0,56),new Vector3(16,0,76),new Vector3(42,0,76),new Vector3(62,0,76),new Vector3(75,0,76)})Fit(Office+"Ext_Doors/DoorFrame_01.prefab",spec,new Vector3(6,4.8f,.5f),0,props,false);
        foreach(var spec in new[]{new Vector3(24,0,10),new Vector3(36,0,36),new Vector3(36,0,66),new Vector3(48,0,10),new Vector3(48,0,34),new Vector3(48,0,62),new Vector3(70,0,10),new Vector3(70,0,34),new Vector3(70,0,62),new Vector3(80,0,10)})Fit(Office+"Ext_Doors/DoorFrame_01.prefab",spec,new Vector3(6,4.8f,.5f),90,props,false);
        // Reception has a working desk, visitor seating, directory and an officer sightline through security.
        Desk(new Vector3(18,0,13),180);Place("Sofa1_C1",new Vector3(4,0,6),1.55f,90);Place("SideTable1_C1",new Vector3(4,0,10),1.05f,0);Place("Plant_02",new Vector3(21,0,3),2.6f,0);
        Place("MemoBoard_01",new Vector3(7,2,19.5f),1.3f,0);
        Desk(new Vector3(32,0,5),0);Place("WorkChair1_C1",new Vector3(32,0,8),2f,180);
        Fit(Office+"Int_Furniture/Cabinet1_C1.prefab",new Vector3(27,0,17),new Vector3(3,3.4f,1.3f),0,props,true);
        // Distinct offices: personnel processing, transcription and a director's office.
        foreach(var p in new[]{new Vector3(5,0,28),new Vector3(25,0,28),new Vector3(5,0,48),new Vector3(27,0,48)})Desk(p,0);
        Place("ConferenceTable_01",new Vector3(27,0,39),1.4f,90);Place("WorkChair1_C1",new Vector3(23,0,39),2f,90);Place("WorkChair1_C1",new Vector3(31,0,39),2f,270);
        foreach(float z in new[]{26f,44f,52f})Place("BookCase1_C1",new Vector3(33,0,z),3.4f,90);
        Desk(new Vector3(8,0,69),180);Place("WorkChair1_C1",new Vector3(8,0,72),2f,180);Place("Sofa1_C1",new Vector3(26,0,71),1.55f,180);Place("Plant_02",new Vector3(32,0,72),2.6f,0);
        Place("BookCase2_C1",new Vector3(3,0,62),3.5f,90);
        // Public route has intermittent cover and observation pockets, rather than an uninterrupted firing lane.
        foreach(float z in new[]{30f,50f,68f})Fit(Office+"Int_Furniture/Storage1_C1.prefab",new Vector3(46,0,z),new Vector3(2,1.8f,3.5f),90,props,true);
        // Dispatch, storage and maintenance use actual warehouse and utility assets from other packs.
        var pallet=FindPrefab("SM_Prop_Pallet_Loaded_01","Assets/PolygonBattleRoyale");
        foreach(var p in new[]{new Vector3(54,0,5),new Vector3(65,0,15),new Vector3(54,0,24),new Vector3(65,0,44)})Fit(pallet,p,new Vector3(4,2.8f,3.5f),0,props,true);
        foreach(var p in new[]{new Vector3(52,0,38),new Vector3(67,0,30),new Vector3(53,0,69),new Vector3(66,0,52)})Place("Storage1_C1",p,3.4f,0);
        var locker=FindPrefab("SM_Prop_Locker_01","Assets/PolygonMilitary");foreach(float z in new[]{55f,59f,68f})Fit(locker,new Vector3(68,0,z),new Vector3(1.5f,3.4f,1.5f),270,props,true);
        Desk(new Vector3(60,0,65),180);Place("Box_01",new Vector3(56,0,54),1.6f,0);Place("Box_01",new Vector3(59,0,54),1.3f,8);
        // Archive stacks and separate receiving cage create cross aisles and genuine architectural separation.
        foreach(float x in new[]{8f,20f,32f,44f})foreach(float z in new[]{86f,96f}){
            Place("BookCase1_C1",new Vector3(x,0,z),3.9f,0);Place("BookCase2_C1",new Vector3(x,0,z+1.5f),3.9f,180);
        }
        Desk(new Vector3(12,0,99),180);Place("Storage1_C1",new Vector3(58,0,100),3.5f,0);Fit(pallet,new Vector3(76,0,88),new Vector3(4,2.8f,4),0,props,true);
        // Exterior arrival and loading bay share the building's logistics language.
        var barrier=FindPrefab("SM_Prop_Cinderblock_Wall_01","Assets/PolygonBattleRoyale");
        foreach(float x in new[]{3f,22f,32f,43f})Fit(barrier,new Vector3(x,0,-17),new Vector3(5,2.2f,.6f),0,props,true);
        var roadLight=FindPrefab("SM_Env_Road_Lights_01","Assets/PolygonMilitary");Fit(roadLight,new Vector3(3,0,-3),new Vector3(1.2f,8,.7f),0,props,false);Fit(roadLight,new Vector3(94,0,17),new Vector3(1.2f,8,.7f),180,props,false);
        Fit(pallet,new Vector3(92,0,3),new Vector3(4,2.8f,4),0,props,true);Desk(new Vector3(89,0,16),180);
        var file=EvidencePoint("Classified file / GENESIS",new Vector3(12,0,96),new Vector3(12,1.5f,98.5f),"GENESIS / LAST CONTACT");
        var index=EvidencePoint("Director archive routing index",new Vector3(8,0,66),new Vector3(8,1.5f,68.5f),"ARCHIVE TRANSFER / 04");
        var memo=EvidencePoint("D-17 correspondence",new Vector3(60,0,62),new Vector3(60,1.5f,64.5f),"D-17 / RETAIN ORIGINAL");
        var route=new GameObject("Service route checkpoint");route.transform.SetParent(props,false);route.transform.position=new Vector3(75,0,54);
        var required=flow.stages.First(s=>s.required).presentation;var memoBrief=flow.stages.First(s=>s.objectiveId=="d17-memo").presentation;var routeBrief=flow.stages.First(s=>s.objectiveId=="service-route").presentation;
        required.Objectives="Recover the classified file in the archive. The director's routing index identifies the active transfer.";required.timer=11;required.onStart=new UnityEvent();required.onComplete=new UnityEvent();
        var indexBrief=new GameObject("Locate the archive routing index").AddComponent<MissionObjective>();indexBrief.transform.SetParent(flow.transform,false);indexBrief.Objectives="Find the director's routing index. Public corridor, office route or east service passage.";indexBrief.objectiveText=required.objectiveText;indexBrief.presentation=required.presentation;indexBrief.timer=12;indexBrief.onStart=new UnityEvent();indexBrief.onComplete=new UnityEvent();
        memoBrief.Objectives="Optional: recover D-17 correspondence in maintenance.";routeBrief.Objectives="Optional: infiltrate through the east service corridor.";
        flow.stages=new[]{
            new MissionStage{objectiveId="archive-index",condition=MissionCondition.Interact,presentation=indexBrief,destination=index.transform,marker=index,actionLabel="READ INDEX",radius=3.2f},
            new MissionStage{objectiveId="classified-file",prerequisites=new[]{"archive-index"},condition=MissionCondition.Interact,presentation=required,destination=file.transform,marker=file,actionLabel="TAKE FILE",radius=3.2f},
            new MissionStage{objectiveId="d17-memo",required=false,condition=MissionCondition.Interact,presentation=memoBrief,destination=memo.transform,marker=memo,actionLabel="READ D-17",radius=3.2f},
            new MissionStage{objectiveId="service-route",required=false,condition=MissionCondition.Reach,presentation=routeBrief,destination=route.transform,radius=3.2f}
        };
        flow.extractionBriefing.Objectives="GENESIS: the missing operative was still reporting after the clearance order. Extract through the east loading bay.";flow.extractionBriefing.timer=12;
        flow.manager.requiredObjectives=new[]{indexBrief,required};flow.manager.missionDisplayName="PAPER TRAIL PROTOCOL 1";
        flow.extraction.transform.localScale=Vector3.one;flow.extraction.transform.rotation=Quaternion.identity;
        foreach(var oldCollider in flow.extraction.GetComponents<Collider>())if(!(oldCollider is BoxCollider))Object.DestroyImmediate(oldCollider);
        foreach(var old in world.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Blockout destination")).ToArray())Object.DestroyImmediate(old.gameObject);
        var beacon=new GameObject("Loading bay extraction perimeter");beacon.transform.SetParent(props,false);var line=beacon.AddComponent<LineRenderer>();line.useWorldSpace=true;line.loop=true;line.widthMultiplier=.12f;line.positionCount=4;line.SetPositions(new[]{new Vector3(85,.05f,6),new Vector3(93,.05f,6),new Vector3(93,.05f,13),new Vector3(85,.05f,13)});line.sharedMaterial=brass;flow.extraction.beacon=beacon;
        Signs();AuthorPatrols();Hiding();Lighting();
        var surface=world.GetComponent<Unity.AI.Navigation.NavMeshSurface>();Bake(surface);flow.ValidatePlan();Save();
        Capture("after-overhead",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);
        Capture("after-arrival",new Vector3(29,22,-30),Quaternion.LookRotation(new Vector3(22,1,8)-new Vector3(29,22,-30)));
        Capture("after-archive",new Vector3(30,28,66),Quaternion.Euler(55,0,0));
    }
    static string FindPrefab(string name,string root="Assets/LowPolyOfficeInterior")
    {var path=AssetDatabase.FindAssets(name+" t:Prefab",new[]{root}).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p)==name);Require(path!=null,"Missing inventoried prefab: "+name);return path;}
    static Bounds BoundsOf(GameObject go){var rs=go.GetComponentsInChildren<Renderer>(true).Where(r=>!(r is ParticleSystemRenderer)).ToArray();Require(rs.Length>0,"No static bounds for "+go.name);var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);return b;}
    static GameObject Fit(string path,Vector3 floor,Vector3 size,float yaw,Transform parent,bool solid)
    {
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),parent);go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);var b=BoundsOf(go);
        if(path.Contains("DoorFrame"))foreach(Transform child in go.transform)child.gameObject.SetActive(false);
        go.transform.localScale=Vector3.Scale(go.transform.localScale,new Vector3(size.x/Mathf.Max(.001f,b.size.x),size.y/Mathf.Max(.001f,b.size.y),size.z/Mathf.Max(.001f,b.size.z)));b=BoundsOf(go);go.transform.position=-b.center+Vector3.up*(size.y/2);go.transform.RotateAround(Vector3.zero,Vector3.up,yaw);go.transform.position+=floor;
        foreach(var c in go.GetComponentsInChildren<Collider>(true))Object.DestroyImmediate(c);
        if(solid){var box=go.AddComponent<BoxCollider>();var bounds=BoundsOf(go);box.center=go.transform.InverseTransformPoint(bounds.center);var local=new Bounds(box.center,Vector3.zero);for(int i=0;i<8;i++)local.Encapsulate(go.transform.InverseTransformPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));box.size=local.size;}
        return go;
    }
    static GameObject Place(string name,Vector3 floor,float height,float yaw)
    {
        var path=FindPrefab(name);var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,props);go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);var b=BoundsOf(go);var size=b.size*(height/b.size.y);Object.DestroyImmediate(go);return Fit(path,floor,size,yaw,props,true);
    }
    static void Desk(Vector3 p,float yaw)
    {
        Place("Desk2_C1",p,1.5f,yaw);var q=Quaternion.Euler(0,yaw,0);Place("Pc1_C1",p+Vector3.up*1.52f+q*new Vector3(0,0,.15f),1.0f,yaw);Place("Doc_04",p+Vector3.up*1.52f+q*new Vector3(.65f,0,-.3f),.07f,yaw);
    }
    static GameObject EvidencePoint(string name,Vector3 access,Vector3 visual,string caption)
    {
        var root=new GameObject(name);root.transform.SetParent(props,false);root.transform.position=access;
        var dossier=Place("MagazineFile_01",visual,.55f,0);dossier.transform.SetParent(root.transform,true);
        var cover=Box("Evidence folder",visual+Vector3.up*.08f,new Vector3(.8f,.12f,1.05f),brass,root.transform);Object.DestroyImmediate(cover.GetComponent<Collider>());
        Label(caption,visual+new Vector3(0,.15f,0),new Vector3(90,0,0),2,.18f,root.transform);
        return root;
    }
    static void Label(string text,Vector3 p,Vector3 euler,float width,float size,Transform parent)
    {var go=new GameObject(text.Replace('\n',' '),typeof(TextMeshPro));go.transform.SetParent(parent,false);go.transform.SetPositionAndRotation(p,Quaternion.Euler(euler));var t=go.GetComponent<TextMeshPro>();t.font=font;t.text=text;t.fontSize=size*10;t.enableAutoSizing=true;t.fontSizeMin=Mathf.Min(5,size*10);t.fontSizeMax=size*10;t.color=new Color(.94f,.82f,.56f);t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(width,3);}
    static void Refine()
    {
        Open();props=world.Find("Final furnishings");font=All<MissionFlowController>().Single().stages[0].presentation.objectiveText.font;
        Require(props.Find("Records population")==null,"Room details already authored.");
        foreach(var text in props.GetComponentsInChildren<TextMeshPro>(true)){text.fontSize*=10;text.enableAutoSizing=true;text.fontSizeMin=Mathf.Min(5,text.fontSize);text.fontSizeMax=text.fontSize;}
        var population=new GameObject("Records population").transform;population.SetParent(props,false);
        foreach(float x in new[]{8f,20f,32f,44f})foreach(float z in new[]{86f,96f})foreach(float h in new[]{.45f,1.35f,2.25f})foreach(float offset in new[]{-.38f,.38f}){
            var file=Place("MagazineFile_02",new Vector3(x+offset,h,z-.32f),.65f,0);file.transform.SetParent(population,true);
        }
        foreach(var p in new[]{new Vector3(5,0,26),new Vector3(25,0,26),new Vector3(5,0,46),new Vector3(27,0,46),new Vector3(18,0,15)}){var chair=Place("WorkChair1_C1",p,2,0);chair.transform.SetParent(population,true);}
        foreach(var p in new[]{new Vector3(51,0,7),new Vector3(57,0,7),new Vector3(63,0,17),new Vector3(57,0,25),new Vector3(64,0,43),new Vector3(51,0,41)}){
            var box=Place("Box_01",p,1.4f,0);box.transform.SetParent(population,true);var tag=Place("Doc_04",p+Vector3.up*1.42f,.03f,0);tag.transform.SetParent(population,true);
        }
        var detector=FindPrefab("SM_Prop_Metal_Detector_01","Assets/PolygonMilitary");Fit(detector,new Vector3(42,0,18),new Vector3(4.4f,4.3f,1.4f),0,population,false);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/FacilityCharcoal.mat");foreach(float x in new[]{40f,44f})Box("Detector physical post",new Vector3(x,2.1f,18),new Vector3(.45f,4.2f,1.4f),mat,population);
        var generator=FindPrefab("SM_Prop_Generator_01","Assets/PolygonBattleRoyale");Fit(generator,new Vector3(52,0,52),new Vector3(3.5f,2.8f,3.5f),0,population,true);
        Label("SECURITY\nSCREENING IN PROGRESS",new Vector3(42,4.4f,18),Vector3.zero,6,1.1f,population);
        Label("D-17\nHOLD FOR TRANSFER",new Vector3(54,3.1f,5),Vector3.zero,4,.7f,population);
        Label("MISSING OPERATIVE\nGENESIS / LAST CONTACT 0315",new Vector3(12,2.3f,100.5f),Vector3.zero,9,1.2f,population);
        // The extraction arrow originally used a sphere; the new loading bay owns a single box.
        var gate=All<MissionFlowController>().Single().extraction;gate.transform.localScale=Vector3.one;gate.transform.rotation=Quaternion.identity;foreach(var c in gate.GetComponents<Collider>())if(!(c is BoxCollider))Object.DestroyImmediate(c);
        Bake(world.GetComponent<Unity.AI.Navigation.NavMeshSurface>());Save();
        Capture("after-overhead",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);Capture("after-arrival",new Vector3(29,22,-30),Quaternion.LookRotation(new Vector3(22,1,8)-new Vector3(29,22,-30)));Capture("after-archive",new Vector3(30,28,66),Quaternion.Euler(55,0,0));
    }
    static void Signs()
    {
        foreach(var r in Rooms)Label(r.name.ToUpperInvariant(),new Vector3(r.x+r.w/2,.035f,r.z+2.5f),new Vector3(90,0,0),Mathf.Max(8,r.w-2),1.7f,props);
        foreach(var item in new[]{("INTELLIGENCE REGISTRY\nVISITORS / SECURITY →",new Vector3(12,3,19.6f)),("DIRECTOR / TRANSFER INDEX",new Vector3(19,3,75.6f)),("CLASSIFIED ARCHIVE\nTRANSFER IN PROGRESS",new Vector3(37,3,103.6f)),("D-17 / DISPATCH HOLD\nRETAIN THE ORIGINAL CLEARANCE STAMP",new Vector3(60,3,75.6f)),("EXTRACTION / EAST LOADING",new Vector3(89,3,19.6f))}){
            var board=Box("Wayfinding / "+item.Item1,item.Item2,new Vector3(12,2.4f,.12f),charcoal,props);Object.DestroyImmediate(board.GetComponent<Collider>());Label(item.Item1,item.Item2+Vector3.back*.09f,Vector3.zero,11,2.1f,props);
        }
        // Narrative evidence is placed in rooms that could actually produce it.
        Label("CLEARANCE LOG\n0210 / BUILDING CLEARED\n0240 / TRANSFER AUTHORIZED",new Vector3(31,2.2f,19.6f),Vector3.zero,11,1.5f,props);
        Label("PERSONNEL / GENESIS\nLAST CONTACT: 0315\nDO NOT ARCHIVE AS CLOSED",new Vector3(12,2.8f,103.6f),Vector3.zero,13,1.7f,props);
    }
    static void AuthorPatrols()
    {
        var guards=All<NPCController>();var patrols=new[]{
            new[]{new Vector3(40,0,8),new Vector3(40,0,16),new Vector3(43,0,27),new Vector3(44,0,16)},
            new[]{new Vector3(10,0,26),new Vector3(10,0,34),new Vector3(14,0,44),new Vector3(10,0,52)},
            new[]{new Vector3(25,0,54),new Vector3(29,0,62),new Vector3(23,0,68),new Vector3(15,0,66)},
            new[]{new Vector3(42,0,38),new Vector3(42,0,54),new Vector3(42,0,72),new Vector3(39,0,62)},
            new[]{new Vector3(56,0,28),new Vector3(63,0,28),new Vector3(63,0,39),new Vector3(56,0,41)},
            new[]{new Vector3(56,0,57),new Vector3(64,0,57),new Vector3(64,0,69),new Vector3(56,0,69)},
            new[]{new Vector3(20,0,82),new Vector3(36,0,82),new Vector3(36,0,100),new Vector3(20,0,100)},
            new[]{new Vector3(61,0,82),new Vector3(73,0,82),new Vector3(73,0,99),new Vector3(61,0,99)}
        };
        var root=new GameObject("New facility patrols");root.transform.SetParent(world,false);var log=new StringBuilder();
        for(int i=0;i<guards.Length;i++){
            var guard=guards[i];guard.name="Registry guard "+(i+1);guard.transform.SetPositionAndRotation(patrols[i][0],Quaternion.LookRotation(patrols[i][1]-patrols[i][0]));guard.enabled=true;guard.gameObject.SetActive(true);
            guard.waypoints=patrols[i].Select((p,j)=>{var point=new GameObject("Registry "+(i+1)+" / "+(j+1)).AddComponent<Waypoint>();point.transform.SetParent(root.transform,false);point.transform.position=p;point.idleDuration=j==1?5:2;return point;}).ToArray();
            var agent=guard.GetComponent<NavMeshAgent>();agent.enabled=true;agent.speed=2.4f;
            var fov=guard.GetComponent<FieldOfView>();if(fov!=null){fov.viewRadius=15;fov.viewAngle=85;fov.sightHeight=2.2f;fov.obstacleMask=fov.obstacleMask.value|1;}
            PrefabUtility.RecordPrefabInstancePropertyModifications(guard);PrefabUtility.RecordPrefabInstancePropertyModifications(agent);if(fov!=null)PrefabUtility.RecordPrefabInstancePropertyModifications(fov);EditorUtility.SetDirty(guard);
            log.AppendLine(guard.name+": "+string.Join(" → ",patrols[i].Select(p=>p.ToString())));
        }
        File.WriteAllText(Evidence+"/new-patrols.txt",log.ToString());
    }
    static void Hiding()
    {
        var positions=new[]{new Vector3(3,0,16),new Vector3(3,0,34),new Vector3(32,0,60),new Vector3(52,0,17),new Vector3(52,0,46),new Vector3(66,0,73),new Vector3(4,0,100)};
        foreach(var p in positions){
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BodyHidingSpot.prefab"),world);go.name="Registry concealment "+p.x+" / "+p.z;go.transform.SetPositionAndRotation(p,Quaternion.identity);var spot=go.GetComponent<BodyHidingSpot>();
            var container=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BodyHideOfficeCabinet.prefab"),go.transform);container.transform.localPosition=Vector3.zero;container.transform.localRotation=Quaternion.identity;
            var settings=new SerializedObject(spot);var storage=(Transform)settings.FindProperty("storageAnchor").objectReferenceValue;var removal=(Transform)settings.FindProperty("removalAnchor").objectReferenceValue;storage.position=p+Vector3.up*.05f;removal.position=p+new Vector3(3.2f,.05f,0);settings.FindProperty("concealer").objectReferenceValue=container.transform;settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    static void Lighting()
    {
        var old=world.Find("Blockout work light");if(old!=null)Object.DestroyImmediate(old.gameObject);
        var rig=new GameObject("Facility / predawn lighting");rig.transform.SetParent(world,false);var sun=new GameObject("Predawn fill").AddComponent<Light>();sun.transform.SetParent(rig.transform,false);sun.type=LightType.Directional;sun.color=new Color(.66f,.78f,1);sun.intensity=.85f;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(55,-28,0);RenderSettings.sun=sun;RenderSettings.ambientLight=new Color(.42f,.45f,.48f);RenderSettings.fog=false;
        foreach(var r in Rooms){var go=new GameObject(r.name+" / task lighting");go.transform.SetParent(rig.transform,false);go.transform.position=new Vector3(r.x+r.w/2,7,r.z+r.d/2);var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=r.name.Contains("Archive")||r.name.Contains("Service")?new Color(.60f,.82f,.87f):new Color(1,.82f,.59f);light.intensity=2.2f;light.range=Mathf.Max(r.w,r.d)*.75f;light.shadows=LightShadows.None;
            if(r.z>=0 && r.x<80){Place("Lamp_01",new Vector3(r.x+r.w-2,3.3f,r.z+r.d-2),1.1f,0);}
        }
    }
    static void PolishEnvironment()
    {
        Open();props=world.Find("Final furnishings");font=All<MissionFlowController>().Single().stages[0].presentation.objectiveText.font;
        var previous=world.Find("New facility patrols");if(previous!=null)Object.DestroyImmediate(previous.gameObject);AuthorPatrols();
        foreach(var go in props.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("DoorFrame_")).ToArray())foreach(Transform child in go)child.gameObject.SetActive(false);
        if(props.Find("Final archive and exterior detail")==null){
            var detail=new GameObject("Final archive and exterior detail").transform;detail.SetParent(props,false);
            foreach(float x in new[]{8f,20f,32f,44f})foreach(float z in new[]{86f,96f})foreach(float offset in new[]{-2f,2f}){
                foreach(float back in new[]{0f,1.5f}){var shelf=Place("BookCase1_C1",new Vector3(x+offset,0,z+back),3.9f,back==0?0:180);shelf.transform.SetParent(detail,true);}
                foreach(float h in new[]{.45f,1.35f,2.25f}){var files=Place("MagazineFile_02",new Vector3(x+offset,h,z-.32f),.65f,0);files.transform.SetParent(detail,true);}
            }
            var grass=FindPrefab("SM_Env_Grass_Square_01","Assets/PolygonBattleRoyale");Fit(grass,new Vector3(40,-.65f,42),new Vector3(160,.3f,180),0,detail,false);
            var apron=FindPrefab("SM_Env_Concrete_Base_01","Assets/PolygonBattleRoyale");Fit(apron,new Vector3(40,-.4f,42),new Vector3(104,.15f,140),0,detail,false);
            // Decorative surroundings have no collision sources and cannot create a navigation bypass.
            var tree=FindPrefab("SM_Generic_Tree_01","Assets/PolygonMilitary");foreach(var p in new[]{new Vector3(-9,-.4f,12),new Vector3(-9,-.4f,60),new Vector3(91,-.4f,58),new Vector3(91,-.4f,100)})Fit(tree,p,new Vector3(9,13,9),0,detail,false);
            charcoal=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/FacilityCharcoal.mat");var board=Box("Exterior registry identity",new Vector3(31,3.4f,-.38f),new Vector3(21,2.2f,.12f),charcoal,detail);Object.DestroyImmediate(board.GetComponent<Collider>());Label("CENTRAL INTELLIGENCE REGISTRY\nADMINISTRATION / RECORDS / DISPATCH",new Vector3(31,3.4f,-.46f),Vector3.zero,20,1.6f,detail);
            foreach(var lamp in props.Cast<Transform>().Where(t=>t.name=="Lamp_01").ToArray()){var p=lamp.position;Object.DestroyImmediate(lamp.gameObject);Fit(FindPrefab("Lamp_01"),p,new Vector3(1.2f,.4f,1.2f),0,detail,false);}
            foreach(var pc in props.Cast<Transform>().Where(t=>t.name=="Pc1_C1"&&Vector3.Distance(t.position,new Vector3(89,2,16))<3).ToArray())Object.DestroyImmediate(pc.gameObject);
        }
        Bake(world.GetComponent<Unity.AI.Navigation.NavMeshSurface>());Save();Capture("after-overhead",new Vector3(40,130,42),Quaternion.Euler(90,0,0),true,78);Capture("after-arrival",new Vector3(29,22,-30),Quaternion.LookRotation(new Vector3(22,1,8)-new Vector3(29,22,-30)));Capture("after-archive",new Vector3(30,28,66),Quaternion.Euler(55,0,0));
    }
}
