using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

// The operative walks into the holding unit instead of gliding in on an idle.
public static partial class LarynxReconstruction
{
    static readonly Vector3 HoldingStart=new Vector3(.2f,0,-10.4f);const double WalkEnd=4.95,StandFrom=4.45;
    static void HoldingWalk(MissionClosingSequence marks)
    {
        var d=marks.director;var track=((TimelineAsset)d.playableAsset).GetOutputTracks().OfType<AnimationTrack>().Single(t=>t.name.EndsWith("/ performance"));var clips=track.GetClips().OrderBy(c=>c.start).ToArray();Require(clips.Length==2,"Holding unit performance: a walk, then a stand.");
        TimelineClip walk=clips[0],stand=clips[1];stand.start=StandFrom;stand.duration=30-StandFrom;walk.start=0;walk.duration=WalkEnd;var log=new StringBuilder();
        var actor=marks.actorStaging[0].animator;bool was=marks.actors.activeSelf;var pose=marks.actors.GetComponentsInChildren<Transform>(true).Select(t=>(t,t.localPosition,t.localRotation,t.localScale)).ToArray();marks.actors.SetActive(true);double bestRate=1;float least=99;
        try{
            var motion=AssetDatabase.LoadAllAssetsAtPath(Stroll).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));((AnimationPlayableAsset)walk.asset).clip=motion;walk.displayName="Walk in";
            for(double rate=.6;rate<=1.21;rate+=.05){walk.timeScale=rate;d.RebuildGraph();float slip=Slip(marks,actor);log.AppendLine("rate "+rate.ToString("F2")+" planted-foot drift "+slip.ToString("F3")+" m/s");if(Mathf.Abs(slip)<least){least=Mathf.Abs(slip);bestRate=rate;}}
            walk.timeScale=bestRate;log.AppendLine("chosen rate "+bestRate.ToString("F2")+" drift "+least.ToString("F3"));
            EditorUtility.SetDirty(walk.asset);EditorUtility.SetDirty(track);EditorUtility.SetDirty(d.playableAsset);d.RebuildGraph();
        }finally{d.Stop();foreach(var (t,p,q,k) in pose){t.localPosition=p;t.localRotation=q;t.localScale=k;}marks.actors.SetActive(was);}
        File.WriteAllText(Evidence+"/holding-walk.txt",log.ToString());
    }
    // Average drift of the planted foot along the path: zero means the steps match the distance covered.
    static float Slip(MissionClosingSequence s,Animator a)
    {
        Transform l=a.GetBoneTransform(HumanBodyBones.LeftFoot),r=a.GetBoneTransform(HumanBodyBones.RightFoot);Vector3 pl=default,pr=default;var way=s.actorStaging[0].end-s.actorStaging[0].start;way.y=0;way.Normalize();float sum=0;int n=0;const float step=1/30f;
        for(float t=.2f;t<4.3f;t+=step){s.director.time=t;s.director.Evaluate();MissionCinematicController.EvaluateStaging(s.director,s.actorStaging,s.shotStaging);if(n++>0){bool left=l.position.y<r.position.y;var m=left?l.position-pl:r.position-pr;sum+=Vector3.Dot(m,way)/step;}pl=l.position;pr=r.position;}
        return sum/(n-1);
    }
    static void ApplyHoldingWalk()
    {
        Require(File.ReadAllText(BuiltHash)==Hash(ScenePath),"The Larynx scene was changed outside this builder; nothing was overwritten.");
        Open();var marks=All<MissionClosingSequence>().Single(s=>s.name=="LarynxNineteenMarks");var staged=marks.actorStaging[0];var from=All<Transform>().Single(t=>t.name=="Holding unit / unmarked container").TransformPoint(HoldingStart);staged.start=new Vector3(from.x,staged.end.y,from.z);EditorUtility.SetDirty(marks);Save();File.WriteAllText(BuiltHash,Hash(ScenePath));
        // Measuring poses the actor, so it happens after the scene is saved.
        HoldingWalk(marks);AssetDatabase.SaveAssets();
        Open();marks=All<MissionClosingSequence>().Single(s=>s.name=="LarynxNineteenMarks");marks.actors.SetActive(true);var cam=marks.cameras[0];int i=1;
        try{foreach(float t in new[]{.3f,1.1f,1.9f,2.7f,3.5f,4.3f,4.7f,5.2f}){foreach(var c in marks.cameras)c.gameObject.SetActive(true);marks.director.time=t;marks.director.Evaluate();MissionCinematicController.EvaluateStaging(marks.director,marks.actorStaging,marks.shotStaging);foreach(var s in marks.actors.GetComponentsInChildren<SkinnedMeshRenderer>())s.forceMatrixRecalculationPerRender=true;Capture("holding-walk-"+i++,cam.transform.position,cam.transform.position+cam.transform.forward*10,false,0,cam.m_Lens.FieldOfView);}}finally{Open();}
    }
}
