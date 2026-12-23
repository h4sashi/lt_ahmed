using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// The words the player sees in PAPER TRAIL PROTOCOL 1: review, authoring and play test.
// Commands arrive through Library/PaperTrailText.request.
[InitializeOnLoad]
public static partial class PaperTrailTextSetup
{
    const string ScenePath="Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity",Request="Library/PaperTrailText.request",Evidence="Docs/CampaignRedesign/Evidence/paper-trail-text";
    static readonly StringBuilder log=new StringBuilder();static readonly List<string> gameErrors=new List<string>();static readonly Stack<IEnumerator> steps=new Stack<IEnumerator>();
    static bool ended,optionsOn,background;static EnterPlayModeOptions options;static double limit;static string command;static int passed;
    static PaperTrailTextSetup(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        var compiled=File.GetLastWriteTimeUtc(typeof(PaperTrailTextSetup).Assembly.Location);if((DateTime.UtcNow-compiled).TotalSeconds<6)return;
        if(Directory.GetFiles("Assets/Editor","PaperTrailText*.cs").Any(p=>File.GetLastWriteTimeUtc(p)>compiled)){AssetDatabase.Refresh();return;}
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
        command=File.ReadAllText(Request).Trim();File.Delete(Request);Directory.CreateDirectory(Evidence);
        try{
            // A half-finished authoring run of ours (its sign group is not in the saved file yet) is dropped, after keeping a copy.
            var left=SceneManager.GetActiveScene();if(left.isDirty&&left.path==ScenePath&&left.GetRootGameObjects().Any(r=>r.transform.Find(SignGroup)!=null)&&!File.ReadAllText(ScenePath).Contains("m_Name: "+SignGroup)){Directory.CreateDirectory("Library/PaperTrailRecovery");EditorSceneManager.SaveScene(left,"Library/PaperTrailRecovery/unfinished-text.unity",true);EditorSceneManager.OpenScene(ScenePath);}
            for(int i=0;i<SceneManager.sceneCount;i++)Require(!SceneManager.GetSceneAt(i).isDirty,"The open scene has unsaved changes; not touching it.");
            File.Delete(Evidence+"/"+command+".error");
            if(command=="survey")Begin(Survey());else if(command=="playtest")Begin(Playtest());else{Author(command);File.WriteAllText(Evidence+"/"+command+".done",DateTime.UtcNow.ToString("O"));}
        }catch(Exception e){File.WriteAllText(Evidence+"/"+command+".error",e.ToString());Debug.LogException(e);}
    }
    static partial void Author(string name);
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
    static void Check(bool ok,string message){log.AppendLine((ok?"PASS: ":"FAIL: ")+message);passed++;Require(ok,message);}
    static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).ToArray();
    static string Hierarchy(Transform t)=>t.parent==null?t.name:Hierarchy(t.parent)+" > "+t.name;
    static string Flat(string s)=>s.Replace("\r","").Replace("\n"," / ");
    static TextMeshPro[] Signs()=>All<TextMeshPro>().Where(t=>t.gameObject.activeInHierarchy&&t.enabled&&t.GetComponentInParent<PlayerScript>()==null).OrderBy(t=>t.transform.position.z).ToArray();

    static void Begin(IEnumerator scenario)
    {
        EditorSceneManager.OpenScene(ScenePath);log.Clear();gameErrors.Clear();passed=0;ended=false;File.Delete(Evidence+"/"+command+".result");
        CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"papertext-"+Guid.NewGuid().ToString("N")),"PaperText");
        optionsOn=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        steps.Clear();steps.Push(scenario);limit=EditorApplication.timeSinceStartup+220;EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Pump;Application.logMessageReceived+=Log;EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange s)
    {
        if(s==PlayModeStateChange.EnteredPlayMode){background=Application.runInBackground;Application.runInBackground=true;var g=new GameObject("Text review fixture");Object.DontDestroyOnLoad(g);g.AddComponent<ControlLayoutValidationDriver>().run=Step;}
        else if(s==PlayModeStateChange.EnteredEditMode){EditorApplication.playModeStateChanged-=Changed;EditorApplication.update-=Pump;Application.logMessageReceived-=Log;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=optionsOn;EditorSettings.enterPlayModeOptions=options;Application.runInBackground=background;}
    }
    static void Pump(){if(ended)return;if(EditorApplication.timeSinceStartup>limit)End(new Exception("Timed out"));else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Log(string m,string trace,LogType t){if(Application.isPlaying&&trace.Contains("Assets/")&&!trace.Contains("Assets/Editor/")&&(t==LogType.Error||t==LogType.Exception))gameErrors.Add(m+"\n"+trace);}
    static void Step(){if(ended)return;try{while(steps.Count>0){var s=steps.Peek();if(!s.MoveNext()){steps.Pop();continue;}if(s.Current is IEnumerator c){steps.Push(c);continue;}return;}End(null);}catch(Exception e){End(e);}}
    static void End(Exception e){if(ended)return;ended=true;Time.timeScale=1;if(gameErrors.Count>0)e=new Exception(string.Join("\n",gameErrors.Take(3))+"\n"+e);log.AppendLine(e==null?"PASS: "+passed+" checks":"FAIL: "+e);File.WriteAllText(Evidence+"/"+command+".txt",log.ToString());File.WriteAllText(Evidence+"/"+command+".result",(e==null?"PASS "+passed:"FAIL "+e)+"\n");EditorApplication.isPlaying=false;}
    static IEnumerator Pause(float n){float end=Time.realtimeSinceStartup+n;while(Time.realtimeSinceStartup<end)yield return null;}

    static void Calm(){foreach(var g in All<NPCController>().Where(g=>g.gameObject.activeInHierarchy)){g.SetInvestigationPaused(true);g.enabled=false;var a=g.GetComponent<NavMeshAgent>();if(a.enabled&&a.isOnNavMesh)a.isStopped=true;foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView||b is TriggerSound||b is Weapon)b.enabled=false;}}
    // Height of one capital letter on a 1080-line screen, from the gameplay camera.
    static float Pixels(TMP_Text t,Camera c)
    {
        t.ForceMeshUpdate();var chars=t.textInfo.characterInfo.Take(t.textInfo.characterCount).Where(x=>x.isVisible).ToArray();if(chars.Length==0)return 0;var one=chars.OrderByDescending(x=>x.topLeft.y-x.bottomLeft.y).First();
        var a=c.WorldToViewportPoint(t.transform.TransformPoint(one.bottomLeft));var b=c.WorldToViewportPoint(t.transform.TransformPoint(one.topLeft));return a.z<0?0:Vector2.Distance(new Vector2(a.x*c.aspect,a.y),new Vector2(b.x*c.aspect,b.y))*1080;
    }
    static void ScreenTexts(string when)
    {
        foreach(var t in All<TextMeshProUGUI>().Where(t=>t.isActiveAndEnabled&&!string.IsNullOrWhiteSpace(t.text)&&t.canvas!=null&&t.canvas.isActiveAndEnabled&&t.GetComponentInParent<PlayerScript>()==null))log.AppendLine("SCREEN ["+when+"] "+Flat(t.text)+" | size "+t.fontSize.ToString("F0")+" scale "+t.canvas.scaleFactor.ToString("F2")+" | colour "+ColorUtility.ToHtmlStringRGBA(t.color)+(t.isTextTruncated||t.isTextOverflowing?" | OVERFLOWS":"")+" | "+Hierarchy(t.transform));
    }
    static bool Near(Rect a,Rect b)=>a.Overlaps(b);
    static Rect Area(Component c){var v=new Vector3[4];((RectTransform)c.transform).GetWorldCorners(v);return Rect.MinMaxRect(v.Min(p=>p.x),v.Min(p=>p.y),v.Max(p=>p.x),v.Max(p=>p.y));}
    static void Order(string words,PlayerScript player)
    {
        var body=All<TextMeshProUGUI>().Single(t=>t.name=="ObjectiveText"&&t.isActiveAndEnabled);body.ForceMeshUpdate();Check(body.text==words,"Objective panel reads: "+words);Check(!body.isTextOverflowing&&!body.isTextTruncated&&body.textInfo.lineCount==1&&body.fontSize>=23,"Objective fits on one line at full size: "+body.fontSize.ToString("F0"));
        var pause=All<PauseScript>().First(p=>p.isActiveAndEnabled);typeof(PauseScript).GetMethod("RefreshMission",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(pause,null);var menu=All<SixPathStudios.PauseUI.PauseMenuView>().Single();Check(menu.objective.text==words,"Pause menu shows the current order: "+menu.objective.text);
    }
    static void Card(string has,string picture)
    {
        var intel=All<EnvironmentalIntel>().Single();Check(intel.canvas.isActiveAndEnabled&&intel.label.text.Contains(has),"Evidence card shows: "+has);intel.label.ForceMeshUpdate();var panel=(RectTransform)intel.label.transform.parent;Check(intel.label.textBounds.size.y<=intel.label.rectTransform.rect.height+1&&intel.label.textInfo.lineCount==3,"Card text fits: "+has);
        var card=Area(panel);foreach(var b in All<UnityEngine.UI.Button>().Where(b=>b.isActiveAndEnabled&&b.GetComponentInParent<Canvas>().isActiveAndEnabled&&(b.name=="StoneBtn"||b.name=="TakedownBtn"||b.name=="switchCameraButton")))Check(!Near(card,Area(b)),"Card leaves "+b.name+" free");Check(!Near(card,Area(All<PlayerJoystick>().Single())),"Card leaves the joystick free");Picture(picture);
    }
    static IEnumerator Playtest()
    {
        yield return Pause(1);var manager=All<GameManager>().Single();var flow=manager.authoredMission;var player=flow.player;var cine=manager.missionCinematic;var words=Signs();
        Check(words.Length==9&&words.All(t=>t.text.Length<23&&!t.text.Contains("/")),"Nine signs, one name each");var front=words.Single(t=>t.text=="INTELLIGENCE REGISTRY");Check(front.GetComponent<Renderer>().enabled,"Building name is up during the opening");
        Time.timeScale=3;while(cine.opening.time<2)yield return null;Time.timeScale=1;Picture("opening");cine.Skip();yield return Pause(1.2f);Calm();Check(!front.GetComponent<Renderer>().enabled,"Building name goes away with the roof");yield return Pause(3);Picture("start");Order("Read the index in the director's office.",player);
        var camera=Camera.main;int n=0;
        foreach(var t in words.Where(t=>t!=front)){
            var at=t.transform.position-t.transform.forward*7;at.y=player.transform.position.y;Require(NavMesh.SamplePosition(at,out var hit,6,NavMesh.AllAreas)&&player.GetComponent<NavMeshAgent>().Warp(hit.position),"Reach "+t.text);
            yield return Pause(.9f);float px=Pixels(t,camera);var v=camera.WorldToViewportPoint(t.transform.position);log.AppendLine("INFO: "+t.text+" "+px.ToString("F0")+" px, view "+v.ToString("F2"));Picture("sign-"+(++n)+"-"+t.text.ToLowerInvariant());Check(px>=30&&v.x>0&&v.x<1&&v.y>0&&v.y<1,"Readable from the middle of the room: "+t.text);
        }
        IEnumerator Take(string id){player.GetComponent<NavMeshAgent>().Warp(flow.stages.Single(s=>s.objectiveId==id).destination.position);yield return Pause(.6f);Require(flow.TryInteract(id,player),"Take "+id);yield return Pause(.3f);}
        yield return Take("d17-memo");Card("D-17 MEMO","card-memo");yield return Take("archive-index");Card("DIRECTOR'S INDEX","card-index");yield return Pause(5);Order("Take the classified file from the archive.",player);
        yield return Take("classified-file");Check(flow.closing.IsPlaying,"File cutscene plays");yield return Pause(2.5f);Picture("file-cutscene");flow.closing.Skip();yield return Pause(1);Card("CLASSIFIED FILE: GENESIS","card-file");yield return Pause(4);Order("Leave through the east loading bay.",player);Picture("leave");
        Check(gameErrors.Count==0,"No game-script errors");
    }
    static IEnumerator Survey()
    {
        yield return Pause(1);var manager=All<GameManager>().Single();var flow=manager.authoredMission;var player=flow.player;var cine=manager.missionCinematic;
        foreach(var stage in flow.stages)log.AppendLine("STAGE "+stage.objectiveId+" required="+stage.required+" action="+stage.actionLabel+" "+EditorJsonUtility.ToJson(stage.presentation));
        foreach(float at in new[]{2f,8,14,20,25}){while(cine.IsBlockingGameplay&&cine.opening.time<at){Time.timeScale=4;yield return null;}Time.timeScale=1;if(cine.IsBlockingGameplay){Picture("survey-opening-"+at);ScreenTexts("opening "+at);}}
        cine.Skip();yield return Pause(1.5f);Calm();yield return Pause(4);Picture("survey-start");ScreenTexts("start");var orbit=Camera.main;int n=0;
        foreach(var t in Signs()){
            var at=t.transform.position-t.transform.forward*4;at.y=player.transform.position.y;if(Mathf.Abs(t.transform.forward.y)>.7f)at=new Vector3(t.transform.position.x,player.transform.position.y,t.transform.position.z-2);
            bool ok=NavMesh.SamplePosition(at,out var hit,5,NavMesh.AllAreas)&&player.GetComponent<NavMeshAgent>().Warp(hit.position);n++;yield return Pause(.6f);var v=orbit.WorldToViewportPoint(t.transform.position);
            log.AppendLine("SIGN "+n+" "+(ok?"":"(not reached) ")+Flat(t.text)+" | "+Pixels(t,orbit).ToString("F0")+" px | at "+t.transform.position.ToString("F1")+" yaw "+t.transform.eulerAngles.y.ToString("F0")+" pitch "+t.transform.eulerAngles.x.ToString("F0")+" | view "+v.ToString("F2")+" | rect "+t.rectTransform.rect.size.ToString("F1")+" font "+t.fontSize.ToString("F1")+" colour "+ColorUtility.ToHtmlStringRGBA(t.color)+" | "+Hierarchy(t.transform));
            Picture("survey-sign-"+n.ToString("00"));
        }
        foreach(var stage in flow.stages){player.GetComponent<NavMeshAgent>().Warp(stage.destination.position);yield return Pause(1);Picture("survey-before-"+stage.objectiveId);ScreenTexts("at "+stage.objectiveId);bool did=flow.TryInteract(stage.objectiveId,player);log.AppendLine("DID "+stage.objectiveId+" "+did);yield return Pause(3);Picture("survey-after-"+stage.objectiveId);ScreenTexts("after "+stage.objectiveId);}
    }
    static void Picture(string name,int width=1600,int height=900)
    {
        var main=Camera.main;var canvases=All<Canvas>().Where(c=>c.isActiveAndEnabled&&c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var saved=canvases.Select(c=>(c.worldCamera,c.planeDistance)).ToArray();var target=main.targetTexture;var old=RenderTexture.active;var rt=new RenderTexture(width,height,24);float aspect=main.aspect;
        try{rt.Create();main.targetTexture=rt;main.aspect=(float)width/height;foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=main;c.planeDistance=main.nearClipPlane+.1f;}Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(main,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());Object.Destroy(tex);}
        finally{for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=saved[i].Item1;canvases[i].planeDistance=saved[i].Item2;}main.targetTexture=target;main.aspect=aspect;RenderTexture.active=old;Object.Destroy(rt);}
    }
}
