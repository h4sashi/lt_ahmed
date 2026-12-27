using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using LtAhmed.Missions;
using LtAhmed.Progression;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

public static partial class WhirlwindReconstruction
{
    static readonly StringBuilder validation=new StringBuilder();static int checks;
    static void Check(bool pass,string message){validation.AppendLine((pass?"PASS: ":"FAIL: ")+message);checks++;File.WriteAllText(Evidence+"/validation-progress.txt",validation.ToString());Require(pass,message);}
    static float Flat(Vector3 a,Vector3 b)=>Vector2.Distance(new Vector2(a.x,a.z),new Vector2(b.x,b.z));
    static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();static bool finished,oldOptionsEnabled,oldBackground;static EnterPlayModeOptions oldOptions;static double deadline;static readonly List<string> runtimeErrors=new List<string>();static readonly List<float> frameTimes=new List<float>();static float cooldown;
    static void PlayChanged(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode){oldBackground=Application.runInBackground;Application.runInBackground=true;var g=new GameObject("Silent Whirlwind validation fixture");Object.DontDestroyOnLoad(g);g.AddComponent<ControlLayoutValidationDriver>().run=Step;}
        else if(state==PlayModeStateChange.EnteredEditMode){EditorApplication.playModeStateChanged-=PlayChanged;EditorApplication.update-=PlayTick;Application.logMessageReceived-=RuntimeLog;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=oldOptionsEnabled;EditorSettings.enterPlayModeOptions=oldOptions;Application.runInBackground=oldBackground;EditorApplication.delayCall+=Open;}
    }
    static void PlayTick(){if(finished)return;if(EditorApplication.timeSinceStartup>deadline)Finish(new Exception("Silent Whirlwind validation timed out"));else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Step(){if(finished)return;if(Time.timeScale==1&&Time.realtimeSinceStartup>cooldown)frameTimes.Add(Time.unscaledDeltaTime*1000);try{while(stack.Count>0){var s=stack.Peek();if(!s.MoveNext()){stack.Pop();continue;}if(s.Current is IEnumerator child){stack.Push(child);continue;}return;}Finish((Exception)null);}catch(Exception e){Finish(e);}}
    static void RuntimeLog(string message,string trace,LogType type){if(Application.isPlaying&&trace.Contains("Assets/")&&!trace.Contains("Assets/Editor/")&&(type==LogType.Error||type==LogType.Exception))runtimeErrors.Add(message+"\n"+trace);}
    static void Finish(Exception e)
    {
        if(finished)return;finished=true;Time.timeScale=1;if(runtimeErrors.Count>0)e=new Exception(string.Join("\n",runtimeErrors.Take(4))+"\n"+e);var times=frameTimes.OrderBy(t=>t).ToArray();if(times.Length>0)validation.AppendLine("INFO: Editor frame time median "+times[times.Length/2].ToString("F1")+" ms, 95th percentile "+times[(int)(times.Length*.95f)].ToString("F1")+" ms; not a device measurement");
        validation.AppendLine(e==null?"PASS: "+checks+" Play Mode checks; temporary save profile.":"FAIL: "+e);File.WriteAllText(Evidence+"/runtime-"+scenarioName+".txt",validation.ToString());File.WriteAllText(Evidence+"/playtest.result",(e==null?"PASS "+checks+"\n"+string.Join("\n",validation.ToString().Split('\n').Where(l=>l.StartsWith("INFO"))):"FAIL "+e));EditorApplication.isPlaying=false;
    }
    static IEnumerator Wait(float n){float until=Time.time+n;while(Time.time<until)yield return null;}
    static IEnumerator Reload(){EditorSceneManager.LoadSceneInPlayMode(ScenePath,new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return Wait(.5f);}
    static void SuspendGuards(){foreach(var g in All<NPCController>().Where(g=>g.gameObject.activeInHierarchy)){g.SetInvestigationPaused(true);g.enabled=false;var a=g.GetComponent<NavMeshAgent>();if(a.enabled&&a.isOnNavMesh)a.isStopped=true;foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView||b is TriggerSound||b is Weapon)b.enabled=false;}}
    static IEnumerator Warp(PlayerScript p,Vector3 point){Require(p.GetComponent<NavMeshAgent>().Warp(Floor(point)),"Warp to "+point);Physics.SyncTransforms();yield return Wait(.3f);}
    static IEnumerator WalkUntil(PlayerScript p,Vector3 point,Func<bool> done,string what){var a=p.GetComponent<NavMeshAgent>();p.SetClickToMove(true);a.isStopped=false;Require(a.SetDestination(Floor(point)),"Walk destination accepted");float end=Time.time+90;while(Time.time<end&&!done())yield return null;Check(done(),what);}
    static bool Card(MissionFlowController f,string words){var i=f.GetComponent<EnvironmentalIntel>();return i.canvas.isActiveAndEnabled&&i.label.text.Contains(words);}
    static void RuntimeCapture(string name,int width=1600,int height=900)
    {
        var main=Camera.main;var canvases=All<Canvas>().Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();var original=main.targetTexture;float aspect=main.aspect;var old=RenderTexture.active;var rt=new RenderTexture(width,height,24);
        void Layout(){foreach(var scaler in All<UnityEngine.UI.CanvasScaler>().Where(c=>c.isActiveAndEnabled))scaler.SendMessage("Update",SendMessageOptions.DontRequireReceiver);Canvas.ForceUpdateCanvases();}
        try{rt.Create();main.targetTexture=rt;main.aspect=(float)width/height;for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=main;canvases[i].planeDistance=main.nearClipPlane+1;}Layout();RenderPipeline.SubmitRenderRequest(main,new RenderPipeline.StandardRequest{destination=rt});RenderTexture.active=rt;var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());Object.Destroy(tex);}
        finally{for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}main.targetTexture=original;main.aspect=aspect;Layout();RenderTexture.active=old;Object.Destroy(rt);cooldown=Time.realtimeSinceStartup+2;}
    }
    static string scenarioName="";
    static IEnumerator Fresh(){yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.4f);SuspendGuards();}
    static partial void RunMission(string command){if(command=="play")Begin("story",Story());else if(command=="retry")Begin("retry",Retry());else if(command=="cuts")Begin("cuts",Cuts());else if(command=="seen")Begin("seen",SeenTest());else if(command=="patrol")Begin("patrol",PatrolTest());else if(command=="carry")Begin("carry",CarryTest());else throw new ArgumentException(command);}
    static void Begin(string name,IEnumerator scenario)
    {
        Open();scenarioName=name;font=All<TMPro.TMP_Text>().First(t=>t.font!=null).font;validation.Clear();checks=0;runtimeErrors.Clear();frameTimes.Clear();finished=false;File.Delete(Evidence+"/playtest.result");CampaignProgressionManager.UseValidationProfile(Path.Combine(Path.GetTempPath(),"whirlwind-"+Guid.NewGuid().ToString("N")),"Silent Whirlwind");oldOptionsEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;stack.Clear();stack.Push(scenario);deadline=EditorApplication.timeSinceStartup+240;EditorApplication.playModeStateChanged+=PlayChanged;EditorApplication.update+=PlayTick;Application.logMessageReceived+=RuntimeLog;EditorApplication.isPlaying=true;
    }
    static (GameManager m,MissionFlowController f,WhirlwindWatch w,PlayerScript p,MissionCheckpoint c) Now(){var f=All<MissionFlowController>().Single();return (f.manager,f,f.GetComponent<WhirlwindWatch>(),f.player,f.GetComponent<MissionCheckpoint>());}
    static IEnumerator WatchOne(int number,bool pictures)
    {
        var (m,f,w,p,c)=Now();yield return Warp(p,HideAt[number]);var e=w.events[number/2];w.Press();yield return Wait(.3f);if(pictures&&number==0)RuntimeCapture("play-raise");yield return Wait(.6f);Check(w.Watching&&w.Current==e,"Watching from hide "+(number+1));
        float t=Time.time;while(e.progress<.4f&&Time.time<t+14){w.Aim(e.focus.position+Vector3.up);yield return null;}Check(e.progress>=.4f,"The ring fills from hide "+(number+1)+": "+e.progress.ToString("F2")+" after "+(Time.time-t).ToString("F1")+" s");if(pictures)RuntimeCapture("play-watch-"+(number/2+1));float kept=e.progress;w.Press();yield return Wait(.4f);Check(!w.Watching&&f.CanAct&&Mathf.Approximately(kept,e.progress),"Stopping keeps the progress and returns control");
        w.Press();yield return Wait(.9f);Check(!w.Tap(Vector2.zero),"An early or wrong tap does nothing");e.progress=.8f;yield return Wait(.2f);bool ok=false;foreach(var d in e.details)if(!ok){w.Aim(d.position);yield return null;yield return null;ok=w.Tap(Camera.main.WorldToScreenPoint(d.position));}Check(ok,"The detail can be tapped from hide "+(number+1));yield return Wait(.6f);
    }
    static IEnumerator Settle(){var (m,f,w,p,c)=Now();float end=Time.time+6;while(Time.time<end&&!f.CanAct){foreach(var s in f.interludes)if(s.IsPlaying)s.Skip();yield return null;}yield return Wait(.4f);SuspendGuards();}
    static IEnumerator Story()
    {
        yield return Fresh();var (m,f,w,p,c)=Now();RuntimeCapture("play-start");yield return WalkUntil(p,HideAt[0],()=>f.State(WhirlwindWatch.Edge)==ObjectiveState.Satisfied,"The footpath leads to the first hide");Check(f.interludes[0].IsPlaying,"Kenji's cutscene plays");yield return Wait(3.4f);RuntimeCapture("play-kenji");var there=(w.kenji.activeInHierarchy?w.kenji:w.standIn).transform.position;float nearest=w.guards.Where(g=>g.gameObject.activeInHierarchy).Min(g=>Flat(g.transform.position,there));Check(Flat(there,HideAt[0])<7&&nearest>10,"Kenji stands by the first hide, beyond every guard's sight: hide "+Flat(there,HideAt[0]).ToString("F1")+", nearest guard "+nearest.ToString("F1"));f.interludes[0].Skip();yield return Settle();
        yield return WatchOne(0,true);yield return Wait(.4f);Check(f.State(WhirlwindWatch.Records)==ObjectiveState.Satisfied&&c.IsSaved(WhirlwindWatch.Records)&&Card(f,"D-17"),"Records done: saved, with its card");SuspendGuards();RuntimeCapture("play-after-records");
        yield return WatchOne(2,true);yield return Wait(.4f);Check(c.IsSaved(WhirlwindWatch.Packs),"Packs done: second save");SuspendGuards();yield return Wait(.5f);Check(w.TruckDistance>.5f,"The truck sets off");yield return Warp(p,new Vector3(96,0,36));Time.timeScale=5;float end=Time.time+110;while(Time.time<end&&w.TruckDistance<44)yield return null;Time.timeScale=1;RuntimeCapture("play-follow");yield return Warp(p,new Vector3(107.5f,0,26.8f));Time.timeScale=5;while(Time.time<end&&!w.TruckArrived)yield return null;Time.timeScale=1;Check(w.TruckArrived,"The truck reaches the burn pit");yield return Wait(.5f);Check(f.State(WhirlwindWatch.Follow)==ObjectiveState.Satisfied,"Following is complete");
        yield return WatchOne(4,true);Check(f.interludes[1].IsPlaying,"The cutscene of the beds plays");yield return Wait(2);RuntimeCapture("play-beds");yield return Settle();yield return Wait(.3f);Check(c.IsSaved(WhirlwindWatch.Beds)&&f.State(WhirlwindWatch.NearHides)==ObjectiveState.Satisfied,"Beds done: third save, near hides counted");Check(w.latecomer.gameObject.activeInHierarchy,"G12 arrives");
        m.TryFailMission("Test");yield return Wait(4);if(c.ContinueButton!=null){c.ContinueButton.onClick.Invoke();float t=Time.realtimeSinceStartup;while(Time.realtimeSinceStartup<t+12&&(All<MissionFlowController>().Length==0||Now().m.MissionEnded))yield return null;yield return Wait(1.5f);(m,f,w,p,c)=Now();SuspendGuards();Check(c.Resumed&&f.State(WhirlwindWatch.Beds)==ObjectiveState.Satisfied&&w.TruckArrived&&w.events[2].movers.All(q=>q.t>=1)&&Flat(p.transform.position,HideAt[4])<3,"The third save returns the hide, the truck and the beds");Check(!m.missionCinematic.IsBlockingGameplay,"No opening after a retry");}else Check(false,"Continue is offered");
        yield return Warp(p,new Vector3(166,0,31));var a=p.GetComponent<NavMeshAgent>();p.SetClickToMove(true);a.isStopped=false;a.SetDestination(Floor(Car));float stop=Time.time+15;while(Time.time<stop&&!f.closing.IsPlaying)yield return null;Check(f.closing.IsPlaying,"The last cutscene plays at the car");yield return Wait(2.5f);RuntimeCapture("play-old-site");f.closing.Skip();yield return Wait(1);Check(m.MissionSucceeded,"The mission is complete, without a takedown");
    }
    static bool Sees(int hide,Vector3 point){var from=HideAt[hide]+Vector3.up*2.7f;var hit=Physics.RaycastAll(from,point-from,Vector3.Distance(from,point)-.6f,~0,QueryTriggerInteraction.Ignore).Where(h=>h.distance>4&&h.collider.GetComponentInParent<NPCController>()==null&&h.collider.GetComponentInParent<PlayerScript>()==null).ToArray();if(hit.Length>0)validation.AppendLine("INFO: hide "+(hide+1)+" is blocked by "+string.Join(", ",hit.Select(h=>h.collider.name+" "+h.point.ToString("F0"))));return hit.Length==0;}
    // The third save, the retry and the way out, without watching again.
    static IEnumerator Retry()
    {
        yield return Fresh();var (m,f,w,p,c)=Now();
        var blind=new List<string>();for(int h=0;h<6;h++){var e=w.events[h/2];if(!Sees(h,e.focus.position+Vector3.up*1.6f)&&!Sees(h,e.focus.position+Vector3.up*2.4f))blind.Add("event from hide "+(h+1));if(!e.details.Any(q=>Sees(h,q.position+Vector3.up*.6f)))blind.Add("detail from hide "+(h+1));}
        foreach(int h in Enumerable.Range(0,6)){var e=w.events[h/2];foreach(var q in new[]{e.focus.position}.Concat(e.details.Select(x=>x.position).Take(h/2==2?0:1))){float off=Mathf.Abs(Mathf.DeltaAngle(e.hides[h%2].spot.eulerAngles.y,Quaternion.LookRotation(q-HideAt[h]).eulerAngles.y));if(off>w.yawLimit+8)blind.Add("hide "+(h+1)+" cannot turn far enough: "+off.ToString("F0"));}}
        File.WriteAllText(Evidence+"/hides.txt",validation+string.Join("\n",blind));Check(blind.Count==0,"Every hide sees its event and its detail "+string.Join("; ",blind));
        foreach(int i in new[]{0,2,4}){yield return Warp(p,HideAt[i]);var e=w.events[i/2];float t=Time.time+130;if(i==4){Time.timeScale=8;while(Time.time<t&&!w.TruckArrived){var at=w.truck.position;if(Flat(at,p.transform.position)>30)p.GetComponent<NavMeshAgent>().Warp(Floor(new Vector3(100,0,31)));yield return null;}Time.timeScale=1;yield return Warp(p,HideAt[4]);yield return Wait(.5f);}t=Time.time+8;while(Time.time<t&&f.State(e.stageId)!=ObjectiveState.Active)yield return Settle();e.usedNear=true;e.tapped=true;yield return Wait(.6f);yield return Settle();Check(f.State(e.stageId)==ObjectiveState.Satisfied&&c.IsSaved(e.stageId),"Save "+(i/2+1)+" is taken");}
        yield return Wait(.5f);m.TryFailMission("Test");float limit=Time.realtimeSinceStartup+12;while(Time.realtimeSinceStartup<limit&&c.ContinueButton==null)yield return null;Check(c.ContinueButton!=null,"Continue is offered");yield return Wait(.6f);RuntimeCapture("play-continue");var old=f;c.ContinueButton.onClick.Invoke();limit=Time.realtimeSinceStartup+20;while(Time.realtimeSinceStartup<limit&&(old!=null||All<MissionFlowController>().Length==0))yield return null;yield return Wait(1.5f);(m,f,w,p,c)=Now();SuspendGuards();
        Check(c.Resumed&&f.State(WhirlwindWatch.Beds)==ObjectiveState.Satisfied&&w.TruckArrived&&w.events[2].movers.All(q=>q.t>=1),"The third save returns the truck and the beds");Check(Flat(p.transform.position,HideAt[4])<3,"The player stands in the hide");Check(!m.missionCinematic.IsBlockingGameplay,"No opening after a retry");
        yield return Warp(p,new Vector3(164,0,30));yield return WalkUntil(p,Car,()=>f.closing.IsPlaying,"The last cutscene plays at the car");yield return Wait(2.5f);RuntimeCapture("play-old-site");f.closing.Skip();yield return Wait(1);Check(m.MissionSucceeded&&m.missionMastery.Nonlethal,"The mission is complete without a takedown");
    }
    static IEnumerator Cuts()
    {
        yield return Reload();var m=All<GameManager>().Single();var cine=m.missionCinematic;var d=cine.opening;var walk=All<CinematicWalk>().Single();var marks=All<VehicleTracks>().First(v=>v.dust!=null);int early=0,late=0;float slip1=0,slip2=0,jerk=0,wide=0;int quiet=0,hipAt=-9;float hop=0,hipY=0,hipLow=9,hipHigh=-9,soleLow=9,soleHigh=-9;var bake=new Mesh();
        var shots=new Queue<float>(new[]{1.5f,3.4f,5.4f,8,9.4f,10.4f,11.2f,12.4f,13.6f,16,28,32.4f,33.6f,34.8f,36,37.4f,38.6f,39.8f});
        while(cine.IsBlockingGameplay)
        {
            float t=(float)d.time;if(t<2)early=marks.Shown;if(t<9.8f)late=marks.Shown;if(t>10.4f&&t<14)slip1=Mathf.Max(slip1,walk.Slip);
            // How even the travel of the actor is, and the angle the camera sees him from.
            if(t>32.3f&&t<37){slip2=Mathf.Max(slip2,walk.Slip);var a=cine.playerActor.transform;if(Time.frameCount>quiet+3){float hip=cine.playerActor.GetBoneTransform(HumanBodyBones.Hips).position.y;if(hipAt==Time.frameCount-1)hop=Mathf.Max(hop,Mathf.Abs(hip-hipY)/Mathf.Max(.001f,Time.deltaTime));hipLow=Mathf.Min(hipLow,hip);hipHigh=Mathf.Max(hipHigh,hip);hipY=hip;hipAt=Time.frameCount;if(Time.frameCount%5==0){float sole=9;foreach(var sk in a.GetComponentsInChildren<SkinnedMeshRenderer>().Where(q=>q.enabled&&q.sharedMesh!=null)){sk.BakeMesh(bake,false);foreach(var v in bake.vertices)sole=Mathf.Min(sole,sk.localToWorldMatrix.MultiplyPoint3x4(v).y);}soleLow=Mathf.Min(soleLow,sole);soleHigh=Mathf.Max(soleHigh,sole);}}
                if(Time.frameCount>quiet+3)jerk=Mathf.Max(jerk,Mathf.Abs(walk.Speed-walk.Pace));var c=cine.shots[5].transform.position-a.position;c.y=0;wide=Vector3.Angle(a.forward,c);}
            if(shots.Count>0&&t>=shots.Peek()){RuntimeCapture("cut-"+shots.Dequeue().ToString("00.0",System.Globalization.CultureInfo.InvariantCulture));quiet=Time.frameCount;}yield return null;
        }
        validation.AppendLine("INFO: pace "+walk.Pace.ToString("F2")+", standing foot moves "+slip1.ToString("F3")+" and "+slip2.ToString("F3")+" units a second; pace varies by "+jerk.ToString("F2")+"; hips between "+hipLow.ToString("F2")+" and "+hipHigh.ToString("F2")+", at most "+hop.ToString("F2")+" a second; lowest sole "+soleLow.ToString("F3")+" to "+soleHigh.ToString("F3"));
        for(int i=0;i<4;i++){RuntimeCapture("handover-"+i);float until=Time.time+.35f;while(Time.time<until)yield return null;}yield return Wait(.5f);
        Check(late>early+20&&late>marks.Steps*.8f,"The car lays its tyre marks as it drives: "+early+", then "+late+" of "+marks.Steps);Check(Mathf.Abs(wide-45)<2,"The camera is 45 degrees off his front: "+wide.ToString("F0"));Check(walk.Pace>.4f&&slip1<.35f&&slip2<.35f,"The standing foot stays put");Check(jerk<.25f,"He moves at an even pace");Check(hipHigh-hipLow<.16f&&hop<1,"His body stays level");Check(soleLow>0&&soleHigh<.125f,"His soles stay on the ground");Check(Now().f.CanAct,"The opening hands over to play");
    }
    // Nothing may move by itself: whatever travels must be in the hands of the guard beside it.
    static IEnumerator CarryTest()
    {
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.4f);var (m,f,w,p,c)=Now();foreach(var g in w.guards){var v=g.GetComponent<FieldOfView>();if(v!=null)v.enabled=false;}
        var both=All<LoadCarrier>().OrderBy(x=>x.stage==WhirlwindWatch.Records?0:1).ToArray();Check(both.Length==2,"Two carriers");foreach(var x in both){var look=x.carrier.GetComponent<EnemyModelReplacement>();Check(look!=null&&!string.IsNullOrEmpty(look.AppliedModelId),x.carrier.name+" uses the project's own enemy model: "+(look!=null?look.AppliedModelId:"none"));}
        for(int n=0;n<2;n++)
        {
            var x=both[n];var e=w.events[n==0?0:2];string tag=n==0?"box":"bed";
            if(n==1){yield return Warp(p,HideAt[2]);float until=Time.time+3;while(Time.time<until&&f.State(WhirlwindWatch.Packs)!=ObjectiveState.Active)yield return null;w.events[1].tapped=true;yield return Wait(1);Check(both[0].Placed==4&&both[0].loads.All(l=>l.item.parent==w.truck),"All the boxes are in the truck when it leaves");Time.timeScale=6;until=Time.time+130;while(Time.time<until&&!w.TruckArrived){if(Flat(w.truck.position,p.transform.position)>30)p.GetComponent<NavMeshAgent>().Warp(Floor(new Vector3(100,0,31)));yield return null;}Time.timeScale=1;Check(w.TruckArrived,"The truck is at the fire");}
            yield return Warp(p,HideAt[n*4]);float t=Time.time+8;while(Time.time<t&&!f.CanAct){foreach(var s in f.interludes)if(s.IsPlaying)s.Skip();yield return null;}yield return Wait(.3f);w.Press();yield return Wait(.8f);Check(w.Watching,"Looking through the binoculars at the "+tag+" work");
            var shown=All<UnityEngine.UI.Selectable>().Where(q=>q.isActiveAndEnabled&&q.GetComponentInParent<Canvas>()!=null&&q.GetComponentInParent<Canvas>().rootCanvas.enabled&&q.GetComponentInParent<Canvas>().rootCanvas.renderMode!=RenderMode.WorldSpace).Select(q=>q.name).ToArray();var sticks=All<PlayerJoystick>().Count(q=>q.isActiveAndEnabled&&q.GetComponentInParent<Canvas>().rootCanvas.enabled);Check(shown.Length==1&&sticks==0,"Only the button of the binoculars is on the screen: "+string.Join(", ",shown));float gunGap=-1;
            float alone=0,gap=0;var last=x.loads.Select(l=>l.item.position).ToArray();var shots=new HashSet<string>();float end=Time.time+(n==0?34:50);int most=n==0?3:2;float inside=9;
            while(Time.time<end&&x.Placed<most&&w.Watching)
            {
                if(e.progress>.7f)e.progress=.7f;var man=x.carrier.transform.position;w.Aim(x.Held!=null?(x.Held.position+man)/2+Vector3.up*.6f:man+Vector3.up*1.6f);yield return null;
                for(int i=0;i<last.Length;i++){var at=x.loads[i].item.position;if((at-last[i]).magnitude>.002f){bool shoved=n==0&&x.Now==LoadCarrier.Phase.Put&&at.y>1.9f;alone=Mathf.Max(alone,Flat(at,x.carrier.transform.position)-(shoved?3.4f:0));}last[i]=at;}
                if(x.Held!=null&&x.Now==LoadCarrier.Phase.ToDrop){gap=Mathf.Max(gap,x.Miss);if(gunGap<0&&x.Slung!=null)gunGap=GunGap(x);}
                {var body=w.truck.GetComponent<BoxCollider>();var at=w.truck.InverseTransformPoint(x.carrier.transform.position)-body.center;inside=Mathf.Min(inside,Mathf.Max(Mathf.Abs(at.x)-body.size.x/2,Mathf.Abs(at.z)-body.size.z/2));}
                float k=x.Phased;string shot=x.Now==LoadCarrier.Phase.Lift&&k>.3f&&k<.5f?"1-lift":x.Now==LoadCarrier.Phase.Lift&&k>.7f?"2-up":x.Now==LoadCarrier.Phase.ToDrop&&k>.25f?"3-walk":x.Now==LoadCarrier.Phase.Put&&k>.35f&&k<.55f?"4-put":x.Now==LoadCarrier.Phase.Put&&k>.6f?"5-push":null;
                if(shot!=null&&shots.Add(shot)){RuntimeCapture("carry-"+tag+"-"+shot);CloseUp("close-"+tag+"-"+shot,x.carrier.transform);}
            }
            validation.AppendLine("INFO: "+tag+": placed "+x.Placed+", carrier never further than "+alone.ToString("F1")+" from a moving load (3.4 more while it slides on the truck floor), hands within "+gap.ToString("F2")+" of the grip");Check(x.Placed>=2,"He carries them to their place, "+tag+": "+x.Placed);Check(alone<3.6f,"No "+tag+" moves by itself");Check(gap<.13f,"His hands are on it");Check(gunGap>=0&&gunGap<.07f,"The rifle lies against his back: "+gunGap.ToString("F3"));Check(shots.Count>=4,"Every step was seen");Check(inside>.1f,"He walks round the truck, never through it: "+inside.ToString("F1"));
            e.progress=.8f;yield return Wait(.2f);bool ok=false;foreach(var d in e.details)if(!ok&&d.gameObject.activeInHierarchy){w.Aim(d.position);yield return null;yield return null;ok=w.Tap(Camera.main.WorldToScreenPoint(d.position));}Check(ok,"The "+tag+" can still be tapped");
            if(n==0){float wait=Time.time+20;while(Time.time<wait&&x.Placed<4)yield return null;Check(x.Placed==4,"He takes the marked box as well");yield return Wait(.5f);Check(!All<LoadCarrier>().Any(q=>q.Held!=null),"His hands are free again");Check(All<PlayerJoystick>().Any(q=>q.GetComponentInParent<Canvas>(true).rootCanvas.enabled),"The buttons come back afterwards");}
        }
    }
    // The nearest distance between the middle of the slung rifle and the surface of his body.
    static float GunGap(LoadCarrier x)
    {
        var f=x.Slung.GetComponentInChildren<MeshFilter>();var centre=f.transform.TransformPoint(f.sharedMesh.bounds.center);var box=f.sharedMesh.bounds;var bake=new Mesh();float best=9;
        foreach(var s in x.carrier.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s=>s.enabled&&s.sharedMesh!=null)){s.BakeMesh(bake,false);var m=s.localToWorldMatrix;foreach(var v in bake.vertices){var p=m.MultiplyPoint3x4(v);if(Vector3.Distance(p,centre)>1.6f)continue;best=Mathf.Min(best,(p-f.transform.TransformPoint(box.ClosestPoint(f.transform.InverseTransformPoint(p)))).sqrMagnitude);}}Object.Destroy(bake);return Mathf.Sqrt(best);
    }
    static void CloseUp(string name,Transform who)
    {
        var cam=new GameObject("Close-up").AddComponent<Camera>();cam.fieldOfView=34;cam.cullingMask=Camera.main.cullingMask;cam.transform.position=who.position+who.TransformDirection(new Vector3(-1,0,.75f)).normalized*8.5f+Vector3.up*3;cam.transform.LookAt(who.position+who.forward*.7f+Vector3.up*1.7f);var rt=new RenderTexture(900,700,24);rt.Create();RenderPipeline.SubmitRenderRequest(cam,new RenderPipeline.StandardRequest{destination=rt});var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(900,700,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,900,700),0,0);tex.Apply();File.WriteAllBytes(Evidence+"/"+name+".png",tex.EncodeToPNG());RenderTexture.active=old;Object.Destroy(tex);Object.Destroy(rt);Object.Destroy(cam.gameObject);
    }
    static IEnumerator SeenTest()
    {
        yield return Fresh();var (m,f,w,p,c)=Now();var g=w.guards[1];var fov=g.GetComponent<FieldOfView>();yield return Warp(p,Leafy[3]);int noise=w.NoiseCount;var a=p.GetComponent<NavMeshAgent>();p.SetClickToMove(true);a.isStopped=false;a.SetDestination(Floor(Leafy[3]+new Vector3(-6,0,2)));yield return Wait(.8f);if(w.Gusting)Check(w.NoiseCount==noise,"Leaves are silent in a gust");else Check(w.NoiseCount>noise,"Leaves are loud without wind");
        a.ResetPath();yield return Warp(p,new Vector3(40,0,57));Require(g.GetComponent<NavMeshAgent>().Warp(Floor(new Vector3(46,0,57))),"Guard placed");g.transform.rotation=Quaternion.LookRotation(Vector3.left);Physics.SyncTransforms();fov.enabled=true;float seen=Time.time;yield return Wait(.55f);Check(!m.MissionEnded&&fov.Suspicion>0,"Half a second of sight is only a warning: "+fov.Suspicion.ToString("F1"));RuntimeCapture("play-suspicion");while(!m.MissionEnded&&Time.time<seen+3){g.transform.rotation=Quaternion.LookRotation(Vector3.left);yield return null;}Check(m.MissionEnded&&!m.MissionSucceeded,"Recognised after "+(Time.time-seen).ToString("F1")+" s: the mission fails");yield return Wait(2.5f);RuntimeCapture("play-seen");
    }
    static IEnumerator PatrolTest()
    {
        yield return Reload();var m=All<GameManager>().Single();m.missionCinematic.Skip();yield return Wait(.4f);var (_,f,w,p,c)=Now();foreach(var g in w.guards){var v=g.GetComponent<FieldOfView>();if(v!=null)v.enabled=false;}
        int n=w.guards.Length;var far=new float[n];var last=w.guards.Select(g=>g.transform.position).ToArray();var pass=new int[6];var near=new bool[6];float close=99;string who="";Time.timeScale=4;float end=Time.time+90;while(Time.time<end){for(int i=0;i<n;i++){var at=w.guards[i].transform.position;far[i]+=Flat(at,last[i]);last[i]=at;for(int j=i+1;j<n;j++)if(w.guards[i].gameObject.activeInHierarchy&&w.guards[j].gameObject.activeInHierarchy){float q=Flat(at,w.guards[j].transform.position);if(q<close){close=q;who=(i+1)+"/"+(j+1);}}}for(int h=0;h<6;h++){bool now=w.guards.Any(g=>g.gameObject.activeInHierarchy&&Flat(g.transform.position,HideAt[h])<9);if(now&&!near[h])pass[h]++;near[h]=now;}yield return null;}Time.timeScale=1;
        validation.AppendLine("INFO: walked "+string.Join(" ",far.Select(x=>x.ToString("F0")))+"; passes at the hides in 90 s "+string.Join(" ",pass)+"; nearest pair "+who+" "+close.ToString("F1"));Check(far.Select((x,i)=>i==6||i==11||x>12).All(x=>x),"Ten guards keep walking");Check(close>2,"Guards never walk through each other");
    }
}
