using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using LtAhmed.Progression;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Timeline;
using UnityEngine.UI;

public static partial class GenesisReconstruction
{
    const string UsabilityEvidence=Evidence+"/usability-fixes";
    static bool usabilityTesting;
    static void UsabilityAudit()
    {
        Open();Directory.CreateDirectory(UsabilityEvidence);
        var health=All<PlayerHealth>().Single();var report=new StringBuilder();
        report.AppendLine("Health binding: "+(health.healthBhv==null?"MISSING":Hierarchy(health.healthBhv.transform)));
        foreach(var t in All<Transform>().Where(t=>t.name.Contains("Health")||t.name.Contains("Bar Canvas")))
            report.AppendLine(Hierarchy(t)+" activeSelf="+t.gameObject.activeSelf+" active="+t.gameObject.activeInHierarchy+" pos="+t.position);
        foreach(var b in All<Minimalist.Bar.UI.BarBhv>())report.AppendLine("BAR "+Hierarchy(b.transform)+" "+EditorJsonUtility.ToJson(b));
        if(health.healthBhv!=null)foreach(var t in health.healthBhv.GetComponentsInParent<Transform>(true))report.AppendLine("ANCESTOR "+Hierarchy(t)+" active="+t.gameObject.activeSelf);
        foreach(var path in new[]{"Assets/Animation/Cinematics/Head Nod.fbx","Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/H2H_Stealth_Idle.FBX"})
            foreach(var c in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())report.AppendLine("ANIM "+path+" "+c.name+" length="+c.length+" human="+c.isHumanMotion);
        var gate=All<MissionExtractionGate>().Single();report.AppendLine("EXIT "+gate.transform.position+" "+gate.GetComponent<Collider>().bounds);
        foreach(var c in health.GetComponentsInChildren<Collider>(true))report.AppendLine("PLAYER COLLIDER "+Hierarchy(c.transform)+" active="+c.gameObject.activeInHierarchy+" enabled="+c.enabled+" layer="+c.gameObject.layer+" gate collision ignored="+Physics.GetIgnoreLayerCollision(c.gameObject.layer,gate.gameObject.layer));
        foreach(var body in health.GetComponentsInChildren<Rigidbody>(true))report.AppendLine("PLAYER RIGIDBODY "+Hierarchy(body.transform)+" kinematic="+body.isKinematic);
        foreach(var c in All<Collider>().Where(c=>c.enabled&&!c.isTrigger&&c.gameObject.activeInHierarchy&&c.bounds.Intersects(new Bounds(new Vector3(0,1,16),new Vector3(8,2,10)))))report.AppendLine("EXIT COLLIDER "+Hierarchy(c.transform)+" "+c.bounds);
        File.WriteAllText(UsabilityEvidence+"/baseline-audit.txt",report.ToString());
        Capture("usability-fixes/before-checkpoint",new Vector3(12,17,33),new Vector3(0,0,14));
    }
    static void UsabilityFix()
    {
        Open();Directory.CreateDirectory(UsabilityEvidence);
        var cine=All<MissionCinematicController>().Single();var timeline=(TimelineAsset)cine.opening.playableAsset;
        var track=timeline.GetOutputTracks().OfType<AnimationTrack>().Single(t=>cine.opening.GetGenericBinding(t)==cine.playerActor);
        foreach(var clip in track.GetClips().Where(c=>c.start>=19).ToArray())track.DeleteClip(clip);
        track.name="Ahmed / approach, listen and acknowledge";
        GenesisMotion(track,"Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/H2H_Stealth_Idle.FBX",19.3,12.7);
        BuildGenesisHeadGestures(timeline,track);
        cine.actorStaging[0].yaw=AnimationCurve.Constant(0,32,180);
        cine.shots[3].name="04 / Ahmed acknowledges with a nod";
        foreach(var shot in timeline.GetOutputTracks().OfType<CinemachineTrack>().Single().GetClips().Where(c=>c.start==20))shot.displayName=cine.shots[3].name;
        RestoreGenesisHealthHud(cine.player.GetComponent<PlayerHealth>());
        BuildGenesisExtractionBeacon(All<MissionExtractionGate>().Single());
        EditorUtility.SetDirty(timeline);Save();CampaignValidate();
        Capture("usability-fixes/after-checkpoint",new Vector3(12,17,33),new Vector3(0,0,14));
    }
    static void BuildGenesisHeadGestures(TimelineAsset timeline,AnimationTrack body)
    {
        foreach(var track in body.GetChildTracks().ToArray())timeline.DeleteTrack(track);
        var mask=AssetDatabase.LoadAssetAtPath<AvatarMask>(Folder+"/GenesisHeadOnly.mask");
        if(mask==null){mask=new AvatarMask();AssetDatabase.CreateAsset(mask,Folder+"/GenesisHeadOnly.mask");}
        for(int i=0;i<(int)AvatarMaskBodyPart.LastBodyPart;i++)mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i,i==(int)AvatarMaskBodyPart.Head);
        mask.transformCount=0;EditorUtility.SetDirty(mask);
        var gestures=timeline.CreateTrack<AnimationTrack>(body,"Head only / listen and acknowledge report order");gestures.avatarMask=mask;gestures.applyAvatarMask=true;
        var nod=AssetDatabase.LoadAllAssetsAtPath("Assets/Animation/Cinematics/Head Nod.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
        Require(nod.isHumanMotion,"Existing Head Nod must retarget to the selected humanoid.");
        foreach(var start in new[]{20.2,23.3}) {
            var c=gestures.CreateClip(nod);c.start=start;c.duration=nod.length;c.easeInDuration=.3;c.easeOutDuration=.4;c.displayName="Acknowledge / head and neck only";
            var asset=(AnimationPlayableAsset)c.asset;asset.loop=AnimationPlayableAsset.LoopMode.Off;asset.applyFootIK=false;asset.removeStartOffset=true;
        }
    }
    static void RestoreGenesisHealthHud(PlayerHealth health)
    {
        var container=All<RectTransform>().Single(t=>t.name=="HealthContainer"&&t.parent.name=="TopContainer");
        foreach(var obsolete in container.GetComponents<MonoBehaviour>().Where(c=>c!=null&&c.GetType().Name=="MissionHealthDisplay"))Object.DestroyImmediate(obsolete);
        container.gameObject.SetActive(false);
        var world=health.GetComponentsInChildren<Minimalist.Bar.UI.BarCanvasBhv>(true).Single();
        var canvas=world.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=Camera.main;canvas.enabled=true;
        world.transform.position=health.transform.position+Vector3.up*(CharacterVisualScale.GameplayHeight+.45f);
        world.transform.rotation=Camera.main.transform.rotation;
        world.gameObject.SetActive(true);
        var bar=world.GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true);bar.gameObject.SetActive(true);
        ((RectTransform)bar.transform).anchoredPosition3D=Vector3.zero;
        foreach(var subscriber in world.GetComponentsInChildren<Minimalist.Bar.UI.QuantitySubscriberBhv>(true)) {
            var serialized=new SerializedObject(subscriber);serialized.FindProperty("_quantity").objectReferenceValue=health.healthBhv;serialized.ApplyModifiedPropertiesWithoutUndo();
            subscriber.SendMessage("OnValidate",SendMessageOptions.DontRequireReceiver);
        }
        health.healthBhv.MinimumAmount=0;health.healthBhv.MaximumAmount=health.maxHealth;health.healthBhv.Amount=health.health;
        foreach(var fill in world.GetComponentsInChildren<Minimalist.Bar.UI.FillableBhv>(true))fill.UpdateFill(health.healthBhv.FillAmount);
        foreach(var graphic in world.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
    }
    static void BuildGenesisExtractionBeacon(MissionExtractionGate gate)
    {
        gate.transform.position=new Vector3(0,.8f,16);gate.GetComponent<BoxCollider>().size=new Vector3(6,3,5);
        // NavMeshAgent-driven actors need a physics body on one side of the trigger pair.
        var physicsBody=gate.GetComponent<Rigidbody>();if(physicsBody==null)physicsBody=gate.gameObject.AddComponent<Rigidbody>();physicsBody.isKinematic=true;physicsBody.useGravity=false;
        var oldBeacon=gate.beacon;
        if(oldBeacon!=null&&oldBeacon.name=="Extraction / pulsing checkpoint marker"){Object.DestroyImmediate(oldBeacon);oldBeacon=null;}
        var root=Group("Extraction / pulsing checkpoint marker",gate.transform);root.position=new Vector3(0,.12f,16);root.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
        if(oldBeacon==null)oldBeacon=Prop("SM_Prop_Light_Portable_01",root,new Vector3(3.2f,0,16),180,.7f,false);
        else{oldBeacon.transform.SetParent(root,true);oldBeacon.transform.position=new Vector3(3.2f,0,16);}
        var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/GenesisExtractionMarker.mat");
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));AssetDatabase.CreateAsset(material,Folder+"/GenesisExtractionMarker.mat");}
        material.SetColor("_BaseColor",gate.beaconColor);material.SetFloat("_Cull",0);EditorUtility.SetDirty(material);
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/GenesisExtractionRing.asset");
        if(mesh==null){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,Folder+"/GenesisExtractionRing.asset");}else mesh.Clear();
        var vertices=new System.Collections.Generic.List<Vector3>();var triangles=new System.Collections.Generic.List<int>();
        const int segments=48;
        for(int i=0;i<segments;i++) {
            float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;int n=vertices.Count;
            vertices.Add(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*2.4f);vertices.Add(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*2.18f);
            vertices.Add(new Vector3(Mathf.Cos(b),0,Mathf.Sin(b))*2.4f);vertices.Add(new Vector3(Mathf.Cos(b),0,Mathf.Sin(b))*2.18f);
            triangles.AddRange(new[]{n,n+2,n+1,n+1,n+2,n+3});
        }
        mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        var ring=Group("Visible ground extraction zone",root);ring.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var ringRenderer=ring.gameObject.AddComponent<MeshRenderer>();ringRenderer.sharedMaterial=material;ringRenderer.shadowCastingMode=ShadowCastingMode.Off;ringRenderer.receiveShadows=false;
        var title=new GameObject("EXTRACT / face gameplay camera",typeof(RectTransform),typeof(TextMeshPro));title.transform.SetParent(root,false);title.transform.position=new Vector3(0,2.8f,16);title.transform.rotation=Camera.main.transform.rotation;
        var text=title.GetComponent<TextMeshPro>();text.font=gate.flow.stages[0].presentation.objectiveText.font;text.text="EXTRACT\n<size=55%>CHECKPOINT EXIT</size>";text.fontSize=8;text.alignment=TextAlignmentOptions.Center;text.color=new Color(.65f,1,.8f);text.rectTransform.sizeDelta=new Vector2(8,2);text.textWrappingMode=TextWrappingModes.NoWrap;
        title.AddComponent<Billboard>().SetTargetCamera(Camera.main);
        var lamp=Group("Blinking exit signal / no shadows",root);lamp.position=new Vector3(0,2,16);var light=lamp.gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=gate.beaconColor;light.intensity=2;light.range=7;light.shadows=LightShadows.None;
        gate.beacon=root.gameObject;gate.beaconLight=light;gate.pulseBeacon=true;gate.pulsePeriod=1.4f;gate.markerRenderers=new Renderer[]{ringRenderer,text.GetComponent<Renderer>()};
        gate.flow.extractionBriefing.Objectives="Report recovered: D-17 exchange scheduled at first light, WINDPIPE SURREAL. Return to the blinking green EXTRACT marker at the front communications checkpoint. Walk into the circle to leave.";
        root.gameObject.SetActive(false);
    }
    static void UsabilityPlaytest(){CampaignValidate();Directory.CreateDirectory(UsabilityEvidence);File.Delete(UsabilityEvidence+"/playtest.result");campaignTesting=false;usabilityTesting=true;Playtest();}
    static void UsabilityCapture(string name,int width=1600,int height=900)=>RuntimeCapture("usability-fixes/"+name,width,height);
    static IEnumerator WalkGenesis(PlayerScript player,Vector3 target,bool extracting=false)
    {
        var agent=player.GetComponent<UnityEngine.AI.NavMeshAgent>();
        Require(UnityEngine.AI.NavMesh.SamplePosition(target,out var hit,1,UnityEngine.AI.NavMesh.AllAreas),"Walk target lies on navigation");
        agent.isStopped=false;Require(agent.SetDestination(hit.position),"Walk destination accepted");float until=Time.time+75;
        while(Time.time<until&&!All<GameManager>().Single().MissionEnded&&(agent.pathPending||Vector2.Distance(new Vector2(player.transform.position.x,player.transform.position.z),new Vector2(hit.position.x,hit.position.z))>.6f))yield return null;
        Check(Time.time<until&&(extracting?All<GameManager>().Single().MissionSucceeded:!All<GameManager>().Single().MissionEnded),extracting?"Walking into the checkpoint automatically completes extraction":"Continuous movement reaches checkpoint approach at "+target);
        if(agent.enabled&&agent.isOnNavMesh)agent.ResetPath();
    }
    static IEnumerator UsabilityScenario()
    {
        yield return Wait(.5f);SeedGenesisValidation();yield return ReloadGenesis();
        var manager=All<GameManager>().Single();var flow=manager.authoredMission;var cine=manager.missionCinematic;var player=flow.player;var health=player.GetComponent<PlayerHealth>();var display=All<PlayerHealth>().Single().GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true);var gate=flow.extraction;
        Check(display.gameObject.activeInHierarchy&&!display.GetComponentInParent<Canvas>().enabled,"Player world health canvas is suppressed during opening");
        Check(display.Quantity==health.healthBhv&&display.transform.IsChildOf(player.transform)&&display.GetComponentInParent<Canvas>().renderMode==RenderMode.WorldSpace,"Existing Player world bar subscribes to PlayerHealth quantity");
        Check(!All<RectTransform>().Single(t=>t.name=="HealthContainer"&&t.parent.name=="TopContainer").gameObject.activeSelf,"Screen health container stays disabled");
        Check(!gate.Available&&!gate.beacon.activeSelf,"Exit marker stays hidden before evidence recovery");
        var timeline=(TimelineAsset)cine.opening.playableAsset;var body=timeline.GetOutputTracks().OfType<AnimationTrack>().Single(t=>cine.opening.GetGenericBinding(t)==cine.playerActor);
        var head=body.GetChildTracks().OfType<AnimationTrack>().Single();
        Check(head.applyAvatarMask&&head.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Head)&&!head.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Body)&&!head.avatarMask.GetHumanoidBodyPartActive(AvatarMaskBodyPart.Root),"Nod track animates head/neck without body or root");
        Check(head.GetClips().All(c=>((AnimationPlayableAsset)c.asset).loop==AnimationPlayableAsset.LoopMode.Off)&&!body.GetClips().Any(c=>((AnimationPlayableAsset)c.asset).clip.name.Contains("Turn")),"Reaction contains no turn clip and nods do not loop");
        Quaternion firstHead=Quaternion.identity,firstHips=Quaternion.identity;float headMotion=0,hipMotion=0,rootMotion=0;bool sampled=false;int pictures=0;
        while(cine.IsBlockingGameplay) {
            if(cine.opening.time>=20.2&&cine.opening.time<26) {
                var actor=cine.playerActor;var h=actor.GetBoneTransform(HumanBodyBones.Head);var chest=actor.GetBoneTransform(HumanBodyBones.Chest);var hips=actor.GetBoneTransform(HumanBodyBones.Hips);
                var localHead=Quaternion.Inverse(chest.rotation)*h.rotation;var localHips=Quaternion.Inverse(actor.transform.rotation)*hips.rotation;
                if(!sampled){firstHead=localHead;firstHips=localHips;sampled=true;}
                headMotion=Mathf.Max(headMotion,Quaternion.Angle(firstHead,localHead));hipMotion=Mathf.Max(hipMotion,Quaternion.Angle(firstHips,localHips));rootMotion=Mathf.Max(rootMotion,Quaternion.Angle(actor.transform.rotation,Quaternion.Euler(0,180,0)));
                if(pictures==0&&cine.opening.time>=20.7){UsabilityCapture("reaction-ahmed");pictures++;}
                if(pictures==1&&cine.opening.time>=24.3){UsabilityCapture("reaction-commander");pictures++;}
            }
            yield return null;
        }
        validation.AppendLine("REACTION: selected="+player.GetComponent<CharacterActivator>().ActiveCharacter.id+"; head range="+headMotion.ToString("F2")+"°; hips range="+hipMotion.ToString("F2")+"°; root yaw error="+rootMotion.ToString("F3")+"°.");
        Check(sampled&&headMotion>3&&hipMotion<20&&rootMotion<.2f,"Natural reaction visibly nods while the crouched body remains steady");
        yield return Wait(.5f);SuspendGenesisGuards();
        Check(cine.RestoreCount==1&&player.CanAcceptGameplayInput&&display.GetComponentInParent<Canvas>().enabled&&display.IsActive,"Natural handoff restores the Player world health bar and controls");
        health.TakeDamage(25);yield return Wait(.5f);Check(Mathf.Abs(display.GetComponentInChildren<Minimalist.Bar.UI.MainFillBhv>().FillAmount-.75f)<.001f,"Health bar responds to damage (75%)");Check(display.GetComponentInChildren<Image>().canvasRenderer.GetAlpha()>0,"World health artwork has visible opacity");UsabilityCapture("world-health-75-percent");UsabilityCapture("world-health-tablet",1200,900);
        health.UpdateHealth(25);yield return Wait(.8f);Check(Mathf.Abs(display.GetComponentInChildren<Minimalist.Bar.UI.MainFillBhv>().FillAmount-1)<.001f,"Health bar responds to healing (100%)");
        bool originalMovement=player.enableClickToMove;player.SetClickToMove(true);WarpGenesis(player,new Vector3(0,0,8));yield return WalkGenesis(player,gate.transform.position);
        Check(!manager.MissionEnded&&!gate.beacon.activeSelf,"Entering the physical exit early cannot finish the mission");
        InteractGenesis(flow,"workstation");InteractGenesis(flow,"severed-lead");InteractGenesis(flow,"operative-log");flow.closing?.Skip();yield return Wait(.3f);
        Check(gate.Available&&gate.beacon.activeInHierarchy&&gate.markerRenderers.All(r=>r.enabled),"Report recovery enables a visible world extraction marker");
        float min=100,max=0,end=Time.time+1.6f;while(Time.time<end){min=Mathf.Min(min,gate.beaconLight.intensity);max=Mathf.Max(max,gate.beaconLight.intensity);yield return null;}
        Check(max-min>1.4f,"Extraction beacon visibly pulses over its 1.4-second cycle");
        Check(gate.beacon.GetComponentsInChildren<Collider>(true).All(c=>!c.enabled),"Extraction decoration cannot block the player's approach");
        yield return WalkGenesis(player,new Vector3(0,0,8));yield return Wait(.4f);UsabilityCapture("extraction-approach");
        Check(gate.markerRenderers.All(r=>GeometryUtility.TestPlanesAABB(GeometryUtility.CalculateFrustumPlanes(Camera.main),r.bounds)),"Ground ring and EXTRACT label are inside the gameplay camera view on approach");
        yield return WalkGenesis(player,gate.transform.position,true);yield return Wait(.7f);
        Check(manager.SuccessSaved&&manager.missionMastery.Nonlethal&&manager.Session.Result.eliminations==0,"Physical walk-in extraction saves a nonlethal clear");
        UsabilityCapture("extraction-complete");
        yield return ReloadGenesis();manager=All<GameManager>().Single();flow=manager.authoredMission;cine=manager.missionCinematic;player=flow.player;display=All<PlayerHealth>().Single().GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true);gate=flow.extraction;
        // Explicitly exercise an armored catalog rig without changing saved equipment or purchases.
        var armored=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters.Single(c=>c.id=="rook");
        cine.playerActor=MissionCinematicCharacter.Bind(cine.opening,cine.playerActor,armored,cine.actorStaging,cine.shotStaging,cine.GetComponentsInChildren<MissionCinematicWorldAction>(true));
        cine.opening.time=20;cine.opening.Evaluate();cine.EvaluateStaging();
        firstHead=Quaternion.identity;sampled=false;headMotion=0;rootMotion=0;
        while(cine.opening.time<25.7) {
            var actor=cine.playerActor;var localHead=Quaternion.Inverse(actor.GetBoneTransform(HumanBodyBones.Chest).rotation)*actor.GetBoneTransform(HumanBodyBones.Head).rotation;
            if(!sampled){firstHead=localHead;sampled=true;}
            headMotion=Mathf.Max(headMotion,Quaternion.Angle(firstHead,localHead));rootMotion=Mathf.Max(rootMotion,Quaternion.Angle(actor.transform.rotation,Quaternion.Euler(0,180,0)));
            if(cine.opening.time>=24.3&&pictures==2){UsabilityCapture("reaction-armored-rook");pictures++;}
            yield return null;
        }
        Check(headMotion>3&&rootMotion<.2f,"Armored ROOK also nods with a fixed body heading");
        cine.Skip();cine.Skip();yield return Wait(.5f);SuspendGenesisGuards();
        Check(cine.RestoreCount==1&&display.IsActive&&display.GetComponentInParent<Canvas>().enabled,"Repeated skip restores health HUD once");
        Check(!gate.Available&&!gate.beacon.activeSelf&&flow.State("operative-log")==ObjectiveState.Inactive,"Replay resets extraction marker and evidence");
        InteractGenesis(flow,"severed-lead");InteractGenesis(flow,"workstation");InteractGenesis(flow,"personal-note");InteractGenesis(flow,"operative-log");flow.closing?.Skip();yield return Wait(.3f);
        Check(manager.missionMastery.AllEvidence&&manager.missionMastery.ClueOrder=="severed-lead → workstation","Reverse clue order and all-evidence mastery remain valid");
        player.SetClickToMove(true);yield return WalkGenesis(player,new Vector3(0,0,8));yield return Wait(.3f);UsabilityCapture("extraction-all-evidence");yield return WalkGenesis(player,gate.transform.position,true);yield return Wait(.3f);
        Check(manager.SuccessSaved&&CampaignProgressionManager.Current.CanLaunch("LTA_003"),"All-evidence walk-in clear preserves campaign handoff");
        yield return ReloadGenesis();manager=All<GameManager>().Single();cine=manager.missionCinematic;cine.Skip();yield return Wait(.4f);SuspendGenesisGuards();
        display=All<PlayerHealth>().Single().GetComponentInChildren<Minimalist.Bar.UI.BarBhv>(true);Check(display.IsActive&&Mathf.Abs(display.GetComponentInChildren<Minimalist.Bar.UI.MainFillBhv>().FillAmount-1)<.001f&&!manager.authoredMission.extraction.Available,"Fresh retry restores full health and keeps extraction locked");
        manager.authoredMission.player.SetClickToMove(originalMovement);
        Check(errors.Count==0,"No game-script errors in the exercised fixes");
    }
}
