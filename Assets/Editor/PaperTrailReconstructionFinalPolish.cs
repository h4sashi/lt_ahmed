using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Timeline;
using TMPro;
using LtAhmed.Missions;
using Object=UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    static void TuneFinalPolish()
    {
        Open();RenderSettings.ambientLight=new Color(.24f,.28f,.34f);RenderSettings.sun.intensity=.44f;
        foreach(var light in All<Light>().Where(l=>l.name=="Occupied desk / tungsten pool"))light.intensity=3.2f;
        var timeline=(TimelineAsset)All<MissionCinematicController>().Single().opening.playableAsset;
        foreach(var track in timeline.GetOutputTracks().OfType<AnimationTrack>())foreach(var clip in track.GetClips()){clip.easeInDuration=.18;clip.easeOutDuration=.18;}
        EditorUtility.SetDirty(timeline);Save();
    }
    static void FinalPolish()
    {
        Open();Require(world.Find("Final visual polish")==null,"Final polish already applied; refusing duplicate dressing.");
        props=world.Find("Final furnishings");font=All<MissionFlowController>().Single().stages[0].presentation.objectiveText.font;
        var detail=new GameObject("Final visual polish").transform;detail.SetParent(world,false);
        charcoal=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/FacilityCharcoal.mat");brass=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/FacilityBrass.mat");
        var source=AssetDatabase.LoadAssetAtPath<Material>("Assets/LowPolyOfficeInterior/Materials/LowPolyOffice_MAIN.mat");
        Material Finish(string name,Color tint){var path=Folder+"/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat==null){mat=new Material(source){name=name,enableInstancing=true};AssetDatabase.CreateAsset(mat,path);}if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",tint);if(mat.HasProperty("_Color"))mat.SetColor("_Color",tint);EditorUtility.SetDirty(mat);return mat;}
        var wall=Finish("RegistryPaint_Sage",new Color(.46f,.58f,.53f));var office=Finish("RegistryFloor_WarmStone",new Color(.58f,.55f,.48f));var service=Finish("RegistryFloor_Slate",new Color(.31f,.39f,.43f));
        foreach(var r in world.Cast<Transform>().Single(t=>t.name=="Architecture / independent partitions").GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>wall).ToArray();
        foreach(var room in Rooms)foreach(var r in world.Find(room.name).GetComponentsInChildren<MeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>room.finish==1?office:service).ToArray();
        void DecorBox(string name,Vector3 p,Vector3 size,Material mat){var go=Box(name,p,size,mat,detail);Object.DestroyImmediate(go.GetComponent<Collider>());}
        foreach(var r in world.Cast<Transform>().Single(t=>t.name=="Architecture / independent partitions").GetComponentsInChildren<MeshRenderer>()){
            var b=r.bounds;bool ns=b.size.z>b.size.x;DecorBox("Dark skirting / wall protection",new Vector3(b.center.x,.34f,b.center.z),new Vector3(b.size.x+.035f,.68f,b.size.z+.035f),charcoal);
            DecorBox("Brass datum / registry wall",new Vector3(b.center.x,1.12f,b.center.z),new Vector3(b.size.x+.04f,.045f,b.size.z+.04f),brass);
        }
        foreach(var t in props.GetComponentsInChildren<TextMeshPro>(true).ToArray()){
            if(Rooms.Any(r=>t.text==r.name.ToUpperInvariant())){Object.DestroyImmediate(t.gameObject);continue;}
            if(t.transform.position.y>.5f){t.enableAutoSizing=true;t.fontSize=5;t.fontSizeMax=5;t.fontSizeMin=2;t.rectTransform.sizeDelta=new Vector2(t.name.StartsWith("CENTRAL")?20:5,1.2f);}
        }
        foreach(var t in props.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Wayfinding /"))){t.localScale=new Vector3(5.4f,1.4f,.12f);}
        void Plaque(string words,Vector3 p,float yaw=0){DecorBox("Door plaque / "+words,p,new Vector3(5,1,.1f),charcoal);Label(words,p+Quaternion.Euler(0,yaw,0)*Vector3.back*.07f,new Vector3(0,yaw,0),4.7f,.4f,detail);var t=detail.GetComponentsInChildren<TextMeshPro>().Last();t.rectTransform.sizeDelta=new Vector2(4.7f,.8f);}
        Plaque("RECEPTION / VISITOR REGISTRY",new Vector3(6,2.8f,19.65f));Plaque("SECURITY / AUTHORIZED PERSONNEL",new Vector3(31,3,19.65f));
        Plaque("PERSONNEL / RECORDS PROCESSING",new Vector3(6,2.8f,55.65f));Plaque("DIRECTOR / TRANSFER CONTROL",new Vector3(25,2.8f,75.65f));
        Plaque("DISPATCH / OUTGOING POUCHES",new Vector3(65,2.8f,19.65f));Plaque("STORES / RETAIN SEALED",new Vector3(55,2.8f,47.65f));
        Plaque("MAINTENANCE / D-17 HOLD",new Vector3(63,2.8f,75.65f));Plaque("CLASSIFIED ARCHIVE / LEVEL 04",new Vector3(44,2.8f,103.65f));
        var oldProps=props;props=detail;
        GameObject Small(string name,Vector3 p,float h,float yaw=0){var go=Place(name,p,h,yaw);foreach(var c in go.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);return go;}
        foreach(var p in new[]{new Vector3(18,1.54f,13),new Vector3(32,1.54f,5),new Vector3(5,1.54f,28),new Vector3(25,1.54f,28),new Vector3(8,1.54f,69),new Vector3(60,1.54f,65)}){
            Small("CoffeeCup_01",p+new Vector3(-.65f,0,.3f),.23f);Small("Phone_01",p+new Vector3(.8f,0,.1f),.28f,15);Small("Doc_06",p+new Vector3(.3f,.02f,-.2f),.045f,22);Small("DeskLamp_02",p+new Vector3(-.9f,0,.35f),.65f);
        }
        foreach(var p in new[]{new Vector3(2,3.3f,19.65f),new Vector3(30,3.3f,55.65f),new Vector3(64,3.3f,75.65f)})Small("Clock_01",p,.7f);
        Small("Printer_01",new Vector3(27,1.7f,17),.75f);Small("Doc_08",new Vector3(27,2.46f,17),.07f,12);
        Small("WorkChair1_C1",new Vector3(28,0,41.5f),2,35).name="Abandoned meeting / chair pushed back";
        Small("Doc_03",new Vector3(29,.04f,40.7f),.035f,28).name="Transfer papers dropped during evacuation";
        Small("Doc_07",new Vector3(8.5f,1.56f,68.8f),.08f,-18).name="Director / clearance order under active transfer";
        Small("MagazineFile_01",new Vector3(59.1f,1.54f,65),.55f).name="D-17 / unsent dispatch bundle";
        props=oldProps;
        var rig=world.Cast<Transform>().Single(t=>t.name=="Facility / predawn lighting");var moon=rig.GetComponentsInChildren<Light>().First(l=>l.type==LightType.Directional);moon.intensity=.32f;moon.color=new Color(.46f,.61f,.86f);moon.transform.rotation=Quaternion.Euler(34,-38,0);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.16f,.20f,.27f);
        foreach(var l in rig.GetComponentsInChildren<Light>().Where(l=>l.type==LightType.Point)){var p=l.transform.position;p.y=4.4f;l.transform.position=p;l.range=Mathf.Min(l.range,22);l.intensity=3.4f;l.color=l.name.Contains("archive")||l.name.Contains("Service")||l.name.Contains("Maintenance")?new Color(.42f,.72f,.83f):new Color(1,.69f,.38f);}
        void Pool(string name,Vector3 p,Color color,float strength,float range,bool flicker=false){var go=new GameObject(name);go.transform.SetParent(detail,false);go.transform.position=p;var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=strength;l.range=range;l.shadows=LightShadows.None;if(flicker)go.AddComponent<LightFlickerEffect>();}
        foreach(var p in new[]{new Vector3(18,3.1f,13),new Vector3(8,3.1f,69),new Vector3(32,3.1f,5),new Vector3(12,3.1f,99)})Pool("Occupied desk / tungsten pool",p,new Color(1,.65f,.30f),2.2f,9);
        Pool("Maintenance / unstable fluorescent",new Vector3(60,4.2f,62),new Color(.48f,.77f,.72f),2,12,true);Pool("Archive / aging ballast",new Vector3(42,4.2f,90),new Color(.50f,.72f,.89f),1.8f,14,true);
        Pool("Entry canopy / warm security lamp",new Vector3(13,4,-2),new Color(1,.64f,.30f),4,17);Pool("Facade / cold night fill",new Vector3(30,4,-8),new Color(.44f,.65f,1),3,21);
        var cine=All<MissionCinematicController>().Single();cine.shots[0].transform.SetPositionAndRotation(new Vector3(28,3.2f,-24),Quaternion.LookRotation(new Vector3(23,2.4f,1)-new Vector3(28,3.2f,-24)));cine.shots[0].m_Lens.FieldOfView=55;
        cine.shotStaging[0].offset=new Vector3(3.8f,.8f,-3);cine.shotStaging[1].offset=new Vector3(3.4f,.25f,2.4f);
        var timeline=(TimelineAsset)cine.opening.playableAsset;var track=timeline.GetOutputTracks().OfType<AnimationTrack>().First();
        foreach(var c in track.GetClips().Where(c=>c.start>=22).ToArray())track.DeleteClip(c);
        AddMotion(track,"Assets/Animation/Cinematics/TalkingOnPhone.fbx",22,4,false);AddMotion(track,"Assets/Animation/Cinematics/Head Nod.fbx",26,2,false);AddMotion(track,"Assets/Animation/Cinematics/Listening Idle.fbx",28,2);
        foreach(var c in timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single().GetClips()){
            var line=(MissionSubtitleClip)c.asset;if(c.start==19)line.subtitle="COMMANDER: Director's index. Then the classified file.";if(c.start==25)line.subtitle="AHMED: Copy. Moving inside.";c.duration=Math.Min(c.duration,4);EditorUtility.SetDirty(line);
        }
        var close=All<MissionClosingSequence>().Single();close.shotStaging[0].offset=new Vector3(3.2f,.3f,1.8f);
        var action=All<MissionCinematicWorldAction>().Single();action.refinedActing=true;
        Calibrate(cine.opening,cine.actorStaging,cine.shotStaging,30);EditorUtility.SetDirty(timeline);
        cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();action.Evaluate();cine.opening.Stop();Save();
        Capture("polish-exterior",cine.shots[0].transform.position,cine.shots[0].transform.rotation);
        Capture("polish-reception",new Vector3(26,18,-3),Quaternion.LookRotation(new Vector3(14,1,12)-new Vector3(26,18,-3)));
        Capture("polish-offices",new Vector3(36,22,15),Quaternion.LookRotation(new Vector3(17,1,41)-new Vector3(36,22,15)));
        Capture("polish-archive",new Vector3(50,25,65),Quaternion.LookRotation(new Vector3(28,1,94)-new Vector3(50,25,65)));
        File.WriteAllText(Evidence+"/final-polish.txt","Scene-only final dressing: atlas-based sage plaster and warm stone/slate floors, skirting and brass datum, eight door plaques, removed twelve floor room labels, workstation lamps/phones/coffee/documents, disturbed meeting chair and dropped dispatch papers. Night moon fill + warm workstations + cool service/archive; two mild non-shadow flickers. Ground exterior shot and tighter character framing; existing phone, nod and listening motion, local neck observation. Layout, collision, patrols, objectives and baked NavMesh preserved.\n");
    }
}
