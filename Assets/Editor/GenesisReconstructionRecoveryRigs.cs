using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    sealed class RecoveryFacePart
    {
        public SkinnedMeshRenderer skin;public int[] indices;public Vector3[] headLocal;
    }
    static List<RecoveryFacePart> RecoveryFaceSnapshot(Animator actor)
    {
        var result=new List<RecoveryFacePart>();var head=actor.GetBoneTransform(HumanBodyBones.Head);var neck=actor.GetBoneTransform(HumanBodyBones.Neck);var mesh=new Mesh();
        try {
            foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled)) {
                skin.BakeMesh(mesh,true);var vertices=mesh.vertices;var indices=new List<int>();var local=new List<Vector3>();
                var facialBones=new HashSet<int>(skin.bones.Select((bone,index)=>new{bone,index}).Where(p=>p.bone!=null&&(p.bone==head||p.bone.IsChildOf(head)||neck!=null&&(p.bone==neck||p.bone.IsChildOf(neck)))).Select(p=>p.index));
                var counts=skin.sharedMesh.GetBonesPerVertex();var weights=skin.sharedMesh.GetAllBoneWeights();int cursor=0;
                Require(counts.Length==vertices.Length,"Facial validation needs the imported skin-weight map: "+skin.name);
                for(int i=0;i<vertices.Length;i++) {
                    float facial=0;for(int b=0;b<counts[i];b++){var weight=weights[cursor++];if(facialBones.Contains(weight.boneIndex))facial+=weight.weight;}
                    // Select by skin influence rather than proximity: a raised hand
                    // can otherwise be mistaken for facial geometry in a close shot.
                    if(facial<.999f)continue;
                    var world=skin.transform.TransformPoint(vertices[i]);
                    indices.Add(i);local.Add(head.InverseTransformPoint(world));
                }
                if(indices.Count>0)result.Add(new RecoveryFacePart{skin=skin,indices=indices.ToArray(),headLocal=local.ToArray()});
            }
        } finally {Object.DestroyImmediate(mesh);}
        return result;
    }
    static float RecoveryFaceError(Animator actor,List<RecoveryFacePart> parts)
    {
        var head=actor.GetBoneTransform(HumanBodyBones.Head);var mesh=new Mesh();float maximum=0;
        try {
            foreach(var part in parts) {
                part.skin.BakeMesh(mesh,true);var vertices=mesh.vertices;
                for(int i=0;i<part.indices.Length;i++)maximum=Mathf.Max(maximum,Vector3.Distance(part.skin.transform.TransformPoint(vertices[part.indices[i]]),head.TransformPoint(part.headLocal[i])));
            }
        } finally {Object.DestroyImmediate(mesh);}
        return maximum;
    }
    static bool RecoveryHandVisible(Camera camera,Animator actor,Transform palm,out string detail)
    {
        var viewport=camera.WorldToViewportPoint(palm.position);var delta=palm.position-camera.transform.position;float distance=delta.magnitude,closest=distance;
        var ray=new Ray(camera.transform.position,delta.normalized);var mesh=new Mesh();var probe=new GameObject("Temporary recovery visibility probe"){hideFlags=HideFlags.HideAndDontSave,layer=2};var collider=probe.AddComponent<MeshCollider>();
        try {
            foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled)) {
                collider.sharedMesh=null;skin.BakeMesh(mesh,true);probe.transform.SetPositionAndRotation(skin.transform.position,skin.transform.rotation);probe.transform.localScale=skin.transform.lossyScale;collider.sharedMesh=mesh;Physics.SyncTransforms();
                if(collider.Raycast(ray,out var hit,distance))closest=Mathf.Min(closest,hit.distance);
            }
        } finally {Object.DestroyImmediate(probe);Object.DestroyImmediate(mesh);}
        bool scenery=Physics.Linecast(ray.origin,ray.GetPoint(Mathf.Max(0,distance-.18f)),out var obstruction,1,QueryTriggerInteraction.Ignore);
        detail="viewport="+viewport.ToString("F2")+" bodyOcclusion="+(distance-closest).ToString("F3")+" m scenery="+(scenery?obstruction.collider.name:"clear");
        return viewport.z>0&&viewport.x>.08f&&viewport.x<.92f&&viewport.y>.22f&&viewport.y<.9f&&distance-closest<.18f&&!scenery;
    }
    static IEnumerator RecoveryCharacterMatrix()
    {
        var catalog=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);var results=new StringBuilder("Native selected-character pickup / reading / facial deformation matrix. Face error compares baked vertices in the head's rigid frame before and after the document action.\n");
        var failures=new List<string>();System.Action<bool,string> expect=(pass,message)=>{validation.AppendLine((pass?"PASS: ":"FAIL: ")+message);checks++;File.WriteAllText(Evidence+"/validation-progress.txt",validation.ToString());if(!pass)failures.Add(message);};
        Directory.CreateDirectory(RecoveryEvidence+"/characters");
        foreach(var entry in catalog.characters) {
            yield return ReloadGenesis();var manager=All<GameManager>().Single();var flow=manager.authoredMission;var player=flow.player;manager.missionCinematic.Skip();yield return Wait(.25f);SuspendGenesisGuards();
            foreach(var id in new[]{"workstation","severed-lead"}){ApproachGenesis(flow,id);flow.TryInteract(id,player);}
            ApproachGenesis(flow,"operative-log");yield return Wait(.15f);
            typeof(CharacterActivator).GetProperty(nameof(CharacterActivator.ActiveCharacter)).SetValue(player.GetComponent<CharacterActivator>(),entry);
            Check(flow.TryInteract("operative-log",player),entry.id+": selected character starts recovery");var close=flow.closing;var action=close.GetComponent<MissionCinematicWorldAction>();yield return Wait(.25f);
            close.director.time=1.599;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);action.EvaluateDocumentPickup(1.599f);
            float contact=Vector3.Distance(action.documentPalm.position,action.documentGrip.position);
            expect(contact<.04f,entry.id+": right palm reaches the resting book ("+contact.ToString("F4")+" m)");
            yield return null;expect(RecoveryHandVisible(Camera.main,close.playerActor,action.documentPalm,out var visibility),entry.id+": reaching hand is visible ("+visibility+")");RuntimeCapture("report-recovery/characters/"+entry.id+"-pickup");
            yield return Wait(2.8f);
            close.director.time=5;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);
            var actor=close.playerActor;var head=actor.GetBoneTransform(HumanBodyBones.Head);var headRotation=head.localRotation;var face=RecoveryFaceSnapshot(actor);action.EvaluateDocumentPickup(5);
            float error=RecoveryFaceError(actor,face);int count=face.Sum(p=>p.indices.Length);
            expect(count>10&&error<.003f&&Quaternion.Angle(headRotation,head.localRotation)<.01f,entry.id+": facial geometry remains rigid ("+count+" vertices, max "+error.ToString("F5")+" m)");
            var shoulder=actor.GetBoneTransform(HumanBodyBones.RightUpperArm);var elbow=actor.GetBoneTransform(HumanBodyBones.RightLowerArm);var hand=actor.GetBoneTransform(HumanBodyBones.RightHand);
            float arm=Vector3.Distance(shoulder.position,elbow.position)+Vector3.Distance(elbow.position,hand.position);float forward=Vector3.Dot(hand.position-shoulder.position,actor.transform.forward)/arm;
            float angle=Vector3.Angle(shoulder.position-elbow.position,hand.position-elbow.position);
            expect(forward>.65f&&angle>110,entry.id+": reading arm extends forward ("+forward.ToString("F2")+" arm lengths, elbow "+angle.ToString("F1")+"°)");
            expect(Vector3.Distance(action.documentPalm.position,action.documentGrip.position)<.02f,entry.id+": book remains attached to the extended hand");
            yield return null;RuntimeCapture("report-recovery/characters/"+entry.id+"-reading");
            results.AppendLine(entry.id+" contact="+contact.ToString("F5")+" faceVertices="+count+" faceError="+error.ToString("F6")+" forward="+forward.ToString("F3")+" elbow="+angle.ToString("F2"));File.WriteAllText(RecoveryEvidence+"/character-matrix.txt",results.ToString());
            close.Skip();yield return Wait(.1f);
        }
        Require(failures.Count==0,"Character matrix failures:\n"+string.Join("\n",failures));
    }
    static void RecoveryRigAudit()
    {
        var result=new StringBuilder();
        foreach(var entry in Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters) {
            var visual=Object.Instantiate(entry.model);
            try {
                var actor=visual.GetComponentInChildren<Animator>();actor.runtimeAnimatorController=null;actor.Rebind();
                CharacterVisualScale.FitStanding(visual.transform,actor,visual.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);
                result.AppendLine("\n"+entry.id+" / "+AssetDatabase.GetAssetPath(entry.model));
                var head=actor.GetBoneTransform(HumanBodyBones.Head);
                foreach(var part in new[]{HumanBodyBones.UpperChest,HumanBodyBones.Chest,HumanBodyBones.Neck,HumanBodyBones.Head,HumanBodyBones.Jaw,HumanBodyBones.LeftEye,HumanBodyBones.RightEye}) {
                    var bone=actor.GetBoneTransform(part);if(bone==null)continue;
                    result.AppendLine(part+" "+Hierarchy(bone)+" scale="+bone.lossyScale+" position="+bone.position+" childOfHead="+bone.IsChildOf(head));
                }
                foreach(var bone in visual.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(s=>s.bones).Distinct().Where(t=>t!=null&&(t.name.ToLowerInvariant().Contains("head")||t.name.ToLowerInvariant().Contains("jaw")||t.name.ToLowerInvariant().Contains("eye")||t.name.ToLowerInvariant().Contains("neck"))))
                    result.AppendLine("SKIN "+Hierarchy(bone)+" childOfHead="+bone.IsChildOf(head));
                var face=RecoveryFaceSnapshot(actor);var chest=actor.GetBoneTransform(HumanBodyBones.Chest);chest.rotation=Quaternion.AngleAxis(7,actor.transform.right)*chest.rotation;
                result.AppendLine("RIGID CHEST TEST vertices="+face.Sum(p=>p.indices.Length)+" faceError="+RecoveryFaceError(actor,face).ToString("F6"));
            } finally {Object.DestroyImmediate(visual);}
        }
        Directory.CreateDirectory(RecoveryEvidence);File.WriteAllText(RecoveryEvidence+"/rig-audit.txt",result.ToString());
        var log=All<MissionFlowController>().Single().stages.Single(s=>s.objectiveId=="operative-log").destination;
        var grip=log.GetChild(0).GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Log / edge grip").position;
        foreach(var offset in new[]{new Vector3(-.6f,1.9f,-3.5f),new Vector3(-1,2.5f,-3.2f),new Vector3(-1.5f,2.8f,-3.6f),new Vector3(-2,3,-3),new Vector3(-3,2.5f,-2),new Vector3(-1.2f,1,-2.6f)}) {
            var origin=log.position+offset;var delta=grip-origin;bool blocked=Physics.Linecast(origin,origin+delta.normalized*(delta.magnitude-.18f),out var hit,1,QueryTriggerInteraction.Ignore);
            result.AppendLine("CAMERA "+offset+" blocked="+(blocked?Hierarchy(hit.collider.transform):"clear"));
        }
        File.WriteAllText(RecoveryEvidence+"/rig-audit.txt",result.ToString());
    }
}
