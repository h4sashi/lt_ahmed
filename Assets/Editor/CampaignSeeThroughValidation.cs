using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

// Play test: every kind of see-through object is opened, photographed and closed again; the bar stays on screen.
public static partial class CampaignSeeThroughSetup
{
    static readonly StringBuilder results=new StringBuilder();static readonly List<string> gameErrors=new List<string>();static readonly Stack<IEnumerator> steps=new Stack<IEnumerator>();
    static int passed;static bool ended,optionsOn,background;static EnterPlayModeOptions options;static double limit;static string playing,command;
    static void Check(bool ok,string what){results.AppendLine((ok?"PASS: ":"FAIL: ")+what);passed++;Require(ok,what);}
    static void Begin(string scene,string name)
    {
        Open(scene);playing=scene;command=name;results.Clear();gameErrors.Clear();passed=0;ended=false;File.Delete(Evidence+"/"+command+".result");
        CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"seethrough-"+Guid.NewGuid().ToString("N")),"SeeThrough");
        optionsOn=EditorSettings.enterPlayModeOptionsEnabled;options=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        steps.Clear();steps.Push(name.StartsWith("bases-")?BasesScenario():Scenario());limit=EditorApplication.timeSinceStartup+150;EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Pump;Application.logMessageReceived+=Log;EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange s)
    {
        if(s==PlayModeStateChange.EnteredPlayMode){background=Application.runInBackground;Application.runInBackground=true;var g=new GameObject("See-through fixture");Object.DontDestroyOnLoad(g);g.AddComponent<ControlLayoutValidationDriver>().run=Step;}
        else if(s==PlayModeStateChange.EnteredEditMode){EditorApplication.playModeStateChanged-=Changed;EditorApplication.update-=Pump;Application.logMessageReceived-=Log;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=optionsOn;EditorSettings.enterPlayModeOptions=options;Application.runInBackground=background;var back=playing;EditorApplication.delayCall+=()=>Open(back);}
    }
    static void Pump(){if(ended)return;if(EditorApplication.timeSinceStartup>limit)End(new Exception("Timed out"));else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Log(string m,string trace,LogType t){if(Application.isPlaying&&trace.Contains("Assets/")&&!trace.Contains("Assets/Editor/")&&(t==LogType.Error||t==LogType.Exception))gameErrors.Add(m+"\n"+trace);}
    static void Step(){if(ended)return;try{while(steps.Count>0){var s=steps.Peek();if(!s.MoveNext()){steps.Pop();continue;}if(s.Current is IEnumerator c){steps.Push(c);continue;}return;}End(null);}catch(Exception e){End(e);}}
    static void End(Exception e){if(ended)return;ended=true;Time.timeScale=1;if(gameErrors.Count>0)e=new Exception(string.Join("\n",gameErrors.Take(3))+"\n"+e);results.AppendLine(e==null?"PASS: "+passed+" checks":"FAIL: "+e);File.WriteAllText(Evidence+"/runtime-"+Slug(playing)+".txt",results.ToString());File.WriteAllText(Evidence+"/"+command+".result",(e==null?"PASS "+passed+"\n":"FAIL "+e+"\n")+string.Join("\n",results.ToString().Split('\n').Where(l=>l.StartsWith("INFO"))));EditorApplication.isPlaying=false;}
    static IEnumerator Pause(float n){float end=Time.realtimeSinceStartup+n;while(Time.realtimeSinceStartup<end)yield return null;}
    static IEnumerator Scenario()
    {
        yield return Pause(1);var manager=All<GameManager>().Single();var flow=manager.authoredMission;var player=flow.player;var cut=All<MissionOccluders>().Single();var camera=Camera.main;
        Check(manager.CinematicBlocksGameplay&&cut.OpenCount==0,"Nothing is cut open during the opening cutscene");manager.missionCinematic.Skip();yield return Pause(1.2f);
        foreach(var g in All<NPCController>().Where(g=>g.gameObject.activeInHierarchy)){g.SetInvestigationPaused(true);g.enabled=false;var a=g.GetComponent<NavMeshAgent>();if(a.enabled&&a.isOnNavMesh)a.isStopped=true;foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView||b is TriggerSound||b is Weapon)b.enabled=false;}
        // The pause menu has to show the order the player is on, never an optional one.
        foreach(var pause in All<PauseScript>().Where(p=>p.isActiveAndEnabled).Take(1))typeof(PauseScript).GetMethod("RefreshMission",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(pause,null);
        var order=flow.stages.First(s=>s.required&&flow.State(s.objectiveId)==ObjectiveState.Active).presentation.Objectives;Check(All<SixPathStudios.PauseUI.PauseMenuView>().Single().objective.text==order,"Pause menu shows the current order: "+order.Replace("\n"," "));
        // The bar in both control modes.
        foreach(bool click in new[]{false,true}){player.SetClickToMove(click);yield return Pause(1.3f);OnScreen(player,camera,click?"tap-to-move":"joystick");Picture(Slug(playing)+"-bar-"+(click?"tap":"joystick"));}
        player.SetClickToMove(false);yield return Pause(.3f);
        string Solid()=>string.Join("|",All<Collider>().Where(c=>c.GetComponentInParent<Rigidbody>()==null&&c.GetComponentInParent<Animator>()==null&&c.GetComponentInParent<PlayerScript>()==null&&c.GetComponentInParent<NPCController>()==null).Select(c=>c.GetInstanceID()+":"+c.enabled+c.gameObject.activeInHierarchy+c.gameObject.layer+c.transform.position.ToString("F2")));var colliders=Solid();
        if(SeeThrough.Contains(playing)){
            camera.GetComponent<PlayerCameraOrbit>().enabled=false;yield return null;foreach(var d in camera.GetComponents<Behaviour>().Where(b=>b is Cinemachine.CinemachineBrain))d.enabled=false;int shot=0;
            foreach(var line in File.ReadAllLines(Recovery+"/spots-"+Slug(playing)+".txt")){
                var f=line.Split(';');float N(int i)=>float.Parse(f[i],CultureInfo.InvariantCulture);var feet=new Vector3(N(0),N(1),N(2));var from=new Vector3(N(3),N(4),N(5));var e=cut.entries[int.Parse(f[6])];
                cut.enabled=false;Require(player.GetComponent<NavMeshAgent>().Warp(feet),"Warp");camera.transform.SetPositionAndRotation(from,Quaternion.LookRotation(feet+Vector3.up*1.5f-from));camera.fieldOfView=65;yield return Pause(.15f);shot++;Picture(Slug(playing)+"-"+shot+"-off",960,540);
                cut.enabled=true;yield return null;yield return null;Check(e.open,"Opens when it hides the player: "+f[7]);Picture(Slug(playing)+"-"+shot+"-on",960,540);
            }
            Check(Solid()==colliders,"Colliders, guard sight and navigation do not change");
            camera.transform.position=player.transform.position+Vector3.up*60;camera.transform.rotation=Quaternion.Euler(90,0,0);
            var open=cut.entries.Where(e=>e.open).ToArray();camera.transform.position=player.transform.position+Vector3.up*2.7f;yield return Pause(.6f);
            Check(cut.entries.Count(e=>e.open&&!e.volume.Contains(e.space.InverseTransformPoint(player.transform.position+Vector3.up*.8f))&&!e.volume.Contains(e.space.InverseTransformPoint(player.transform.position+Vector3.up*2.6f)))==0,"Everything closes again once the view is clear");
            Check(cut.entries.SelectMany(e=>e.shell).Distinct().Count()==cut.entries.Sum(e=>e.shell.Length),"No object belongs to two openings");Check(cut.entries.Where(e=>!e.open).All(e=>Enumerable.Range(0,e.shell.Length).All(i=>e.shell[i]==null||e.shell[i].shadowCastingMode==e.shadows[i]&&!e.shell[i].forceRenderingOff)),"Closed objects look exactly as they did");
        }
        var times=new List<float>();foreach(bool on in new[]{false,true}){cut.enabled=on;yield return Pause(.4f);times.Clear();for(float end=Time.realtimeSinceStartup+2;Time.realtimeSinceStartup<end;){times.Add(Time.unscaledDeltaTime*1000);yield return null;}times.Sort();results.AppendLine("INFO: Editor frame, see-through "+(on?"on":"off")+": median "+times[times.Count/2].ToString("F1")+" ms ("+cut.entries.Length+" objects)");}
        Check(gameErrors.Count==0,"No game-script errors");
    }
    static void OnScreen(PlayerScript player,Camera camera,string mode)
    {
        var bar=player.GetComponentInChildren<Minimalist.Bar.UI.BarCanvasBhv>();Check(bar!=null&&bar.GetComponent<Canvas>().enabled,"Health bar is shown: "+mode);var c=new Vector3[4];((RectTransform)bar.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>().transform).GetWorldCorners(c);var v=c.Select(p=>camera.WorldToViewportPoint(p)).ToArray();
        results.AppendLine("INFO: Bar in "+mode+": x "+v.Min(p=>p.x).ToString("F2")+".."+v.Max(p=>p.x).ToString("F2")+", y "+v.Min(p=>p.y).ToString("F2")+".."+v.Max(p=>p.y).ToString("F2")+" of the screen");Check(v.All(p=>p.z>0&&p.x>0&&p.x<1&&p.y>0&&p.y<.95f),"Health bar is fully on screen: "+mode);
        if(Bars.Contains(playing)){var head=camera.WorldToViewportPoint(player.CharacterAnimator.GetBoneTransform(HumanBodyBones.Head).position);float up=v.Average(p=>p.y)-head.y,across=v.Average(p=>p.x)-head.x;Check(up>0&&up<.12f&&Mathf.Abs(across)<.04f,"Health bar sits just over the head: "+up.ToString("F2")+" up, "+across.ToString("F2")+" across ("+mode+")");}
    }
    static void Picture(string name,int width=1600,int height=900)
    {
        var main=Camera.main;var canvases=All<Canvas>().Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var saved=canvases.Select(c=>(c.worldCamera,c.planeDistance)).ToArray();var target=main.targetTexture;var old=RenderTexture.active;var rt=new RenderTexture(width,height,24);float aspect=main.aspect;
        try{rt.Create();main.targetTexture=rt;main.aspect=(float)width/height;foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=main;c.planeDistance=main.nearClipPlane+1;}Canvas.ForceUpdateCanvases();RenderPipeline.SubmitRenderRequest(main,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());Object.Destroy(tex);}
        finally{for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=saved[i].Item1;canvases[i].planeDistance=saved[i].Item2;}main.targetTexture=target;main.aspect=aspect;RenderTexture.active=old;Object.Destroy(rt);}
    }
}
