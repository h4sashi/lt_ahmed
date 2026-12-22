using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;

public static partial class WindpipeReconstruction
{
    static AnimationClip DepartureGait()
    {
        const string path=Folder+"/WindpipeDepartureWalk.anim";
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if(clip!=null)return clip;
        var source=AssetDatabase.LoadAllAssetsAtPath("Assets/Ultimate_Ninja_Anims/Animations/Ninja_Walk_Forward.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        clip=Object.Instantiate(source);clip.name="Windpipe departure / in-place gait";
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=true;settings.loopBlend=true;
        settings.loopBlendOrientation=true;settings.loopBlendPositionY=true;settings.loopBlendPositionXZ=true;
        settings.keepOriginalOrientation=true;settings.keepOriginalPositionY=true;settings.keepOriginalPositionXZ=true;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,path);
        return clip;
    }
    static void BuildScriptedDeparture()
    {
        Open();
        var sequence=All<WindpipeExchange>().Single().identificationSequence;
        var timeline=(TimelineAsset)sequence.director.playableAsset;
        foreach(var track in timeline.GetOutputTracks().OfType<AnimationTrack>())
            foreach(var segment in track.GetClips().Where(c=>c.start>=14)){
                var animation=(AnimationPlayableAsset)segment.asset;
                animation.clip=DepartureGait();
                animation.loop=AnimationPlayableAsset.LoopMode.On;
                EditorUtility.SetDirty(animation);
            }
        EditorUtility.SetDirty(timeline);AssetDatabase.SaveAssets();
        Validate();
    }
}
