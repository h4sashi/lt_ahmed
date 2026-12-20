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
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    static readonly StringBuilder validation=new StringBuilder();static int checks;
    static void Check(bool pass,string message){validation.AppendLine((pass?"PASS: ":"FAIL: ")+message);checks++;File.WriteAllText(Evidence+"/validation-progress.txt",validation.ToString());Require(pass,message);}
    static float RouteLength(Vector3 a,Vector3 b)
    {
        if(!NavMesh.SamplePosition(a,out var start,3,NavMesh.AllAreas)||!NavMesh.SamplePosition(b,out var end,3,NavMesh.AllAreas))return -1;
        var path=new NavMeshPath();if(!NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)return -1;
        float length=0;for(int i=1;i<path.corners.Length;i++)length+=Vector3.Distance(path.corners[i-1],path.corners[i]);return length;
    }
    static partial void Validate()
    {
        Open();validation.Clear();checks=0;layout=All<Transform>().Single(t=>t.name==LayoutName);var player=All<PlayerScript>().Single();
        Check(AssetDatabase.AssetPathToGUID(ScenePath)=="99c9720ab356a0642a771bea13969a05","Genesis scene identity preserved");
        var definition=CampaignProgressionManager.Catalog.ForScene(ScenePath);Check(definition.missionId=="LTA_002"&&definition.campaignOrder==2,"Stable mission ID and campaign order preserved");
        Check(!All<Transform>().Single(t=>t.name=="Legacy Genesis environment / preserved").gameObject.activeSelf,"Original compound is disabled; new geometry replaces its floor plan");
        Check(layout.GetComponentsInChildren<Unity.AI.Navigation.NavMeshSurface>().Single().navMeshData!=null,"New scene-owned native NavMesh is baked");
        Check(layout.GetComponentsInChildren<Transform>().Single(t=>t.name=="Continuous paved foundation").gameObject.layer==LayerMask.NameToLayer("Clickable"),"New floor preserves the existing click-to-move collision layer");
        Check(All<MissionFlowController>().Length==0&&All<MissionCinematicController>().Length==0,"This pass changes level design only; new mission logic and cinematics remain deferred");
        Check(All<TacticalMapArea>().Count(a=>a.isActiveAndEnabled)==10,"New functional areas have tactical-map names");
        foreach(var wing in Wings)Check(RouteLength(player.transform.position,wing.Centre)>0,"Insertion reaches "+wing.name);
        foreach(var g in All<NPCController>()){
            Check((g.GetComponent<FieldOfView>().obstacleMask.value&1)!=0&&g.GetComponent<FieldOfView>().sightHeight>0,"New architecture occludes elevated guard sight: "+g.name);
            Check(g.waypoints.Length==4,"Existing guard uses a new four-point patrol: "+g.name);
            for(int i=0;i<g.waypoints.Length;i++)Check(RouteLength(g.waypoints[i].transform.position,g.waypoints[(i+1)%g.waypoints.Length].transform.position)>0,"Complete patrol segment "+g.name+" / "+i);
        }
        foreach(var p in new[]{new Vector3(-30,0,-24),new Vector3(30,0,-44),new Vector3(0,0,-44),new Vector3(0,0,-81),new Vector3(-3.58f,0,12.07f)})Check(RouteLength(player.transform.position,p)>0,"New central/perimeter/extraction approach is reachable at "+p);
        Check(All<NPCController>().Length==6,"Six original enemy identities retained without count padding");
        Check(All<BodyHidingSpot>().Count(s=>s.isActiveAndEnabled)==7,"Seven native concealment containers support the redesigned routes");
        var hiding=CampaignBodyHidingSetup.VerifyAuthoredScene(ScenePath,true);Check(hiding.verified==7,"Existing body-hiding validator verifies all seven interaction approaches");
        Check(layout.GetComponentsInChildren<LightFlickerEffect>().Length==1,"Localized signal-relay lighting uses the existing flicker effect");
        Check(layout.GetComponentsInChildren<MeshFilter>().All(m=>m.sharedMesh!=null),"All reconstructed architecture and furnishing meshes resolve");
        File.WriteAllText(Evidence+"/edit-validation.txt",validation+"PASS: "+checks+" native scene/navigation checks.\n");
    }
    static IEnumerator routine;static readonly Stack<IEnumerator> stack=new Stack<IEnumerator>();static bool finished;static double deadline;static bool oldOptionsEnabled,oldBackground;static EnterPlayModeOptions oldOptions;static readonly List<string> errors=new List<string>();
    static partial void Playtest()
    {
        Require(File.Exists(Evidence+"/edit-validation.txt"),"Validate the reconstructed level before playback.");
        Open();validation.Clear();checks=0;errors.Clear();finished=false;CampaignProgressionManager.UseValidationProfile(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"genesis-layout-"+Guid.NewGuid().ToString("N")),"GenesisLayout");
        oldOptionsEnabled=EditorSettings.enterPlayModeOptionsEnabled;oldOptions=EditorSettings.enterPlayModeOptions;EditorSettings.enterPlayModeOptionsEnabled=true;EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload;
        routine=recoveryTesting?RecoveryScenario():usabilityTesting?UsabilityScenario():campaignTesting?CampaignScenario():LayoutScenario();stack.Clear();stack.Push(routine);deadline=EditorApplication.timeSinceStartup+(campaignTesting?900:recoveryTesting?720:360);EditorApplication.playModeStateChanged+=PlayChanged;EditorApplication.update+=PlayTick;Application.logMessageReceived+=RuntimeLog;EditorApplication.isPlaying=true;
    }
    static void PlayChanged(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode){oldBackground=Application.runInBackground;Application.runInBackground=true;var go=new GameObject("Genesis layout smoke fixture");Object.DontDestroyOnLoad(go);go.AddComponent<ControlLayoutValidationDriver>().run=Step;}
        else if(state==PlayModeStateChange.EnteredEditMode){EditorApplication.playModeStateChanged-=PlayChanged;EditorApplication.update-=PlayTick;Application.logMessageReceived-=RuntimeLog;CampaignProgressionManager.ClearValidationProfile();EditorSettings.enterPlayModeOptionsEnabled=oldOptionsEnabled;EditorSettings.enterPlayModeOptions=oldOptions;Application.runInBackground=oldBackground;EditorApplication.delayCall+=()=>Open();}
    }
    static void PlayTick(){if(finished)return;if(EditorApplication.timeSinceStartup>deadline)Finish(new Exception("Playback validation timed out"));else if(EditorApplication.isPlaying)EditorApplication.QueuePlayerLoopUpdate();}
    static void Step(){if(finished)return;try{while(stack.Count>0){var top=stack.Peek();if(!top.MoveNext()){stack.Pop();continue;}if(top.Current is IEnumerator child){stack.Push(child);continue;}return;}Finish(null);}catch(Exception e){Finish(e);}}
    static void RuntimeLog(string message,string trace,LogType type){if(Application.isPlaying&&trace.Contains("Assets/")&&!trace.Contains("Assets/Editor/")&&(type==LogType.Error||type==LogType.Exception))errors.Add(message+"\n"+trace);}
    static void Finish(Exception error){if(finished)return;finished=true;Time.timeScale=1;if(errors.Count>0)error=new Exception(string.Join("\n",errors)+"\n"+error);validation.AppendLine(error==null?"PASS: "+checks+(campaignTesting?" campaign runtime checks; automated fixture, not a human timing or mobile benchmark.":recoveryTesting?" report recovery checks in native Play Mode.":usabilityTesting?" usability regression checks in native Play Mode.":" layout runtime checks; not a mission redesign or timed human clear."):"FAIL: "+error);var output=recoveryTesting?RecoveryEvidence:usabilityTesting?UsabilityEvidence:Evidence;File.WriteAllText(output+"/runtime-validation.txt",validation.ToString());File.WriteAllText(output+"/playtest.result",error==null?"PASS":"FAIL");if(campaignTesting)File.WriteAllText(CampaignEvidence+"/runtime-validation.txt",validation.ToString());usabilityTesting=false;recoveryTesting=false;EditorApplication.isPlaying=false;}
    static IEnumerator Wait(float time){float end=Time.time+time;while(Time.time<end)yield return null;}
    static IEnumerator LayoutScenario()
    {
        yield return Wait(1);var player=All<PlayerScript>().Single();var health=player.GetComponent<PlayerHealth>();float startingHealth=health.health;
        // Complete the existing legacy briefing rather than replacing its sequence.
        for(int i=0;i<20&&!player.CanAcceptGameplayInput;i++){foreach(var dialogue in All<DialogueManager>().Where(d=>d.isActiveAndEnabled))dialogue.DisplayNextSentence();yield return Wait(.1f);}
        Check(player.CanAcceptGameplayInput,"Existing briefing hands off to normal player controls in the new level");
        Check(All<BodyHidingSpot>().Count(s=>s.isActiveAndEnabled)==7,"New concealment containers are active in Play Mode");
        var map=Object.FindFirstObjectByType<TacticalMapView>();Check(map!=null&&map.CanOpen,"Existing shared minimap is usable after the briefing");
        map.Open();yield return null;Check(map.IsOpen&&map.AreaCount>=10,"Expanded map shows the reconstructed floor plan and functional area names");RuntimeCapture("runtime-expanded-map");map.Close();yield return Wait(.1f);
        var guards=All<NPCController>();foreach(var g in guards){g.SetInvestigationPaused(true);g.enabled=false;foreach(var b in g.GetComponentsInChildren<Behaviour>(true))if(b is FieldOfView||b is TriggerSound||b is Weapon)b.enabled=false;var a=g.GetComponent<NavMeshAgent>();if(a.enabled&&a.isOnNavMesh)a.isStopped=true;var weapon=g.GetComponent<Weapon>();if(weapon!=null)weapon.StopShooting();}
        startingHealth=health.health;var agent=player.GetComponent<NavMeshAgent>();player.SetCombatPaused(true);float travelled=0;var before=player.transform.position;
        int stop=0;
        foreach(var point in new[]{new Vector3(-18,0,-20),new Vector3(-22,0,-43),new Vector3(-21,0,-66),new Vector3(0,0,-80),new Vector3(18,0,-66),new Vector3(25,0,-24),new Vector3(29,0,-44),new Vector3(2,0,-40),new Vector3(-3,0,12)}){
            Require(NavMesh.SamplePosition(point,out var hit,3,NavMesh.AllAreas),"Walk target exists");agent.isStopped=false;agent.SetDestination(hit.position);float end=Time.time+70;
            while(Time.time<end&&(agent.pathPending||Vector3.Distance(new Vector3(player.transform.position.x,0,player.transform.position.z),new Vector3(hit.position.x,0,hit.position.z))>.8f)){travelled+=Vector3.Distance(before,player.transform.position);before=player.transform.position;yield return null;}
            Check(Time.time<end,"Continuous navigation reaches the redesigned area at "+point);
            if(stop==0||stop==2||stop==4||stop==5){agent.ResetPath();player.SetCombatPaused(false);yield return Wait(.4f);RuntimeCapture("runtime-interior-"+stop);player.SetCombatPaused(true);}stop++;
        }
        player.SetCombatPaused(false);yield return Wait(.4f);Check(travelled>200,"Traversal exercises the new connected level routes ("+travelled.ToString("F1")+"m)");Check(!health.isDead&&health.health==startingHealth,"Geometry traversal preserves the player and active scene");RuntimeCapture("runtime-return-to-insertion");
        var presentation=All<PaperTrailArchitecturalPresentation>().Single();Check(presentation.enclosedVisuals.All(r=>!r.enabled),"Gameplay cutaway preserves visibility through authored roofs");
        Check(errors.Count==0,"No new game-script errors in the layout smoke test");
    }
    static void RuntimeCapture(string name,int width=1600,int height=900)
    {
        var main=Camera.main;var canvases=Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c=>c.isActiveAndEnabled&&c.renderMode==RenderMode.ScreenSpaceOverlay).ToArray();var cameras=canvases.Select(c=>c.worldCamera).ToArray();var distances=canvases.Select(c=>c.planeDistance).ToArray();var original=main.targetTexture;float aspect=main.aspect;var old=RenderTexture.active;var rt=new RenderTexture(width,height,24);
        try{main.targetTexture=rt;main.aspect=(float)width/height;for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceCamera;canvases[i].worldCamera=main;canvases[i].planeDistance=main.nearClipPlane+1;}RefreshCaptureLayout();
            if(GraphicsSettings.currentRenderPipeline!=null)RenderPipeline.SubmitRenderRequest(main,new RenderPipeline.StandardRequest{destination=rt});else main.Render();
            RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGB24,false);try{image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();var pixels=image.GetPixels32();var first=pixels[0];Require(pixels.Any(p=>p.r!=first.r||p.g!=first.g||p.b!=first.b),"Runtime capture must contain a rendered frame: "+name);File.WriteAllBytes(Evidence+"/"+name+".png",image.EncodeToPNG());}finally{Object.Destroy(image);}
        }finally{for(int i=0;i<canvases.Length;i++){canvases[i].renderMode=RenderMode.ScreenSpaceOverlay;canvases[i].worldCamera=cameras[i];canvases[i].planeDistance=distances[i];}main.targetTexture=original;main.aspect=aspect;RefreshCaptureLayout();RenderTexture.active=old;Object.Destroy(rt);}
    }
    static void RefreshCaptureLayout()
    {
        // ScreenSpaceCamera needs the same scaler/layout update the Game View would receive
        // on the next frame; without it a second offscreen aspect ratio reuses stale sizes.
        foreach(var scaler in All<UnityEngine.UI.CanvasScaler>().Where(c=>c.isActiveAndEnabled))scaler.SendMessage("Update",SendMessageOptions.DontRequireReceiver);
        Canvas.ForceUpdateCanvases();
        foreach(var layout in All<LtAhmed.MissionCompleteUI.MissionCompleteLayout>().Where(c=>c.isActiveAndEnabled))layout.SendMessage("LateUpdate",SendMessageOptions.DontRequireReceiver);
        Canvas.ForceUpdateCanvases();
    }

}
