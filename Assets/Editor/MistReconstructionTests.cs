using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// Play tests for VEIL OF MIST: only what the brief asks to be checked.
public static partial class MistReconstruction
{
    static (GameManager m,MissionFlowController f,MistSite w,PlayerScript p,MissionCheckpoint c) Now(){if(world==null)world=Named(World);var f=All<MissionFlowController>().Single();return (f.manager,f,f.GetComponent<MistSite>(),f.player,f.GetComponent<MissionCheckpoint>());}
    static partial void RunMission(string command)
    {
        switch(command){case "play":Begin("story",Story());break;case "light":Begin("light",LightTest());break;case "road":Begin("road",Road());break;case "watch":Begin("watch",Watch());break;case "length":Begin("length",Length());break;case "original":Original();break;
            default:if(command.StartsWith("cuts-"))Begin(command,Cuts(command.Substring(5)));else throw new ArgumentException(command);break;}
    }
    const string Copy="Assets/Scenes/VEIL OF MIST (Original).unity";
    static void Original()
    {
        Require(Hash(Copy)==Hash(BaseScene),"The copy is the scene as it was");Require(!EditorBuildSettings.scenes.Any(s=>s.path==Copy),"The copy is outside the build list");Require(EditorBuildSettings.scenes.Any(s=>s.path==ScenePath&&!s.enabled),"The mission keeps its place in the build list, not released as before");
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(Copy);int n=All<Transform>().Length;Require(n>100&&All<PlayerScript>().Length==1,"The copy opens");File.WriteAllText(Evidence+"/original.txt","PASS: the copy opens, "+n+" objects, unchanged, outside the build list\n");Open();
    }
    static bool Done(MissionFlowController f,string id)=>f.State(id)==ObjectiveState.Satisfied;
    static string link="";static bool Linked(Vector3 a,Vector3 b)
    {
        var path=new NavMeshPath();if(!NavMesh.SamplePosition(a,out var from,2,NavMesh.AllAreas)){link="no ground at the beginning";return false;}if(!NavMesh.SamplePosition(b,out var to,1.2f,NavMesh.AllAreas)){link="no ground at the end";return false;}
        bool ok=NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path);link=ok+" "+path.status+" to "+(path.corners.Length>0?path.corners[path.corners.Length-1].ToString("F1"):"nowhere")+", wanted "+to.position.ToString("F1");return ok&&path.status==NavMeshPathStatus.PathComplete;
    }
    // Skips part by part, the way a person does.
    static IEnumerator Whole(MissionClosingSequence s,string picture,float at){float end=Time.time+12;while(Time.time<end&&!s.IsPlaying)yield return null;Check(s.IsPlaying,"Cutscene plays: "+picture);while(s.IsPlaying&&s.director.time<at)yield return null;if(at>0)RuntimeCapture("play-"+picture);int presses=0;while(s.IsPlaying&&presses<9){s.Skip();presses++;yield return null;}Check(presses==s.parts.Count(q=>q>at+.2f)+1,"Skipped in "+presses);end=Time.time+6;while(Time.time<end&&!Now().f.CanAct&&!Now().m.MissionEnded)yield return null;yield return Wait(.3f);}
    static IEnumerator Again(){var (m,f,w,p,c)=Now();m.TryFailMission("Test");float t=Time.realtimeSinceStartup+12;while(Time.realtimeSinceStartup<t&&c.ContinueButton==null)yield return null;Check(c.ContinueButton!=null,"Continue is offered");yield return Wait(.5f);var old=f;c.ContinueButton.onClick.Invoke();t=Time.realtimeSinceStartup+20;while(Time.realtimeSinceStartup<t&&(old!=null||All<MissionFlowController>().Length==0))yield return null;yield return Wait(1.5f);}
    static string Heading()=>All<MissionFlowController>().Single().stages[0].presentation.objectiveText.text;
    static IEnumerator Story()
    {
        yield return Fresh();var (m,f,w,p,c)=Now();yield return Wait(.6f);RuntimeCapture("play-start");Check(Heading().Contains("Find the red light"),"First: "+Heading());Check(f.unmarked&&All<ArrowTrigger>().Length==0,"No arrow, no way and no marker on the map");
        foreach(var (n,q) in Checks)Check(Linked(Start,q),"Reached: "+n+(Linked(Start,q)?"":" / "+link));for(int i=0;i<5;i++){var q=HidingPlaces[i].at+HidingPlaces[i].step;Check(Linked(Start,q)&&Physics.OverlapSphere(Floor(q)+Vector3.up*1.2f,.5f,1,QueryTriggerInteraction.Ignore).Length==0,"Body spot "+(i+1)+" can be reached and used "+link);}
        // Lamps: told apart by how they burn.
        var turns=new int[3];var lit=new float[3];var was=new bool[3];float t0=Time.time;while(Time.time<t0+9.6f){for(int i=0;i<3;i++){bool on=w.lights[i].power>.5f;if(on&&!was[i])turns[i]++;was[i]=on;if(on)lit[i]+=Time.deltaTime;}yield return null;}Check(turns[0]==3&&turns[1]>=7&&turns[2]<=1&&lit[2]>9,"Red is slow, amber comes in pairs, green stays on: "+string.Join(" ",turns));
        {var map=All<TacticalMapView>().First();float t=Time.realtimeSinceStartup+4;while(Time.realtimeSinceStartup<t&&!map.CanOpen)yield return null;map.Open();yield return null;yield return null;RuntimeCapture("play-map");Check(map.MapGraphic.objectives.Count==0&&map.MapGraphic.routes.Count==0,"The map marks nothing");map.Close();yield return Wait(.3f);}
        foreach(var (n,q) in new[]{("glow-red",new Vector3(20,0,23.5f)),("backlane",new Vector3(46,0,-7)),("tower",new Vector3(60.6f,0,21.5f)),("2nd",new Vector3(80,0,40))}){yield return Warp(p,q);yield return Wait(.9f);RuntimeCapture("play-"+n);}
        yield return Warp(p,new Vector3(53,0,8.4f));yield return Whole(f.interludes[0],"red",1.4f);Check(Heading().Contains("Find the amber light"),"Then: "+Heading());yield return Warp(p,new Vector3(106.6f,0,44.6f));yield return Whole(w.amberScene,"amber",9.5f);Check(c.SavesTaken==1&&Heading().Contains("Cross the road"),"Saved after the car: "+Heading());yield return Wait(.6f);Check(!w.car.Staged&&!w.car.Outward,"The car drives away to the west");RuntimeCapture("play-road");
        yield return Again();(m,f,w,p,c)=Now();SuspendGuards();Check(c.Resumed&&Done(f,MistSite.Red)&&Done(f,MistSite.Amber)&&f.State(MistSite.Cross)==ObjectiveState.Active&&!f.interludes.Any(s=>s.IsPlaying),"A retry keeps the first two lights and repeats no cutscene");Check(Flat(p.transform.position,AmberAt)<8,"The player is under the bridge");
        yield return Warp(p,Crossing);yield return Wait(.8f);RuntimeCapture("play-crossing");Check(!Done(f,MistSite.Cross),"Not across yet");yield return Warp(p,new Vector3(99,0,66));yield return Wait(.6f);Check(Done(f,MistSite.Cross),"Across the road");yield return Wait(2.6f);Check(Heading().Contains("Find the green light"),"Then: "+Heading());
        yield return Warp(p,LogAt);yield return Wait(.6f);RuntimeCapture("play-log");w.prompt_Use();yield return Wait(.5f);Check(Done(f,MistSite.Log)&&Card(f,"DO NOT ANSWER "+w.PlayerName),"The log is read, with the name of the player");
        yield return Warp(p,new Vector3(144,0,66));yield return Wait(.8f);RuntimeCapture("play-station");Check(w.yaaz.gameObject.activeSelf,"Yaaz waits under the roof");yield return Warp(p,GreenAt);yield return Whole(w.meeting,"yaaz",5);SuspendGuards();Check(!w.yaaz.gameObject.activeSelf,"Yaaz is gone");Check(Card(f,"SIGNED BY: YAAZ"),"The arrivals sheet is on a card");Check(Heading().Contains("1st Street, north end"),"Last: "+Heading());
        w.ShowLog(true);yield return Wait(.2f);RuntimeCapture("play-papers");Check(w.papers.All(q=>q.page.activeSelf),"All papers and lines can be read again");w.ShowLog(false);yield return Wait(10);Check(Card(f,"PEOPLE: 0"),"Then the personnel file");yield return Wait(10);Check(Card(f,"GRID 16-04"),"Then the coordinates");
        // Lost for ninety seconds: one gentle turn, no words.
        yield return Warp(p,new Vector3(150,0,62.6f));{Time.timeScale=6;float t=Time.time+110;while(Time.time<t&&w.Turns==0)yield return null;Time.timeScale=1;Check(w.Turns==1,"The camera turns once when the player is lost");}
        SuspendGuards();yield return Warp(p,new Vector3(30,0,100));yield return Wait(.6f);RuntimeCapture("play-exit");yield return WalkUntil(p,ExitAt,()=>f.closing.IsPlaying,"The ending plays at the end of 1st Street");yield return Wait(3);RuntimeCapture("play-ending");f.closing.Skip();yield return Wait(1);Check(m.MissionSucceeded&&m.missionMastery.Ghost&&m.missionMastery.Nonlethal,"Complete, unseen and without a takedown");
    }
    static void prompt_Use(this MistSite w){var f=w.flow;Require(f.TryInteract(MistSite.Log,f.player),"The log can be used");}
    static readonly BindingFlags Inner=BindingFlags.Instance|BindingFlags.NonPublic;
    static bool Sees(FieldOfView v)=>(bool)typeof(FieldOfView).GetField("detectPlayer",Inner).GetValue(v);
    static void Calm(FieldOfView v){foreach(var (n,x) in new (string,object)[]{("detectPlayer",false),("hunting",0f),("huntingNow",false),("clearSight",0f)})typeof(FieldOfView).GetField(n,Inner).SetValue(v,x);v.GetComponent<NPCController>().enemyState=EnemyState.Patrol;}
    static bool Face(NPCController g,Vector3 player,float far)
    {
        for(int i=0;i<36;i++){var dir=Quaternion.Euler(0,i*10,0)*Vector3.forward;var at=player+dir*far;if(!NavMesh.SamplePosition(at,out var hit,.12f+Mathf.Abs(at.y),NavMesh.AllAreas)||Flat(hit.position,at)>.12f)continue;var v=g.GetComponent<FieldOfView>();var eye=new Vector3(at.x,player.y+1.6f,at.z);if(Physics.Raycast(eye,-dir,far+1,v.obstacleMask,QueryTriggerInteraction.Ignore)||Physics.CheckSphere(eye,.8f,v.obstacleMask,QueryTriggerInteraction.Ignore))continue;g.GetComponent<NavMeshAgent>().enabled=false;g.transform.SetPositionAndRotation(new Vector3(at.x,player.y,at.z),Quaternion.LookRotation(-dir));Physics.SyncTransforms();return true;}
        return false;
    }
    static float Drawn(FieldOfView v){var q=v.fovMesh.sharedMesh;float far=0;foreach(var x in q.vertices)far=Mathf.Max(far,Flat(v.transform.TransformPoint(x),v.transform.position));return far;}
    // Seven in the fog, ten in the headlights and for a torch; the drawn cone says the same.
    static IEnumerator LightTest()
    {
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.4f);var (m,f,w,p,c)=Now();var plain=w.lookouts.guards[1];var torch=w.lookouts.guards[0];foreach(var q in w.lookouts.guards)if(q!=plain&&q!=torch)q.gameObject.SetActive(false);w.lookouts.enabled=false;foreach(var g in new[]{plain,torch}){g.SetInvestigationPaused(true);g.enabled=false;var v=g.GetComponent<FieldOfView>();v.enabled=true;v.fovMesh.gameObject.SetActive(true);}w.car.Staged=true;
        foreach(var (n,q) in new[]{("red",new Vector3(56,0,8.6f)),("amber",AmberAt),("green",GreenAt)})Check(!w.rules.Lit(q),"The "+n+" light does not cancel the fog");Vector3 fog=new Vector3(110,0,23.5f),beamAt=new Vector3(60,0,56);w.car.Place(beamAt.x-14-w.car.from.x,true);
        foreach(var (g,where,light,reach) in new[]{(plain,fog,false,7f),(plain,beamAt,true,10f),(torch,fog,false,10f)})
        {
            foreach(var q in new[]{plain,torch})if(q!=g){q.GetComponent<NavMeshAgent>().enabled=false;q.transform.position=new Vector3(-60,0,-60);}var v=g.GetComponent<FieldOfView>();g.transform.position=new Vector3(-60,0,-60);yield return Warp(p,where);yield return Wait(.5f);string what=(g==torch?"torch":"no torch")+", player in the "+(light?"headlights":"fog");Check(p.GetComponent<PlayerVisibility>().Lit==light,"The rule agrees: "+what);
            var target=p.GetComponentsInChildren<Collider>().First(q=>q.gameObject.layer==LayerMask.NameToLayer("Player")).transform.position;
            foreach(float off in new[]{.35f,-.35f}){Calm(v);Require(Face(g,target,reach+off),"Room for the guard: "+what);yield return null;yield return null;Calm(v);yield return Wait(.55f);bool saw=Sees(v);Check(saw==off<0,"Sight "+what+" at "+(reach+off).ToString("F2")+": "+saw);if(off>0)Check(Mathf.Abs(Drawn(v)-reach)<.25f,"The cone is drawn to "+Drawn(v).ToString("F2")+", sight is "+reach);}
            RuntimeCapture("light-"+(g==torch?"torch":light?"headlights":"fog"));Calm(v);
        }
        Check(All<Light>().Count(l=>l.isActiveAndEnabled&&l.intensity>.01f)<=4,"At most four real lights: "+string.Join(", ",All<Light>().Where(l=>l.isActiveAndEnabled&&l.intensity>.01f).Select(l=>l.name)));
    }
    static bool OnCrossing(ArmouredCar car)=>Mathf.Abs(car.transform.position.x-Crossing.x)<6.5f||car.zone.Lights(Crossing);
    static IEnumerator Road()
    {
        yield return Fresh();var (m,f,w,p,c)=Now();var car=w.car;w.lookouts.Blind(900);yield return Warp(p,Start);var gaps=new List<float>();float clear=0,shut=0,longest=0,left=float.MaxValue,right=0;bool was=false,seen=false;float began=Time.time;Time.timeScale=3;
        while(Time.time<began+165){bool on=OnCrossing(car);float z=Mathf.Abs(car.transform.position.z-56);Require(z<.1f,"The car stays on the road");left=Mathf.Min(left,car.transform.position.x);right=Mathf.Max(right,car.transform.position.x);if(on&&!was&&seen)gaps.Add(clear);if(on){seen=true;clear=0;shut+=Time.deltaTime;longest=Mathf.Max(longest,shut);}else{clear+=Time.deltaTime;shut=0;}was=on;yield return null;}Time.timeScale=1;
        Check(gaps.Count>=3&&gaps.Min()>=12,"The safe gap after each pass: "+string.Join(", ",gaps.Select(g=>g.ToString("F0")))+" s");Check(longest<12,"It never blocks the crossing: at most "+longest.ToString("F1")+" s");Check(left<-9&&right>199,"It drives from "+left.ToString("F0")+" to "+right.ToString("F0"));
        // Half a second in the light has no effect; behind a parked car there is none; longer calls two guards.
        IEnumerator Ahead(float x,float z,float far){car.Place(x-far-car.from.x,true);car.Staged=true;yield return Warp(p,new Vector3(x,0,z));}yield return Ahead(56,56,20);int calls=car.Calls;car.Staged=false;yield return Wait(.45f);yield return Warp(p,new Vector3(56,0,60.8f));yield return Wait(1);Check(car.Calls==calls,"A short moment in the light does nothing");
        car.Staged=true;car.Place(44-14-car.from.x,true);yield return Warp(p,new Vector3(49.6f,0,51.6f));Check(!car.zone.Lights(p.transform.position),"A parked car gives cover");foreach(var g in w.lookouts.guards)g.SetInvestigationPaused(false);
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.4f);(m,f,w,p,c)=Now();car=w.car;w.lookouts.Blind(900);yield return Ahead(60,57,18);calls=car.Calls;car.Staged=false;float end=Time.time+3;while(Time.time<end&&car.Calls==calls)yield return null;Check(car.Calls==calls+1&&car.Stopped,"In the headlights for .8 seconds: the car stops");yield return Wait(.6f);RuntimeCapture("road-called");int come=w.lookouts.guards.Count(g=>g.enemyState!=EnemyState.Patrol&&g.enemyState!=EnemyState.Idle);Check(come==2,"Two guards come to look: "+come);yield return Warp(p,Start);yield return Wait(7);Check(!car.Stopped&&!m.MissionEnded&&f.CanAct,"It drives on, and the mission goes on");
    }
    static bool InView(Vector3 at,NPCController g,MistSite w,bool full){if(!g.gameObject.activeInHierarchy||g.isDead)return false;var v=g.GetComponent<FieldOfView>();var eye=g.transform.position;eye.y=1.6f;var d=new Vector3(at.x,1.6f,at.z)-eye;float r=full||v.ignoresDark?v.viewRadius:v.viewRadius*w.rules.darkSight;return d.magnitude<r&&Vector3.Angle(g.transform.forward,d)<v.viewAngle/2&&!Physics.Raycast(eye,d.normalized,d.magnitude,v.obstacleMask,QueryTriggerInteraction.Ignore);}
    static IEnumerator Watch()
    {
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.2f);var (m,f,w,p,c)=Now();var gs=w.lookouts.guards;float t=Time.time+9.6f;while(Time.time<t){Require(gs.All(g=>g.PlayerDetectionCount==0),"Nobody sees the player in the first ten seconds");yield return null;}Check(true,"Nobody sees the player in the first ten seconds");w.lookouts.Blind(400);
        var spots=Checks.Where(q=>q.Item1!="start").Concat(new[]{("south street, G1",new Vector3(46,0,23.6f)),("2nd street, G3",new Vector3(82,0,24)),("raised road, G6",new Vector3(102,0,36)),("main road, north",new Vector3(82,0,62)),("north street, G8",new Vector3(128,0,88)),("3rd street, G9",new Vector3(141,0,72)),("north street, G10",new Vector3(60,0,89)),("1st street, G11",new Vector3(30,0,92)),("green light, Yaaz",YaazAt)}).ToArray();
        var clear=new float[spots.Length];var best=new float[spots.Length];var last=gs.Select(g=>g.transform.position).ToArray();var walked=new float[gs.Length];string through="",station="";t=Time.time+130;
        while(Time.time<t){Time.timeScale=Mathf.Clamp(.14f/Mathf.Max(.01f,Time.unscaledDeltaTime),1,5);for(int i=0;i<gs.Length;i++){var at=gs[i].transform.position;if((at-last[i]).sqrMagnitude>.0001f&&Physics.Linecast(last[i]+Vector3.up*1.2f,at+Vector3.up*1.2f,out var hit,1,QueryTriggerInteraction.Ignore)&&hit.collider.transform.IsChildOf(world))through+=gs[i].name+" "+hit.collider.name+"; ";walked[i]+=Flat(at,last[i]);last[i]=at;if(Flat(at,YaazAt)<8)station=gs[i].name;}for(int k=0;k<spots.Length;k++){clear[k]=gs.Any(g=>InView(spots[k].Item2,g,w,false))?0:clear[k]+Time.deltaTime;best[k]=Mathf.Max(best[k],clear[k]);}yield return null;}Time.timeScale=1;
        for(int k=0;k<spots.Length;k++)validation.AppendLine("INFO: longest safe gap, "+spots[k].Item1+": "+best[k].ToString("F0")+" s");Check(through=="","Nobody walks through a wall "+through);Check(station=="","No guard comes nearer than 8 to the meeting "+station);Check(best.All(b=>b>=8),"Every place is free for at least 8 seconds");Check(walked.All(q=>q>20),"The patrols walk: "+string.Join(" ",walked.Select(x=>x.ToString("F0"))));
    }
    static float Gap(Animator a,float ground){float low=99;foreach(var s in a.GetComponentsInChildren<SkinnedMeshRenderer>().Where(q=>q.enabled)){var m=new Mesh();s.BakeMesh(m,true);var t=s.transform;foreach(var v in m.vertices)low=Mathf.Min(low,t.TransformPoint(v).y);UnityEngine.Object.Destroy(m);}return low-ground;}
    // All seven, played to their end with one character.
    static IEnumerator Cuts(string id)
    {
        float worst=0;string gaps="";Cast(id);yield return Reload();var (m,f,w,p,c)=Now();var name=p.GetComponent<CharacterActivator>().ActiveCharacter.displayName.ToUpperInvariant();string plain=name.Replace("LT. ",""),other=id=="yaaz"?"SOURCE":"YAAZ";Check(p.GetComponent<CharacterActivator>().ActiveCharacter.id==id,"Playing as "+name);var cine=m.missionCinematic;Time.timeScale=2.4f;
        void Feet(Animator a,float ground,string what){float g=Gap(a,ground);gaps+=what+": "+g.ToString("F3")+"; ";worst=Mathf.Max(worst,Mathf.Abs(g));}
        IEnumerator Restored(MissionClosingSequence s,string what){float end=Time.time+5;while(Time.time<end&&!f.CanAct)yield return null;yield return Wait(.6f);Check(f.CanAct&&s.RestoreCount==1&&p.GetComponent<CharacterActivator>().ActiveModel.GetComponentsInChildren<SkinnedMeshRenderer>().Any(q=>q.enabled)&&!s.actors.activeSelf&&s.cameras.All(q=>!q.gameObject.activeSelf),"Control is back after "+what);}
        var said=new List<string>();var shots=new Queue<float>(new[]{1f,6,9.4f,12,15.4f});while(cine.IsBlockingGameplay){if(cine.subtitle.text.Length>0&&!said.Contains(cine.subtitle.text))said.Add(cine.subtitle.text);if(shots.Count>0&&cine.opening.time>=shots.Peek()){if(shots.Peek()>9)Feet(cine.playerActor,cine.actorStaging[0].start.y,"1");RuntimeCapture("cut-"+id+"-1-"+shots.Dequeue().ToString("00"));}yield return null;}Check(said.SequenceEqual(new[]{name+": Commander?",name+": I'll find my own way."}),"What is said: "+string.Join(" / ",said));yield return Wait(2.6f);Check(f.CanAct,"Control is back after the opening");SuspendGuards();Check(w.PlayerName==plain&&w.Contact==other&&!w.named.Any(l=>l.text.Contains("{")||id!="ahmed"&&l.text.Contains("AHMED")),"The papers carry "+w.PlayerName+" and "+w.Contact);
        IEnumerator Look(MissionClosingSequence s,string number,float[] at,string[] lines){float t=Time.time+12;while(Time.time<t&&!s.IsPlaying)yield return null;Check(s.IsPlaying,"Cutscene "+number+" plays");var q=new Queue<float>(at);said.Clear();var label=s.overlay.transform.Find("Subtitle").GetComponentInChildren<TMP_Text>(true);while(s.IsPlaying){if(label.text.Length>0&&!said.Contains(label.text)){yield return null;if(!said.Contains(label.text)&&label.text.Length>0)said.Add(label.text);}if(q.Count>0&&s.director.time>=q.Peek()){foreach(var a in s.actorStaging)if(a.animator!=null&&a.animator.gameObject.activeInHierarchy)Feet(a.animator,a.start.y,number);RuntimeCapture("cut-"+id+"-"+number+"-"+q.Dequeue().ToString("00"));}yield return null;}Check(said.SequenceEqual(lines),"What is said in "+number+": "+string.Join(" / ",said));if(!m.MissionEnded&&s!=f.closing)yield return Restored(s,"cutscene "+number);}
        yield return Warp(p,new Vector3(53,0,8.4f));yield return Look(f.interludes[0],"3",new[]{1.4f,4},Array.Empty<string>());SuspendGuards();yield return Warp(p,new Vector3(106.6f,0,44.6f));yield return Look(w.amberScene,"4",new[]{1.4f,4.6f,8,10,11.6f},Array.Empty<string>());SuspendGuards();yield return Warp(p,new Vector3(99,0,66));yield return Wait(.5f);yield return Warp(p,GreenAt);yield return Look(w.meeting,"6",new[]{2f,5,9,12.2f,15,18.6f},new[]{other+": I signed for five from the island. The file says none arrived.",other+": The records don't match what happened."});SuspendGuards();
        yield return Warp(p,new Vector3(30,0,104));yield return WalkUntil(p,ExitAt,()=>f.closing.IsPlaying,"The last cutscene plays");yield return Look(f.closing,"7",new[]{1f,3.4f,6},Array.Empty<string>());yield return Wait(1);Check(m.MissionSucceeded,"The mission is complete");validation.AppendLine("INFO: feet above the ground: "+gaps);Check(worst<.07f,"Nobody floats or sinks: "+worst.ToString("F3"));
    }

    // ---- How long it is: somebody who knows the way walks all of it, and waits for guards and for the car. Never caught, never lost, so a person needs longer.
    static bool Seen(Vector3 at,MistSite w,float more){foreach(var g in w.lookouts.guards){if(g.isDead||!g.gameObject.activeInHierarchy)continue;var v=g.GetComponent<FieldOfView>();var eye=g.transform.position+Vector3.up*1.6f;var d=at+Vector3.up*1.2f-eye;if(d.magnitude<(v.ignoresDark||w.rules.Lit(at)?v.viewRadius:7)+more&&Vector3.Angle(g.transform.forward,new Vector3(d.x,0,d.z))<v.viewAngle/2+6&&!Physics.Raycast(eye,d.normalized,d.magnitude,v.obstacleMask,QueryTriggerInteraction.Ignore))return true;}return false;}
    static IEnumerator Length()
    {
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.4f);var (m,f,w,p,c)=Now();var a=p.GetComponent<NavMeshAgent>();float walking=0,waiting=0,walked=0;int exposed=0;bool was=false;var told=new List<string>();float began=Time.time,since=began;var path=new NavMeshPath();
        IEnumerator Film(){foreach(var s in f.interludes.Append(f.closing))while(s.IsPlaying){s.Skip();yield return null;}yield return Wait(.3f);}
        IEnumerator Go(string what,Func<bool> there,params Vector3[] ways)
        {
            foreach(var to in ways){var line=new List<Vector3>();float plan=0,stood=0,brave=0,end=Time.time+500;while(!there()&&!m.MissionEnded&&Flat(p.transform.position,to)>1.2f)
            {
                Require(Time.time<end,"Reached "+to+" from "+p.transform.position);if(!f.CanAct){yield return Film();continue;}w.lookouts.Blind(5);Time.timeScale=Mathf.Clamp(.2f/Mathf.Max(.01f,Time.unscaledDeltaTime),1,8);if(Time.time>plan){plan=Time.time+.8f;if(a.CalculatePath(Floor(to),path)&&path.corners.Length>1)line=path.corners.Skip(1).ToList();}
                var here=p.transform.position;while(line.Count>1&&Flat(here,line[0])<.5f)line.RemoveAt(0);if(line.Count==0){yield return null;continue;}var way=line[0]-here;way.y=0;var ahead=here+Vector3.ClampMagnitude(way,5);bool now=Seen(here,w,0);if(now&&!was)exposed++;was=now;
                // The car: wait beside the road until it has gone by.
                bool road=here.z<51&&ahead.z>=51||here.z>61.2f&&ahead.z<=61.2f;float gap=(w.car.transform.position.x-here.x)*(w.car.Outward?-1:1);bool car=road&&gap>-4&&gap<62;
                if(car||brave<=0&&!now&&Seen(ahead,w,1)){waiting+=Time.deltaTime;stood+=car?0:Time.deltaTime;if(stood>25){brave=3;stood=0;}yield return null;continue;}brave-=Time.deltaTime;var step=Vector3.ClampMagnitude(way,PlayerScript.TopSpeed*Time.deltaTime);a.Move(step);walked+=step.magnitude;walking+=Time.deltaTime;yield return null;
            }}
            while(!f.CanAct&&!m.MissionEnded)yield return Film();told.Add(what+" "+(Time.time-since).ToString("F0")+" s");since=Time.time;
        }
        yield return Go("red",()=>Done(f,MistSite.Red),new Vector3(30,0,8),new Vector3(30,0,-7),new Vector3(50,0,-7),new Vector3(54,0,8));yield return Go("amber",()=>Done(f,MistSite.Amber),new Vector3(80,0,20),new Vector3(100,0,30),AmberAt);yield return Go("log",()=>false,new Vector3(110,0,28),LogAt);f.TryInteract(MistSite.Log,p);yield return Go("road",()=>Done(f,MistSite.Cross),Crossing,new Vector3(99,0,66));yield return Go("green",()=>Done(f,MistSite.Green),new Vector3(99,0,87),new Vector3(141,0,86),GreenAt);yield return Go("way out",()=>false,new Vector3(141,0,86),new Vector3(32,0,88),ExitAt);yield return Wait(.5f);while(f.closing.IsPlaying)yield return Film();yield return Wait(1);
        Time.timeScale=1;float all=walking+waiting;validation.AppendLine("INFO: one clean pass with the log, by somebody who knows the way: "+(int)(all/60)+":"+((int)all%60).ToString("00")+"; walking "+walking.ToString("F0")+" s ("+walked.ToString("F0")+" units), waiting "+waiting.ToString("F0")+" s; in view "+exposed+" times; stages: "+string.Join(", ",told)+"; cutscenes 61 s more");Check(m.MissionSucceeded,"The whole mission can be walked from start to finish");
    }
}
