using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class SecondaryTakedownSetup
{
    // Which pack animation the studies look at, and how far in front of the guard the player starts (cm).
    // "raw", "phases" and "roster" take both: phases-BodyColide-235.
    static string subject="DiveDrop";static float gap=2.35f;static string Attack=>"AS_AB_T_"+subject;static string Suffix=>subject=="DiveDrop"?"":"-"+subject;
    static partial void Run(string command)
    {
        subject="DiveDrop";gap=2.35f;var parts=command.Split('-');
        if(new[]{"raw","phases","roster"}.Contains(parts[0])&&parts.Length>1){subject=parts[1];if(parts.Length>2)gap=int.Parse(parts[2])/100f;command=parts[0];MakeHumanoid(Attack);}
        switch(command){
            case "raw":Raw();break;
            case "fit":Fit();break;
            case "roster":Roster();break;
            case "phases":Phases();break;
            case "guards":Guards();break;
            case "folded":repaired=false;Folded("FaceOff");break;
            case "repair":EnemyModelRepair.RepairAll();repaired=true;Folded("FaceOff");break;
            default:RunMore(command);break;
        }
    }
    static partial void RunMore(string command);
    // The authored spacing, read from untouched Generic copies of the clips.
    static void Raw()
    {
        const string temp="Assets/Editor/SecondaryRawTemp";var log=new StringBuilder();if(!AssetDatabase.IsValidFolder(temp))AssetDatabase.CreateFolder("Assets/Editor","SecondaryRawTemp");
        var scene=EditorSceneManager.NewPreviewScene();
        try{
            var bodies=new List<(GameObject go,AnimationClip clip)>();
            foreach(var name in new[]{Attack,Attack+"_React"}){
                var path=temp+"/"+name+".fbx";AssetDatabase.CopyAsset(Pack+name+".fbx",path);var importer=(ModelImporter)AssetImporter.GetAtPath(path);importer.clipAnimations=new ModelImporterClipAnimation[0];importer.animationType=ModelImporterAnimationType.Generic;importer.avatarSetup=ModelImporterAvatarSetup.NoAvatar;importer.SaveAndReimport();
                var go=(GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);bodies.Add((go,Clip(path)));
                log.AppendLine(name+" bones: "+string.Join(", ",go.GetComponentsInChildren<Transform>().Take(14).Select(t=>t.name+t.localPosition.ToString("F2")+t.localScale.ToString("F2"))));
            }
            for(int i=0;i<=30;i++){float t=i/30f;var line=t.ToString("F2");foreach(var (go,clip) in bodies){clip.SampleAnimation(go,t*clip.length);
                foreach(var want in new[]{"root","pelvis","head"}){var b=go.GetComponentsInChildren<Transform>().FirstOrDefault(x=>x.name.ToLowerInvariant()==want||(want=="pelvis"&&x.name.ToLowerInvariant().Contains("hips")));line+=" "+want+(b==null?" -":b.position.ToString("F2"));}
                var l=go.GetComponentsInChildren<Transform>().FirstOrDefault(x=>x.name.ToLowerInvariant()=="thigh_l");var r=go.GetComponentsInChildren<Transform>().FirstOrDefault(x=>x.name.ToLowerInvariant()=="thigh_r");if(l&&r)line+=" faces "+Vector3.Cross(r.position-l.position,Vector3.up).normalized.ToString("F1");line+=" |";}
                log.AppendLine(line);}
            foreach(var b in bodies)Object.DestroyImmediate(b.go);
        }finally{EditorSceneManager.ClosePreviewScene(scene);AssetDatabase.DeleteAsset(temp);File.WriteAllText(Evidence+"/raw"+Suffix+".txt",log.ToString());}
    }
    // The pair at gameplay size: the attacker faces the victim from the pack's authored 180 degree placement.
    static void Fit()
    {
        var log=new StringBuilder();var scene=EditorSceneManager.NewPreviewScene();
        try{
            var a=Player(scene);var v=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"),scene);v.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            foreach(var c in a.GetComponentsInChildren<Canvas>(true).Concat(v.GetComponentsInChildren<Canvas>(true)))c.gameObject.SetActive(false);
            foreach(var (name,att,vic,at,yaw,phases) in new[]{("fit",Pack+"AS_AB_T_DiveDrop.fbx",Pack+"AS_AB_T_DiveDrop_React.fbx",new Vector3(0,0,2.35f),180f,new[]{0,.07f,.13f,.17f,.2f,.23f,.3f,.43f,.57f,.63f,.67f,.75f}),
                ("grab",Stealth+"Paired_H2H_Stealth_FailedAttack_Att.FBX",Stealth+"Paired_H2H_Stealth_FailedAttack_Vic.FBX",new Vector3(0,0,-.7f),0f,new[]{0,.12f,.2f,.27f,.35f,.45f,.55f,.63f,.7f,.78f,.86f,.96f})})
            using(var pa=new Puppet(a,Clip(att)))using(var pv=new Puppet(v,Clip(vic))){
                a.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));
                for(int i=0;i<phases.Length;i++){pa.At(phases[i]);pv.At(phases[i]);log.AppendLine(name+" "+phases[i]+" hands "+pa.Bone(HumanBodyBones.LeftHand).ToString("F2")+pa.Bone(HumanBodyBones.RightHand).ToString("F2")+" feet "+pa.Bone(HumanBodyBones.LeftFoot).ToString("F2")+pa.Bone(HumanBodyBones.RightFoot).ToString("F2")+" | vic neck "+pv.Bone(HumanBodyBones.Neck).ToString("F2")+" chest "+pv.Bone(HumanBodyBones.Chest).ToString("F2")+" head "+pv.Bone(HumanBodyBones.Head).ToString("F2"));Picture(scene,name+"-"+i.ToString("00"),(pa.Bone(HumanBodyBones.Hips)+pv.Bone(HumanBodyBones.Hips))/2);}
            }
            Object.DestroyImmediate(a);Object.DestroyImmediate(v);
        }finally{EditorSceneManager.ClosePreviewScene(scene);File.WriteAllText(Evidence+"/fit.txt",log.ToString());}
    }
    static GameObject Player(UnityEngine.SceneManagement.Scene scene,string who="Ahmed")
    {
        var holder=new GameObject("Player");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(holder,scene);var a=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/"+who+".prefab"),scene);a.transform.SetParent(holder.transform,false);a.transform.localPosition=Vector3.zero;a.transform.localRotation=Quaternion.identity;
        CharacterVisualScale.FitStanding(a.transform,a.GetComponentInChildren<Animator>(true),a.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);return holder;
    }
    // Every playable character against the same guard: where the kick and the landing meet the body.
    static void Roster()
    {
        var log=new StringBuilder();var scene=EditorSceneManager.NewPreviewScene();
        try{
            var v=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"),scene);v.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            using(var pv=new Puppet(v,Clip(Pack+"AS_AB_T_DiveDrop_React.fbx")))
            foreach(var who in Directory.GetFiles("Assets/Prefabs/PlayableCharacters","*.prefab").Select(Path.GetFileNameWithoutExtension)){
                var a=Player(scene,who);using(var pa=new Puppet(a,Clip(Pack+"AS_AB_T_DiveDrop.fbx"))){
                    a.transform.SetPositionAndRotation(new Vector3(0,0,2.35f),Quaternion.Euler(0,180,0));Vector3 Foot()=>(pa.Bone(HumanBodyBones.LeftFoot)+pa.Bone(HumanBodyBones.RightFoot))/2;
                    pa.At(.185f);pv.At(.185f);var chest=pv.Bone(HumanBodyBones.Chest);var kick=Foot();pa.At(.67f);pv.At(.67f);var land=Foot()-pv.Bone(HumanBodyBones.Head);pa.At(.43f);float apex=pa.Bone(HumanBodyBones.Hips).y;
                    log.AppendLine(who.PadRight(9)+" kick: "+(kick.z-chest.z).ToString("F2")+" m in front of the chest at height "+kick.y.ToString("F2")+" (chest "+chest.y.ToString("F2")+"); landing: "+new Vector2(land.x,land.z).magnitude.ToString("F2")+" m from the head, "+land.y.ToString("F2")+" above; apex "+apex.ToString("F1"));}
                Object.DestroyImmediate(a);}
            Object.DestroyImmediate(v);
        }finally{EditorSceneManager.ClosePreviewScene(scene);File.WriteAllText(Evidence+"/roster.txt",log.ToString());}
    }
    // The dive in small steps from the side of the reference video, to match it to the animation.
    static void Phases()
    {
        var scene=EditorSceneManager.NewPreviewScene();
        try{
            var a=Player(scene);var v=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"),scene);v.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
            foreach(var r in v.GetComponentsInChildren<MeshRenderer>())r.enabled=false;
            using(var pa=new Puppet(a,Clip(Pack+Attack+".fbx")))using(var pv=new Puppet(v,Clip(Pack+Attack+"_React.fbx"))){
                a.transform.SetPositionAndRotation(new Vector3(0,0,gap),Quaternion.Euler(0,180,0));var log=new StringBuilder("length "+pa.clip.length+" / "+pv.clip.length+"\n");for(int i=0;i<=50;i++){float t=i*.02f;pa.At(t);pv.At(t);string B(Puppet q,HumanBodyBones b)=>q.Bone(b).ToString("F2");log.AppendLine(t.ToString("F2")+" player hips "+B(pa,HumanBodyBones.Hips)+" head "+B(pa,HumanBodyBones.Head)+" feet "+B(pa,HumanBodyBones.LeftFoot)+B(pa,HumanBodyBones.RightFoot)+" arms "+B(pa,HumanBodyBones.LeftUpperArm)+B(pa,HumanBodyBones.LeftLowerArm)+B(pa,HumanBodyBones.LeftHand)+B(pa,HumanBodyBones.RightUpperArm)+B(pa,HumanBodyBones.RightLowerArm)+B(pa,HumanBodyBones.RightHand)+" neck "+B(pv,HumanBodyBones.Neck)+" | guard hips "+B(pv,HumanBodyBones.Hips)+" chest "+B(pv,HumanBodyBones.Chest)+" head "+B(pv,HumanBodyBones.Head)+" feet "+B(pv,HumanBodyBones.LeftFoot)+B(pv,HumanBodyBones.RightFoot));Picture(scene,"phase"+Suffix+"-"+t.ToString("F2"),(pa.Bone(HumanBodyBones.Hips)+pv.Bone(HumanBodyBones.Hips))/2);}File.WriteAllText(Evidence+"/phases"+Suffix+".txt",log.ToString());}
            Object.DestroyImmediate(a);Object.DestroyImmediate(v);
        }finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
    // Every guard model lying down after the dive, and after an ordinary takedown, to compare their meshes.
    static void Guards()
    {
        var log=new StringBuilder();var scene=EditorSceneManager.NewPreviewScene();
        try{
            string primary=Clips("Paired_H2H_Stealth_").First(p=>p.EndsWith("Vic.FBX")&&!p.Contains("Failed"));log.AppendLine("Primary clip "+primary);
            foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs/EnemyModels"}).Append(AssetDatabase.AssetPathToGUID("Assets/Prefabs/Terrorist.prefab"))){
                var path=AssetDatabase.GUIDToAssetPath(guid);var name=Path.GetFileNameWithoutExtension(path);
                foreach(var (kind,clip,t) in new[]{("stand",Pack+"AS_AB_T_DiveDrop_React.fbx",.02f),("dive",Pack+"AS_AB_T_DiveDrop_React.fbx",.74f),("dive2",Pack+"AS_AB_T_DiveDrop_React.fbx",.95f),("primary",primary,.95f),("back",Pack+"AS_AB_T_DiveDrop_React.fbx",.02f)}){
                    var v=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),scene);v.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);v.SetActive(true);if(kind=="back")v.transform.rotation=Quaternion.Euler(0,-90,0);
                    using(var pv=new Puppet(v,Clip(clip))){pv.At(t);var h=pv.Bone(HumanBodyBones.Hips);h.y=1.6f;Picture(scene,"guard-"+name+"-"+kind,h);}
                    if(kind=="stand")foreach(var r in v.GetComponentsInChildren<SkinnedMeshRenderer>()){var w=r.sharedMesh.boneWeights;log.AppendLine(name+" "+r.name+" "+r.sharedMesh.name+" vertices "+r.sharedMesh.vertexCount+", weight below .99: "+w.Count(x=>x.weight0+x.weight1+x.weight2+x.weight3<.99f)+", quality "+r.quality+", material "+string.Join("+",r.sharedMaterials.Select(m=>m?m.name+" "+m.shader.name:"none")));}
                    Object.DestroyImmediate(v);}
            }
        }finally{EditorSceneManager.ClosePreviewScene(scene);File.WriteAllText(Evidence+"/guards.txt",log.ToString());}
    }
    static IEnumerable<string> Clips(string part)=>AssetDatabase.FindAssets("t:Model").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains(part));
}
