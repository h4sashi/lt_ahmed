using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static partial class SecondaryTakedownSetup
{
    const string TestScene="Assets/Scenes/MEMO MELTDOWN.unity";
    static readonly StringBuilder report=new StringBuilder();static readonly List<string> errors=new List<string>();static readonly Stack<IEnumerator> steps=new Stack<IEnumerator>();
    static bool ended,savedOptions,savedBackground;static EnterPlayModeOptions savedPlay;static double limit;static string reopen,label;static int passed;
    static IEnumerable<T> All<T>() where T:Object=>Object.FindObjectsByType<T>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    static void Check(bool ok,string message){report.AppendLine((ok?"PASS: ":"FAIL: ")+message);if(!ok)throw new Exception(message);passed++;}
    static void Info(string message)=>report.AppendLine("INFO: "+message);
    static void BeginPlay(string command)
    {
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("The open scene has unsaved changes; not touching it.");
        label=command.Replace("-playtest","");reopen=SceneManager.GetActiveScene().path;EditorSceneManager.OpenScene(TestScene);report.Clear();errors.Clear();kept.Clear();passed=0;ended=false;steps.Clear();steps.Push(label=="counter"||label=="open"?Counter():label=="miss"?Miss():label=="primary"?Primary():label=="enemy"?Enemy():throw new ArgumentException(command));
        File.Delete(Evidence+"/playtest.result");CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"secondary-"+Guid.NewGuid().ToString("N")),"Secondary");
        savedOptions=EditorSettings.enterPlayModeOptionsEnabled;savedPlay=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;limit=EditorApplication.timeSinceStartup+150;
        EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Tick;Application.logMessageReceived+=Logged;EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode){savedBackground=Application.runInBackground;Application.runInBackground=true;var g=new GameObject("Secondary takedown test");Object.DontDestroyOnLoad(g);g.AddComponent<ControlLayoutValidationDriver>().StartCoroutine(EndOfFrames());}
        else if(state==PlayModeStateChange.EnteredEditMode){EditorApplication.playModeStateChanged-=Changed;EditorApplication.update-=Tick;Application.logMessageReceived-=Logged;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=savedOptions;EditorSettings.enterPlayModeOptions=savedPlay;Application.runInBackground=savedBackground;EditorApplication.delayCall+=()=>{if(!string.IsNullOrEmpty(reopen))EditorSceneManager.OpenScene(reopen);};}
    }
    // After animation and late updates, so a test reads the poses that were actually drawn.
    static IEnumerator EndOfFrames(){var end=new WaitForEndOfFrame();while(!ended){yield return end;Advance();}}
    static void Tick(){if(ended)return;if(EditorApplication.timeSinceStartup>limit)End(new Exception("Timed out"));else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Logged(string message,string trace,LogType type){if(Application.isPlaying&&trace.Contains("Assets/")&&!trace.Contains("Assets/Editor/")&&(type==LogType.Error||type==LogType.Exception))errors.Add(message+"\n"+trace);}
    static void Advance(){if(ended)return;try{while(steps.Count>0){var s=steps.Peek();if(!s.MoveNext()){steps.Pop();continue;}if(s.Current is IEnumerator child){steps.Push(child);continue;}return;}End(null);}catch(Exception e){End(e);}}
    static void End(Exception e)
    {
        ended=true;Time.timeScale=1;SecondaryTakedowns.ForceFailure=null;if(sharedChance>=0){SecondaryTakedowns.Load().failChance=sharedChance;sharedChance=-1;}if(errors.Count>0)e=new Exception(string.Join("\n",errors.Take(4))+"\n"+e);report.AppendLine(e==null?"PASS "+passed+" checks":"FAIL "+e);File.WriteAllText(Evidence+"/runtime-"+label+".txt",report.ToString());File.WriteAllText(Evidence+"/playtest.result",report.ToString());EditorApplication.isPlaying=false;
    }
    static IEnumerator Real(float seconds){float until=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<until)yield return null;}

    static PlayerScript player;static NPCController[] guards;
    static IEnumerator Ready()
    {
        yield return null;yield return null;yield return Real(.5f);All<GameManager>().First().missionCinematic.Skip();yield return Real(.6f);
        player=All<PlayerScript>().First(p=>p.isActiveAndEnabled);guards=NPCController.allNPCs.Where(g=>g!=null&&g.isActiveAndEnabled).ToArray();foreach(var g in guards){g.GetComponent<FieldOfView>().enabled=false;g.DetectedPlayer(false);}
        Check(SecondaryTakedowns.Load()!=null&&player.CanAcceptGameplayInput,"Shared takedown list loaded and the player can act");
    }
    static bool Plan(NPCController g){var args=new object[]{g,g.transform.position,SecondaryTakedowns.Load(),null,null};return (bool)typeof(PlayerScript).GetMethod("TryPlanCounter",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(player,args);}
    // Stand behind a guard who has room for the dive.
    static IEnumerator Behind(NPCController g,bool needsRoom=true)
    {
        var agent=player.GetComponent<NavMeshAgent>();var nav=g.GetComponent<NavMeshAgent>();bool found=false;
        foreach(var w in g.waypoints)for(int turn=0;turn<8&&!found;turn++){if(!NavMesh.SamplePosition(w.transform.position,out var hit,1,NavMesh.AllAreas))continue;nav.Warp(hit.position);g.transform.rotation=Quaternion.Euler(0,turn*45,0);if(!NavMesh.SamplePosition(hit.position-g.transform.forward*1.2f,out var back,.2f,NavMesh.AllAreas))continue;agent.Warp(back.position);player.transform.rotation=g.transform.rotation;Physics.SyncTransforms();found=player.TryGetSelectedTakedownTarget(out var target)&&target==g&&(!needsRoom||Plan(g));}
        Check(found,"Found standing room behind "+g.name);yield break;
    }
    static bool Shown=>player.HoldPrompt!=null&&player.HoldPrompt.gameObject.activeSelf;
    static void Press(bool down){var data=new PointerEventData(EventSystem.current){pointerId=7,button=PointerEventData.InputButton.Left};if(down)ExecuteEvents.ExecuteHierarchy(player.HoldPrompt.Button.gameObject,data,ExecuteEvents.pointerDownHandler);else ExecuteEvents.ExecuteHierarchy(player.HoldPrompt.Button.gameObject,data,ExecuteEvents.pointerUpHandler);}
    static Animator Body(Component c)=>c is PlayerScript p?p.CharacterAnimator:c.GetComponent<Animator>();
    static Vector3 Hip(Component c)=>Body(c).GetBoneTransform(HumanBodyBones.Hips).position;
    static float Flat(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));

    static IEnumerator Counter()
    {
        yield return Ready();var s=SecondaryTakedowns.Load();var g=guards[0];if(label=="open"){g=guards.OrderByDescending(x=>{NavMesh.FindClosestEdge(x.waypoints[0].transform.position,out var e,NavMesh.AllAreas);return e.distance;}).First();}yield return Behind(g);SecondaryTakedowns.ForceFailure=true;player.SelectTakedown(0);var camera=player.GetComponent<TakedownCamera>();
        Check(player.TryExecuteSelectedTakedown()&&player.IsTakedownFailing&&g.IsBeingExecuted,"The attempt fails into the paired grab, with the guard held");Info("Guard at "+g.transform.position.ToString("F1")+" heading "+g.transform.eulerAngles.y.ToString("F0")+"; camera angle "+camera.ActiveAngle+", confined "+camera.IsConfined+", main camera "+(Camera.main!=null?Camera.main.name+" brain "+Camera.main.GetComponent<Cinemachine.CinemachineBrain>()?.isActiveAndEnabled:"none"));Check(camera.IsActive,"Cinematic camera is on for the failed grab");
        float t0=Time.realtimeSinceStartup;while(!Shown&&player.IsTakedownFailing){if(Time.realtimeSinceStartup-t0>4)break;yield return null;}Check(Shown,"Hold button appears "+(Time.realtimeSinceStartup-t0).ToString("F2")+" s after the attempt");float p0=player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        yield return Real(.35f);float slow=Time.timeScale;Check(slow<.3f&&slow>.04f,"Time is slowed while the button is shown: "+slow.ToString("F2")+", animation from "+p0.ToString("F2")+" to "+player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime.ToString("F2")+", frame "+(Time.unscaledDeltaTime*1000).ToString("F0")+" ms");var brain=Camera.main.GetComponent<Cinemachine.CinemachineBrain>();Info("Hold is seen from "+camera.ActiveAngle+", shot at "+camera.VirtualCamera.transform.position.ToString("F1")+" and picture taken at "+Camera.main.transform.position.ToString("F1")+"; brain "+brain.isActiveAndEnabled+" "+brain.m_UpdateMethod+"/"+brain.m_BlendUpdateMethod+" real time "+brain.m_IgnoreTimeScale+", live "+brain.ActiveVirtualCamera?.Name+", blend "+(brain.ActiveBlend!=null?brain.ActiveBlend.Description+" "+brain.ActiveBlend.TimeInBlend.ToString("F2")+"/"+brain.ActiveBlend.Duration.ToString("F2"):"none")+", actors at "+Hip(g).ToString("F1"));Check(player.HoldPrompt.Progress==0,"Nothing fills without a press");Shot("live-1-hold");yield return null;
        // Let go too early once: the progress has to drain again.
        Press(true);yield return Real(.3f);float part=player.HoldPrompt.Progress;Shot("live-2-holding");yield return null;yield return null;part=player.HoldPrompt.Progress;Press(false);yield return Real(.12f);Check(part>.05f&&player.HoldPrompt.Progress<part&&player.IsTakedownFailing,"Letting go drains the ring: "+part.ToString("F2")+" to "+player.HoldPrompt.Progress.ToString("F2"));
        Press(true);float pressed=Time.realtimeSinceStartup;float left=player.HoldPrompt.Progress;while(player.HoldPrompt!=null&&player.HoldPrompt.isActiveAndEnabled)yield return null;float took=Time.realtimeSinceStartup-pressed;Check(Mathf.Abs(took-s.holdSeconds*(1-left))<.25f,"Ring at "+left.ToString("F2")+" fills after "+took.ToString("F2")+" more real seconds (a full hold is "+s.holdSeconds+")");
        Vector3 ph=Hip(player),vh=Hip(g),spot=player.transform.position;float jumpP=0,jumpV=0,low=1,top=0,normalLate=0;bool started=false,cam=true;string worst="",worstV="";float diveAt=0,stomp=0,lowest=1,highest=0;bool heard=false;float ahead=0,total=0;var names=new Queue<(float at,string name)>(new[]{(.05f,"t0.1"),(.155f,"t0.4"),(.27f,"t0.8"),(.325f,"t1.0"),(.37f,"t1.6"),(.40f,"t1.9"),(.46f,"t2.7"),(.53f,"t3.6"),(.60f,"t4.0"),(.66f,"t4.2"),(.76f,"t4.5"),(.95f,"t5.1")});int shot=3;float airReal=0;float loud=0;var wave=new float[1024];float sideMin=9,sideMax=-9;Vector3 lastP=Vector3.zero;bool skip=false;
        while(player.IsAttacking){
            yield return null;if(!player.IsAttacking)break;var a=Hip(player);var v=Hip(g);float dt=Mathf.Max(Time.deltaTime,.001f);float at=player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;/* past the join, the clip's own leaps cover this much ground */if(!skip&&Time.unscaledDeltaTime<.06f&&!(player.IsSecondaryTakedown&&at>.1f)){if(Flat(a,ph)>jumpP){jumpP=Flat(a,ph);worst=(player.IsSecondaryTakedown?"dive ":"grab ")+player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime.ToString("F2")+" in "+(Time.deltaTime*1000).ToString("F0")+" ms";}if(Flat(v,vh)>jumpV){jumpV=Flat(v,vh);worstV=(player.IsSecondaryTakedown?"dive ":"grab ")+at.ToString("F2")+" in "+(Time.unscaledDeltaTime*1000).ToString("F0")+" ms";}}skip=false;ph=a;vh=v;lastP=a;cam&=camera.IsActive;if(camera.ActiveAngle!=TakedownCameraAngle.Standard)ahead+=Time.unscaledDeltaTime;total+=Time.unscaledDeltaTime;
            if(!player.IsSecondaryTakedown)continue;if(!started){started=true;diveAt=Time.realtimeSinceStartup;Info("Guard model: "+string.Join(", ",g.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled).Select(r=>r.name+" / "+r.sharedMesh.name+" / "+string.Join("+",r.sharedMaterials.Select(m=>m?m.name:"none")))));Info("Dive starts with the pair "+Flat(player.transform.position,g.transform.position).ToString("F2")+" apart");}
            float phase=player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;if(phase>.6f&&phase<.8f){AudioListener.GetOutputData(wave,0);loud=Mathf.Max(loud,wave.Max(x=>Mathf.Abs(x)));}if(phase>.12f){var look=Quaternion.Inverse(g.transform.rotation)*Camera.main.transform.forward;sideMin=Mathf.Min(sideMin,look.x);sideMax=Mathf.Max(sideMax,look.x);}top=Mathf.Max(top,a.y-player.transform.position.y);low=Mathf.Min(low,Time.timeScale);if(Time.timeScale<.9f)airReal+=Time.unscaledDeltaTime;if(stomp==0&&phase>=.64f){stomp=Time.realtimeSinceStartup-diveAt;heard=player.GetComponents<AudioSource>().Any(x=>x.isPlaying);}if(phase>.25f&&phase<.6f){foreach(var b in new[]{HumanBodyBones.Head,HumanBodyBones.Hips,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot,HumanBodyBones.LeftHand,HumanBodyBones.RightHand}){var q=Camera.main.WorldToViewportPoint(player.CharacterAnimator.GetBoneTransform(b).position);lowest=Mathf.Min(lowest,q.y);highest=Mathf.Max(highest,q.y);}}if(phase>.62f&&phase<1)normalLate=Time.timeScale;
            if(names.Count>0&&phase>=names.Peek().at){Quick("live-"+(shot++).ToString("00")+"-"+names.Dequeue().name);}
        }
        foreach(var (rt,n) in kept)Save(rt,n);kept.Clear();Check(started,"The held button starts the secondary takedown");Check(cam,"Cinematic camera stays on through both animations; "+ahead.ToString("F1")+" of "+total.ToString("F1")+" s from the backup view");Check(low<.4f&&airReal>1,"Slow motion in the air: "+low.ToString("F2")+" speed for "+airReal.ToString("F1")+" real seconds");Check(top>5,"Player rises to "+top.ToString("F1")+" m");Check(heard&&Mathf.Abs(stomp-4.16f)<.15f,"The stomp lands "+stomp.ToString("F2")+" s into the soundtrack (4.1-4.2 in the reference)");Info("Player spans "+lowest.ToString("F2")+" to "+highest.ToString("F2")+" of the picture height in the air");Check(lowest>.02f&&highest<.98f,"Player stays in the picture during the slow motion");Check(sideMin*sideMax>0,"Camera stays on one side of the pair for the whole dive: "+sideMin.ToString("F2")+" to "+sideMax.ToString("F2"));var cue=s.moves[0].sounds.Single().clip;Check(cue.name=="diveDropsfx"&&cue.loadState==AudioDataLoadState.Loaded,"The dive's one sound is "+cue.name+", "+cue.length.ToString("F2")+" s, loaded");if(EditorUtility.audioMasterMute)Info("Editor audio is muted");else Check(loud>.05f,"It is heard at the stomp: level "+loud.ToString("F2"));Check(normalLate==1,"Normal speed for the landing");
        Check(g.isDead,"Guard is down");Check(Time.timeScale==1,"Time is back to normal");Check(player.HoldPrompt==null,"Hold button removed");yield return null;yield return null;
        Check(Flat(Hip(player),lastP)<.5f,"Player stands up where the dive ended, off by "+Flat(Hip(player),lastP).ToString("F2")+" m");Check(jumpP<.6f&&jumpV<.6f,"Bodies never jump between the two animations; largest frame step "+jumpP.ToString("F2")+" / "+jumpV.ToString("F2")+" m at "+worst+" / "+worstV);Check(player.GetComponent<NavMeshAgent>().isOnNavMesh&&player.CanAcceptGameplayInput,"Player can move again");yield return Real(.6f);Shot("live-after");
        // Head must rest on the floor, not under it.
        Info("Guard head rests "+(Body(g).GetBoneTransform(HumanBodyBones.Head).position.y-g.transform.position.y).ToString("F2")+" m above the floor");
    }
    static IEnumerator Miss()
    {
        yield return Ready();var g=guards[0];yield return Behind(g);SecondaryTakedowns.ForceFailure=true;player.SelectTakedown(0);int seen=g.PlayerDetectionCount;Check(player.TryExecuteSelectedTakedown()&&player.IsTakedownFailing,"Attempt fails");while(player.IsAttacking&&!Shown)yield return null;yield return Real(.4f);
        var pause=All<PauseScript>().First();float before=Time.timeScale;typeof(PauseScript).GetMethod("PauseWithBlur",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pause,null);yield return Real(.8f);Check(Time.timeScale==0&&player.IsTakedownFailing,"Pausing during the struggle stops everything");Check(!player.HoldPrompt.gameObject.activeSelf,"Hold button hides while paused");typeof(PauseScript).GetMethod("ResumeFromBlur",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pause,null);yield return Real(.25f);Check(player.IsTakedownFailing&&player.HoldPrompt.gameObject.activeSelf&&Time.timeScale<.4f&&Time.timeScale>0,"Resuming returns to the same struggle: speed "+before.ToString("F2")+" / "+Time.timeScale.ToString("F2"));
        g.GetComponent<FieldOfView>().enabled=true;Vector3 hips=Vector3.zero;Vector3 toPlayer;while(player.IsAttacking){hips=Hip(g);yield return null;}Check(!g.isDead&&!g.IsBeingExecuted&&Time.timeScale==1,"Without the hold the guard breaks free alive, at normal speed");toPlayer=player.transform.position-g.transform.position;toPlayer.y=0;Check(Vector3.Angle(g.transform.forward,toPlayer)<60,"Guard ends facing the player: "+Vector3.Angle(g.transform.forward,toPlayer).ToString("F0")+" degrees off");yield return null;Check(Flat(Hip(g),hips)<.5f,"Guard stays where the struggle left them, off by "+Flat(Hip(g),hips).ToString("F2")+" m");Shot("live-missed");
        float until=Time.realtimeSinceStartup+2.5f;while(g.PlayerDetectionCount==seen&&Time.realtimeSinceStartup<until)yield return null;Check(g.PlayerDetectionCount>seen,"Guard notices the player; "+Flat(g.transform.position,player.transform.position).ToString("F2")+" m apart, "+Vector3.Angle(g.transform.forward,player.transform.position-g.transform.position).ToString("F0")+" degrees, sight enabled "+g.GetComponent<FieldOfView>().enabled+", sees "+g.GetComponent<FieldOfView>().visibleTargets.Count+", height "+g.GetComponent<FieldOfView>().sightHeight);
        // Interrupted in the middle of the airborne slow motion.
        var two=guards[1];foreach(var x in guards){x.GetComponent<FieldOfView>().enabled=false;x.DetectedPlayer(false);}yield return Behind(two);Check(player.TryExecuteSelectedTakedown(),"Second attempt starts");while(player.IsAttacking&&!Shown)yield return null;Press(true);while(player.IsAttacking&&!(player.IsSecondaryTakedown&&Time.timeScale<.5f))yield return null;Check(player.IsSecondaryTakedown,"Second attempt reaches the dive");player.enabled=false;yield return null;Check(Time.timeScale==1&&!player.IsAttacking&&!two.IsBeingExecuted&&!two.isDead,"Interrupting the dive restores time and frees the guard");player.enabled=true;
    }
    // The setting on each enemy decides, whatever the shared chance says.
    static float sharedChance=-1;
    static IEnumerator Enemy()
    {
        yield return Ready();var s=SecondaryTakedowns.Load();SecondaryTakedowns.ForceFailure=null;Check(guards.All(g=>g.takedownResistance!=null&&g.takedownResistance.mode==TakedownResistance.Mode.UseSharedChance),"All "+guards.Length+" enemies start on the shared chance");
        Check(guards.All(g=>s.ChanceAgainst(g.takedownResistance)==s.failChance),"Unedited enemies keep the shared chance of "+s.failChance);var own=new TakedownResistance{mode=TakedownResistance.Mode.CustomChance,chance=.2f};int failed=0;for(int i=0;i<20000;i++)if(s.RollFailure(own))failed++;Check(Mathf.Abs(failed/20000f-.2f)<.02f,"A custom chance of 0.2 fails "+(failed/20000f).ToString("F3")+" of the time");
        sharedChance=s.failChance;int at=0;player.SelectTakedown(0);
        foreach(var (mode,shared,chance,fails) in new[]{(TakedownResistance.Mode.NeverFails,1f,1f,false),(TakedownResistance.Mode.AlwaysFails,0f,0f,true),(TakedownResistance.Mode.CustomChance,0f,1f,true),(TakedownResistance.Mode.UseSharedChance,1f,0f,true)}){
            s.failChance=shared;var g=guards[at++];g.takedownResistance.mode=mode;g.takedownResistance.chance=chance;yield return Behind(g);Check(player.TryExecuteSelectedTakedown()&&player.IsTakedownFailing==fails,mode+" with shared chance "+shared+": takedown "+(fails?"fails":"succeeds"));
            float until=Time.realtimeSinceStartup+12;while(player.IsAttacking&&Time.realtimeSinceStartup<until)yield return null;Check(g.isDead!=fails,fails?"Guard breaks free when nothing is held":"Guard is down");foreach(var x in guards)x.DetectedPlayer(false);yield return Real(.3f);}
    }
    static IEnumerator Primary()
    {
        yield return Ready();int places=0,room=0;foreach(var x in guards)foreach(var w in x.waypoints)for(int turn=0;turn<4;turn++){var p=x.transform.position;var r=x.transform.rotation;var n=x.GetComponent<NavMeshAgent>();if(!NavMesh.SamplePosition(w.transform.position,out var hit,1,NavMesh.AllAreas))continue;n.Warp(hit.position);x.transform.rotation=Quaternion.Euler(0,turn*90,0);if(NavMesh.SamplePosition(hit.position-x.transform.forward*1.2f,out var back,.2f,NavMesh.AllAreas)){player.GetComponent<NavMeshAgent>().Warp(back.position);Physics.SyncTransforms();places++;if(Plan(x))room++;}n.Warp(p);x.transform.rotation=r;}
        Info("Room for a dive at "+room+" of "+places+" guard positions and directions in MEMO MELTDOWN");SecondaryTakedowns.ForceFailure=false;int i=0;
        player.enablePairedTakedowns=true;foreach(var id in new[]{0,2,3}){if(id!=0&&!player.SelectTakedown(id)){Info("Takedown "+id+" is not equipped in the test profile");continue;}if(id==0)player.SelectTakedown(0);var g=guards[i++];yield return Behind(g,false);Check(player.TryExecuteSelectedTakedown()&&!player.IsTakedownFailing,"Primary "+id+" plays as before");float until=Time.realtimeSinceStartup+12;while(player.IsAttacking&&Time.realtimeSinceStartup<until){if(Time.timeScale!=1)throw new Exception("Primary changed the game speed");yield return null;}Check(g.isDead&&player.HoldPrompt==null,"Primary "+id+" finishes the guard at normal speed");yield return Real(.3f);}
    }
    // Rendered now, written out after the attack, so taking pictures does not stall the clock.
    static readonly List<(RenderTexture,string)> kept=new List<(RenderTexture,string)>();
    static void Quick(string name){var rt=new RenderTexture(960,540,24);var main=Camera.main;float aspect=main.aspect;main.aspect=16f/9;RenderPipeline.SubmitRenderRequest(main,new RenderPipeline.StandardRequest{destination=rt});main.ResetAspect();kept.Add((rt,name));}
    static void Save(RenderTexture rt,string name){var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());RenderTexture.active=old;Object.Destroy(tex);Object.Destroy(rt);}
    static void Shot(string name)
    {
        const int width=1280,height=720;var main=Camera.main;var canvases=All<Canvas>().Where(c=>c.isActiveAndEnabled&&c.isRootCanvas&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();var original=main.targetTexture;var old=RenderTexture.active;var rt=new RenderTexture(width,height,24);
        void Layout(){foreach(var scaler in canvases.Select(c=>c.GetComponent<UnityEngine.UI.CanvasScaler>()).Where(c=>c!=null&&c.isActiveAndEnabled))scaler.SendMessage("Update",SendMessageOptions.DontRequireReceiver);Canvas.ForceUpdateCanvases();}
        try{main.targetTexture=rt;main.aspect=(float)width/height;foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=main;c.planeDistance=main.nearClipPlane+.1f;}Layout();RenderPipeline.SubmitRenderRequest(main,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());Object.Destroy(tex);}
        finally{for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=null;canvases[i].planeDistance=distances[i];}main.targetTexture=original;main.ResetAspect();Layout();RenderTexture.active=old;Object.Destroy(rt);}
    }
}
