using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using LtAhmed.Missions;
using Object=UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    public const string ArtisticEvidence=ProductionEvidence+"/artistic-acceptance";
    static bool artisticEvidence;
    static readonly string[] ArtCandidates={"Reception_01","Reception_02","Desk3_C1","CornerDesk1_C1","Shelf1_C1","Shelf2_C1","Shelf3_C1","Shelf4_C2","Shelf1Box_C1_01","Storage2_C1","Storage3_C1","BookCase1_C1","Armchair1_C1","SideTable2_C1","GlassPartition_01","Partition1_01","ClothesRack1_C1","DeskOrganizer_01","LetterTray_01","LetterTray_02","Doc_01","Doc_04","Doc_06","Doc_08","MagazineFile_01","Book_01","Notebook1_C1","Pc1_C1","Xerox_01","WaterCooler_01","Clock_01","MemoBoard_02","Painting_01","Painting_03","Flags_01","FireExtinguisher_01","CleaningCart_01","VendingMachine_01","Sign_01","Ceiling1_01","Ceiling2_01","Ceiling3_01","Ceiling5_01","Roof_01","Roof_02","Roof_03","Roofbuilding_01","Roofbuilding_02","Roofpart_01","Wall1_04","Window1_02","Lamp_02","Plant_02","Plant_03","PC_Keyboard_01","Phone_01","DeskLamp_02","Box_02","Bin_01","Globe_01"};
    static void ArtisticAudit()
    {
        Open();Directory.CreateDirectory(Evidence+"/prefabs");
        var report=new StringBuilder("# Native prefab visual inspection\n\nEach numbered PNG is rendered in the running Unity Editor from the exact prefab below; original material assignments and proportions retained.\n\n");
        var root=new GameObject("Temporary native asset inspection");var sun=new GameObject("Inspection light");sun.transform.SetParent(root.transform);sun.transform.rotation=Quaternion.Euler(45,-35,0);var li=sun.AddComponent<Light>();li.type=LightType.Directional;li.intensity=1.2f;li.shadows=LightShadows.None;
        int i=0;
        try {foreach(var name in ArtCandidates){var path=AssetDatabase.FindAssets(name+" t:Prefab",new[]{"Assets/LowPolyOfficeInterior"}).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p)==name);if(path==null)continue;
            var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);var b=BoundsOf(go);var size=b.size;go.transform.position+=new Vector3(500,0,0)-b.center;b=BoundsOf(go);float d=Mathf.Max(size.x,size.y,size.z)*1.55f;
            string id=(++i).ToString("D2")+"-"+name;Capture("prefabs/"+id,b.center+new Vector3(d*.8f,d*.55f,-d),Quaternion.LookRotation(new Vector3(-d*.8f,-d*.55f,d)));
            report.AppendLine("- "+id+" | `"+path+"` | bounds "+size.ToString("F3")+" | materials "+string.Join(", ",go.GetComponentsInChildren<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m!=null).Select(AssetDatabase.GetAssetPath).Distinct()));Object.DestroyImmediate(go);
        }}finally{Object.DestroyImmediate(root);}
        File.WriteAllText(Evidence+"/visual-asset-audit.md",report.ToString());ArtisticCaptures("before");File.WriteAllText(Evidence+"/before-stats.json",JsonUtility.ToJson(SceneStatistics(),true));
    }
    static readonly (string,Vector3,Vector3)[] ArtViews={
        ("exterior",new Vector3(28,4.2f,-27),new Vector3(23,3,1)),
        ("reception",new Vector3(25,21,-2),new Vector3(13,1,12)),
        ("security",new Vector3(53,22,-1),new Vector3(35,1,12)),
        ("dispatch",new Vector3(68,20,-1),new Vector3(59,1,12)),
        ("admin-south",new Vector3(36,25,15),new Vector3(17,1,30)),
        ("admin-north",new Vector3(35,25,35),new Vector3(17,1,48)),
        ("public-circulation",new Vector3(52,32,14),new Vector3(42,1,47)),
        ("storage",new Vector3(72,26,17),new Vector3(60,1,37)),
        ("maintenance",new Vector3(72,24,46),new Vector3(59,1,64)),
        ("director",new Vector3(32,22,49),new Vector3(12,1,68)),
        ("archive-west",new Vector3(40,28,67),new Vector3(19,1,94)),
        ("archive-east",new Vector3(81,27,66),new Vector3(63,1,94)),
        ("service",new Vector3(91,27,34),new Vector3(72,1,58)),
        ("loading-bay",new Vector3(104,23,-5),new Vector3(88,1,11))};
    static readonly (string,Vector3,Vector3)[] ArtDetails={
        ("reception",new Vector3(21.7f,3.3f,5),new Vector3(14,2.1f,15)),
        ("security",new Vector3(46,3.5f,5),new Vector3(32,2,14)),
        ("dispatch",new Vector3(67,3.4f,2),new Vector3(58,2,15)),
        ("administration",new Vector3(16,3.4f,23),new Vector3(8,2,34)),
        ("administration-north",new Vector3(32,3.4f,43),new Vector3(21,2,52)),
        ("public",new Vector3(40,3.2f,23),new Vector3(43,2,47)),
        ("storage",new Vector3(66,3.5f,22),new Vector3(55,2,41)),
        ("maintenance",new Vector3(63,3.4f,51),new Vector3(58,2,67)),
        ("director",new Vector3(30,3.4f,59),new Vector3(11,2.3f,70)),
        ("archive",new Vector3(15,3.3f,79),new Vector3(25,2.4f,98)),
        ("archive-intake",new Vector3(76,3.5f,79),new Vector3(63,2,97)),
        ("service",new Vector3(74,3.4f,43),new Vector3(76,2,67)),
        ("loading",new Vector3(82,3.4f,3),new Vector3(91,2,16))};
    static void ArtCinematicCapture(string name,Cinemachine.CinemachineVirtualCamera camera)
    {
        var player=All<PlayerScript>().Single();var rs=player.GetComponentsInChildren<Renderer>(true);var state=rs.Select(r=>r.enabled).ToArray();foreach(var r in rs)r.enabled=false;
        var fovs=All<FieldOfView>().Where(f=>f.fovMesh!=null).Select(f=>f.fovMesh.GetComponent<Renderer>()).Where(r=>r!=null).ToArray();var enabled=fovs.Select(r=>r.enabled).ToArray();foreach(var r in fovs)r.enabled=false;
        // Multiple sampled poses can render in one Editor update; refresh skin matrices for each shot.
        var skins=All<SkinnedMeshRenderer>();var force=skins.Select(s=>s.forceMatrixRecalculationPerRender).ToArray();foreach(var s in skins)s.forceMatrixRecalculationPerRender=true;
        try { using(var silhouettes=new TakedownSilhouettes())Capture(name,camera.transform.position,camera.transform.rotation,false,30,camera.m_Lens.FieldOfView); }
        finally { for(int i=0;i<skins.Length;i++)skins[i].forceMatrixRecalculationPerRender=force[i]; }
        for(int i=0;i<rs.Length;i++)rs[i].enabled=state[i];for(int i=0;i<fovs.Length;i++)fovs[i].enabled=enabled[i];
    }
    static void ArtisticCaptures(string phase)
    {
        if(phase=="before-detail"){
            using(var input=File.OpenRead(ArtisticEvidence+"/baseline.unity.gz"))using(var zip=new System.IO.Compression.GZipStream(input,System.IO.Compression.CompressionMode.Decompress))using(var output=File.Create("Assets/Editor/PaperTrailArtReviewBaseline.unity"))zip.CopyTo(output);
            AssetDatabase.ImportAsset("Assets/Editor/PaperTrailArtReviewBaseline.unity",ImportAssetOptions.ForceSynchronousImport);UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Editor/PaperTrailArtReviewBaseline.unity");world=GameObject.Find(WorldName).transform;
        }else Open();Directory.CreateDirectory(Evidence+"/"+phase);var presentation=All<PaperTrailArchitecturalPresentation>().Single();
        foreach(var v in ArtViews){presentation.SetEnclosed(v.Item1=="exterior");ReviewCapture(phase+"/"+v.Item1,v.Item2,Quaternion.LookRotation(v.Item3-v.Item2));}
        foreach(var v in ArtDetails){presentation.SetEnclosed(true);ReviewCapture(phase+"/detail-"+v.Item1,v.Item2,Quaternion.LookRotation(v.Item3-v.Item2));}
        var cine=All<MissionCinematicController>().Single();var close=All<MissionClosingSequence>().Single();var action=All<MissionCinematicWorldAction>().Single();
        cine.stagedActors.SetActive(true);
        for(int i=0;i<5;i++){cine.opening.time=i*6+3;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();presentation.SetEnclosed(i<4);var c=cine.shots[i];ArtCinematicCapture(phase+"/opening-"+(i+1),c);}
        cine.opening.Stop();cine.stagedActors.SetActive(false);
        var actorActive=close.actors.activeSelf;close.actors.SetActive(true);
        for(int i=0;i<3;i++){close.director.time=i*3.3+1.5;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);action.Evaluate();presentation.SetEnclosed(true);var c=close.cameras[i];ArtCinematicCapture(phase+"/closing-"+(i+1),c);}
        close.director.Stop();close.actors.SetActive(actorActive);cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();presentation.SetEnclosed(true);if(phase=="before-detail"){Open();AssetDatabase.DeleteAsset("Assets/Editor/PaperTrailArtReviewBaseline.unity");}
    }
}

public static partial class PaperTrailReconstruction
{
    [Serializable] public class ArtPatch { public string phase; public ArtOperation[] operations; public bool bake; }
    [Serializable] public class ArtOperation { public string op,name,path,group,target,material; public Vector3 position,size,euler; public float height,yaw,intensity,range; public Color color; public bool solid; }
    static Transform ArtTarget(string name){return world.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name==name);}
    static void ArtisticPatch()
    {
        Open();var patch=JsonUtility.FromJson<ArtPatch>(File.ReadAllText("Library/PaperTrailArtPatch.json"));var production=world.Find("Production Registry");var manifest=new StringBuilder();
        Require(File.Exists(ArtisticEvidence+"/production-art-audit.done"),"Native visual inspection must precede authoring.");
        foreach(var op in patch.operations){
            if(op.op=="material"){var target=ArtTarget(op.target);Require(target!=null,"Missing material target "+op.target);var material=AssetDatabase.LoadAssetAtPath<Material>(op.material);Require(material!=null,"Unresolved material "+op.material);foreach(var r in target.GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>material).ToArray();continue;}
            if(op.op=="atmosphere"){RenderSettings.ambientLight=op.color;RenderSettings.sun.intensity=op.intensity;continue;}
            if(op.op=="offset"){var close=All<MissionClosingSequence>().Single();var shot=close.shotStaging.Single(s=>s.camera==close.cameras[int.Parse(op.target)]);shot.offset=op.position;continue;}
            if(op.op=="camera"){var cameras=op.group=="opening"?All<MissionCinematicController>().Single().shots:All<MissionClosingSequence>().Single().cameras;var camera=cameras[int.Parse(op.target)];camera.transform.SetPositionAndRotation(op.position,Quaternion.LookRotation(op.size-op.position));camera.m_Lens.FieldOfView=op.height;continue;}
            if(op.op=="delete"){var old=world.GetComponentsInChildren<Transform>(true).Where(t=>t.name==op.target).OrderBy(t=>Vector3.Distance(t.position,op.position)).FirstOrDefault();if(old!=null)Object.DestroyImmediate(old.gameObject);continue;}
            if(op.op=="turn"){var old=world.GetComponentsInChildren<Transform>(true).Where(t=>t.name==op.target).OrderBy(t=>Vector3.Distance(t.position,op.position)).FirstOrDefault();Require(old!=null,"Missing turn target "+op.target);var bounds=BoundsOf(old.gameObject);old.RotateAround(bounds.center,Vector3.up,op.yaw);continue;}
            if(op.op=="move"){var old=ArtTarget(op.target);Require(old!=null,"Missing move target "+op.target);old.position=op.position;continue;}
            if(op.op=="light"){foreach(var light in All<Light>().Where(l=>l.name==op.target)){light.intensity=op.intensity;if(op.range>0)light.range=op.range;if(op.color.a>0)light.color=op.color;}continue;}
            var parent=production.Find(op.group);if(parent==null)parent=ProductionGroup(production,op.group);
            if(op.op=="label"){font=All<MissionFlowController>().Single().stages[0].presentation.objectiveText.font;Label(op.name,op.position,op.euler,op.size.x,op.height,parent);continue;}
            Require(op.op=="place","Unsupported native art operation "+op.op);Require(AssetDatabase.LoadAssetAtPath<GameObject>(op.path)!=null,"Unverified prefab "+op.path);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(op.path);var probe=(GameObject)PrefabUtility.InstantiatePrefab(prefab);var b=BoundsOf(probe);var nativeSize=b.size;Object.DestroyImmediate(probe);
            var size=op.height>0?nativeSize*(op.height/nativeSize.y):op.size;
            var go=Fit(op.path,op.position,size,op.yaw,parent,op.solid);if(!string.IsNullOrEmpty(op.name))go.name=op.name;
            if(!string.IsNullOrEmpty(op.material)){var mat=AssetDatabase.LoadAssetAtPath<Material>(op.material);Require(mat!=null,"Missing scene material");foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>mat).ToArray();}
            if(op.euler!=Vector3.zero){var rb=BoundsOf(go);go.transform.RotateAround(rb.center,Vector3.right,op.euler.x);go.transform.RotateAround(rb.center,Vector3.forward,op.euler.z);rb=BoundsOf(go);go.transform.position+=Vector3.up*(op.position.y-rb.min.y);}
            go.isStatic=true;manifest.AppendLine(op.name+" | "+op.path+" | "+op.position+" | native "+nativeSize+" | placed "+size+" | solid="+op.solid);
        }
        var presentation=production.GetComponent<PaperTrailArchitecturalPresentation>();presentation.enclosedVisuals=new[]{"RoofVisuals","CeilingVisuals","UpperWallVisuals"}.Select(n=>production.Find(n)).SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).ToArray();
        if(patch.bake)Bake(world.GetComponent<Unity.AI.Navigation.NavMeshSurface>());presentation.SetEnclosed(true);Save();
        File.WriteAllText(Evidence+"/"+patch.phase+"-placements.txt",manifest.ToString());ArtisticCaptures(patch.phase);File.WriteAllText(Evidence+"/"+patch.phase+"-stats.json",JsonUtility.ToJson(SceneStatistics(),true));
    }
    static void ArtisticExtras()
    {
        Open();Directory.CreateDirectory(Evidence+"/extras");var root=new GameObject("Temporary logistics inspection");root.transform.rotation=Quaternion.Euler(45,135,0);var light=root.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;
        string[] paths={"Assets/PolygonMilitary/Prefabs/Vehicles/SM_Veh_Truck_01.prefab","Assets/PolygonMilitary/Prefabs/Props/Military/SM_Prop_Generator_01.prefab","Assets/PolygonBattleRoyale/Prefabs/Props/SM_Prop_Pallet_Loaded_01.prefab"};
        if(File.Exists("Library/PaperTrailArtAssets.txt"))paths=File.ReadAllLines("Library/PaperTrailArtAssets.txt").Where(p=>!string.IsNullOrWhiteSpace(p)).ToArray();
        var log=new StringBuilder();try{foreach(var path in paths){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab==null){log.AppendLine("UNRESOLVED "+path);continue;}var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);var b=BoundsOf(go);float d=Mathf.Max(b.size.x,b.size.y,b.size.z)*1.5f;log.AppendLine(path+" | "+b.size);go.transform.position+=new Vector3(500,0,0)-b.center;b=BoundsOf(go);Capture("extras/"+Path.GetFileNameWithoutExtension(path),b.center+new Vector3(-d*.8f,d*.55f,d),Quaternion.LookRotation(new Vector3(d*.8f,-d*.55f,-d)));Object.DestroyImmediate(go);}}finally{Object.DestroyImmediate(root);}File.WriteAllText(Evidence+"/extras/audit.txt",log.ToString());
    }
    static void ArtisticBatch()
    {
        Open();Directory.CreateDirectory(Folder+"/ArtBatches");var production=world.Find("Production Registry");int saved=0;
        foreach(Transform group in production.Cast<Transform>().Where(t=>t.name.StartsWith("Art ")||t.name=="CeilingVisuals")){
            var filters=group.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&f.GetComponent<MeshRenderer>()!=null&&f.GetComponentInParent<LODGroup>()==null&&f.GetComponentInParent<Collider>()==null).ToArray();
            var mats=filters.SelectMany(f=>f.GetComponent<MeshRenderer>().sharedMaterials).Where(m=>m!=null).Distinct().ToArray();int slot=0;
            foreach(var mat in mats){var combines=new System.Collections.Generic.List<CombineInstance>();foreach(var f in filters){var ms=f.GetComponent<MeshRenderer>().sharedMaterials;for(int sub=0;sub<Math.Min(ms.Length,f.sharedMesh.subMeshCount);sub++)if(ms[sub]==mat)combines.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=sub,transform=group.worldToLocalMatrix*f.transform.localToWorldMatrix});}
                if(combines.Count==0)continue;var mesh=new Mesh();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;mesh.CombineMeshes(combines.ToArray(),true,true);mesh.RecalculateBounds();var path=Folder+"/ArtBatches/"+group.name.Replace(' ','_')+"_"+(slot++)+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old!=null){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,path);
                var go=new GameObject("Batched native art / "+mat.name);go.transform.SetParent(group,false);go.isStatic=true;go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;
            }
            foreach(var f in filters){var r=f.GetComponent<MeshRenderer>();if(PrefabUtility.IsPartOfPrefabInstance(f.gameObject)){var outer=PrefabUtility.GetOutermostPrefabInstanceRoot(f.gameObject);if(outer!=null)PrefabUtility.UnpackPrefabInstance(outer,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);}Object.DestroyImmediate(r);Object.DestroyImmediate(f);saved++;}
        }
        var presentation=production.GetComponent<PaperTrailArchitecturalPresentation>();presentation.enclosedVisuals=new[]{"RoofVisuals","CeilingVisuals","UpperWallVisuals"}.Select(n=>production.Find(n)).SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).ToArray();presentation.SetEnclosed(true);Save();ArtisticCaptures("after");File.WriteAllText(Evidence+"/batching.txt","Combined "+saved+" small native decorative mesh renderers by material and room. Physical furniture retains editable prefab renderers and colliders. Exact prefab provenance is retained in placements reports. No runtime batching system added.");File.WriteAllText(Evidence+"/after-stats.json",JsonUtility.ToJson(SceneStatistics(),true));
    }
    static void ArtisticReverseAudit()
    {
        Open();Directory.CreateDirectory(Evidence+"/reverse-prefabs");var root=new GameObject("Temporary reverse inspection");var light=root.AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.1f;root.transform.rotation=Quaternion.Euler(45,135,0);
        var names=new[]{"Reception_02","Shelf1_C1","Shelf2_C1","Shelf3_C1","BookCase1_C1","MemoBoard_02","Painting_01","Painting_03","Sign_01","Flags_01","Desk3_C1","LetterTray_01","Doc_04","Doc_06","Doc_08","Globe_01","Xerox_01","WaterCooler_01","Ceiling1_01","Ceiling5_01"};
        try{foreach(var name in names){var path=FindPrefab(name);var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));var b=BoundsOf(go);float d=Mathf.Max(b.size.x,b.size.y,b.size.z)*1.5f;go.transform.position+=new Vector3(500,0,0)-b.center;b=BoundsOf(go);Capture("reverse-prefabs/"+name,b.center+new Vector3(-d*.8f,d*.55f,d),Quaternion.LookRotation(new Vector3(d*.8f,-d*.55f,-d)));Object.DestroyImmediate(go);}}
        finally{Object.DestroyImmediate(root);}
    }
}
