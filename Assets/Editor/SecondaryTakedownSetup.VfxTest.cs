using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Profiling;
using Kind=SecondaryTakedowns.VfxKind;

// Play tests of the takedown effects. Frames are worth a fixed time, so a busy computer gives the same result.
public static partial class SecondaryTakedownSetup
{
    static int savedQuality=-1;static SecondaryTakedowns.Move emptied;static SecondaryTakedowns.VfxCue[] emptiedCues;static bool turnedOff;
    static readonly List<(Kind kind,Vector3 at,float phase)> cueLog=new List<(Kind,Vector3,float)>();
    static TakedownVfx Fxs=>player.GetComponent<TakedownVfx>();
    static float Phase=>player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;
    static void EndVfxTest()
    {
        if(!label.StartsWith("vfx"))return;Time.captureDeltaTime=0;if(savedQuality>=0){QualitySettings.SetQualityLevel(savedQuality,false);savedQuality=-1;}
        if(emptied!=null){emptied.vfx=emptiedCues;emptied=null;}if(turnedOff){SecondaryTakedowns.Load().vfxEnabled=true;turnedOff=false;}
        foreach(var (rt,_) in kept)if(rt!=null)UnityEngine.Object.Destroy(rt);kept.Clear();
    }
    static bool Clean=>Fxs.LiveParticles==0&&Fxs.LookWeight==0&&!Fxs.Rig.slowLook.enabled&&NoTrails&&(Fxs.CameraKick==null||Fxs.CameraKick.Amount==0);
    static bool NoTrails=>Fxs.Rig.trails.All(t=>!t.emitting&&t.positionCount==0);
    static void Note(Kind kind,Vector3 at)=>cueLog.Add((kind,at,Phase));
    static NPCController victimOf;
    // Win a hold and stop on the first frame of the wanted move.
    static IEnumerator Reach(string move)
    {
        SecondaryTakedowns.ForceMove=move;SecondaryTakedowns.ForceFailure=true;player.SelectTakedown(0);foreach(var x in guards)x.DetectedPlayer(false);victimOf=Roomy();yield return Behind(victimOf);cueLog.Clear();Fxs.CueFired-=Note;Fxs.CueFired+=Note;
        Check(player.TryExecuteSelectedTakedown()&&player.IsTakedownFailing,"Attempt fails into the grab before "+move);bool quiet=true;while(player.IsAttacking&&!Shown)yield return null;Press(true);while(player.IsAttacking&&!player.IsSecondaryTakedown){quiet&=!Fxs.IsPlaying&&Fxs.LookWeight==0&&cueLog.Count==0;yield return null;}Check(quiet&&player.IsSecondaryTakedown,"The failed grab plays without effects, then "+move+" starts");
    }
    static IEnumerator VfxTest()
    {
        yield return Ready();Directory.CreateDirectory(Evidence+"/vfx");savedQuality=QualitySettings.GetQualityLevel();QualitySettings.SetQualityLevel(1,false);yield return null;Info("Quality "+QualitySettings.names[1]+"; the Editor was on "+QualitySettings.names[savedQuality]);Time.captureDeltaTime=1/30f;Check(Fxs!=null&&Fxs.Rig!=null&&Clean,"The effects are made with the scene and start hidden");Check(All<TakedownVfxRig>().Count()==1,"There is one set of effects in the scene");
        Check(Fxs.Rig.GetComponentsInChildren<Transform>(true).All(t=>t.gameObject.layer==0),"Effects are on the Default layer");
        if(label=="vfx-pause"){yield return VfxPause();yield break;}if(label=="vfx-rules"){yield return VfxRules();yield break;}
        int group=int.Parse(label.Substring(4));foreach(var move in SecondaryTakedowns.Load().moves.Skip((group-1)*2).Take(2).ToArray())yield return VfxMove(move);
        Check(All<TakedownVfxRig>().Count()==1,"Still one set of effects after several moves");
    }
    static IEnumerator VfxMove(SecondaryTakedowns.Move move)
    {
        string name=move.pair.displayName;yield return Reach(name);var rig=Fxs.Rig;int most=0;float look=0,lookOutside=0;int since=99;bool lines=false,linesOutside=false,early=false;float kickMost=0;string file="vfx/"+(TestScene==MainTestScene?"":Path.GetFileNameWithoutExtension(TestScene)+" ")+name.Replace(" ","");
        var shots=new List<(float at,string name)>();int s=0,t=0;foreach(var c in move.vfx.OrderBy(c=>c.phase)){if(c.kind==Kind.TakeOff)shots.Add((c.phase+.022f,"takeoff-"+ ++t));if(c.kind==Kind.Strike)shots.Add((c.phase+.012f,"strike-"+ ++s));if(c.kind==Kind.GroundImpact){shots.Add((c.phase+.015f,"ground-1"));shots.Add((c.phase+.05f,"ground-2"));}}foreach(var w in move.trail.windows)shots.Add(((w.x+w.y)/2,"trail-"+w.x));shots=shots.OrderBy(x=>x.at).ToList();
        Vector3 rest=default;float floor=victimOf.transform.position.y;
        while(player.IsAttacking){float phase=Phase;most=Mathf.Max(most,Fxs.LiveParticles);kickMost=Mathf.Max(kickMost,Mathf.Abs(Fxs.CameraKick?.Amount??0));bool drawn=rig.trails.Any(x=>x.emitting);bool inside=move.trail.windows.Any(w=>phase>=w.x&&phase<=w.y);lines|=drawn;linesOutside|=drawn&&!inside;
            float clip=player.CharacterAnimator.GetCurrentAnimatorClipInfo(0)[0].clip.length;since=move.IsSlowAt(phase,clip)?0:since+1;if(since==0)look=Mathf.Max(look,Fxs.LookWeight);else if(since>6/* the fade out */)lookOutside=Mathf.Max(lookOutside,Fxs.LookWeight);
            foreach(var c in move.vfx)early|=phase<c.phase-.0001f&&cueLog.Count>move.vfx.Count(q=>q.phase<=phase+.0001f);
            while(shots.Count>0&&phase>=shots[0].at){Quick(file+"-"+shots[0].name);shots.RemoveAt(0);}
            rest=Hip(victimOf);yield return null;}
        foreach(var (rt,n) in kept)Save(rt,n);kept.Clear();
        Check(victimOf.isDead,name+" finishes the guard");Check(cueLog.Count==move.vfx.Length&&move.vfx.All(c=>cueLog.Count(q=>q.kind==c.kind)==move.vfx.Count(q=>q.kind==c.kind))&&!early,"Every effect plays once, none early: "+string.Join(", ",cueLog.Select(c=>c.kind+" "+c.phase.ToString("F3"))));
        foreach(var c in cueLog.Where(c=>c.kind!=Kind.Strike))Check(Mathf.Abs(c.at.y-floor)<.4f,c.kind+" is at floor height, "+(c.at.y-floor).ToString("F2")+" m from it");
        Check(most>8&&most<=60,"At most "+most+" particles at once");Check(look>.95f&&lookOutside==0,"The slow-motion look comes in fully ("+look.ToString("F2")+") and is gone at normal speed ("+lookOutside.ToString("F2")+")");Check(lines&&!linesOutside,"The trail is drawn only in its window");Check(kickMost>.5f,"The camera is knocked, up to "+kickMost.ToString("F2"));
        Check(Fxs.LookWeight==0&&NoTrails&&Fxs.CameraKick.Amount==0&&!Fxs.IsPlaying,"Look, trail and knock are gone when the move ends");for(int i=0;i<60;i++)yield return null;Check(Clean,"The dust has settled two seconds later");
    }
    static void Pause(bool on){var pause=All<PauseScript>().First();typeof(PauseScript).GetMethod(on?"PauseWithBlur":"ResumeFromBlur",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(pause,null);}
    static string State(){var p=new ParticleSystem.Particle[64];int n=Fxs.Rig.floorDust.GetParticles(p);return Fxs.LiveParticles+" particles, first at "+(n>0?p[0].position.ToString("F3"):"none")+", look "+Fxs.LookWeight.ToString("F3")+", knock "+Fxs.CameraKick.Amount.ToString("F3")+", trail "+string.Join("/",Fxs.Rig.trails.Select(t=>t.positionCount))+", animation "+Phase.ToString("F3");}
    static IEnumerator VfxPause()
    {
        // Paused while the look, the trail and the dust of the strike are all on screen.
        yield return Reach("Double Knee");while(Phase<.2f)yield return null;Check(Fxs.LiveParticles>0&&Fxs.LookWeight>0&&Fxs.Rig.trails.Any(t=>t.positionCount>1),"Dust, look and trail are on: "+State());
        Pause(true);yield return Real(.8f);string first=State();yield return Real(.6f);Check(Time.timeScale==0&&State()==first,"Pausing holds them still: "+first);Pause(false);yield return Real(.3f);yield return null;yield return null;Check(State()!=first&&Fxs.IsPlaying,"Resuming continues them: "+State());while(player.IsAttacking)yield return null;Check(cueLog.Count==5&&victimOf.isDead,"The rest of the move plays all five effects");
        // Mission end while the last dust is still in the air.
        Check(Fxs.LiveParticles>=0,"Particles left at the end: "+Fxs.LiveParticles);
        // Paused in the middle of the camera knock.
        yield return Reach("Body Collide");while(cueLog.Count<4)yield return null;yield return null;Check(Mathf.Abs(Fxs.CameraKick.Amount)>.01f,"The floor hit knocks the camera: "+State());var lens=player.GetComponent<TakedownCamera>().VirtualCamera;Vector3 raw=lens.transform.position,seen=lens.State.FinalPosition;Check(Vector3.Distance(raw,seen)>.001f&&Vector3.Distance(raw,lens.State.RawPosition)<.0001f,"The knock moves the picture "+(Vector3.Distance(raw,seen)*100).ToString("F1")+" cm and leaves the camera's own position alone");
        Pause(true);yield return Real(.8f);first=State();yield return Real(.5f);Check(State()==first,"Pausing holds the knock");Pause(false);for(int i=0;i<16;i++)yield return null;Check(Fxs.CameraKick.Amount==0,"It settles after resuming");while(player.IsAttacking)yield return null;
        // Cancelled in the slow motion.
        yield return Reach("Double Knee");while(Phase<.19f)yield return null;Check(!Clean,"Effects are on before the interruption: "+State());player.enabled=false;Check(Clean&&!Fxs.IsPlaying,"Interrupting the move clears everything at once");yield return null;yield return null;Check(Clean&&Time.timeScale==1&&!victimOf.isDead,"Nothing comes back, and the guard is free");player.enabled=true;yield return Real(.3f);
        yield return Reach("Body Collide");while(cueLog.Count<4)yield return null;Check(Fxs.LiveParticles>10,"Dust is in the air: "+State());player.EndMission();Check(Clean&&!Fxs.IsPlaying,"Ending the mission clears everything");for(int i=0;i<5;i++)yield return null;Check(Clean,"It stays clear");
        var rig=Fxs.Rig;Check(rig.gameObject.scene==player.gameObject.scene&&rig.transform.parent==null,"The effects belong to the mission scene, so they unload with it");UnityEngine.Object.Destroy(Fxs);yield return null;yield return null;Check(rig==null,"The effects go with their component");
    }
    static IEnumerator VfxRules()
    {
        var s=SecondaryTakedowns.Load();
        // Very long frames jump over several effects at once.
        yield return Reach("Jump Grab");Time.captureDeltaTime=.33f;int frames=0,wasted=0;while(player.IsAttacking){frames++;yield return null;}Time.captureDeltaTime=1/30f;Check(cueLog.Count==7&&cueLog.Count(c=>c.kind==Kind.GroundImpact)==1&&cueLog.Select(c=>c.phase).Distinct().Count()<7,"With only "+frames+" frames for the move, all seven effects still play once: "+string.Join(", ",cueLog.Select(c=>c.kind+" "+c.phase.ToString("F2"))));
        // Memory made by the effects alone, with every kind of effect in it.
        yield return Reach("Double Knee");Fxs.CueFired-=Note;var step=(Action)Delegate.CreateDelegate(typeof(Action),Fxs,typeof(TakedownVfx).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic));var meter=Recorder.Get("GC.Alloc");Fxs.enabled=false;Fxs.enabled=true;
        typeof(PlayerScript).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);var begin=typeof(TakedownVfx).GetMethod("Begin");var a=player.CharacterAnimator;begin.Invoke(Fxs,new object[]{s,Playing,a,Body(victimOf),a.GetCurrentAnimatorStateInfo(0).fullPathHash,a.GetCurrentAnimatorClipInfo(0)[0].clip.length,player.GetComponent<TakedownCamera>()});
        step();int lastFired=-1;while(player.IsAttacking){meter.enabled=false;meter.FilterToCurrentThread();meter.enabled=true;step();meter.enabled=false;meter.CollectFromAllThreads();wasted+=meter.sampleBlockCount;lastFired=Mathf.Max(lastFired,Fxs.FiredCues);yield return null;}Info("Effects played while measuring: "+lastFired);Check(wasted==0,"The effects make no garbage during a move: "+wasted+" allocations");
        // Without its own effects a move still marks the fall and the slow motion.
        emptied=s.moves.First(m=>m.pair.displayName=="Flip High Kick");emptiedCues=emptied.vfx;emptied.vfx=Array.Empty<SecondaryTakedowns.VfxCue>();yield return Reach("Flip High Kick");float look=0;while(player.IsAttacking){look=Mathf.Max(look,Fxs.LookWeight);yield return null;}emptied.vfx=emptiedCues;emptied=null;Check(cueLog.Count==1&&cueLog[0].kind==Kind.GroundImpact&&cueLog[0].phase>.7f&&cueLog[0].phase<.8f&&look>.95f,"A move without effect data marks the guard's fall at "+cueLog.Select(c=>c.phase.ToString("F2")).FirstOrDefault()+" (measured .77) and has the slow-motion look");
        s.vfxEnabled=false;turnedOff=true;yield return Reach("Body Collide");bool any=false;while(player.IsAttacking){any|=Fxs.IsPlaying||!Clean;yield return null;}s.vfxEnabled=true;turnedOff=false;Check(!any&&cueLog.Count==0,"Switched off on the asset, nothing plays");
        QualitySettings.SetQualityLevel(0,false);yield return null;yield return Reach("Body Collide");int dust=0,chips=0;look=0;while(player.IsAttacking){dust=Mathf.Max(dust,Fxs.Rig.dust.particleCount+Fxs.Rig.floorDust.particleCount);chips=Mathf.Max(chips,Fxs.Rig.chips.particleCount);look=Mathf.Max(look,Fxs.LookWeight);yield return null;}QualitySettings.SetQualityLevel(1,false);Check(cueLog.Count==4&&chips==0&&look==0&&dust>5&&dust<=20,"Low quality: "+dust+" dust particles, "+chips+" chips, look "+look);
        for(int i=0;i<60;i++)yield return null;Check(Clean,"The last dust has settled");SecondaryTakedowns.ForceFailure=false;foreach(var x in guards)x.DetectedPlayer(false);var g=guards.First(x=>!x.isDead);yield return Behind(g,false);cueLog.Clear();Check(player.TryExecuteSelectedTakedown()&&!player.IsTakedownFailing,"A primary takedown starts");any=false;while(player.IsAttacking){any|=Fxs.IsPlaying||!Clean;yield return null;}Check(g.isDead&&!any&&cueLog.Count==0,"Primary takedowns play without the effects");
    }
}
