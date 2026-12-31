using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Playables;
using Object=UnityEngine.Object;

// The fight outside the fence that opens VEILED SURGE, and its play test.
public static partial class VeiledReconstruction
{
    static readonly Vector3 FightAt=new Vector3(-15,0,11);
    internal static AnimationClip MotionOf(RuntimeAnimatorController source,string state)
    {
        while(source is AnimatorOverrideController over)source=over.runtimeAnimatorController;IEnumerable<ChildAnimatorState> States(AnimatorStateMachine m)=>m.states.Concat(m.stateMachines.SelectMany(s=>States(s.stateMachine)));
        var clip=States(((AnimatorController)source).layers[0].stateMachine).Where(s=>s.state.name==state).Select(s=>s.state.motion).OfType<AnimationClip>().FirstOrDefault();Require(clip!=null&&clip.isHumanMotion,"Paired move "+state);assets.Add(AssetDatabase.GetAssetPath(clip));return clip;
    }
    static void BuildFight(Transform root,MissionCinematicController cine)
    {
        var go=Group("Opening fight / three guards outside the fence",root);var fight=go.gameObject.AddComponent<OpeningFight>();var stage=Group("Staged fighters",go);fight.stage=stage.gameObject;fight.at=new Vector3(FightAt.x,0,FightAt.z);
        var roster=Resources.Load<EnemyModelCatalog>(EnemyModelCatalog.ResourcePath);var settings=Resources.Load<SecondaryTakedowns>("SecondaryTakedowns");var mine=cine.player.GetComponentInChildren<Animator>(true).runtimeAnimatorController;var theirs=cine.guards[0].GetComponent<Animator>().runtimeAnimatorController;
        OpeningFight.Fighter Man(string model,float far)
        {
            var entry=roster.models.Single(m=>m.id==model);var g=(GameObject)PrefabUtility.InstantiatePrefab(entry.model,stage);g.name="Guard / "+model;assets.Add(AssetDatabase.GetAssetPath(entry.model));var a=g.GetComponentInChildren<Animator>(true);Require(a!=null&&a.isHuman,"Humanoid guard "+model);
            a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;CharacterVisualScale.FitStanding(g.transform,a,g.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;foreach(var t in g.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
            return new OpeningFight.Fighter{animator=a,pace=Pace(a,Sprint)*a.humanScale*a.transform.lossyScale.y,far=far};
        }
        AnimationClip Take(string path){var c=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(q=>!q.name.StartsWith("__preview__"));Require(c!=null&&c.isHumanMotion,"Human move "+path);assets.Add(path);return c;}
        SecondaryTakedowns.Move Move(string name)=>settings.moves.Single(m=>m.pair.displayName==name);AudioClip Sound(string id)=>settings.moves.SelectMany(m=>m.sounds).First(q=>AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(q.clip)).StartsWith(id)).clip;
        OpeningFight.Beat Strike(string move,int guard,bool button,float from,float open,float hit,float land,float to,float yaw,float round,float away,float high,float view,float speed)
        {
            var m=Move(move);return new OpeningFight.Beat{name=move,kind=OpeningFight.Kind.Strike,guard=guard,button=button,mine=MotionOf(mine,m.pair.attackerState),theirs=MotionOf(theirs,m.pair.victimState),distance=m.pair.attackerOffset.z,sounds=m.sounds,from=from,open=open,hit=hit,land=land,to=to,yaw=yaw,round=round,away=away,high=high,view=view,speed=speed,window=.75f};
        }
        fight.guards=new[]{Man("taliban",0),Man("faceoff",11),Man("bigman",24)};fight.run=Take(Sprint);fight.runUp=4;fight.runPace=Pace(fight.guards[0].animator,Sprint);fight.words=cine.subtitle;fight.hint="Press STRIKE as soon as it lights up. Keep HOLD pressed until the ring is full.\nMiss one, and the mission fails.";
        SecondaryTakedowns.SoundCue Cue(string id,float at,float loud=1)=>new SecondaryTakedowns.SoundCue{clip=Sound(id),phase=at,volume=loud};const string Whoosh="be6fd32c",Thud="37ae4a0b",Cloth="0d7237d9";
        var punch=new OpeningFight.Beat{name="Punches",kind=OpeningFight.Kind.Struck,guard=0,mine=Take(Folder+"/AS_AB_T_TriplePunch_React.fbx"),theirs=Take(Folder+"/AS_AB_T_TriplePunch.fbx"),distance=PunchFar,from=PunchFrom,open=PunchBlows[0],hit=PunchBlows[1],land=1,to=PunchTo,blows=PunchBlows,drives=new[]{1f,-1f},yaw=0,round=-78,away=6,high=1.6f,view=40,speed=1.2f,sounds=PunchBlows.SelectMany(b=>new[]{Cue(Whoosh,b-.045f),Cue(Thud,b)}).ToArray()};
        // One unbroken move: a kick spins him round, the player runs up behind, gets an arm round his neck and holds on until he goes limp.
        const string Choke="Assets/StealthFinishers_Knife_and_Hand/Animations/H2H_Stealth/Paired_H2H_Stealth_SleeperChoke_Fast_";
        var turn=new OpeningFight.Beat{name="Kick and turn",kind=OpeningFight.Kind.Strike,guard=1,mine=Take(Folder+"/AS_AB_T_LaunchSlam.fbx"),theirs=Take(Folder+"/AS_AB_T_LaunchSlam_React.fbx"),distance=2.45f,from=.06f,open=.10f,hit=.145f,land=.335f,to=.335f,yaw=180,round=98,away=7,high=1.6f,view=40,speed=1.08f,sounds=new[]{Cue(Whoosh,.10f),Cue(Thud,.145f),Cue(Cloth,.29f)}};
        var grip=new OpeningFight.Beat{name="Choke",kind=OpeningFight.Kind.Grapple,guard=1,button=true,joined=true,mine=Take(Choke+"Att.FBX"),theirs=Take(Choke+"Vic.FBX"),behind=true,distance=.7f,from=.03f,open=.13f,hit=.62f,land=.86f,to=.90f,yaw=180,round=98,away=5.2f,high=1.8f,view=36,speed=1.45f,window=1.45f,sounds=new[]{Cue(Cloth,.05f),Cue(Cloth,.14f),Cue(Cloth,.34f,.7f),Cue(Cloth,.5f,.7f),Cue(Thud,.86f)}};
        // He is hit first and answers; the second is choked; the third runs into the last move.
        fight.beats=new[]{punch,Strike("Spin Kick",0,true,.27f,.43f,.49f,.66f,.78f,0,-90,6.8f,1.5f,42,1.25f),turn,grip,Strike("Double Knee",2,true,.04f,.38f,.455f,.68f,.98f,20,-150,6.8f,1.7f,44,1.15f)};
        // Whoever misses a button gets the spin kick from the guard instead.
        {var m=Move("Spin Kick");fight.lost=Enumerable.Range(0,3).Select(k=>new OpeningFight.Beat{name="Struck down",kind=OpeningFight.Kind.Struck,guard=k,joined=true,mine=MotionOf(theirs,m.pair.victimState),theirs=MotionOf(mine,m.pair.attackerState),distance=m.pair.attackerOffset.z,sounds=m.sounds,from=.36f,open=.44f,hit=.49f,land=.66f,to=.94f,speed=1.2f}).ToArray();}
        foreach(var b in fight.beats.Concat(fight.lost))b.guardHeight=HeightThrough(fight.guards[b.guard].animator,b.theirs);
        fight.hidden=HidingPlaces.SelectMany((_,i)=>new[]{Named("BodyHide - 0"+(i+1)),Named("Concealment for BodyHide - 0"+(i+1))}).SelectMany(t=>t.GetComponentsInChildren<Renderer>(true)).ToArray();
        var fill=Lamp("Fill light / only in this scene",FightAt+new Vector3(-3.4f,4.2f,0),new Color(1,.78f,.54f),26,13);fill.transform.SetParent(stage,true);Lively(fight,stage);stage.gameObject.SetActive(false);cine.fight=fight;
        File_Fight(fight.Longest);foreach(var b in fight.beats)System.IO.File.AppendAllText(Evidence+"/fight.txt",b.name+": "+b.mine.length.ToString("F2")+" / "+b.theirs.length.ToString("F2")+" s of clip, takes "+(b.Before+b.Middle+b.After).ToString("F2")+"\n");System.IO.File.AppendAllText(Evidence+"/fight.txt","The run before it: "+fight.runUp.ToString("F1")+" s\n");Require(fight.Longest<9.8f,"The fight stays short: "+fight.Longest.ToString("F2"));
    }
    // How high this guard has to be carried through a move, so that his real body just touches the floor: standing, falling and lying.
    internal static AnimationCurve HeightThrough(Animator who,AnimationClip clip,bool thrown=false)
    {
        const int n=120;var copy=Object.Instantiate(who.gameObject);copy.SetActive(true);var a=copy.GetComponent<Animator>();a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;copy.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
        var graph=UnityEngine.Playables.PlayableGraph.Create("Height");graph.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual);var play=UnityEngine.Animations.AnimationClipPlayable.Create(graph,clip);play.SetApplyFootIK(false);play.SetApplyPlayableIK(false);UnityEngine.Animations.AnimationPlayableOutput.Create(graph,"Height",a).SetSourcePlayable(play);
        var keys=new Keyframe[n+1];float stand=0;try{for(int i=0;i<=n;i++){float at=i/(float)n;UnityEngine.Playables.PlayableExtensions.SetTime(play,Mathf.Min(at,.999f)*clip.length);graph.Evaluate();float low=OpeningFight.Skin-Gap(a,0);if(i==0)stand=low;float lies=Mathf.InverseLerp(1.0f,.6f,a.GetBoneTransform(HumanBodyBones.Hips).position.y+low);/* a body high in the air is not lying */if(thrown)lies*=Mathf.InverseLerp(stand-.6f,stand-.2f,low);keys[i]=new Keyframe(at,Mathf.Lerp(Mathf.Max(stand,low),low,lies));}}
        finally{graph.Destroy();Object.DestroyImmediate(copy);}
        var curve=new AnimationCurve(keys);for(int i=0;i<=n;i++)AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.Linear);for(int i=0;i<=n;i++)AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.Linear);return curve;
    }
    internal static readonly float[] PunchBlows={.217f,.333f};const float PunchFar=2.84f,PunchFrom=.0f,PunchTo=.48f;
    // Everything painted or laid on the ground hung up to seven centimetres above it, and hid boots to the ankle. A third of that is enough.
    static void Flatten()
    {
        int n=0;foreach(var r in environment.GetComponentsInChildren<Renderer>(true)){var b=r.bounds;if(b.size.y>.1f||b.max.y>.1f||b.max.y<.003f||b.min.y<-.001f)continue;var t=r.transform;var p=t.position;t.position=new Vector3(p.x,p.y*.33f,p.z);if(Mathf.Abs(t.up.y)>.99f){var k=t.localScale;t.localScale=new Vector3(k.x,k.y*.33f,k.z);}n++;}
        System.IO.File.WriteAllText(Evidence+"/flattened.txt",n+" flat pieces lowered\n");
    }
    static void File_Fight(float seconds)=>System.IO.File.WriteAllText(Evidence+"/fight.txt","Longest opening fight: "+seconds.ToString("F2")+" s\n");

    // What a guard sees is drawn on the small and the large map, and nowhere in the game picture.
    static IEnumerator MapTest()
    {
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.6f);var (m,f,w,p,c)=Now();w.lookouts.enabled=false;var sights=w.lookouts.guards.Where(g=>g.gameObject.activeInHierarchy).Select(g=>g.GetComponent<FieldOfView>()).ToArray();foreach(var v in sights){v.enabled=true;v.fovMesh.gameObject.SetActive(true);}yield return Wait(.3f);var small=Object.FindFirstObjectByType<MinimapFollow>().GetComponent<Camera>();
        Check(sights.Length>=6,"Guards who look round: "+sights.Length);Check(sights.All(v=>v.fovMesh.gameObject.layer==TacticalMapRendering.Layer),"What they see is on the map layer");
        Check(Camera.allCameras.Where(q=>q!=small).All(q=>(q.cullingMask&1<<TacticalMapRendering.Layer)==0),"No game camera draws it");Check((small.cullingMask&1<<TacticalMapRendering.Layer)!=0,"The minimap does");
        var near=sights.OrderBy(v=>Flat(v.transform.position,p.transform.position)).First();yield return Warp(p,near.transform.position-near.transform.forward*7);yield return Wait(.5f);
        var frame=near.fovMesh.GetComponent<Renderer>().bounds;Check(frame.max.y<small.transform.position.y&&frame.size.x*frame.size.z>1,"The area lies below the map camera: "+frame);Check(Mathf.Abs(small.orthographicSize-MinimapFollow.Reach)<.1f,"The minimap reaches "+MinimapFollow.Reach+" m");RuntimeCapture("map-small");yield return Wait(.3f);
        var map=small.GetComponent<TacticalMapView>();map.Open();yield return null;yield return null;Check(map.IsOpen&&map.MapGraphic.sights.Count==map.MapGraphic.guards.Count(),"The large map shows what each of "+map.MapGraphic.guards.Count+" guards sees");RuntimeCapture("map-large");yield return null;map.Close();yield return null;Check(!map.IsOpen,"Closed again");
    }

    // Plays the fight the way a person does, for tests that are about something else.
    static void Fights(OpeningFight fight){if(fight==null||!fight.Running)return;fight.Holding=fight.Open&&fight.beats[fight.Index].kind==OpeningFight.Kind.Grapple;if(fight.Open)fight.Press();}
    // Played to the end; the first STRIKE missed; HOLD let go. The last two must end the mission, and a retry begins the fight again.
    static IEnumerator FightTest(string id)
    {
        int routes=VeiledSite.RoutesTaken;try{
        Cast(id);
        // Once without pictures: a picture halts the game, so only this run tells how long the fight takes and how smoothly it runs.
        {
            yield return Reload();var fight=Now().m.missionCinematic.fight;var ran=new List<float>();var fought=new List<float>();int frames=0;while(fight.Rushing){if(frames++>20)ran.Add(Time.unscaledDeltaTime*1000);yield return null;}
            while(fight.Running&&!fight.Losing){fought.Add(Time.unscaledDeltaTime*1000);var b=fight.beats[fight.Index];if(fight.Open){if(b.kind==OpeningFight.Kind.Grapple)fight.Holding=fight.Phase>Mathf.Lerp(b.open,b.Late,.25f);else if(fight.Phase>Mathf.Lerp(b.open,b.Late,.6f))fight.Press();}else fight.Holding=false;yield return null;}
            string Times(List<float> l){l.Sort();return l[l.Count/2].ToString("F1")+" ms, slowest "+l[^1].ToString("F0")+" ms";}validation.AppendLine("INFO: frames while running "+Times(ran)+"; while fighting "+Times(fought));
            Check(fight.Hits==3&&!fight.Lost&&fight.Seconds<9.4f,"The fight itself takes "+fight.Seconds.ToString("F1")+" s after "+fight.runUp.ToString("F1")+" s of running");
        }
        // As the Unity Recorder films it: a fixed step for every frame, and frames that take far longer to draw than they last.
        try
        {
            yield return Reload();Time.captureDeltaTime=1f/30;var fight=Now().m.missionCinematic.fight;float clock=0,most=0;int run=0,all=0;while(fight.Rushing){if(fight.Rushed>0)run++;System.Threading.Thread.Sleep(60);yield return null;}
            clock=fight.Seconds;while(fight.Running&&!fight.Losing){var b=fight.beats[fight.Index];if(fight.Open){if(b.kind==OpeningFight.Kind.Grapple)fight.Holding=fight.Phase>Mathf.Lerp(b.open,b.Late,.25f);else if(fight.Phase>Mathf.Lerp(b.open,b.Late,.6f))fight.Press();}else fight.Holding=false;System.Threading.Thread.Sleep(60);yield return null;all++;most=Mathf.Max(most,fight.Seconds-clock);clock=fight.Seconds;}
            Check(fight.Landings.Count==2&&fight.Landings.Max()<.06f,"Punches on film: "+string.Join(" and ",fight.Landings.Select(q=>q.ToString("F2")))+" m from the jaw");Check(!fight.Lost&&most<.035f&&run/30f>fight.runUp-.2f&&run/30f<fight.runUp+.4f&&Mathf.Abs(all/30f-fight.Seconds)<.2f&&fight.Seconds<9.4f,"Recorded at 30 frames a second it plays at normal speed: "+(run/30f).ToString("F1")+" s of running and "+(all/30f).ToString("F1")+" s of fight on film, longest step "+(most*1000).ToString("F0")+" ms");
        }
        finally{Time.captureDeltaTime=0;}
        foreach(string way in new[]{"played","strike missed","let go"})
        {
            bool press=way=="played";yield return Reload();var (m,f,w,p,c)=Now();var cine=m.missionCinematic;var fight=cine.fight;Check(fight!=null&&fight.Running&&fight.Rushing,"The run opens the mission: "+way);Check(p.GetComponent<CharacterActivator>().ActiveCharacter.id==id,"Playing as "+id);Check(!cine.stagedActors.activeSelf&&cine.opening.time<.01,"The opening waits");
            if(press){Check(!cine.skippable&&!cine.overlay.GetComponentsInChildren<UnityEngine.UI.Button>(true).Any()&&!Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None).Any(t=>t.gameObject.activeInHierarchy&&t.text.Contains("SKIP")),"No Skip button in the first cutscene");}
            // The run: nobody floats or sinks, nothing asks for a press yet, and they come closer all the time.
            {var take=new Queue<float>(new[]{.04f,.2f,.36f,.44f,.58f,.7f,.76f,.86f,.94f,.99f});float lowest=9,highest0=-9,began=-1,apart=99;bool closer=true,early=false;string near="";while(fight.Rushing){if(began<0&&fight.Rushed>0)began=Time.realtimeSinceStartup;var g0=fight.guards[0].animator;float gap=Flat(fight.Hero.transform.position,g0.transform.position);if(gap>apart+.01f)closer=false;apart=gap;early|=fight.Open;if(press&&take.Count>0&&fight.Rushed>=take.Peek()){RuntimeCapture("fight-"+id+"-0-"+(char)('a'+10-take.Count));take.Dequeue();foreach(var a in new[]{fight.Hero,g0}){float q=Gap(a,fight.at.y);lowest=Mathf.Min(lowest,q);highest0=Mathf.Max(highest0,q);}}yield return null;}
            if(press){Check(closer&&!early&&fight.runUp>=3,"Both run at each other for "+fight.runUp.ToString("F1")+" s, without a button");Check(lowest>-.03f,"Nobody runs under the ground: "+lowest.ToString("F3")+" to "+highest0.ToString("F2"));validation.AppendLine("INFO: they meet "+apart.ToString("F1")+" m apart");}}
            int seen=-1;var wanted=new Queue<float>();float worst=9,highest=-9;string where="";int shot=0;var ends=new[]{HumanBodyBones.Hips,HumanBodyBones.Head};var before=new Vector3[4];int same=0;float clock=0,grip=0,front=9,fastest=0,sawJoin=0,first=-1;string quick="";float chests=9;Vector3 eye=Vector3.zero;float eyeFast=0;Animator other=null;
            while(fight.Running)
            {
                if(fight.Index!=seen){seen=fight.Index;wanted.Clear();foreach(var q in seen>4?new[]{.03f,.12f,.25f,.45f,.7f,.97f}:seen==2?new[]{.06f,.3f,.5f,.7f,.85f,.97f}:seen==0?new[]{.1f,.2f,.3f,.36f,.41f,.44f,.455f,.48f,.53f,.6f,.66f,.7f,.725f,.76f,.82f,.92f}:seen==3?new[]{.03f,.06f,.1f,.15f,.3f,.5f,.75f,.96f}:new[]{.06f,.38f,.66f,.96f})wanted.Enqueue(q);shot=0;}
                bool down=fight.Losing;var b=down?fight.lost[seen-fight.beats.Length]:fight.beats[seen];float share=Mathf.InverseLerp(b.from,b.to,fight.Phase);var him=fight.guards[b.guard].animator;if(fight.Open&&first<0)first=fight.Seconds;
                if(seen==0)
                {
                    if(!fight.Joining)chests=Mathf.Min(chests,Flat(fight.Hero.GetBoneTransform(HumanBodyBones.Hips).position,him.GetBoneTransform(HumanBodyBones.Hips).position));
                }
                if(seen==3&&fight.Phase>.2f&&fight.Phase<.7f)
                {
                    var neck=him.GetBoneTransform(HumanBodyBones.Neck).position;grip=Mathf.Max(grip,Vector3.Distance(neck,TakedownContact.ChokeNeckPoint(fight.Hero,TakedownContact.ChokeClearance(him))));
                    var to=him.GetBoneTransform(HumanBodyBones.Hips).position-fight.Hero.GetBoneTransform(HumanBodyBones.Hips).position;var side=him.GetBoneTransform(HumanBodyBones.RightUpperLeg).position-him.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;front=Mathf.Min(front,Vector3.Dot(to,Vector3.Cross(side,Vector3.up).normalized));
                }
                // Between two frames nothing may jump where one move flows into the next. Feet are left out: a kick and a sprint are as fast as they were made.
                if(seen==0||seen==2||seen==3||down)
                {
                    if(other!=him){same=0;other=him;}var now=new[]{fight.Hero,him}.SelectMany(a=>ends.Select(e=>a.GetBoneTransform(e).position)).ToArray();float dt=fight.Seconds-clock;clock=fight.Seconds;if(fight.Joining){sawJoin++;if((press&&seen==3||down)&&sawJoin%3==1)RuntimeCapture("fight-"+id+(down?"-lost-"+way[0]:"")+"-join-"+(int)(sawJoin/3));}fight.Pace=press&&(fight.Joining||seen==0||seen==2&&fight.Phase>.31f)?.35f:1;
                    if(same++>1&&dt>.004f&&dt<.06f){for(int i=0;i<4;i++){float v=(now[i]-before[i]).magnitude/dt;if((seen!=0&&!down||fight.Joining)&&v>fastest){fastest=v;quick=(i<2?"player ":"guard ")+ends[i%2]+" in "+b.name+" at "+fight.Phase.ToString("F3")+" from "+before[i].ToString("F2")+" to "+now[i].ToString("F2")+" in "+dt.ToString("F3")+" s";}}eyeFast=Mathf.Max(eyeFast,(Camera.main.transform.position-eye).magnitude/dt);}before=now;eye=Camera.main.transform.position;
                }
                else{same=0;clock=fight.Seconds;}
                if((press||down)&&wanted.Count>0&&share>=wanted.Peek()){wanted.Dequeue();RuntimeCapture("fight-"+id+"-"+(down?"lost-"+way[0]:(seen+1).ToString())+"-"+(char)('a'+shot++));
                    foreach(var a in fight.guards.Select(g=>g.animator).Append(fight.Hero)){if(a.GetComponentsInChildren<Renderer>().All(r=>!r.enabled))continue;float g=Gap(a,fight.at.y);if(g<worst){worst=g;where=a.name+" in "+b.name+" at "+fight.Phase.ToString("F2");}}
                    if(down){if(share>.9f)highest=Mathf.Max(highest,Gap(fight.Hero,fight.at.y));}else{if(seen>1)highest=Mathf.Max(highest,Gap(fight.guards[0].animator,fight.at.y));if(seen>3)highest=Mathf.Max(highest,Gap(fight.guards[1].animator,fight.at.y));if(seen==4&&fight.Phase>.9f)highest=Mathf.Max(highest,Gap(fight.guards[2].animator,fight.at.y));}}
                // Pressed as late as a slow person would, but in time.
                bool can=way!="strike missed";if(can&&fight.Open){if(b.kind==OpeningFight.Kind.Grapple)fight.Holding=press&&fight.Phase>Mathf.Lerp(b.open,b.Late,.25f)||way=="let go"&&fight.Phase<Mathf.Lerp(b.open,b.Late,.3f);else if(fight.Phase>Mathf.Lerp(b.open,b.Late,.6f))fight.Press();}else fight.Holding=false;
                yield return null;
            }
            validation.AppendLine("INFO: "+way+": fastest point "+fastest.ToString("F1")+" m/s, "+quick+"; camera "+eyeFast.ToString("F1")+" m/s; blended over "+sawJoin+" frames; first button "+(fight.runUp+first).ToString("F1")+" s after the start");
            Check(worst>-.03f,"No boot, knee or body under the ground: "+worst.ToString("F3")+", "+where);Check(highest<.06f,(press?"Fallen guards lie":"The player lies")+" on the ground, not above it: "+highest.ToString("F2"));
            if(press)
            {
                Check(fight.Landings.Count==2&&fight.Landings.Max()<.06f,"Both punches land on the jaw, in the frame with the sound: "+string.Join(" and ",fight.Landings.Select(q=>q.ToString("F2")))+" m off");Check(chests>.85f,"The bodies stay clear of each other during the punches: hips "+chests.ToString("F2")+" m apart");
                validation.AppendLine("INFO: choke: neck at most "+grip.ToString("F2")+" m out of the arm bend; guard "+front.ToString("F2")+" m in front of the player");Check(grip<.12f&&front>.05f,"The guard is held in front of the player with the neck in the bend of the arm");Check(first>1&&fight.runUp+first>5,"The first button comes after a build-up: "+(fight.runUp+first).ToString("F1")+" s");
                Check(fight.Hits==3&&!fight.Lost,"Buttons in time: "+fight.Hits);validation.AppendLine("INFO: "+fight.Seconds.ToString("F1")+" s with the pictures being taken");
                yield return null;Check(!fight.stage.activeSelf&&Object.FindObjectsByType<FightButton>(FindObjectsSortMode.None).Length==0,"The staged guards and the button are gone");Check(cine.IsBlockingGameplay&&cine.opening.state==UnityEngine.Playables.PlayState.Playing&&cine.stagedActors.activeSelf,"The airfield follows");while(cine.IsBlockingGameplay&&cine.opening.time<1)yield return null;RuntimeCapture("fight-"+id+"-airfield");
                cine.Skip();yield return Wait(.5f);Check(f.CanAct,"Control is given");var counts=All<TMPro.TMP_Text>().Where(t=>t.isActiveAndEnabled&&System.Text.RegularExpressions.Regex.IsMatch(t.text,@"^\d{1,2} ?/ ?\d{1,2}$")).Select(t=>t.text).ToArray();Check(counts.Length>0&&counts.All(t=>t.StartsWith("0")),"They do not count as kills: "+string.Join(", ",counts));continue;
            }
            Check(fastest<32&&eyeFast<16&&sawJoin>5,"No body and no camera jumps");Check(fight.Lost&&m.MissionFailed&&!m.MissionSucceeded,"The mission has failed: "+way);Check(fight.Hits==(way=="let go"?1:0),"Buttons in time before that: "+fight.Hits);yield return Wait(1.2f);string all=string.Join(" | ",m.FailureView!=null?m.FailureView.GetComponentsInChildren<TMPro.TMP_Text>().Select(t=>t.text):new string[0]);Check(all.Contains(way=="let go"?"let go of the guard":"missed the strike"),"The screen tells why: "+all.Replace("\n"," "));RuntimeCapture("fight-"+id+"-failed-"+way[0]);
            {
                // Really on the screen: drawn, not see-through, and a finger on RETRY reaches RETRY.
                var view=m.FailureView;var canvas=view.GetComponentInChildren<Canvas>(true);var hits=new List<UnityEngine.EventSystems.RaycastResult>();var events=UnityEngine.EventSystems.EventSystem.current;if(events!=null)events.RaycastAll(new UnityEngine.EventSystems.PointerEventData(events){position=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)view.retry.transform).TransformPoint(((RectTransform)view.retry.transform).rect.center))},hits);
                Check(canvas.isActiveAndEnabled&&view.IsShown&&view.overlay.alpha>.99f&&hits.Count>0&&hits[0].gameObject.transform.IsChildOf(view.retry.transform),"The failure screen is visible and RETRY can be pressed: canvas "+canvas.isActiveAndEnabled+", strength "+view.overlay.alpha.ToString("F2")+", under the finger "+(hits.Count>0?hits[0].gameObject.name:"nothing"));
            }Check(fight.stage.activeSelf&&!cine.IsBlockingGameplay,"The last picture stays behind it");
            if(way=="let go"){var old=f;m.Restart();float t=Time.realtimeSinceStartup+20;while(Time.realtimeSinceStartup<t&&(old!=null||All<MissionFlowController>().Length==0))yield return null;yield return Wait(.8f);var n=Now().m.missionCinematic.fight;Check(n.Running&&n.Rushing&&!n.Lost,"A retry starts with the run again");}
        }
        }finally{VeiledSite.RoutesTaken=routes;}
    }
}
