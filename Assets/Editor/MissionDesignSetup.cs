using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

// Explicit pilots only. Never rebuilds geometry, enables disabled scenes or edits vendor scenes.
public static class MissionDesignSetup
{
    public static void DryRunBatch()
    {
        var log = new StringBuilder();
        foreach (var m in Resources.Load<MissionCatalog>(CampaignProgressionManager.CatalogResource).Ordered) {
            var scene = EditorSceneManager.OpenScene(m.scenePath, OpenSceneMode.Single);
            var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).ToArray();
            var player = all.OfType<PlayerScript>().Single();
            bool playerNav = NavMesh.SamplePosition(player.transform.position, out var startHit, 3, NavMesh.AllAreas);
            NavMeshHit hit;
            log.AppendLine(m.missionId + " player " + player.transform.position + " nav=" + playerNav);
            foreach (var arrow in all.OfType<ArrowTrigger>().Where(a => Enumerable.Range(0,a.onTrigger.GetPersistentEventCount()).Any(i => a.onTrigger.GetPersistentMethodName(i)=="MissionComplete"))) {
                bool on = NavMesh.SamplePosition(arrow.transform.position,out hit,4,NavMesh.AllAreas);
                var path = new NavMeshPath(); bool route = playerNav && on && NavMesh.CalculatePath(startHit.position,hit.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete;
                log.AppendLine("  EXTRACT " + arrow.transform.position + " nav=" + on + " reachable=" + route);
            }
            foreach (var score in all.OfType<CustomScore>()) foreach (var go in score.customScore)
                if (go!=null) log.AppendLine("  ITEM " + go.name + " " + go.transform.position + " components=" + string.Join(",",go.GetComponents<Component>().Where(c=>c!=null).Select(c=>c.GetType().Name)) + " nav="+NavMesh.SamplePosition(go.transform.position,out hit,4,NavMesh.AllAreas));
            foreach (var follow in all.OfType<NpcFollow>()) log.AppendLine("  FOLLOW " + follow.name + " " + follow.transform.position);
        }
        Directory.CreateDirectory("Logs");File.WriteAllText("Logs/mission-design-path-baseline.txt",log.ToString());EditorApplication.Exit(0);
    }
    public static void InstallPilotsBatch()
    {
        try { Install("LTA_001"); Install("LTA_007"); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
    public static void ValidateInstallerIdempotence()
    {
        var log=new StringBuilder();
        foreach(string id in new[]{"LTA_001","LTA_007"}) {
            var definition=Resources.Load<MissionCatalog>(CampaignProgressionManager.CatalogResource).Find(id);
            byte[] before=File.ReadAllBytes(definition.scenePath);Install(id);Install(id);
            if(!before.SequenceEqual(File.ReadAllBytes(definition.scenePath)))throw new InvalidOperationException("Installer changed an already authored scene: "+id);
            using(var sha=SHA256.Create())log.AppendLine("PASS: existing "+id+" scene unchanged after two installer runs; SHA256 "+BitConverter.ToString(sha.ComputeHash(before)).Replace("-","").ToLowerInvariant());
        }
        Directory.CreateDirectory("Logs");File.WriteAllText("Logs/mission-design-installer-idempotence.txt",log.ToString());
    }
    [MenuItem("Tools/Lt. Ahmed/Mission Design/Install current pilot after audit")]
    public static void InstallCurrent()
    {
        var scene = SceneManager.GetActiveScene();
        var definition = Resources.Load<MissionCatalog>(CampaignProgressionManager.CatalogResource).ForScene(scene.path);
        if (definition == null || (definition.missionId != "LTA_001" && definition.missionId != "LTA_007")) throw new InvalidOperationException("Select an approved enabled pilot scene.");
        Install(definition.missionId);
    }
    static void Install(string id)
    {
        if (!File.Exists("Docs/MissionDesign_Audit.md")) throw new InvalidOperationException("Complete the before-change audit first.");
        var definition = Resources.Load<MissionCatalog>(CampaignProgressionManager.CatalogResource).Find(id);
        if (!definition.availableInRelease || !EditorBuildSettings.scenes.Any(s=>s.enabled&&s.path==definition.scenePath)) throw new InvalidOperationException("Disabled scenes are read-only.");
        var existing = SceneManager.GetSceneByPath(definition.scenePath);
        if (existing.IsValid() && existing.isLoaded && existing.isDirty) throw new InvalidOperationException("Refusing to overwrite a dirty scene.");
        var scene = existing.IsValid() && existing.isLoaded ? existing : EditorSceneManager.OpenScene(definition.scenePath, OpenSceneMode.Single);
        var all = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Component>(true)).ToArray();
        if (all.OfType<MissionFlowController>().Any()) { Debug.Log("Mission design already installed: "+id); return; }
        if(id=="LTA_007"&&(!all.OfType<PlayerJoystick>().Any()||!all.OfType<ObjectivePresentation>().Any()||!all.OfType<PlayerCameraOrbit>().Any()))
            throw new InvalidOperationException("Apply the explicit Voicebox HUD migration before installing this pilot.");
        var manager = all.OfType<GameManager>().Single(); var player = all.OfType<PlayerScript>().Single();
        var first = all.OfType<MissionObjective>().First(o=>o.Objectives.Contains("(1/2)"));
        var second = all.OfType<MissionObjective>().First(o=>o.Objectives.Contains("(2/2)"));
        var terminal = all.OfType<ArrowTrigger>().First(a=>Enumerable.Range(0,a.onTrigger.GetPersistentEventCount()).Any(i=>a.onTrigger.GetPersistentTarget(i)==manager&&a.onTrigger.GetPersistentMethodName(i)=="MissionComplete"));
        var root = new GameObject("Mission Design | "+id); var flow=root.AddComponent<MissionFlowController>();
        flow.manager=manager;flow.player=player;flow.extractionBriefing=second;manager.authoredMission=flow;
        var gate=terminal.gameObject.AddComponent<MissionExtractionGate>();gate.flow=flow;
        gate.beacon=terminal.GetComponentsInChildren<Renderer>(true).FirstOrDefault()?.gameObject;
        if(gate.beacon==terminal.gameObject)gate.beacon=null;
        flow.extraction=gate;terminal.enabled=false;
        foreach(var pickup in all.OfType<CustomScore>()) foreach(var go in pickup.customScore)
            if(go!=null) {
                foreach(var trigger in go.GetComponentsInChildren<ArrowTrigger>(true))trigger.enabled=false;
                foreach(var trigger in go.GetComponentsInChildren<TriggerEvent>(true))trigger.enabled=false;
            }
        if(id=="LTA_001") {
            var intel=CreateIntel(root.transform,player.transform.position+Vector3.forward*8, "Optional field notes");
            var optional=Presentation(root.transform,first,"Optional: Recover the field notes. Clearance orders remain in force.");
            flow.stages=new[]{new MissionStage{objectiveId="clear-island",condition=MissionCondition.GroupEliminated,presentation=first,actors=all.OfType<NPCController>().ToArray()},
                new MissionStage{objectiveId="field-notes",required=false,condition=MissionCondition.Interact,presentation=optional,destination=intel.transform,marker=intel,actionLabel="RECOVER"}};
            AddPaperHint(flow);
        } else {
            var score=all.OfType<CustomScore>().First(s=>s.customScore.Any(g=>g!=null));
            var source=score.customScore.First(g=>g!=null);
            var near=NavPoint(source.transform.position);
            var cache=CreateIntel(root.transform,near,"Intel cache — original");
            var backup=CreateIntel(root.transform,NavPoint(near+Vector3.right*8),"Intel cache — relocated");
            var approach=Presentation(root.transform,first,"Reach the warehouse intel cache. Three packages are required. Avoid patrols or use distractions.");
            var revised=Presentation(root.transform,first,"The cache has moved. Recover it at the alternate marker. Recover all three packages before extraction.");
            var authored = new System.Collections.Generic.List<MissionStage>{new MissionStage{objectiveId="reach-cache",condition=MissionCondition.Reach,presentation=approach,destination=cache.transform,marker=cache,radius=4},
                new MissionStage{objectiveId="original-intel",condition=MissionCondition.Interact,presentation=first,destination=cache.transform,prerequisites=new[]{"reach-cache"},marker=cache},
                new MissionStage{objectiveId="relocated-intel",condition=MissionCondition.Interact,presentation=revised,destination=backup.transform,prerequisites=new[]{"original-intel"},marker=backup,interactionCallbacks=source.GetComponents<TriggerEvent>()}};
            int ordinal=1;
            foreach(var package in score.customScore.Where(g=>g!=null&&g!=source)) {
                ordinal++;
                authored.Add(new MissionStage{objectiveId="warehouse-package-"+ordinal,condition=MissionCondition.Interact,
                    presentation=Presentation(root.transform,first,"Recover warehouse package "+ordinal+" of "+score.customScore.Length+". All marked packages are required."),
                    destination=package.transform,marker=package,radius=3.5f,interactionCallbacks=package.GetComponents<TriggerEvent>()});
            }
            flow.stages=authored.ToArray();
            var twist=root.AddComponent<MissionComplication>();twist.afterStageId="reach-cache";twist.supersededStageId="original-intel";twist.replacementStageId="relocated-intel";
            twist.disableObjects=new[]{cache};flow.complications=new[]{twist};
            // Original package visuals/events remain serialized, but the active interaction owns retrieval.
            source.SetActive(false);
            ConfigurePackageCounter(scene,score);
        }
        var prompt=root.AddComponent<MissionInteractionPrompt>();prompt.flow=flow;
        SuppressRetiredAbilityStarts(all.OfType<DialogueManager>());
        flow.ValidatePlan();
        EditorUtility.SetDirty(manager);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Directory.CreateDirectory("Logs");File.AppendAllText("Logs/mission-design-install.txt","Installed "+id+" in "+definition.scenePath+"\n");
    }
    public static void ValidateVoiceboxBatch() { BindPilotCallbacks(false); MissionDesignValidation.RunVoiceboxBatch(); }
    public static void ValidatePaperBatch()
    {
        FinalizePaperBindings();MissionDesignValidation.RunPaperBatch();
    }
    public static void FinalizePilotBindings()
    {
        FinalizePaperBindings();BindPilotCallbacks(false);
    }
    static void FinalizePaperBindings()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity");
        bool changed=AddPaperHint(UnityEngine.Object.FindFirstObjectByType<MissionFlowController>());
        if(SuppressRetiredAbilityStarts(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<DialogueManager>(true)))||changed) {
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
    }
    static bool AddPaperHint(MissionFlowController flow)
    {
        var first=flow.stages.Single(s=>s.objectiveId=="clear-island").presentation;
        const string longHint="\nLeft stick: move. Drag the right side: look.\nOptional: recover the field notes near your entry point.";
        const string shortHint="\nOptional: recover field notes near your entry point.";
        if(first.Objectives.Contains(longHint))first.Objectives=first.Objectives.Replace(longHint,shortHint);
        else if(!first.Objectives.Contains("Optional:"))first.Objectives+=shortHint;
        else return false;
        EditorUtility.SetDirty(first);return true;
    }
    static bool SuppressRetiredAbilityStarts(System.Collections.Generic.IEnumerable<DialogueManager> dialogues)
    {
        bool changed=false;
        foreach(var dialogue in dialogues) for(int i=0;i<dialogue.dialogueOnEnd.GetPersistentEventCount();i++) {
            var target=dialogue.dialogueOnEnd.GetPersistentTarget(i);
            bool retired=target is StealthAbility stealth&&stealth.stealthButton==null || target is RampageAbility rampage&&rampage.rampageButton==null;
            if(retired&&dialogue.dialogueOnEnd.GetPersistentMethodName(i)=="set_enabled"&&dialogue.dialogueOnEnd.GetPersistentListenerState(i)!=UnityEventCallState.Off) {
                dialogue.dialogueOnEnd.SetPersistentListenerState(i,UnityEventCallState.Off);
                EditorUtility.SetDirty(dialogue);changed=true;
            }
        }
        return changed;
    }
    public static void BindPilotCallbacksBatch() => BindPilotCallbacks(true);
    static void BindPilotCallbacks(bool exit)
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Voicebox Vale.unity");
        var flow=UnityEngine.Object.FindFirstObjectByType<MissionFlowController>();
        SuppressRetiredAbilityStarts(scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<DialogueManager>(true)));
        var approach=flow.stages.Single(s=>s.objectiveId=="reach-cache");
        if(approach.marker==null)approach.marker=approach.destination.gameObject;
        approach.presentation.Objectives="Reach the warehouse intel cache. Three packages are required. Avoid patrols or use distractions.";
        flow.stages.Single(s=>s.objectiveId=="relocated-intel").presentation.Objectives="The cache has moved. Recover it at the alternate marker. Recover all three packages before extraction.";
        var score=UnityEngine.Object.FindObjectsByType<CustomScore>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(s=>s.customScore.Length==3);
        ConfigurePackageCounter(scene,score);
        foreach(var stage in flow.stages.Where(s=>s.condition==MissionCondition.Interact&&s.objectiveId!="original-intel")) {
            int index=stage.objectiveId=="relocated-intel"?0:int.Parse(stage.objectiveId.Substring(stage.objectiveId.LastIndexOf('-')+1))-1;
            if(stage.interactionCallbacks.Length==0)stage.interactionCallbacks=score.customScore[index].GetComponents<TriggerEvent>();
        }
        EditorUtility.SetDirty(flow);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);if(exit)EditorApplication.Exit(0);
    }
    static void ConfigurePackageCounter(Scene scene,CustomScore score)
    {
        foreach(var kills in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<ScoreSystem>(true))) {
            if(kills.textScore==score.textScoreValue){kills.textScore=null;EditorUtility.SetDirty(kills);}
        }
        foreach(var label in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<TMPro.TMP_Text>(true)))
            if(label.text=="OPERATIVES"){label.text="PACKAGES";EditorUtility.SetDirty(label);}
    }
    static Vector3 NavPoint(Vector3 value)
    {
        if(!NavMesh.SamplePosition(value,out var hit,4,NavMesh.AllAreas))throw new InvalidOperationException("No nearby NavMesh at "+value);
        return hit.position;
    }
    static GameObject CreateIntel(Transform parent,Vector3 location,string name)
    {
        string path=AssetDatabase.FindAssets("MagazineFile_01 t:Prefab").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
        if(path==null)throw new InvalidOperationException("Existing licensed file prop not found.");
        var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        go.name=name;go.transform.SetParent(parent);go.transform.position=NavPoint(location)+Vector3.up*.2f;
        return go;
    }
    static MissionObjective Presentation(Transform parent,MissionObjective source,string text)
    {
        var go=new GameObject(text);go.transform.SetParent(parent);var objective=go.AddComponent<MissionObjective>();
        objective.Objectives=text;objective.objectiveText=source.objectiveText;objective.presentation=source.presentation;objective.timer=source.timer;
        objective.onStart=new UnityEvent();objective.onComplete=new UnityEvent();return objective;
    }
}
