using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;

public static partial class WhirlwindReconstruction
{
    // What a walk clip really does to the body, step by step: root curves, hips, feet, the lowest point of the skin, and the loop seam.
    static void ClipReport()
    {
        var text=new System.Text.StringBuilder();
        foreach(var path in new[]{Creep,Stealth+"H2H_Stealth_WalkForward_rm.fbx"})
        {
            var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));text.AppendLine("== "+clip.name+" length "+clip.length+" fps "+clip.frameRate+" loop "+clip.isLooping+" motion curves "+clip.hasMotionCurves+" root curves "+clip.hasRootCurves+" average speed "+clip.averageSpeed.ToString("F3"));
            foreach(var b in AnimationUtility.GetCurveBindings(clip).Where(b=>b.propertyName.StartsWith("RootT")||b.propertyName.StartsWith("MotionT")||b.propertyName.StartsWith("RootQ"))){var c=AnimationUtility.GetEditorCurve(clip,b);float lo=1e9f,hi=-1e9f;for(int i=0;i<=60;i++){float v=c.Evaluate(clip.length*i/60);lo=Mathf.Min(lo,v);hi=Mathf.Max(hi,v);}text.AppendLine(b.propertyName+" from "+c.Evaluate(0).ToString("F4")+" to "+c.Evaluate(clip.length).ToString("F4")+" range "+lo.ToString("F4")+" .. "+hi.ToString("F4"));}
            foreach(string who in new[]{"ahmed"})
            {
                var holder=new GameObject("probe").transform;var a=Actor(who,holder,Vector3.zero,0);a.gameObject.SetActive(true);a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;var graph=PlayableGraph.Create("Clip");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var play=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);play.SetApplyFootIK(true);UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Clip",a).SetSourcePlayable(play);var mesh=new Mesh();text.AppendLine(who+": frame | root xyz | hips xyz | left foot y z | right foot y z | lowest skin");
                for(int i=0;i<=40;i++){play.SetTime(i*clip.length/32);graph.Evaluate();float low=9;foreach(var s in a.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled&&s.sharedMesh!=null)){s.BakeMesh(mesh,false);var m=s.localToWorldMatrix;foreach(var v in mesh.vertices)low=Mathf.Min(low,m.MultiplyPoint3x4(v).y);}
                    var h=a.GetBoneTransform(HumanBodyBones.Hips).position;var l=a.GetBoneTransform(HumanBodyBones.LeftFoot).position;var r=a.GetBoneTransform(HumanBodyBones.RightFoot).position;text.AppendLine(i+" | "+a.transform.position.ToString("F3")+" | "+h.ToString("F3")+" | "+l.y.ToString("F3")+" "+l.z.ToString("F3")+" | "+r.y.ToString("F3")+" "+r.z.ToString("F3")+" | "+low.ToString("F3"));}
                graph.Destroy();Object.DestroyImmediate(mesh);Object.DestroyImmediate(holder.gameObject);
            }
        }
        File.WriteAllText(Evidence+"/clip.txt",text.ToString());
    }
}
