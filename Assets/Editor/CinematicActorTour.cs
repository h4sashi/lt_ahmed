using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Plays the opening of each named level as one character and measures him frame by frame: soles against the floor, and shaking.
// Request: "<character id>|<level>|<level>" in Library/CinematicActor.request. Nothing is saved.
[InitializeOnLoad]
public static class CinematicActorTour
{
    const string Request="Library/CinematicActor.request",Evidence="Docs/CampaignRedesign/Evidence/cutscene-actor";
    static StringBuilder log;static readonly List<string> trace=new List<string>();static string id,home,mine;static string[] levels;static double limit;static bool optionsOn,background;static EnterPlayModeOptions options;
    static CinematicActorTour(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request))return;
        // The same map camera as in every other level, set in the scene as it is open now, so unsaved work in it is kept.
        if(File.ReadAllText(Request).Trim()=="map")
        {
            File.Delete(Request);var said="";if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            foreach(var map in All<MinimapFollow>()){var view=map.GetComponent<Camera>();said+=map.name+" "+view.orthographicSize+" "+view.cullingMask+" "+map.yOffset+" -> ";view.orthographic=true;view.orthographicSize=40.6f;view.cullingMask=1<<9|1<<TacticalMapRendering.Layer;map.yOffset=73.24f;said+=view.orthographicSize+" "+view.cullingMask+" "+map.yOffset+"\n";EditorUtility.SetDirty(map);EditorUtility.SetDirty(view);if(PrefabUtility.IsPartOfPrefabInstance(view)){PrefabUtility.RecordPrefabInstancePropertyModifications(view);PrefabUtility.RecordPrefabInstancePropertyModifications(map);}}
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());said+="saved "+EditorSceneManager.SaveScene(SceneManager.GetActiveScene())+" "+SceneManager.GetActiveScene().path;Directory.CreateDirectory(Evidence);File.WriteAllText(Evidence+"/map.txt",said);return;
        }
        var open=SceneManager.GetActiveScene();if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||open.isDirty){File.WriteAllText("Library/CinematicActor.waiting",open.path+" dirty "+open.isDirty+" playing "+EditorApplication.isPlaying+" paused "+EditorApplication.isPaused+" compiling "+EditorApplication.isCompiling+" updating "+EditorApplication.isUpdating);return;}
        var p=File.ReadAllText(Request).Trim().Split('|');File.Delete(Request);Directory.CreateDirectory(Evidence);id=p[0];levels=p.Skip(1).ToArray();home=SceneManager.GetActiveScene().path;log=new StringBuilder();
        var all=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters;mine=SleepySailor.Economy.EquipmentLoadout.CharacterId;SleepySailor.Economy.EquipmentLoadout.SelectCharacter(id,Array.FindIndex(all,c=>c.id==id));
        CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"actor-"+Guid.NewGuid().ToString("N")),"CinematicActor");
        optionsOn=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;EditorSceneManager.OpenScene("Assets/Scenes/"+levels[0]+".unity");limit=EditorApplication.timeSinceStartup+70+60*levels.Length;EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Pump;EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange s)
    {
        if(s==PlayModeStateChange.EnteredPlayMode){background=Application.runInBackground;Application.runInBackground=true;var g=new GameObject("Cinematic actor tour");Object.DontDestroyOnLoad(g);g.AddComponent<ControlLayoutValidationDriver>().StartCoroutine(Tour());}
        else if(s==PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.playModeStateChanged-=Changed;EditorApplication.update-=Pump;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=optionsOn;EditorSettings.enterPlayModeOptions=options;Application.runInBackground=background;
            var all=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters;SleepySailor.Economy.EquipmentLoadout.SelectCharacter(mine,Array.FindIndex(all,c=>c.id==mine));File.WriteAllLines(Evidence+"/trace-"+id+".log",trace);trace.Clear();File.WriteAllText(Evidence+"/"+id+".txt",log.ToString());if(!string.IsNullOrEmpty(home))EditorApplication.delayCall+=()=>EditorSceneManager.OpenScene(home);
        }
    }
    static void Pump(){if(EditorApplication.timeSinceStartup>limit){log.AppendLine("FAIL: timed out");limit=double.MaxValue;EditorApplication.isPlaying=false;}else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    static IEnumerator Tour()
    {
        foreach(var level in levels)
        {
            EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/"+level+".unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var film=All<MissionCinematicController>().FirstOrDefault(f=>f.isActiveAndEnabled);if(film==null||!film.IsBlockingGameplay){log.AppendLine("NONE: "+level+": no opening");continue;}
            var who=All<CharacterActivator>().Select(c=>c.ActiveCharacter).FirstOrDefault(c=>c!=null)?.id;var actor=film.playerActor;var stage=film.actorStaging.FirstOrDefault(a=>a.animator==actor);
            if(actor==null||stage==null){log.AppendLine("NONE: "+level+": the player is not in the opening");continue;}
            var skins=actor.GetComponentsInChildren<SkinnedMeshRenderer>();var hips=actor.GetBoneTransform(HumanBodyBones.Hips);var feet=new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot,HumanBodyBones.LeftToes,HumanBodyBones.RightToes}.Select(b=>actor.GetBoneTransform(b)).Where(b=>b!=null).ToArray();
            // Vertices that belong to the feet, by weight: the only honest sole.
            var sole=skins.Select(s=>{var bones=s.bones;var w=s.sharedMesh.boneWeights;return Enumerable.Range(0,w.Length).Where(i=>bones[w[i].boneIndex0]!=null&&feet.Any(f=>bones[w[i].boneIndex0].IsChildOf(f))).ToArray();}).ToArray();
            var mesh=new Mesh();var gap=new List<float>();var low=new List<float>();var rise=new List<float>();var drop=new Dictionary<string,int>();Vector3 a=default,b=default;int n=0,shot=0;float worst=0,shake=0,t0=(float)film.opening.time;var note="";
            var rig=actor.GetComponentInParent<LtAhmed.SecondaryMotion.SpringBoneRig>();
            while(film!=null&&film.IsBlockingGameplay)
            {
                yield return new WaitForEndOfFrame();if(film==null||!film.IsBlockingGameplay||!actor.gameObject.activeInHierarchy)break;float bottom=9e9f,lowest=9e9f;string piece="";
                for(int k=0;k<skins.Length;k++){if(!skins[k].enabled)continue;skins[k].BakeMesh(mesh,true);var v=mesh.vertices;var m=skins[k].transform.localToWorldMatrix;int at=-1;for(int i=0;i<v.Length;i++){float y=m.MultiplyPoint3x4(v[i]).y;if(y<lowest){lowest=y;at=i;}}foreach(int i in sole[k])bottom=Mathf.Min(bottom,m.MultiplyPoint3x4(v[i]).y);if(at>=0)piece=skins[k].name+"/"+skins[k].bones[skins[k].sharedMesh.boneWeights[at].boneIndex0].name;}
                drop[piece]=drop.TryGetValue(piece,out int q)?q+1:1;float floor=stage.start.y;gap.Add(bottom-floor);low.Add(lowest-floor);var h=hips.position;if(n>1){float jerk=(h-2*b+a).magnitude;shake=Mathf.Max(shake,jerk);rise.Add(jerk);}if(bottom-floor>.3f||bottom-floor<-.05f||n>1&&(h-b).magnitude>1)trace.Add(level+" "+film.opening.time.ToString("F2")+" s gap "+(bottom-floor).ToString("F2")+" hips "+h+" root "+actor.transform.position.ToString("F2")+" shown "+skins.Any(x=>x.enabled&&x.isVisible));a=b;b=h;n++;
                if(Mathf.Abs(bottom-floor)>worst){worst=Mathf.Abs(bottom-floor);note=" worst at "+film.opening.time.ToString("F1")+" s";}
                if(shot<4&&film.opening.time>film.opening.duration*(.2f+.2f*shot)){shot++;Picture(level+"-"+id+"-"+shot,actor);}
            }
            for(float wait=0;wait<1.5f;wait+=Time.deltaTime)yield return null;
            foreach(var map in All<MinimapFollow>().Take(1)){var rt=map.GetComponent<Camera>().targetTexture;if(rt==null)continue;var old=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);t.Apply();RenderTexture.active=old;File.WriteAllBytes(Evidence+"/map-"+level+".png",t.EncodeToPNG());Object.Destroy(t);}
            Object.Destroy(mesh);if(gap.Count<10){log.AppendLine("FAIL: "+level+": measured "+gap.Count+" frames");continue;}gap.Sort();low.Sort();rise.Sort();float At(List<float> l,float p)=>l[(int)(p*(l.Count-1))];/* running lifts both boots for a moment */bool ok=gap[0]>-.05f&&Mathf.Abs(At(gap,.5f))<.05f&&At(gap,.98f)<.3f;
            log.AppendLine((ok?"PASS: ":"FAIL: ")+level+" as "+who+": "+n+" frames; soles above the floor "+At(gap,.02f).ToString("F2")+" .. "+At(gap,.5f).ToString("F2")+" .. "+At(gap,.98f).ToString("F2")+note+"; lowest point of all "+At(low,.02f).ToString("F2")+" .. "+At(low,.98f).ToString("F2")+"; shaking median "+At(rise,.5f).ToString("F3")+" 95% "+At(rise,.95f).ToString("F3")+" most "+shake.ToString("F2")+"; height handling "+(stage.runtimeGrounding!=null?"runtime":stage.groundedRootHeight!=null&&stage.groundedRootHeight.length>0?"curve":stage.groundFeet?"feet":"none")+(stage.seatedHeadHeight>0?" seated":"")+"; hair rig "+(rig!=null)+"; lowest piece "+string.Join(", ",drop.OrderByDescending(d=>d.Value).Take(3).Select(d=>d.Key+" "+d.Value)));
        }
        EditorApplication.isPlaying=false;
    }
    static void Picture(string name,Animator actor)
    {
        var g=new GameObject("Actor camera");var c=g.AddComponent<Camera>();c.fieldOfView=30;c.nearClipPlane=.05f;var p=actor.GetBoneTransform(HumanBodyBones.Hips).position;var side=actor.transform.right+actor.transform.forward*.6f;c.transform.position=p+side.normalized*7.5f+Vector3.up*.7f;c.transform.LookAt(p+Vector3.down*.1f);c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=Color.gray;
        var rt=new RenderTexture(480,480,24);var old=RenderTexture.active;try{rt.Create();RenderPipeline.SubmitRenderRequest(c,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;var t=new Texture2D(480,480,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,480,480),0,0);t.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",t.EncodeToPNG());Object.Destroy(t);}finally{RenderTexture.active=old;Object.Destroy(rt);Object.Destroy(g);}
    }
}
