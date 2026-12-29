using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Opens every level that has enemies and lets one of them notice the player: the alert bar has to appear, fill and go.
// Request: "1/3", "2/3" or "3/3" in Library/GuardAlertBar.request. Nothing is saved.
[InitializeOnLoad]
public static class GuardAlertBarTour
{
    const string Request="Library/GuardAlertBar.request",Evidence="Docs/CampaignRedesign/Evidence/alert-bar",Scenes="Assets/Scenes/";
    static IEnumerator run;static StringBuilder log;static string part;static double limit,wait;static bool optionsOn,background;static EnterPlayModeOptions options;static string home;
    static GuardAlertBarTour(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(!File.Exists(Request)||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode)return;
        if(SceneManager.GetActiveScene().isDirty)return;part=File.ReadAllText(Request).Trim();File.Delete(Request);Directory.CreateDirectory(Evidence);bool named=part.StartsWith("only ");var p=named?new[]{1,1}:part.Split('/').Select(int.Parse).ToArray();
        var guid=AssetDatabase.AssetPathToGUID("Assets/Prefabs/Terrorist.prefab");var all=Directory.GetFiles(Scenes,"*.unity").Where(f=>File.ReadAllText(f).Contains(guid)).OrderBy(f=>f,StringComparer.Ordinal).ToArray();var mine=all.Where((f,i)=>named?part.Substring(5).Split('|').Contains(Path.GetFileNameWithoutExtension(f)):i%p[1]==p[0]-1).ToArray();if(named)part="named";
        home=SceneManager.GetActiveScene().path;log=new StringBuilder();wait=0;run=Tour(mine);CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"alertbar-"+Guid.NewGuid().ToString("N")),"AlertBar");
        optionsOn=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;EditorSceneManager.OpenScene(mine[0]);limit=EditorApplication.timeSinceStartup+300;EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Pump;EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange s)
    {
        if(s==PlayModeStateChange.EnteredPlayMode){background=Application.runInBackground;Application.runInBackground=true;var g=new GameObject("Alert bar tour");Object.DontDestroyOnLoad(g);g.AddComponent<ControlLayoutValidationDriver>().run=Step;}
        else if(s==PlayModeStateChange.EnteredEditMode){EditorApplication.playModeStateChanged-=Changed;EditorApplication.update-=Pump;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=optionsOn;EditorSettings.enterPlayModeOptions=options;Application.runInBackground=background;if(!string.IsNullOrEmpty(home))EditorApplication.delayCall+=()=>EditorSceneManager.OpenScene(home);}
    }
    static void Pump(){if(EditorApplication.timeSinceStartup>limit)End("TIMED OUT");else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Step(){if(run==null||Time.realtimeSinceStartup<wait)return;try{if(!run.MoveNext())End(null);else if(run.Current is float f)wait=Time.realtimeSinceStartup+f;}catch(Exception e){End(e.ToString());}}
    static void End(string bad){if(run==null)return;run=null;Time.timeScale=1;if(bad!=null)log.AppendLine("FAIL: "+bad);File.WriteAllText(Evidence+"/tour-"+part.Replace('/','-')+".txt",log.ToString());EditorApplication.isPlaying=false;}
    static T[] All<T>() where T:Component=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>()).Where(c=>c.gameObject.activeInHierarchy).ToArray();
    static bool Ready(NPCController g){var a=g.GetComponent<UnityEngine.AI.NavMeshAgent>();return a!=null&&a.enabled&&a.isOnNavMesh;}
    static IEnumerator Tour(string[] scenes)
    {
        foreach(var path in scenes)
        {
            string name=Path.GetFileNameWithoutExtension(path);EditorSceneManager.LoadSceneInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return 1f;
            foreach(var m in All<GameManager>())if(m.missionCinematic!=null)m.missionCinematic.Skip();double opened=Time.realtimeSinceStartup+20;while(Time.realtimeSinceStartup<opened&&All<GameManager>().Any(m=>m.missionCinematic!=null&&m.missionCinematic.IsBlockingGameplay)){foreach(var m in All<GameManager>())if(m.missionCinematic!=null)m.missionCinematic.Skip();yield return null;}yield return .5f;Time.timeScale=1;
            var player=All<PlayerScript>().FirstOrDefault();if(player==null){log.AppendLine("FAIL: "+name+": no active player");continue;}
            if(All<NPCController>().Length==0){log.AppendLine("NONE: "+name+": every enemy is switched off in this level");continue;}
            // Here being seen ends the mission: the bar shows the moment he needs to recognise the player. Tested with his real sight.
            var eye=All<NPCController>().Where(g=>Ready(g)&&!g.isDead).Select(g=>(g,f:g.GetComponentInChildren<FieldOfView>())).Where(x=>x.f!=null&&x.f.isActiveAndEnabled&&x.f.recognitionDelay>0).OrderBy(x=>(x.g.transform.position-player.transform.position).sqrMagnitude).ToArray();
            if(eye.Length>0)
            {
                var (g,f)=eye.FirstOrDefault(x=>!Physics.Raycast(x.g.transform.position+Vector3.up*1.2f,x.g.transform.forward,6,~0,QueryTriggerInteraction.Ignore));if(g==null)(g,f)=eye[0];var foot=player.GetComponent<UnityEngine.AI.NavMeshAgent>();var body=g.GetComponent<UnityEngine.AI.NavMeshAgent>();var cam=Camera.main;float most=0,back=0;bool up=true,seen=false,shot=false,over=false;
                for(double stop=Time.realtimeSinceStartup+10;Time.realtimeSinceStartup<stop&&!All<GameManager>().Any(m=>m.MissionEnded);)
                {
                    if(body.enabled&&body.isOnNavMesh)body.isStopped=true;if(!seen)foot.Warp(g.transform.position+g.transform.forward*4.5f);yield return null;var b=g.GetComponent<GuardAlertBar>();if(b==null||!b.Showing)continue;
                    seen=true;over|=b.Amount>=1;up&=b.Amount>=back-.001f;back=b.Amount;most=Mathf.Max(most,back);if(!shot&&back>.5f){shot=true;var focus=g.transform.position+Vector3.up*2;cam.transform.position=focus+new Vector3(-7,11,-7);cam.transform.rotation=Quaternion.LookRotation(focus-cam.transform.position);b.SendMessage("LateUpdate");Picture(name,cam);}
                }
                bool ended=All<GameManager>().Any(m=>m.MissionEnded);log.AppendLine((seen&&up&&shot&&most>.75f&&ended?"PASS: ":"FAIL: ")+name+": being seen ends the mission; warning bar shown "+seen+", rises "+up+", filled to "+most.ToString("F2")+", full at the end "+over+", mission ended "+ended+", guard "+g.name);continue;
            }
            NPCController guard=null;bool shown=false,rises=true,framed=false,text=true;float last=0,took=0,wide=0;var camera=Camera.main;
            foreach(var g in All<NPCController>().Where(g=>g.isActiveAndEnabled&&!g.isDead).OrderBy(g=>Ready(g)?0:1).ThenBy(g=>(g.transform.position-player.transform.position).sqrMagnitude).Take(4))
            {
                foreach(var b in g.GetComponentsInChildren<FieldOfView>())b.enabled=false;g.DetectedPlayer(true);double until=Time.realtimeSinceStartup+1.5;while(Time.realtimeSinceStartup<until&&g.enemyState!=EnemyState.Alert)yield return null;if(g.enemyState==EnemyState.Alert){guard=g;break;}
            }
            if(guard==null){log.AppendLine("FAIL: "+name+": no guard could be alerted, "+All<NPCController>().Length+" present, "+All<NPCController>().Count(Ready)+" on walkable ground, time scale "+Time.timeScale+", nearest is "+All<NPCController>().Select(g=>g.enemyState.ToString()).FirstOrDefault());continue;}
            foreach(var b in camera.GetComponents<Behaviour>().Where(b=>b is Cinemachine.CinemachineBrain||b is PlayerCameraOrbit||b.GetType().Name.Contains("Follow")))b.enabled=false;
            float began=Time.time;bool pictured=false;float step=0;var bar=guard.GetComponent<GuardAlertBar>();
            while(guard.enemyState==EnemyState.Alert&&Time.time-began<6)
            {
                var focus=guard.transform.position+Vector3.up*2;camera.transform.position=focus+new Vector3(-7,11,-7);camera.transform.rotation=Quaternion.LookRotation(focus-camera.transform.position);yield return null;
                if(guard.enemyState!=EnemyState.Alert)break;shown|=bar!=null&&bar.Showing;if(bar==null)break;rises&=bar.Amount>=last-.001f;step=Time.deltaTime/Mathf.Max(.1f,bar.Amount>0?(Time.time-began)/bar.Amount:1);last=bar.Amount;text&=guard.alertDurationText==null||string.IsNullOrEmpty(guard.alertDurationText.text);
                if(!pictured&&bar.Amount>.6f){pictured=true;camera.transform.position=focus+new Vector3(-7,11,-7);camera.transform.rotation=Quaternion.LookRotation(focus-camera.transform.position);bar.SendMessage("LateUpdate");var q=new Vector3[4];bar.Plate.GetWorldCorners(q);var v=q.Select(z=>camera.WorldToViewportPoint(z)).ToArray();wide=v.Max(z=>z.x)-v.Min(z=>z.x);framed=v.All(z=>z.z>0&&z.x>0&&z.x<1&&z.y>0&&z.y<1)&&wide>.07f&&(camera.cullingMask&1<<bar.Plate.gameObject.layer)!=0;Picture(name,camera);}
            }
            took=Time.time-began;bool filled=last+1.5f*step>=1f;yield return .6f;bool gone=bar!=null&&!bar.Showing;bool ok=shown&&rises&&filled&&framed&&text&&gone;
            log.AppendLine((ok?"PASS: ":"FAIL: ")+name+": "+took.ToString("F1")+" s, filled to "+last.ToString("F2")+", width "+wide.ToString("F2")+(ok?"":" shown "+shown+" rises "+rises+" framed "+framed+" digits gone "+text+" bar gone "+gone+" state "+guard.enemyState+" guard "+guard.name+" on "+guard.isActiveAndEnabled+" progress "+guard.AlertProgress.ToString("F2")+" main camera "+(Camera.main!=null)+" cinematic "+All<GameManager>().Any(m=>m.missionCinematic!=null&&m.missionCinematic.IsBlockingGameplay)+" pause "+string.Join(",",All<PauseScript>().Select(q=>q.enabled))+" time scale "+Time.timeScale+" bar on "+(bar!=null&&bar.enabled)));
        }
    }
    static void Picture(string name,Camera main)
    {
        var rt=new RenderTexture(800,450,24);var old=RenderTexture.active;var target=main.targetTexture;float aspect=main.aspect;
        try{rt.Create();main.targetTexture=rt;main.aspect=16/9f;RenderPipeline.SubmitRenderRequest(main,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;var t=new Texture2D(800,450,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,800,450),0,0);t.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",t.EncodeToPNG());Object.Destroy(t);}finally{main.targetTexture=target;main.aspect=aspect;RenderTexture.active=old;Object.Destroy(rt);}
    }
}
