using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object=UnityEngine.Object;

// VEIL OF MIST: the civilians in the streets, with the models of the Civilian folder.
public static partial class MistReconstruction
{
    const string Civil="Assets/Model/Ahmed New Models/Civilian";
    // A copy of a clip whose rise and fall stay in the body and whose way ahead is left to the walker.
    static AnimationClip Baked(string name,string source)
    {
        var path=Folder+"/"+name+".anim";var c=Object.Instantiate(ClipAt(source));c.name=name;var s=AnimationUtility.GetAnimationClipSettings(c);s.loopTime=true;s.loopBlendOrientation=true;s.keepOriginalOrientation=true;s.loopBlendPositionY=true;s.keepOriginalPositionY=true;s.heightFromFeet=false;s.loopBlendPositionXZ=false;AnimationUtility.SetAnimationClipSettings(c,s);
        var old=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(old==null){AssetDatabase.CreateAsset(c,path);return c;}EditorUtility.CopySerialized(c,old);Object.DestroyImmediate(c);EditorUtility.SetDirty(old);return old;
    }
    static void Civilians()
    {
        // The models arrive without a human skeleton and with pictures too large for a phone.
        foreach(var q in AssetDatabase.FindAssets("t:Model",new[]{Civil}).Select(AssetDatabase.GUIDToAssetPath)){var i=(ModelImporter)AssetImporter.GetAtPath(q);if(i.animationType==ModelImporterAnimationType.Human)continue;i.animationType=ModelImporterAnimationType.Human;i.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;i.importAnimation=false;i.SaveAndReimport();}
        foreach(var q in AssetDatabase.FindAssets("t:Texture2D",new[]{Civil}).Select(AssetDatabase.GUIDToAssetPath)){if(AssetImporter.GetAtPath(q) is TextureImporter i&&i.maxTextureSize>1024){i.maxTextureSize=1024;i.SaveAndReimport();}}
        var hold=Group("Civilians",town);var folk=hold.gameObject.AddComponent<StreetPeople>();life.folk=folk;var clips=new Dictionary<string,AnimationClip>{["stand"]=Baked("Civilian standing",Stand),["talk"]=Baked("Civilian talking",Talk),["walk"]=Baked("Civilian walk",WalkSource),["run"]=Baked("Civilian run",Sprint)};AssetDatabase.SaveAssets();float walk=ClipAt(WalkSource).averageSpeed.z,run=ClipAt(Sprint).averageSpeed.z;
        var models=new[]{"Mama","StreetBoy","StreetBoy_1","StreetGirl","muscular man 3d model","old man 3d model"};var told="walk "+walk+" run "+run+"\n";var soles=new Dictionary<string,float>();var list=new List<StreetPeople.Person>();int agent=All<PlayerScript>().Single().GetComponent<NavMeshAgent>().agentTypeID;float street=Seen(new Vector3(-7,0,30));
        float Low(string model,string clip,Animator a){string key=model+clip;if(!soles.TryGetValue(key,out float v)){var s=Soles(a,Folder+"/"+clips[clip].name+".anim",10);Array.Sort(s);soles[key]=v=s[2];}return v;}
        void One(int m,float x,float z,float yaw,string calm,params Vector3[] way)
        {
            string dir=Civil+"/"+models[m],path=AssetDatabase.FindAssets("t:Model",new[]{dir}).Select(AssetDatabase.GUIDToAssetPath).Single();var go=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),hold);assets.Add(path);var a=go.GetComponentInChildren<Animator>();Require(a!=null&&a.isHuman&&a.avatar.isValid,"The model has a human skeleton: "+path);a.runtimeAnimatorController=null;a.applyRootMotion=false;
            foreach(var c in go.GetComponentsInChildren<Collider>())Object.DestroyImmediate(c);var size=new[]{.96f,.94f,.93f,.92f,1.03f,.95f}[m];CharacterVisualScale.FitStanding(go.transform,a,go.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight*size,0);go.name="Civilian / "+models[m].Replace(" 3d model","")+" "+(list.Count+1);
            var at=new Vector3(x,street,z);foreach(var q in way.Append(at))Require(NavMesh.SamplePosition(q,out var hit,.8f,NavMesh.AllAreas)&&Flat(hit.position,q)<.4f,"A civilian stands on open ground: "+q);go.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));var skins=go.GetComponentsInChildren<SkinnedMeshRenderer>();
            if(!soles.ContainsKey(models[m]+"walk"))told+=models[m]+": "+skins.Sum(s=>s.sharedMesh.triangles.Length/3)+" triangles, "+skins[0].sharedMaterial.shader.name+", picture "+(skins[0].sharedMaterial.mainTexture!=null?skins[0].sharedMaterial.mainTexture.name+" "+skins[0].sharedMaterial.mainTexture.width:"NONE")+"\n";
            float unit=a.humanScale*a.transform.lossyScale.y;var p=new StreetPeople.Person{body=a,calm=clips[calm],walk=clips["walk"],run=clips["run"],walkPace=walk*unit,runPace=run*unit,soles=new Vector3(Low(models[m],calm,a),Low(models[m],"walk",a),Low(models[m],"run",a)),way=way,rest=5+list.Count%4};
            go.transform.SetPositionAndRotation(at,Quaternion.Euler(0,yaw,0));var n=go.AddComponent<NavMeshAgent>();n.agentTypeID=agent;n.radius=.4f/go.transform.lossyScale.x;n.height=2.6f/go.transform.lossyScale.y;n.baseOffset=-p.soles.x/go.transform.lossyScale.y;n.obstacleAvoidanceType=ObstacleAvoidanceType.LowQualityObstacleAvoidance;p.agent=n;foreach(var s in skins)s.updateWhenOffscreen=false;list.Add(p);
        }
        Vector3 V(float x,float z)=>new Vector3(x,street,z);
        // Near the start, in front of the chemist and at the first stall.
        One(5,-8.75f,30.4f,90,"talk");One(0,-7.25f,30.5f,270,"stand");One(1,-6,16.4f,90,"stand",V(-6,16.4f),V(22,16.4f));One(3,16,28.9f,90,"stand",V(16,28.9f),V(23.6f,28.9f),V(23.6f,46));
        // South street, on the way to the tower, and the video club.
        One(4,41.6f,17,20,"talk");One(2,42.3f,18.3f,200,"stand");One(0,43.25f,64,90,"stand");One(1,44.75f,64.1f,270,"talk");
        // Provision store, east.
        One(3,151.25f,17.7f,90,"talk");One(5,152.75f,17.8f,270,"stand");One(4,150,30.4f,90,"stand",V(150,30.4f),V(184,30.4f));
        // North street.
        One(0,91.4f,92.9f,60,"stand");One(2,76,94.2f,90,"stand",V(76,94.2f),V(88,96.2f));One(5,56,95.2f,90,"stand",V(56,95.2f),V(69,95.2f));One(1,152,96,90,"stand",V(152,96),V(183,95.4f));
        folk.people=list.ToArray();folk.refuges=new[]{V(-20,-6),V(-18,60),V(-18,96),V(24,-6),V(24,60),V(52,-6),V(96,-7),V(66,62),V(118,-7),V(30,104),V(112,62),V(170,-6),V(196,24),V(196,60),V(196,96),V(166,60),V(120,104),V(66,104)}.Select(q=>NavMesh.SamplePosition(q,out var hit,6,NavMesh.AllAreas)?hit.position:Vector3.positiveInfinity).Where(q=>q.x<9999).ToArray();
        File.WriteAllText(Evidence+"/people.txt",told+list.Count+" civilians, "+folk.refuges.Length+" refuges\n"+string.Join("\n",soles.Select(q=>q.Key+" "+q.Value.ToString("F3"))));Require(folk.refuges.Length>=8,"Places to run to: "+folk.refuges.Length);
    }

    static IEnumerator PeopleTest()
    {
        yield return Reload();All<GameManager>().Single().missionCinematic.Skip();yield return Wait(.5f);var (m,f,w,p,c)=Now();var folk=life.folk;Check(!life.cars.Any(q=>q.body.name.Contains("Truck_01")),"No canopy truck: "+string.Join(", ",life.cars.Select(q=>q.body.name)));w.lookouts.Blind(900);
        foreach(var (n,q) in new[]{("start",new Vector3(-7,0,25)),("tower",new Vector3(42,0,22)),("north",new Vector3(90,0,89)),("shop",new Vector3(152,0,23))}){yield return Warp(p,q);yield return Wait(1.2f);RuntimeCapture("people-"+n);}
        var walker=folk.people[2];yield return Warp(p,new Vector3(6,0,23));float t=Time.time+14;while(Time.time<t&&walker.agent.velocity.magnitude<1)yield return null;yield return Wait(.6f);Check(walker.agent.velocity.magnitude>.9f&&walker.agent.velocity.magnitude<1.5f,"They walk slowly: "+walker.agent.velocity.magnitude.ToString("F2"));RuntimeCapture("people-walk");
        float worst=0;foreach(var q in folk.people.Take(3)){float g=Gap(q.body,q.agent.nextPosition.y);worst=Mathf.Max(worst,Mathf.Abs(g));}Check(worst<.12f,"Feet on the ground: "+worst.ToString("F3"));
        // A real guard sees the player and opens fire.
        int shots=0;Vector3 from=default;void Count(Vector3 a,Vector3 b){if(shots++==0)from=a;}Weapon.Fired+=Count;var before=folk.people.Select(q=>q.body.transform.position).ToArray();
        try{
            typeof(GuardLookouts).GetProperty("Grace").SetValue(w.lookouts,0f);var guard=w.lookouts.guards.First(g=>g.name.Contains("G1 ")||g.name.EndsWith("G1"));yield return Warp(p,new Vector3(2,0,24.5f));Require(guard.GetComponent<NavMeshAgent>().Warp(Floor(new Vector3(11,0,24.5f))),"The guard comes near the civilians");guard.transform.rotation=Quaternion.Euler(0,270,0);t=Time.time+30;while(Time.time<t&&shots==0){if(Flat(p.transform.position,guard.transform.position)>9)yield return Warp(p,guard.transform.position+guard.transform.forward*6);yield return null;}
            Check(shots>0,"A guard fires at the player");before=folk.people.Select(q=>q.body.transform.position).ToArray();var close=folk.people.Where((q,i)=>!q.gone&&Flat(before[i],from)<folk.hears-1).ToArray();Check(close.Length>0,"Civilians nearby: "+close.Length);for(int i=1;i<=5;i++){yield return Wait(.35f);RuntimeCapture("people-run-"+i);}Check(close.All(q=>q.gone||q.afraid),"All of them run");Check(close.Any(q=>q.gone||q.agent.velocity.magnitude>4),"They run fast: "+string.Join(" ",close.Select(q=>q.agent.velocity.magnitude.ToString("F1"))));
            w.lookouts.Blind(900);t=Time.time+16;while(Time.time<t&&close.Any(q=>!q.gone))yield return null;Check(close.All(q=>q.gone),"The street is clear after "+(16-(t-Time.time)).ToString("F0")+" s");RuntimeCapture("people-clear");Check(folk.people.Any(q=>!q.afraid),"Who is far away stays: "+folk.people.Count(q=>!q.afraid));
        }finally{Weapon.Fired-=Count;}
    }
}
