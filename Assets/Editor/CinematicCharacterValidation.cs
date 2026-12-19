using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Uses the saved mission in preview scenes; never edits selection, ownership or scene assets.
[InitializeOnLoad]
public static class CinematicCharacterValidation
{
    const string Request="Library/CinematicCharacters-Validate.request";
    const string Report="Library/CinematicCharacters-Validation.txt";
    static IEnumerator routine;
    static Scene scene;
    static readonly StringBuilder report=new StringBuilder();
    static CinematicCharacterValidation(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(routine==null && File.Exists(Request))
        {
            File.Delete(Request);report.Clear();routine=Validate();
        }
        if(routine==null)return;
        try
        {
            if(routine.MoveNext())return;
            Finish(null);
        }
        catch(Exception error){Finish(error);}
    }
    static void Finish(Exception error)
    {
        (routine as IDisposable)?.Dispose();routine=null;
        if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
        report.AppendLine(error==null?"PASS: All roster characters animate in opening and closing; staging, camera targets, document grip and subtitle names follow the selected role.":"FAIL: "+error);
        File.WriteAllText(Report,report.ToString());
        if(error!=null)Debug.LogException(error);else Debug.Log("Cinematic character validation passed. "+Report);
    }
    static void Check(bool pass,string message){if(!pass)throw new Exception(message);}
    static T Find<T>() where T:Component => scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single();
    static IEnumerator Validate()
    {
        var catalog=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);
        Check(catalog!=null && catalog.characters.Length>1,"Playable roster is missing.");
        foreach(var entry in catalog.characters)
        {
            scene=EditorSceneManager.OpenPreviewScene("Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity");
            var opening=Find<MissionCinematicController>();var closing=Find<MissionClosingSequence>();var action=Find<MissionCinematicWorldAction>();
            var template=opening.playerActor;var endTemplate=closing.playerActor;
            var clerk=action.registryClerk;var mesh=new Mesh();
            try
            {
                Check(template!=null && endTemplate!=null,"Player roles must be explicitly bound in the mission.");
                opening.stagedActors.SetActive(true);closing.actors.SetActive(true);
                // Exercise replacement with an existing playable graph as well as a new one.
                opening.opening.RebuildGraph();
                var originalBindings=opening.opening.playableAsset.outputs.ToDictionary(o=>o.sourceObject,o=>opening.opening.GetGenericBinding(o.sourceObject));
                // Awake does not run in preview scenes; supply the entry resolved by gameplay startup.
                typeof(CharacterActivator).GetProperty(nameof(CharacterActivator.ActiveCharacter)).SetValue(opening.player.GetComponent<CharacterActivator>(),entry);
                opening.PrepareCharacter();closing.PrepareCharacter();
                var actor=opening.playerActor;var endActor=closing.playerActor;
                opening.PrepareCharacter();closing.PrepareCharacter();
                Check(opening.playerActor==actor && closing.playerActor==endActor,entry.id+": repeated preparation duplicates the model.");
                Check(actor!=template && endActor!=endTemplate,entry.id+": character was not replaced.");
                var avatar=entry.model.GetComponentInChildren<Animator>(true).avatar;
                Check(actor.avatar==avatar && endActor.avatar==avatar,entry.id+": selected avatar is not used in both sequences.");
                Check(!template.gameObject.activeInHierarchy && !endTemplate.gameObject.activeInHierarchy,entry.id+": template remains visible.");
                Check(opening.actorStaging[0].animator==actor && closing.actorStaging[0].animator==endActor,entry.id+": staging uses the old actor.");
                Check(opening.shotStaging.All(s=>s.actor!=template) && closing.shotStaging.All(s=>s.actor!=endTemplate),entry.id+": camera targets use the old actor.");
                Check(action.openingActor==actor && action.closingActor==endActor && action.registryClerk==clerk,entry.id+": world action roles are wrong.");
                Check(action.documentPalm!=null && action.documentPalm.IsChildOf(endActor.transform),entry.id+": document palm uses the old skeleton.");
                foreach(var binding in originalBindings)
                    Check(opening.opening.GetGenericBinding(binding.Key)==(binding.Value==template?(Object)actor:binding.Value),entry.id+": a Timeline binding was lost.");
                Check(MissionCinematicCharacter.FormatSubtitle("AHMED: Move out.",entry.displayName)==entry.displayName.ToUpperInvariant()+": Move out.",entry.id+": incorrect subtitle speaker.");
                Check(MissionCinematicCharacter.SpeakerName(closing.director.gameObject)==entry.displayName,entry.id+": closing uses the wrong player selection.");
                Check(MissionCinematicCharacter.FormatSubtitle("COMMANDER: Move out.",entry.displayName)=="COMMANDER: Move out.","Supporting dialogue changed.");
                float worst=0;
                Vector3 firstHand=Vector3.zero;float motion=0;
                foreach(float time in new[]{0f,3f,6.8f,7.4f,8.5f,12f,15f,17f,20f,23f,27f})
                {
                    opening.opening.time=time;opening.opening.Evaluate();opening.EvaluateStaging();action.Evaluate();
                    if(time==17)Check(opening.subtitle.text.StartsWith(entry.displayName.ToUpperInvariant()+":"),entry.id+": live Timeline subtitles use the old speaker.");
                    var hand=actor.transform.InverseTransformPoint(actor.GetBoneTransform(HumanBodyBones.RightHand).position);
                    if(time==0)firstHand=hand;else motion=Mathf.Max(motion,Vector3.Distance(firstHand,hand));
                    worst=Mathf.Max(worst,Mathf.Abs(Bottom(actor,mesh)));
                    Check(Finite(actor.GetBoneTransform(HumanBodyBones.Head).position),entry.id+": invalid opening pose.");
                    foreach(var shot in opening.shotStaging)
                        Check(Vector3.Distance(shot.camera.transform.position,actor.GetBoneTransform(shot.focusBone).position+shot.offset)<.001f,entry.id+": close-up camera lost its target.");
                }
                Check(motion>.02f,entry.id+": Timeline does not animate the replacement rig.");
                float contact=0;
                foreach(float time in new[]{.4f,1.6f,2.8f,4f,6.5f,9f})
                {
                    closing.director.time=time;closing.director.Evaluate();MissionCinematicController.EvaluateStaging(closing.director,closing.actorStaging,closing.shotStaging);
                    action.EvaluateDocumentPickup(time);
                    worst=Mathf.Max(worst,Mathf.Abs(Bottom(endActor,mesh)));
                    if(time>=1.6f && time<8)contact=Mathf.Max(contact,Vector3.Distance(action.documentPalm.position,action.documentGrip.position));
                    Check(Finite(endActor.GetBoneTransform(HumanBodyBones.Head).position),entry.id+": invalid closing pose.");
                }
                Check(contact<.002f,entry.id+": document detaches from the palm: "+contact);
                Check(worst<.2f,entry.id+": feet leave the floor: "+worst);
                // The normal/skip cleanup disables the enclosing actor group, including the new model.
                opening.stagedActors.SetActive(false);closing.actors.SetActive(false);
                Check(!actor.gameObject.activeInHierarchy && !endActor.gameObject.activeInHierarchy,entry.id+": staged model survives handoff.");
                report.AppendLine($"PASS {entry.id}: both avatars and animation; floor error {worst:F3} m; document gap {contact:F4} m; role/camera bindings; handoff visibility.");
                File.WriteAllText(Report,report.ToString());
            }
            finally
            {
                opening.opening.Stop();closing.director.Stop();Object.DestroyImmediate(mesh);
                EditorSceneManager.ClosePreviewScene(scene);
            }
            yield return null;
        }
        Check(MissionCinematicCharacter.FormatSubtitle("AHMED: Move out.",null)=="AHMED: Move out.","Missing catalog must preserve legacy subtitles.");
    }
    static bool Finite(Vector3 value)=>!float.IsNaN(value.x+value.y+value.z) && !float.IsInfinity(value.x+value.y+value.z);
    static float Bottom(Animator actor,Mesh mesh)
    {
        float bottom=float.PositiveInfinity;
        foreach(var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())if(skin.enabled)
        {
            skin.BakeMesh(mesh,false);
            foreach(var vertex in mesh.vertices)bottom=Mathf.Min(bottom,skin.transform.TransformPoint(vertex).y);
        }
        Check(!float.IsInfinity(bottom),"Character has no rendered skin.");return bottom;
    }
}
