using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Playables;

namespace LtAhmed.Missions
{
    // Replace only the player role. Timeline assets and supporting actors remain scene-authored.
    public static class MissionCinematicCharacter
    {
        public static Animator Bind(PlayableDirector director, Animator template, PlayableCharacterCatalog.Entry entry,
            MissionCinematicController.StagedActor[] actors, MissionCinematicController.StagedShot[] shots,
            MissionCinematicWorldAction[] actions)
        {
            if(director==null || template==null || entry?.model==null)return template;
            var source=entry.model.GetComponentInChildren<Animator>(true);
            if(source==null || source.avatar==null || !source.avatar.isValid || !source.avatar.isHuman)
            {
                Debug.LogError("Cinematic character needs a valid humanoid Animator: "+entry.displayName,director);
                return template;
            }

            var visual=UnityEngine.Object.Instantiate(entry.model,template.transform.parent,false);
            visual.name=entry.displayName+" Cinematic Model";
            visual.transform.SetPositionAndRotation(template.transform.position,template.transform.rotation);
            visual.SetActive(true);
            var animator=visual.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController=null;
            animator.applyRootMotion=false;
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            animator.enabled=true;
            animator.Rebind();
            var renderers=visual.GetComponentsInChildren<Renderer>(true);
            var originalRenderer=template.GetComponentInChildren<Renderer>(true);
            uint layers=originalRenderer!=null?originalRenderer.renderingLayerMask:1;
            foreach(var part in visual.GetComponentsInChildren<Transform>(true))part.gameObject.layer=template.gameObject.layer;
            foreach(var renderer in renderers)renderer.renderingLayerMask=layers;
            foreach(var skin in renderers.OfType<SkinnedMeshRenderer>())skin.updateWhenOffscreen=true;

            CharacterVisualScale.FitStanding(visual.transform,animator,renderers,
                CharacterVisualScale.GameplayHeight,template.transform.position.y);
            EnemyModelReplacement.SetNeutralPose(animator);
            // Staging moves the animator, not the prefab root. Hair must watch the part that moves,
            // or every new shot flings it across the stage.
            foreach(var hair in visual.GetComponentsInChildren<LtAhmed.SecondaryMotion.SpringBoneRig>(true)){hair.motionRoot=animator.transform;hair.Rebuild();}
            if(actors!=null)foreach(var actor in actors)if(actor.animator==template)
            {
                actor.animator=animator;
                // Authored height curves are specific to the original skeleton and footwear.
                // Without a curve the default character's boots are measured too: an ankle height sinks a crouching man.
                bool authored=actor.groundedRootHeight!=null && actor.groundedRootHeight.length>0;
                if((template.avatar!=animator.avatar || !authored) && actor.groundFeet)
                {
                    var grounding=visual.GetComponent<MissionCinematicGrounding>();
                    if(grounding==null)grounding=visual.AddComponent<MissionCinematicGrounding>();
                    grounding.Initialize(animator,renderers.OfType<SkinnedMeshRenderer>().ToArray());
                    actor.runtimeGrounding=grounding;
                }
            }
            if(shots!=null)foreach(var shot in shots)if(shot.actor==template)shot.actor=animator;
            if(actions!=null)foreach(var action in actions)action.RebindActor(template,animator);
            if(director.playableAsset!=null)foreach(var output in director.playableAsset.outputs)
            {
                var binding=director.GetGenericBinding(output.sourceObject);
                if(binding==template || binding==template.gameObject)director.SetGenericBinding(output.sourceObject,animator);
            }
            template.gameObject.SetActive(false);
            if(director.playableGraph.IsValid())director.RebindPlayableGraphOutputs();
            return animator;
        }

        public static string SpeakerName(GameObject owner)
        {
            if(owner==null)return null;
            var opening=owner.GetComponentInParent<MissionCinematicController>();
            var closing=owner.GetComponentInParent<MissionClosingSequence>();
            var player=opening!=null?opening.player:closing!=null && closing.flow!=null?closing.flow.player:null;
            var name=player!=null?player.GetComponent<CharacterActivator>()?.ActiveCharacter?.displayName:null;
            var scene=opening!=null?opening:closing!=null && closing.flow!=null && closing.flow.manager!=null?closing.flow.manager.missionCinematic:null;
            return name!=null && scene!=null && scene.withheldSpeakers.Any(w=>string.Equals(w,name,StringComparison.OrdinalIgnoreCase))?null:name;
        }

        public static string FormatSubtitle(string text,string speaker)
        {
            const string prefix="AHMED:";
            return !string.IsNullOrEmpty(speaker) && text!=null && text.StartsWith(prefix,StringComparison.Ordinal)
                ? speaker.ToUpperInvariant()+text.Substring(prefix.Length-1):text;
        }
    }
}
