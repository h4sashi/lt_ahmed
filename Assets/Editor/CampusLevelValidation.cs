using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Native checks against the authored scene, its real controls, guards, and animations.</summary>
public static class CampusLevelValidation
{
    static readonly Stack<IEnumerator> routines=new Stack<IEnumerator>();
    static readonly List<string> results=new List<string>();
    static string error;
    static double deadline;
    static bool finishing;
    static readonly Dictionary<string,int?> savedPreferences=new Dictionary<string,int?>();
    const string Result="/private/tmp/lt-ahmed-campus-result.txt";
    public static void Begin()
    {
        results.Clear();routines.Clear();error=null;finishing=false;
        // Prefab source associations are available in Edit mode, before runtime mesh clones.
        var prefabPaths=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Select(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).Where(p=>!string.IsNullOrEmpty(p)).ToArray();
        foreach(string pack in new[]{"LowPolyOfficeInterior","PolygonMilitary","PolygonBattleRoyale","Lowpoly Style"})
            Check(prefabPaths.Any(p=>p.StartsWith("Assets/"+pack+"/")),"The saved campus contains assets from "+pack);
        var entry=EditorBuildSettings.scenes.Single(s=>s.path=="Assets/Scenes/KEYBOARD KAMIKAZE 1.unity");
        Check(entry.guid.ToString()==AssetDatabase.AssetPathToGUID(entry.path),"The campaign build entry references the current scene GUID");
        SavePreference("PlayerCurrency");
        for(int i=0;i<20;i++)SavePreference("Level_"+i);
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload|EnterPlayModeOptions.DisableSceneReload;
        Application.logMessageReceived+=OnLog;
        deadline=EditorApplication.timeSinceStartup+180;
        routines.Push(Tests());EditorApplication.update+=Tick;EditorApplication.isPlaying=true;
    }
    static void SavePreference(string key) => savedPreferences[key]=PlayerPrefs.HasKey(key)?PlayerPrefs.GetInt(key):(int?)null;
    static void OnLog(string text,string stack,LogType type)
    {
        if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) error=text+"\n"+stack;
    }
    static void Check(bool value,string message)
    {
        if(!value)throw new Exception(message);
        results.Add("PASS: "+message);Debug.Log(results.Last());
    }
    static IEnumerator Wait(float seconds)
    {
        double until=EditorApplication.timeSinceStartup+seconds;
        while(EditorApplication.timeSinceStartup<until)yield return null;
    }
    static void Tick()
    {
        if(finishing || !EditorApplication.isPlaying)return;
        try
        {
            if(error!=null)throw new Exception(error);
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Campus playtest timed out");
            while(routines.Count>0)
            {
                var current=routines.Peek();
                if(!current.MoveNext()){routines.Pop();continue;}
                if(current.Current is IEnumerator nested){routines.Push(nested);continue;}
                return;
            }
            Finish(null);
        }
        catch(Exception ex){Finish(ex.ToString());}
    }
    static void Finish(string failure)
    {
        finishing=true;EditorApplication.update-=Tick;Application.logMessageReceived-=OnLog;
        foreach(var entry in savedPreferences) {if(entry.Value.HasValue)PlayerPrefs.SetInt(entry.Key,entry.Value.Value);else PlayerPrefs.DeleteKey(entry.Key);}
        PlayerPrefs.Save();
        File.WriteAllText(Result,string.Join("\n",results)+"\n"+(failure==null?$"PASS: {results.Count} native campus checks\n":"FAIL: "+failure));
        EditorApplication.isPlaying=false;
        EditorApplication.delayCall+=()=>EditorApplication.Exit(failure==null?0:1);
    }
    static IEnumerator Tests()
    {
        yield return Wait(1.5f);
        var flow=Object.FindFirstObjectByType<OfficeMissionFlow>();
        var player=flow.player;var agent=player.GetComponent<NavMeshAgent>();
        var score=Object.FindFirstObjectByType<ScoreSystem>();
        var camera=Camera.main;var orbit=camera.GetComponent<PlayerCameraOrbit>();
        Check(player.CanAcceptGameplayInput && agent.isOnNavMesh,"Player starts on the campus NavMesh with gameplay input enabled");
        Check(orbit.IsControlling,"The gameplay camera follows the redesigned level at startup");
        Check(score.enabled && score.totalKills==7 && score.textScore.text=="0/7","The kill counter starts at 0/7");
        Check(player.GetComponent<PlayerHealth>().enabled,"The health system is enabled at startup");
        CampusLevelBuilder.RenderCampus("/private/tmp/lt-ahmed-campus-overview.png",new Vector3(65,85,-85),new Vector3(0,0,1),true);
        CampusLevelBuilder.RenderCampus("/private/tmp/lt-ahmed-campus-player.png",camera.transform.position,player.transform.position+Vector3.up*1.2f,false);
        Check(flow.assaultObjective.gameObject.activeInHierarchy && !flow.extractionObjective.gameObject.activeInHierarchy,"The campus briefing starts before the extraction briefing");
        CampusLevelBuilder.ValidateCampusRoutes(flow);
        Check(flow.guards.All(g=>g.GetComponent<NavMeshAgent>().isOnNavMesh),"All seven guards start on the rebuilt navigation mesh");
        Check(flow.guards.All(g=>g.waypoints.Length==3),"All seven patrol assignments survive saving and reopening the scene");
        Check(!NavMesh.SamplePosition(new Vector3(40,0,0),out var outside,1,NavMesh.AllAreas),"The playable boundary prevents walking into the scenery");

        Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex>=0,"The redesigned scene is registered in the campaign for restart and progression");
        flow.EnableExtraction();flow.CompleteExtraction();
        Check(!flow.ExtractionReady && !flow.Completed,"Reception cannot complete the mission before the guards are eliminated");
        var starts=flow.guards.Select(g=>g.transform.position).ToArray();
        double patrolDeadline=EditorApplication.timeSinceStartup+15;
        while(!flow.guards.Where((g,i)=>Vector3.Distance(starts[i],g.transform.position)>.2f).Any() && EditorApplication.timeSinceStartup<patrolDeadline) yield return null;
        if(!flow.guards.Where((g,i)=>Vector3.Distance(starts[i],g.transform.position)>.2f).Any())
            throw new Exception("Patrol did not move; time="+Time.time+" scale="+Time.timeScale+"\n"+string.Join("\n",flow.guards.Select(g=>{var n=g.GetComponent<NavMeshAgent>();return g.name+" enabled="+g.enabled+" state="+g.enemyState+" speed="+n.speed+" stopped="+n.isStopped+" path="+n.pathStatus+" pending="+n.pathPending+" distance="+n.remainingDistance+" destination="+n.destination+" waypoints="+g.waypoints.Length;})));
        Check(true,"Guards actually walk their new campus patrol routes");

        var joystick=Object.FindFirstObjectByType<PlayerJoystick>();
        Canvas.ForceUpdateCanvases();
        var rect=(RectTransform)joystick.transform;
        Vector2 center=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        var pointer=new PointerEventData(EventSystem.current){pointerId=-1,position=center+Vector2.up*150,button=PointerEventData.InputButton.Left};
        Vector3 before=player.transform.position;
        joystick.OnPointerDown(pointer);
        Check(joystick.Value.y>.9f,"The actual mobile HUD joystick accepts pointer input");
        yield return Wait(.7f);joystick.OnPointerUp(pointer);
        Check(Vector3.Distance(before,player.transform.position)>1,"Joystick input moves the real player through the helipad");
        yield return Wait(.2f);before=player.transform.position;
        yield return Wait(.2f);
        Check(Vector3.Distance(before,player.transform.position)<.1f,"Releasing the joystick stops movement");
        var radial=Object.FindFirstObjectByType<TakedownRadialWheel>();
        var radialRect=(RectTransform)radial.transform;
        var skillPointer=new PointerEventData(EventSystem.current){pointerId=-1,position=RectTransformUtility.WorldToScreenPoint(null,radialRect.TransformPoint(radialRect.rect.center)),button=PointerEventData.InputButton.Left};
        radial.OnPointerDown(skillPointer);yield return Wait(.6f);
        Check(radial.IsOpen && !player.CanAcceptGameplayInput,"Holding the actual takedown button opens skill selection and suspends movement");
        radial.Cancel();yield return Wait(.3f);
        Check(!radial.IsOpen && player.CanAcceptGameplayInput,"Cancelling skill selection restores movement");

        // Validate collision and LOS against a wall rather than only inspecting the scene hierarchy.
        Check(Physics.Linecast(new Vector3(-13,.7f,21),new Vector3(-16,.7f,21),1,QueryTriggerInteraction.Ignore),"Interior walls block guard line of sight");
        Check(!Physics.Linecast(new Vector3(-17,.7f,26),new Vector3(-10,.7f,26),1,QueryTriggerInteraction.Ignore),"The west flanking doorway remains open");

        var pause=Object.FindFirstObjectByType<PauseScript>();
        pause.Pause();yield return Wait(1.5f);
        Check(!player.CanAcceptGameplayInput && Time.timeScale==0,"Pause blocks input and stops the campus simulation");
        pause.Resume();yield return Wait(1.5f);
        Check(player.CanAcceptGameplayInput && agent.isOnNavMesh && orbit.IsControlling,"Resume restores the player, NavMesh and camera");
        var health=player.GetComponent<PlayerHealth>();
        float healthy=health.health;health.TakeDamage(5);
        Check(Mathf.Abs(health.health-(healthy-5))<.01f,"The real health system receives damage");
        health.UpdateHealth(5);
        Check(Mathf.Abs(health.health-healthy)<.01f,"Health pickups can restore the player");

        // Exercise the real paired-animation completion and score pipeline for every operative.
        foreach(var guard in flow.guards)
        {
            var fov=guard.GetComponent<FieldOfView>();if(fov!=null)fov.enabled=false;
            guard.StopAllCoroutines();
            guard.waypoints=Array.Empty<Waypoint>();
            typeof(NPCController).GetField("currentWaypoint",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(guard,null);
            guard.enemyState=EnemyState.Idle;
            var nav=guard.GetComponent<NavMeshAgent>();nav.ResetPath();nav.isStopped=true;
        }
        int count=0;
        foreach(var guard in flow.guards)
        {
            var victimAgent=guard.GetComponent<NavMeshAgent>();
            Check(victimAgent.Warp(new Vector3(0,0,-4)) && agent.Warp(new Vector3(0,0,-5.2f)),"Both actors can occupy a clear takedown approach on the new floor");
            guard.transform.rotation=Quaternion.identity;player.transform.rotation=Quaternion.identity;
            Physics.SyncTransforms();
            Check(player.SelectTakedown(2),"The HUD's Head Stomp paired skill is available");
            skillPointer.position=RectTransformUtility.WorldToScreenPoint(null,radialRect.TransformPoint(radialRect.rect.center));
            radial.OnPointerDown(skillPointer);radial.OnPointerUp(skillPointer);
            Check(player.IsAttacking,"Tapping the actual HUD button starts a rear takedown in the campus");
            double until=EditorApplication.timeSinceStartup+15;
            while(player.IsAttacking && EditorApplication.timeSinceStartup<until)yield return null;
            yield return Wait(.1f);
            count++;
            Check(guard.isDead && player.CanAcceptGameplayInput && score.textScore.text==count+"/7","The paired animation eliminates the guard, restores controls, and increments the counter");
            if(count<7)Check(!flow.ExtractionReady,"Extraction stays locked while an operative is alive");
        }
        Check(flow.ExtractionReady && flow.extractionBeacon.activeInHierarchy && flow.extractionObjective.gameObject.activeInHierarchy,"The seventh elimination reveals the extraction beacon and objective");
        flow.CompleteExtraction();Check(!flow.Completed,"Extraction cannot complete from another room");
        Time.timeScale=0;agent.Warp(flow.extractionPoint.position);flow.CompleteExtraction();
        Check(!flow.Completed,"Extraction stays blocked while paused");Time.timeScale=1;
        yield return Wait(.2f);
        Check(flow.Completed && !player.CanAcceptGameplayInput,"Returning to the helipad completes the mission and stops player input");
        Check(flow.gameManager.missionCompleteCanvas.GetComponent<Animator>().GetBool("isOpen"),"The existing mission-complete screen opens after extraction");
        flow.CompleteExtraction();Check(flow.Completed,"Repeated extraction is harmless");
        CampusLevelBuilder.RenderCampus("/private/tmp/lt-ahmed-campus-cleared.png",new Vector3(65,85,-85),new Vector3(0,0,1),true);
    }
}
