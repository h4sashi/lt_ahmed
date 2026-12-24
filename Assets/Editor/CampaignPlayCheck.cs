using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using SixPathStudios.PauseUI;
using SixPathStudios.SettingsUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// Plays a mission to measure its opening's movement or press every button in its pause settings.
// Write "opening" or "settings", then "|" and a scene name, to Library/CampaignCheck.request.
[InitializeOnLoad]
public static class CampaignPlayCheck
{
    const string Request="Library/CampaignCheck.request",Folder="Library/CampaignCheck";
    static readonly StringBuilder report=new StringBuilder();static readonly List<string> errors=new List<string>();static readonly Stack<IEnumerator> steps=new Stack<IEnumerator>();
    static bool ended=true,savedOptions,savedBackground;static EnterPlayModeOptions savedPlay;static double limit;static string reopen,label,scene;static int failed;
    // The player's own choices, put back after the test has pressed everything.
    static readonly string[] floats={SettingsPreferences.MusicKey,SettingsPreferences.EffectsKey,SettingsPreferences.QualityKey},ints={SettingsPreferences.FrameRateKey,SixPathStudios.ControlsUI.ControlsPreferences.MovementKey},texts={"Controls.HudLayout.v1"};
    static readonly Dictionary<string,object> saved=new Dictionary<string,object>();
    static void KeepPreferences(){saved.Clear();foreach(var k in floats)saved[k]=PlayerPrefs.HasKey(k)?(object)PlayerPrefs.GetFloat(k):null;foreach(var k in ints)saved[k]=PlayerPrefs.HasKey(k)?(object)PlayerPrefs.GetInt(k):null;foreach(var k in texts)saved[k]=PlayerPrefs.HasKey(k)?PlayerPrefs.GetString(k):null;quality=QualitySettings.GetQualityLevel();}
    static void RestorePreferences(){foreach(var x in saved){if(x.Value==null)PlayerPrefs.DeleteKey(x.Key);else if(x.Value is float f)PlayerPrefs.SetFloat(x.Key,f);else if(x.Value is int i)PlayerPrefs.SetInt(x.Key,i);else PlayerPrefs.SetString(x.Key,(string)x.Value);}PlayerPrefs.Save();QualitySettings.SetQualityLevel(quality,true);Application.targetFrameRate=-1;}
    static int quality;
    static CampaignPlayCheck(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(Request))return;
        // Pick up changed scripts first, so a check never runs on old code.
        if(!SessionState.GetBool(Request,false)){SessionState.SetBool(Request,true);AssetDatabase.Refresh();return;}
        SessionState.SetBool(Request,false);
        var command=File.ReadAllText(Request).Trim();File.Delete(Request);Directory.CreateDirectory(Folder);
        try{if(command=="smooth-genesis"){GenesisReconstruction.SmoothOpening();File.WriteAllText(Folder+"/result.txt","ok");}else Begin(command);}catch(Exception e){File.WriteAllText(Folder+"/result.txt","FAIL "+e);}
    }
    static void Begin(string command)
    {
        var parts=command.Split('|');label=parts[0];scene=parts[1];var path="Assets/Scenes/"+scene+".unity";var asset=AssetDatabase.LoadAssetAtPath<SceneAsset>(path);if(asset==null)throw new FileNotFoundException(path);
        // Never disturb a scene someone is editing: Unity plays the mission instead and brings theirs back.
        for(int i=0;i<SceneManager.sceneCount;i++){var open=SceneManager.GetSceneAt(i);if(open.isDirty&&!EditorSceneManager.SaveScene(open,"Library/Unsaved "+(open.name==""?"Untitled":open.name)+".unity",true))throw new InvalidOperationException("The open scene could not be backed up.");}
        KeepPreferences();EditorSceneManager.playModeStartScene=asset;report.Clear();errors.Clear();failed=0;ended=false;steps.Clear();steps.Push(label=="opening"?Opening():label=="settings"?Settings():throw new ArgumentException(command));
        CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"check-"+Guid.NewGuid().ToString("N")),"Check");
        savedOptions=EditorSettings.enterPlayModeOptionsEnabled;savedPlay=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;limit=EditorApplication.timeSinceStartup+400;
        EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Tick;Application.logMessageReceived+=Logged;EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode){limit=EditorApplication.timeSinceStartup+(label=="settings"?200:240);savedBackground=Application.runInBackground;Application.runInBackground=true;var g=new GameObject("Campaign check");Object.DontDestroyOnLoad(g);g.AddComponent<ControlLayoutValidationDriver>().StartCoroutine(Frames());}
        else if(state==PlayModeStateChange.EnteredEditMode){EditorApplication.playModeStateChanged-=Changed;EditorApplication.update-=Tick;Application.logMessageReceived-=Logged;CampaignProgressionManager.ClearValidationProfile();RestorePreferences();EditorSceneManager.playModeStartScene=null;EditorSettings.enterPlayModeOptionsEnabled=savedOptions;EditorSettings.enterPlayModeOptions=savedPlay;Application.runInBackground=savedBackground;}
    }
    static IEnumerator Frames(){var end=new WaitForEndOfFrame();while(!ended){yield return end;Advance();}}
    static void Tick(){if(ended)return;if(EditorApplication.timeSinceStartup>limit)End(new Exception("Timed out"));else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Logged(string message,string trace,LogType type){if((type==LogType.Error||type==LogType.Exception)&&!message.StartsWith("CurrencyManager instance is null"))errors.Add(message+"\n"+trace);}
    static void Advance(){if(ended)return;try{while(steps.Count>0){var s=steps.Peek();if(!s.MoveNext()){steps.Pop();continue;}if(s.Current is IEnumerator child){steps.Push(child);continue;}return;}End(null);}catch(Exception e){End(e);}}
    static void End(Exception e){ended=true;Time.timeScale=1;while(steps.Count>0)(steps.Pop() as IDisposable)?.Dispose();foreach(var x in errors.Take(4))report.AppendLine("ERROR "+x);if(e!=null||errors.Count>0)failed++;report.AppendLine(failed==0?"PASS":"FAIL "+failed+" "+e);File.WriteAllText(Folder+"/"+label+"-"+scene+".txt",report.ToString());File.WriteAllText(Folder+"/result.txt",report.ToString());EditorApplication.isPlaying=false;}
    static void Check(bool ok,string message){report.AppendLine((ok?"PASS: ":"FAIL: ")+message);if(!ok)failed++;}
    static IEnumerator Real(float seconds){float until=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<until)yield return null;}
    static IEnumerable<T> All<T>() where T:Object=>Object.FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    static void Shot(string name)=>ScreenCapture.CaptureScreenshot(Folder+"/"+name+".png");

    // One line per drawn frame for the hero and every guard.
    static IEnumerator Opening()
    {
        /* fixed steps: a slow computer must not look like uneven movement */Time.captureDeltaTime=1/30f;yield return null;var cine=All<MissionCinematicController>().First();var log=new StringBuilder("time,dt,who,x,y,z,yaw,hx,hy,hz,lx,ly,lz,rx,ry,rz,state,speed,seen,ex,ey,ez,cx,cy,cz\n");float next=0;
        var bodies=new List<(string name,Animator body,NavMeshAgent agent)>{("hero",cine.playerActor,null)};foreach(var g in cine.guards)if(g!=null)bodies.Add((g.name,g.GetComponentsInChildren<Animator>().FirstOrDefault(a=>a.isHuman&&a.isActiveAndEnabled),g.GetComponent<NavMeshAgent>()));
        try{while(cine.IsBlockingGameplay){float t=(float)cine.opening.time;var cam=Camera.main;
            foreach(var (name,body,agent) in bodies){if(body==null)continue;var p=body.transform.position;Vector3 B(HumanBodyBones b)=>body.GetBoneTransform(b).position;Vector3 h=B(HumanBodyBones.Hips),l=B(HumanBodyBones.LeftFoot),r=B(HumanBodyBones.RightFoot),v=cam.WorldToViewportPoint(h);
                bool seen=v.z>0&&v.x>-.02f&&v.x<1.02f&&v.y>-.05f&&v.y<1.05f&&v.z<60;
                log.AppendLine(string.Join(",",new[]{t,Time.deltaTime}.Select(x=>x.ToString("F4")))+","+name.Replace(",","")+","+string.Join(",",new[]{p.x,p.y,p.z,body.transform.eulerAngles.y,h.x,h.y,h.z,l.x,l.y,l.z,r.x,r.y,r.z}.Select(x=>x.ToString("F4")))+","+(body.runtimeAnimatorController!=null?body.GetCurrentAnimatorStateInfo(0).shortNameHash+(body.IsInTransition(0)?"t":""):"timeline")+","+(agent!=null?agent.velocity.magnitude.ToString("F2"):"")+","+(seen?1:0)+","+string.Join(",",new[]{B(HumanBodyBones.Head),cam.transform.position}.SelectMany(q=>new[]{q.x,q.y,q.z}).Select(x=>x.ToString("F4"))));}
            if(t>=next){Shot("open-"+next.ToString("00.0"));next+=1;}
            yield return null;}
        yield return null;yield return null;Guards(cine);
        }finally{Time.captureDeltaTime=0;File.WriteAllText(Folder+"/opening.csv",log.ToString());}
    }

    static void Guards(MissionCinematicController cine)=>Check(cine.guards.Where(g=>g!=null).All(g=>g.GetComponent<PatrolStride>()==null&&Mathf.Approximately(g.GetComponent<Animator>().speed,1)),"Guards are back to their normal animation after the opening");
    static string PathOf(Transform t){var s=t.name;for(int i=0;i<3&&t.parent!=null;i++){t=t.parent;s=t.name+"/"+s;}return s;}
    // Tap where a finger would, and deliver it to whatever is on top there.
    static GameObject Tap(RectTransform target,out string top)
    {
        var c=target.GetComponentInParent<Canvas>().rootCanvas;var cam=c.renderMode==RenderMode.ScreenSpaceOverlay?null:c.worldCamera;
        var at=RectTransformUtility.WorldToScreenPoint(cam,target.TransformPoint(target.rect.center));var data=new PointerEventData(EventSystem.current){position=at,button=PointerEventData.InputButton.Left,pointerId=-1};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        top=hits.Count==0?"nothing at "+at:PathOf(hits[0].gameObject.transform);if(hits.Count==0)return null;data.pointerCurrentRaycast=data.pointerPressRaycast=hits[0];
        var down=ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerDownHandler);var click=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);if(down!=null)ExecuteEvents.Execute(down,data,ExecuteEvents.pointerUpHandler);if(click!=null)ExecuteEvents.Execute(click,data,ExecuteEvents.pointerClickHandler);return click??down;
    }
    static IEnumerator Settings()
    {
        yield return Real(1f);var cine=All<MissionCinematicController>().FirstOrDefault();if(cine!=null){cine.Skip();yield return Real(1.2f);Guards(cine);}
        var pause=All<PauseScript>().First(p=>p.gameObject.activeInHierarchy);pause.Pause();yield return Real(.5f);var view=All<PauseMenuView>().First();
        var es=EventSystem.current;report.AppendLine("INFO: event systems "+All<EventSystem>().Count(e=>e.isActiveAndEnabled)+", module "+(es!=null&&es.currentInputModule!=null?es.currentInputModule.GetType().Name:"none")+", time scale "+Time.timeScale);
        foreach(var r in All<BaseRaycaster>().Where(r=>r.isActiveAndEnabled)){var c=r.GetComponent<Canvas>();report.AppendLine("INFO: raycaster "+PathOf(r.transform)+(c!=null?" order "+c.sortingOrder+" "+c.renderMode:""));}
                Check(view.IsVisible,"Pause menu is open");Shot("pause-"+scene);yield return null;
        var open=view.GetComponentsInChildren<Button>(true).First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentMethodName(i)=="RequestSettings"));
        Tap((RectTransform)open.transform,out var hit);yield return null;yield return null;Check(view.IsSubmenuOpen,"Settings opens (tap lands on "+hit+")");if(!view.IsSubmenuOpen){view.RequestSettings();yield return null;}
        var s=view.settingsView;
        foreach(var section in new[]{SettingsAudioView.Section.Controls,SettingsAudioView.Section.Audio,SettingsAudioView.Section.Graphics}){
            var tab=s.tabs[(int)section].button;var got=Tap((RectTransform)tab.transform,out hit);yield return null;yield return null;Check(got==tab.gameObject&&s.CurrentSection==section,section+" tab responds (top: "+hit+", now "+s.CurrentSection+")");if(s.CurrentSection!=section)s.ShowSection(section);yield return Real(.2f);Shot("settings-"+section+"-"+scene);yield return null;
            foreach(var item in s.GetComponentsInChildren<Selectable>().Where(x=>x.isActiveAndEnabled&&!s.tabs.Any(t=>t.button==x)&&x!=s.backButton)){
                if(!item.IsInteractable()){Check(false,section+" / "+item.name+" is switched off");continue;}
                var rect=(RectTransform)(item is Slider sl&&sl.handleRect!=null?sl.handleRect:item.transform);string before=State(s);float pressed=Time.realtimeSinceStartup;got=Tap(rect,out hit);yield return null;yield return null;float took=Time.realtimeSinceStartup-pressed;Check(got!=null&&(got==item.gameObject||got.transform.IsChildOf(item.transform)),section+" / "+PathOf(item.transform)+" gets the tap (top: "+hit+")"+(State(s)!=before?" and changes the setting":"")+" in "+took.ToString("F2")+" s");if(took>1)report.AppendLine("INFO: "+item.name+" held the game for "+took.ToString("F1")+" s");}
        }
        var bk=Tap((RectTransform)s.backButton.transform,out hit);yield return null;yield return null;Check(!view.IsSubmenuOpen,"Back closes the settings (top: "+hit+")");
        Tap((RectTransform)view.resumeButton.transform,out hit);yield return Real(.3f);Check(!pause.isPaused&&Time.timeScale>0,"Resume continues the game (top: "+hit+")");
    }
    static string State(SettingsAudioView s)=>s.MusicVolume+"|"+s.SoundEffectsVolume+"|"+QualitySettings.GetQualityLevel()+"|"+Application.targetFrameRate+"|"+(s.controlsView!=null?s.controlsView.CurrentMovement.ToString():"");
}
