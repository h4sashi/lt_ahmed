using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

// VEIL OF MIST: the walk at the end. Its clip is used as it is; nothing bends the legs.
public static partial class MistReconstruction
{
    static AnimationClip ClipAt(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
    // How far the lowest point of the body is above its own ground, at n moments of the clip.
    static float[] Soles(Animator hero,string path,int n)
    {
        var graph=PlayableGraph.Create("Soles");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var clip=ClipAt(path);var play=AnimationClipPlayable.Create(graph,clip);play.SetApplyFootIK(true);AnimationPlayableOutput.Create(graph,"Soles",hero).SetSourcePlayable(play);var all=new float[n];
        for(int i=0;i<n;i++){play.SetTime(clip.length*i/n);graph.Evaluate();float low=99;foreach(var s in hero.GetComponentsInChildren<SkinnedMeshRenderer>().Where(q=>q.enabled)){var m=new Mesh();s.BakeMesh(m,true);foreach(var v in m.vertices)low=Mathf.Min(low,s.transform.TransformPoint(v).y);Object.DestroyImmediate(m);}all[i]=low-hero.transform.position.y;}
        graph.Destroy();return all;
    }
    // The project's own upright walk. Its rise and fall stay in the body, and only the way ahead is left to the scene.
    const string WalkSource="Assets/Model/Character/1toonteen/Model/Female Walk.fbx";
    static string Walk{get{
        var path=Folder+"/Ending walk.anim";var c=Object.Instantiate(ClipAt(WalkSource));c.name="Ending walk";var s=AnimationUtility.GetAnimationClipSettings(c);s.loopTime=true;s.loopBlendOrientation=true;s.keepOriginalOrientation=true;s.loopBlendPositionY=true;s.keepOriginalPositionY=true;s.heightFromFeet=false;s.loopBlendPositionXZ=false;AnimationUtility.SetAnimationClipSettings(c,s);
        var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(old==null)AssetDatabase.CreateAsset(c,path);else{EditorUtility.CopySerialized(c,old);Object.DestroyImmediate(c);EditorUtility.SetDirty(old);}AssetDatabase.SaveAssets();return path;}}
    static void Stride(CinematicWalk walk)
    {
        var a=walk.closing.playerActor;float size=a.humanScale*a.transform.lossyScale.y;walk.asMade=true;walk.clipSpeed=ClipAt(WalkSource).averageSpeed.z;var s=Soles(a,Walk,24);Array.Sort(s);walk.lower=s[6]/size;
        walk.legs=new[]{new CinematicWalk.Leg{start=0,stop=7,slow=0,until=7.2f,end=new Vector3(30.4f,0,107+walk.clipSpeed*size*7),yaw=0,look=1.2f}};Portrait(walk);
    }
    // From the head down to the waist, and never lower. The black bars hide the lowest fifth and the top of the picture, so the waist lies on the edge of the lower one, which is solid here.
    const float Upper=.70f,Lower=-.58f;
    static void Portrait(CinematicWalk walk)
    {
        var a=walk.closing.playerActor;float foot=a.transform.position.y,top=0;foreach(var s in a.GetComponentsInChildren<SkinnedMeshRenderer>().Where(q=>q.enabled)){var m=new Mesh();s.BakeMesh(m,true);foreach(var v in m.vertices)top=Mathf.Max(top,s.transform.TransformPoint(v).y-foot);Object.DestroyImmediate(m);}
        float waist=a.GetBoneTransform(HumanBodyBones.Hips).position.y-foot+top*.035f;var cam=walk.closing.cameras.Single();float half=Mathf.Tan(cam.m_Lens.FieldOfView*.5f*Mathf.Deg2Rad);var leg=walk.legs[0];
        Vector3 Place(float low){float far=(top-low)/((Upper-Lower)*half);var side=new Vector3(-.42f,0,-1).normalized*far;return new Vector3(side.x,top-Upper*half*far,side.z);}
        leg.shot=cam;leg.level=3.4f;leg.from=Place(top-(top-waist)*.52f);leg.to=Place(waist);foreach(var i in walk.closing.overlay.GetComponentsInChildren<UnityEngine.UI.Image>(true))if(i.name=="Subtitle"){var c=i.color;c.a=1;i.color=c;}
    }
    // Only the last cutscene of the saved scene, without building the level again.
    static void Ending()
    {
        Open();var walk=All<CinematicWalk>().Single(w=>w.closing!=null&&w.closing.name.Contains("MistOwnWay")||w.closing==All<MissionFlowController>().Single().closing);var end=walk.closing;bool on=end.actors.activeSelf;end.actors.SetActive(true);var place=end.playerActor.transform.position;Stride(walk);end.playerActor.transform.position=place;end.actors.SetActive(on);var clip=ClipAt(Walk);int n=0;foreach(var rail in end.cameras[0].GetComponentsInParent<Animator>(true)){rail.enabled=false;EditorUtility.SetDirty(rail);}
        foreach(var track in ((TimelineAsset)end.director.playableAsset).GetOutputTracks().OfType<AnimationTrack>())foreach(var c in track.GetClips())if(c.asset is AnimationPlayableAsset q&&q.clip!=null&&q.clip.name!="Ending walk"&&q.clip.isHumanMotion){q.clip=clip;EditorUtility.SetDirty(q);n++;}
        File.WriteAllText(Evidence+"/ending.txt",n+" clips changed, speed "+walk.clipSpeed+", lower "+walk.lower+", ends "+walk.legs[0].end);foreach(var i in end.overlay.GetComponentsInChildren<UnityEngine.UI.Image>(true))EditorUtility.SetDirty(i);EditorUtility.SetDirty(walk);EditorUtility.SetDirty(end.director.playableAsset);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(end.gameObject.scene);EditorSceneManager.SaveScene(end.gameObject.scene);File.WriteAllText(BuiltHash,Hash(ScenePath));
    }
    static IEnumerator EndingTest(string who){foreach(var id in who=="all"?new[]{"kairo","ahmed","yaaz"}:new[]{who})yield return EndingAs(id);}
    static IEnumerator EndingAs(string id)
    {
        Cast(id);yield return Reload();var (m,f,w,p,c)=Now();yield return Wait(.5f);var cine=m.missionCinematic;float t=Time.time+40;while(Time.time<t&&cine.IsBlockingGameplay)yield return null;yield return Wait(1);SuspendGuards();var end=f.closing;
        var state=(IDictionary)typeof(MissionFlowController).GetField("state",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(f);foreach(var s in f.stages)state[s.objectiveId]=ObjectiveState.Satisfied;f.extraction.SetAvailable(true);yield return Warp(p,new Vector3(30,0,108));yield return WalkUntil(p,ExitAt,()=>end.IsPlaying,"The last cutscene plays");Check(end.IsPlaying,"The last cutscene plays");float low=9,high=-9;int shot=0;var feet=new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot};var last=new Vector3[2];var slips=new List<float>();float hip=-9,head=-9;double before=-1;
        while(end.IsPlaying){yield return new WaitForEndOfFrame();var a=end.playerActor;double now=end.director.time;if(!end.IsPlaying||a==null||!a.gameObject.activeInHierarchy)continue;var at=feet.Select(q=>a.GetBoneTransform(q).position).ToArray();if(before>=0&&now>before&&now<6.9){var eye=Camera.main;hip=Mathf.Max(hip,eye.WorldToViewportPoint(a.GetBoneTransform(HumanBodyBones.Hips).position).y);head=Mathf.Max(head,eye.WorldToViewportPoint(a.GetBoneTransform(HumanBodyBones.Head).position).y);int k=at[0].y<at[1].y?0:1;var d=at[k]-last[k];d.y=0;slips.Add(d.magnitude/(float)(now-before));}last=at;before=now;if(shot<14&&now>=.6+shot*.42){float g=Gap(a,0);low=Mathf.Min(low,g);high=Mathf.Max(high,g);RuntimeCapture("ending-"+id+"-"+shot.ToString("00"));shot++;}}
        slips.Sort();validation.AppendLine("INFO: "+id+" soles "+low.ToString("F3")+" to "+high.ToString("F3")+", standing foot moves "+slips[slips.Count/2].ToString("F2")+" m/s (middle), "+slips.Count+" frames");validation.AppendLine("INFO: "+id+" highest on the screen: hips "+hip.ToString("F3")+" (bar ends at 0.200), head "+head.ToString("F3"));Check(hip<.2f&&head<.94f,"Nothing below the waist, and the head is in view");Check(low>-.11f&&high<.08f,"Feet on the ground");
    }
    // Labelled strips of every walk the project has, on the player's own model.
    static void Walks()
    {
        Open();var path=Walk;var root=Group("Walks",null);var o=new Vector3(3000,0,3000);var sun=new GameObject("Walks sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.6f;sun.transform.rotation=Quaternion.Euler(40,-25,0);RenderSettings.fog=false;var told="";var clip=ClipAt(path);
        var rows=new[]{("kairo",true),("kairo",false),("ahmed",true),("yaaz",true)};for(int c=0;c<rows.Length;c++){var (id,ik)=rows[c];
            for(int i=0;i<8;i++){var a=Actor(id,root,o+new Vector3(i*1.7f+(i>=6?.6f:0),-(c%2)*2.5f,c/2*40),i<6?90:i==6?180:0);a.gameObject.SetActive(true);if(i==0){var s=Soles(a,path,24);told+=id+" speed "+clip.averageSpeed.ToString("F2")+" size "+(a.humanScale*a.transform.lossyScale.y).ToString("F3")+" soles "+string.Join(" ",s.Select(q=>q.ToString("F3")))+"\n";}
                var graph=PlayableGraph.Create("Pose");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var play=AnimationClipPlayable.Create(graph,clip);play.SetApplyFootIK(ik);AnimationPlayableOutput.Create(graph,"Pose",a).SetSourcePlayable(play);play.SetTime(clip.length*(i%6)/6f);graph.Evaluate();graph.Destroy();}}
        for(int page=0;page<2;page++){var mid=o+new Vector3(6.3f,-.35f,page*40);Capture("look-walks-"+page,mid+Vector3.back*18,mid,true,3.0f);}File.WriteAllText(Evidence+"/walks.txt",told);Open();
    }
}
