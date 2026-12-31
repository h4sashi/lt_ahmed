using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// The fight in front of the elevator that belongs to the opening of PERFORMANCE REVIEW PANIC, its play test, and the things the added tasks need.
public static partial class PanicReconstruction
{
    static readonly Vector3 FightAt=new Vector3(4.6f,0,49);static readonly string[] FightMen={"taliban","faceoff"};
    static int ModelOf(string id)=>Array.FindIndex(Resources.Load<EnemyModelCatalog>(EnemyModelCatalog.ResourcePath).models.Where(m=>m!=null&&m.model!=null).ToArray(),m=>m.id==id);
    static void BuildFight(Transform root,MissionCinematicController cine)
    {
        const string Moves="Assets/CampaignRedesign/VeiledSurge/";var go=Group("Opening fight / two guards at the elevator",root);var fight=go.gameObject.AddComponent<OpeningFight>();var stage=Group("Staged fighters",go);fight.stage=stage.gameObject;fight.at=FightAt;
        var roster=Resources.Load<EnemyModelCatalog>(EnemyModelCatalog.ResourcePath);var settings=Resources.Load<SecondaryTakedowns>("SecondaryTakedowns");var mine=cine.player.GetComponentInChildren<Animator>(true).runtimeAnimatorController;var theirs=cine.guards[0].GetComponent<Animator>().runtimeAnimatorController;
        OpeningFight.Fighter Man(string model,float far)
        {
            var entry=roster.models.Single(m=>m.id==model);var g=(GameObject)PrefabUtility.InstantiatePrefab(entry.model,stage);g.name="Guard / "+model;assets.Add(AssetDatabase.GetAssetPath(entry.model));var a=g.GetComponentInChildren<Animator>(true);Require(a!=null&&a.isHuman,"Humanoid guard "+model);
            a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;CharacterVisualScale.FitStanding(g.transform,a,g.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,0);foreach(var c in g.GetComponentsInChildren<Collider>(true))c.enabled=false;foreach(var t in g.GetComponentsInChildren<Transform>(true))t.gameObject.layer=0;
            return new OpeningFight.Fighter{animator=a,pace=Pace(a,Sprint)*a.humanScale*a.transform.lossyScale.y,far=far};
        }
        AnimationClip Take(string path){var c=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(q=>!q.name.StartsWith("__preview__"));Require(c!=null&&c.isHumanMotion,"Human move "+path);assets.Add(path);return c;}
        SecondaryTakedowns.Move Move(string name)=>settings.moves.Single(m=>m.pair.displayName==name);
        SecondaryTakedowns.SoundCue Cue(string id,float at)=>new SecondaryTakedowns.SoundCue{clip=settings.moves.SelectMany(m=>m.sounds).First(q=>AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(q.clip)).StartsWith(id)).clip,phase=at,volume=1};
        OpeningFight.Beat Strike(string move,int guard,float from,float open,float hit,float land,float to,float yaw,float speed,float away)
        {
            // Always seen from the south, where the lobby is clear.
            var m=Move(move);return new OpeningFight.Beat{name=move,kind=OpeningFight.Kind.Strike,pressure=true,guard=guard,button=true,mine=VeiledReconstruction.MotionOf(mine,m.pair.attackerState),theirs=VeiledReconstruction.MotionOf(theirs,m.pair.victimState),distance=m.pair.attackerOffset.z,sounds=m.sounds,from=from,open=open,hit=hit,land=land,to=to,yaw=yaw,round=180-yaw,away=away,high=1.7f,view=42,speed=speed,window=1.35f};
        }
        fight.guards=new[]{Man(FightMen[0],0),Man(FightMen[1],8)};fight.run=Take(Sprint);fight.runUp=0;fight.runPace=Pace(fight.guards[0].animator,Sprint);fight.hold=.55f;fight.words=cine.subtitle;fight.hint="Keep STRIKE pressed until the ring is full. Once for each guard.\nLet go, and the mission fails.";
        // The first guard is quicker and hits twice; then both are taken down, one after the other.
        var blows=VeiledReconstruction.PunchBlows;var punch=new OpeningFight.Beat{name="Punches",kind=OpeningFight.Kind.Struck,guard=0,mine=Take(Moves+"AS_AB_T_TriplePunch_React.fbx"),theirs=Take(Moves+"AS_AB_T_TriplePunch.fbx"),distance=2.84f,from=0,open=blows[0],hit=blows[1],land=1,to=.48f,blocks=true,blows=blows,drives=new[]{1f,-1f},yaw=90,round=90,away=6,high=1.6f,view=40,speed=1.2f,sounds=blows.SelectMany(b=>new[]{Cue("be6fd32c",b-.045f),Cue("37ae4a0b",b)}).ToArray()};
        // STRIKE gathers the leap: held, the player springs onto the first guard's shoulders, off them, and down on them again.
        var bounce=Strike("Bounce Jump",0,0,.07f,.135f,.62f,.93f,90,1.2f,9.6f);bounce.joined=bounce.squared=true;bounce.blows=new[]{.24f,.58f};
        fight.beats=new[]{punch,bounce,Strike("Double Knee",1,.04f,.38f,.455f,.68f,.98f,50,1.15f,7.2f)};
        {var m=Move("Spin Kick");fight.lost=Enumerable.Range(0,2).Select(k=>new OpeningFight.Beat{name="Struck down",kind=OpeningFight.Kind.Struck,guard=k,joined=true,mine=VeiledReconstruction.MotionOf(theirs,m.pair.victimState),theirs=VeiledReconstruction.MotionOf(mine,m.pair.attackerState),distance=m.pair.attackerOffset.z,sounds=m.sounds,from=.36f,open=.44f,hit=.49f,land=.66f,to=.94f,speed=1.2f}).ToArray();}
        foreach(var b in fight.beats.Concat(fight.lost))b.guardHeight=VeiledReconstruction.HeightThrough(fight.guards[b.guard].animator,b.theirs,b.name=="Bounce Jump");
        // The camera follows the two past the reception desk, which would stand in front of them.
        fight.hidden=world.GetComponentsInChildren<Renderer>(true).Where(r=>{var b=r.bounds;return b.center.x>13.5f&&b.center.x<21.8f&&b.center.z>40.5f&&b.center.z<49.5f&&b.max.y>.3f&&b.max.y<3.6f&&b.size.x<9&&b.size.z<9;}).ToArray();Require(fight.hidden.Length>0&&fight.hidden.Length<12,"The reception desk: "+string.Join(", ",fight.hidden.Select(r=>r.name)));
        var fill=Lamp("Fill light / only in this scene",FightAt+new Vector3(3,4.4f,-3),new Color(1,.90f,.74f),20,14);fill.transform.SetParent(stage,true);stage.gameObject.SetActive(false);
        cine.fight=fight;cine.fightAt=9.22f;cine.resumeAt=9.32f;cine.lostLine="The guards at the elevator stopped you";File.WriteAllText(Evidence+"/fight.txt","Longest opening fight: "+fight.Longest.ToString("F2")+" s\n");Require(fight.Longest<11,"The fight stays short: "+fight.Longest.ToString("F2"));
    }

    // ---- What the added tasks need: a key, an alarm cabinet, a computer, a motor, a page of notes
    static void MoreWork(PanicSite site,MissionFlowController flow)
    {
        Transform At(string id)=>flow.stages.Single(s=>s.objectiveId==id).destination;site.drawerAt=At(PanicSite.Pass);site.shelvesAt=At(PanicSite.Custody);site.alarmAt=At(PanicSite.Alarm);site.motorAt=At(PanicSite.Motor);
        GameObject Thing(string name,Vector3 at,Vector3 size,Material m,float yaw=0){var g=Box(name,world,at,size,m,false,yaw);g.isStatic=false;return g;}
        site.key=Thing("Drawer key",new Vector3(15.2f,1.48f,15.2f),new Vector3(.7f,.07f,.3f),Glow("Drawer key",new Color(1,.80f,.30f),1.5f),30);site.notes=Thing("Meeting notes",new Vector3(47.8f,1.50f,75),new Vector3(.9f,.04f,1.2f),Material("Paper "+ColorUtility.ToHtmlStringRGB(PaperC),PaperC),12);
        site.alarmLamp=Lit("Alarm light",new Vector3(113.25f,2.3f,19.5f),new Color(1,.16f,.10f),4);Thing("Motor switch",new Vector3(149.5f,1.8f,27.6f),new Vector3(.16f,1.3f,.9f),Frame());site.motorLamp=Lit("Motor light",new Vector3(149.4f,2.7f,27.6f),new Color(.3f,1,.5f),4);site.screen=Lit("Computer light",new Vector3(79.6f,2.4f,80.6f),new Color(.35f,.80f,1),4);
        PoolAt(rooms[Staff],new Vector3(16,0,16),2.6f,2.2f,Additive("Roster light",soft,new Color(1,.86f,.56f,.22f)));PoolAt(rooms[Meet],new Vector3(50.6f,0,75),2.8f,2.2f,Additive("Roster light",soft,new Color(1,.86f,.56f,.22f)));PoolAt(rooms[Plant],new Vector3(147,0,27.6f),2.8f,2.4f,Additive("Roster light",soft,new Color(1,.86f,.56f,.22f)));
    }

    // Plays the fight the way a person does.
    static void Fights(OpeningFight fight){if(fight!=null&&fight.Running)fight.Holding=fight.Open;}
    // Both held; the first let go; the second let go. Only the first may go on.
    static IEnumerator FightTest()
    {
        foreach(int until in new[]{9,1,2})
        {
            string way=until==9?"held":"guard "+until+" let go";yield return Reload();var (m,f,w,p,c)=Now();var cine=m.missionCinematic;var fight=cine.fight;Check(fight!=null&&!fight.Running&&cine.IsBlockingGameplay,"The opening begins with the elevator: "+way);
            if(until!=9)cine.Skip();float t=Time.realtimeSinceStartup+20;bool seen=false;while(!fight.Running&&Time.realtimeSinceStartup<t){if(!seen&&until==9&&cine.opening.time>8.8f){seen=true;RuntimeCapture("fight-doors");}yield return null;}
            Check(fight.Running&&w.elevator.open&&cine.opening.state!=UnityEngine.Playables.PlayState.Playing&&!cine.overlay.GetComponentsInChildren<UnityEngine.UI.Button>().Any(),"The doors are open, the opening halts, no Skip button: "+way);
            var last=-1;var take=new Queue<float>();int shot=0;float worst=9;string where="";while(fight.Running)
            {
                if(last!=fight.Index){last=fight.Index;take=new Queue<float>(fight.Index==0?new[]{.12f,.3f,.45f,.6f,.72f,.95f}:fight.Index==1?new[]{.02f,.08f,.15f,.21f,.27f,.36f,.44f,.52f,.6f,.63f,.68f,.8f,.97f}:new[]{.1f,.45f,.75f,.97f});}var b=fight.Losing?fight.lost[last-fight.beats.Length]:fight.beats[last];
                // A slow person: the button is pressed a third of the way through its time.
                fight.Holding=fight.Open&&fight.Index<until&&fight.Phase>Mathf.Lerp(b.open,b.Late,.3f);if(fight.Index>=until&&fight.Open)fight.Press();
                if(take.Count>0&&Mathf.InverseLerp(b.from,b.to,fight.Phase)>=take.Peek()){take.Dequeue();RuntimeCapture("fight-"+(until==9?"":"lost"+until+"-")+(char)('a'+shot++));foreach(var a in fight.guards.Select(g=>g.animator).Append(fight.Hero)){float g=Gap(a,fight.at.y);if(g<worst){worst=g;where=a.name+" in "+b.name;}}}
                yield return null;
            }
            Check(worst>-.03f,"Nobody sinks into the floor: "+worst.ToString("F3")+" "+where);
            if(until==9)
            {
                Check(fight.Hits==2&&!fight.Lost,"Two guards down: "+fight.Hits);validation.AppendLine("INFO: the fight takes "+fight.Seconds.ToString("F1")+" s with the pictures being taken");yield return null;yield return null;Check(cine.IsBlockingGameplay&&cine.opening.state==UnityEngine.Playables.PlayState.Playing&&!fight.stage.activeSelf,"The opening goes on");while(cine.IsBlockingGameplay&&cine.opening.time<11)yield return null;RuntimeCapture("fight-after");
                t=Time.realtimeSinceStartup+15;while(!f.CanAct&&Time.realtimeSinceStartup<t)yield return null;Check(f.CanAct&&Flat(p.transform.position,Start)<1,"Control is given in front of the elevator");
            }
            else{Check(fight.Lost&&m.MissionFailed&&fight.Hits==until-1,"Letting go loses the mission: "+way);yield return Wait(1.2f);string all=string.Join(" | ",m.FailureView!=null?m.FailureView.GetComponentsInChildren<TMPro.TMP_Text>().Select(q=>q.text):new string[0]);Check(all.Contains("let go of the strike"),"The screen says why: "+all.Replace("\n"," "));RuntimeCapture("fight-failed");}
        }
    }
}
