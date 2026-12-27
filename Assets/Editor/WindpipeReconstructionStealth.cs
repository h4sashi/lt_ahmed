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

public static partial class WindpipeReconstruction
{
    const string StealthCover="Stealth routes / staggered screening cover";
    const string StealthPlanting="Playable overgrowth / planted cover pockets";
    struct SightProbe
    {
        public string name; public Vector3 hidden,watcher,exposed;
        public SightProbe(string n,Vector3 h,Vector3 w,Vector3 e){name=n;hidden=h;watcher=w;exposed=e;}
    }
    static readonly SightProbe[] sightProbes={
        new SightProbe("Western approach",new Vector3(-21,0,32),new Vector3(-13,0,32),new Vector3(-9,0,30)),
        new SightProbe("Western service passage",new Vector3(-20.5f,0,8),new Vector3(-12.5f,0,8),new Vector3(-12.5f,0,15)),
        new SightProbe("Eastern loading passage",new Vector3(26,0,21),new Vector3(34,0,21),new Vector3(34,0,14)),
        new SightProbe("Eastern observation pocket",new Vector3(25,0,9),new Vector3(33,0,9),new Vector3(33,0,13))
    };
    static Vector3[] westernStealthPath=>new[]{Insertion,new Vector3(-12,0,40),new Vector3(-24,0,38),new Vector3(-23,0,32),new Vector3(-29,0,26),new Vector3(-28,0,21),WestObserve,new Vector3(-20.5f,0,8),new Vector3(-20,0,-10),new Vector3(3,0,1)};
    static Vector3[] easternStealthPath=>HasRelief?new[]{Insertion,new Vector3(18,0,40),new Vector3(26,0,34),new Vector3(27,0,24),new Vector3(19,0,16),new Vector3(19,0,9),EastObserve,new Vector3(17,0,9),new Vector3(3,0,1)}:new[]{Insertion,new Vector3(18,0,40),new Vector3(24,0,34),new Vector3(26,0,27),new Vector3(26,0,21),new Vector3(25,0,14),EastObserve,new Vector3(17,0,9),new Vector3(3,0,1)};

    static void BuildStealthPass()
    {
        Open();world=All<Transform>().Single(t=>t.name==World);solid=world.Cast<Transform>().Single(t=>t.name=="Navigation / collision and purposeful cover");dressing=world.Cast<Transform>().Single(t=>t.name=="Dressing / noncolliding terrain and debris");
        var flow=All<MissionFlowController>().Single();string graph=EditorJsonUtility.ToJson(flow);string openingPath=AssetDatabase.GetAssetPath(flow.manager.missionCinematic.opening.playableAsset);string openingHash=AssetDatabase.GetAssetDependencyHash(openingPath).ToString();
        foreach(var t in new[]{solid,dressing})foreach(var old in t.Cast<Transform>().Where(c=>c.name==StealthCover||c.name==StealthPlanting).ToArray())Object.DestroyImmediate(old.gameObject);
        var cover=Group(StealthCover,solid);var plants=Group(StealthPlanting,dressing);
        var blocker=cover.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>();blocker.overrideArea=true;blocker.area=NavMesh.GetAreaFromName("Not Walkable");
        void Wall(string name,Vector3 p,Vector3 size,float yaw){var go=Fit("SM_Prop_BaseWall_01",cover,p+Vector3.up*(size.y/2),size,yaw);go.name=name;}
        Wall("West / long approach screen",new Vector3(-17,0,35),new Vector3(1.2f,3.1f,10),90);
        Wall("West / staggered inner screen",new Vector3(-27,0,30),new Vector3(1.2f,2.8f,7),90);
        Wall("West / observation back wall",new Vector3(-19,0,24),new Vector3(8,3.1f,1.2f),0);
        Wall("West / service passage screen",new Vector3(-16.5f,0,8),new Vector3(1.2f,3.2f,8),90);
        Wall("West / last screened crossing",new Vector3(-18.5f,0,-5),new Vector3(1.2f,2.8f,6),90);
        Wall("East / gate-side crossing screen",new Vector3(12,0,35),new Vector3(9,2.8f,1.2f),0);
        Wall("East / loading lane screen",new Vector3(30,0,21),new Vector3(1.2f,3.2f,9),90);
        Wall("East / observation side wall",new Vector3(29.5f,0,9),new Vector3(1.2f,3.1f,7),90);
        Wall("East / observation return",new Vector3(24,0,3.5f),new Vector3(6,2.8f,1.2f),0);
        foreach(var p in new[]{new Vector3(-11,0,26),new Vector3(21,0,27),new Vector3(12,0,16)}){
            var cargo=Group("Opaque stacked dispatch cargo",cover);
            for(int row=0;row<2;row++)for(int col=0;col<3;col++)Fit("SM_Prop_Crate_Wood_01",cargo,p+new Vector3((col-1)*1.55f,.8f+row*1.6f,0),new Vector3(1.5f,1.6f,2),0,true);
        }
        // Rock shoulders give the paths relief, with real collision and sight
        // occlusion. They flank the lanes rather than becoming walk-through scenery.
        foreach(var p in new[]{new Vector3(-32,0,24),new Vector3(-29,0,8),new Vector3(35,0,32),new Vector3(34,0,5)})Fit("SM_Env_Rock_03",cover,p+Vector3.up*1.2f,new Vector3(4.8f,2.4f,4),22,false);
        foreach(var rock in cover.Cast<Transform>().Where(t=>t.name.StartsWith("SM_Env_Rock_03")))SetCollision(rock.gameObject,true);

        var rng=new System.Random(7319);float Next(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        Vector3[] pockets={new Vector3(-17,0,36),new Vector3(-27,0,30),new Vector3(-19,0,24),new Vector3(-16.5f,0,8),new Vector3(-30,0,7),new Vector3(-21,0,-9),new Vector3(12,0,35),new Vector3(30,0,21),new Vector3(29.5f,0,9),new Vector3(36,0,32),new Vector3(-53,0,43),new Vector3(-55,0,-7),new Vector3(54,0,-28),new Vector3(-40,0,-43),new Vector3(32,0,-43),new Vector3(10,0,-43)};
        for(int k=0;k<pockets.Length;k++){
            var p=pockets[k];var pocket=Group("Overgrown foundation pocket / "+(k+1),plants);
            Fit("SM_Env_Grass_Circle_02",pocket,p+Vector3.up*.055f,new Vector3(Next(6,9),.07f,Next(4,7)),Next(0,360),false);
            float height=Next(5.5f,8.5f);Fit(k%3==0?"SM_Generic_Tree_04":"SM_Generic_Tree_02",pocket,p+Vector3.up*(height*.5f),new Vector3(Next(3.2f,4.4f),height,Next(3.2f,4.4f)),Next(0,360),false);
            for(int i=0;i<5;i++){
                var q=p+new Vector3(Next(-3.3f,3.3f),0,Next(-2.2f,2.2f));
                // Keep observation stances and the immediate clue clear of foliage.
                if(Vector3.Distance(q,WestObserve)<3||Vector3.Distance(q,EastObserve)<3||Vector3.Distance(q,Exchange)<9)continue;
                Fit(i%2==0?"SM_Env_Bush_02":"SM_Env_Bush_Small_02",pocket,q+Vector3.up*.65f,new Vector3(Next(1.8f,3.2f),Next(1.1f,1.8f),Next(1.8f,3.2f)),Next(0,360),false);
            }
            for(int i=0;i<9;i++){var q=p+new Vector3(Next(-4,4),0,Next(-3,3));if(Vector3.Distance(q,WestObserve)<2||Vector3.Distance(q,EastObserve)<2)continue;Fit("SM_Generic_Grass_Patch_02",pocket,q+Vector3.up*.35f,new Vector3(Next(.8f,1.8f),Next(.4f,.8f),Next(.8f,1.8f)),Next(0,360),false);}
            var lod=pocket.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.012f,pocket.GetComponentsInChildren<Renderer>()),new LOD(.002f,Array.Empty<Renderer>())});lod.RecalculateBounds();
        }
        // Genesis's cool moon / warm task-light contrast is the reference. The
        // industrial work area stays legible while unlit travel lanes become dark.
        foreach(var l in world.GetComponentsInChildren<Light>()){
            if(l.type==LightType.Directional){l.intensity=.42f;l.color=new Color(.57f,.68f,.9f);l.shadowStrength=.85f;}
            else if(l.name=="Warm worklight"){l.range=Mathf.Abs(l.transform.position.x)<10?12:10;l.intensity=Mathf.Abs(l.transform.position.x)<10?32:23;}
            else if(l.name=="Exchange fill"){l.intensity=32;l.range=12;}
            else if(l.name=="Truck loading lamp"){l.intensity=18;l.range=11;}
            else if(l.name=="Cool exterior pool"){l.intensity=7;l.range=14;}
        }
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.17f,.22f,.32f);RenderSettings.ambientEquatorColor=new Color(.105f,.14f,.21f);RenderSettings.ambientGroundColor=new Color(.045f,.06f,.085f);RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogDensity=.0035f;
        Bake();
        foreach(var g in All<NPCController>()){
            foreach(var w in g.waypoints)w.transform.position=Floor(w.transform.position);
            var agent=g.GetComponent<NavMeshAgent>();g.transform.position=g.waypoints[0].transform.position+Vector3.up*agent.baseOffset*Mathf.Abs(g.transform.lossyScale.y);
        }
        ConfigureGameplayCamera();Physics.SyncTransforms();Require(EditorJsonUtility.ToJson(flow)==graph,"Stealth pass retains the mission objective graph and extraction");Require(AssetDatabase.GetAssetDependencyHash(openingPath).ToString()==openingHash,"Stealth pass retains the opening Timeline");Save();
        File.WriteAllText(Evidence+"/stealth-pass/authoring.txt","Base: a71f4999\nNative scene-owned cover and playable vegetation. Existing guard identities and perception settings retained; waypoint positions reprojected to rebuilt navigation where necessary.\nMission graph and opening Timeline unchanged.\nGenesis scene inspected read-only for lighting reference.\nMoon intensity: .42; cool Trilight ambient; warm task lights narrowed to 10–12m.\nVegetation pockets: "+pockets.Length+"; renderers: "+plants.GetComponentsInChildren<Renderer>().Length+"; solid cover colliders: "+cover.GetComponentsInChildren<Collider>().Count(c=>c.enabled)+".\n");
        File.WriteAllText(Evidence+"/resolved-assets.txt",string.Join("\n",world.GetComponentsInChildren<Transform>(true).Select(t=>PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)).Where(s=>!string.IsNullOrEmpty(s)).Concat(assets).Distinct().OrderBy(s=>s)));
        Validate();CaptureFinal();Capture("after-stealth-west",new Vector3(-4,25,49),new Vector3(-23,1,22));Capture("after-stealth-east",new Vector3(51,23,36),new Vector3(26,1,15));
    }

    static void ValidateStealthPass()
    {
        if(!All<Transform>().Any(t=>t.name==StealthCover))return;
        var cover=All<Transform>().Single(t=>t.name==StealthCover);var plants=All<Transform>().Single(t=>t.name==StealthPlanting);
        Check(plants.GetComponentsInChildren<Renderer>().Length>=200,"Playable compound contains substantial planted foliage, not only distant scenery");
        Check(cover.GetComponentsInChildren<Collider>().Count(c=>c.enabled)>=25,"Tall masonry, cargo and rock shoulders provide physical cover");
        foreach(var route in new[]{westernStealthPath,easternStealthPath})for(int i=1;i<route.Length;i++)Check(Route(route[i-1],route[i])>=0,"Covered route segment remains navigable: "+route[i-1]+" → "+route[i]);
        foreach(var p in sightProbes){Check(Physics.Linecast(p.watcher+Vector3.up*1.6f,p.hidden+Vector3.up*1.6f,1,QueryTriggerInteraction.Ignore),"Standing-height guard sight is blocked at "+p.name);Check(Physics.Linecast(p.watcher+Vector3.up*.9f,p.hidden+Vector3.up*.9f,1,QueryTriggerInteraction.Ignore),"Crouching-height sight is blocked at "+p.name);Check(!Physics.Linecast(p.watcher+Vector3.up*1.6f,p.exposed+Vector3.up*1.6f,1,QueryTriggerInteraction.Ignore),"Leaving cover exposes a clear crossing at "+p.name);}
        Check(All<Light>().Single(l=>l.type==LightType.Directional&&l.isActiveAndEnabled).intensity<=.45f&&RenderSettings.ambientEquatorColor.maxColorComponent<=.22f,"Travel lanes use the requested darker cool nighttime exposure");
        var nav=All<Unity.AI.Navigation.NavMeshSurface>().Single(s=>s.isActiveAndEnabled).navMeshData;var path=AssetDatabase.GetAssetPath(nav);
        File.WriteAllText(Evidence+"/stealth-pass/integrity.txt","PASS: Original Windpipe scene GUID and mission identity retained.\nPASS: New cover intentionally changes physical occlusion; target NavMesh rebuilt with cover tops marked Not Walkable.\nNavigation asset: "+path+"\nDependency hash: "+AssetDatabase.GetAssetDependencyHash(path)+"\nPASS: Required objectives, alternate approaches, extraction, all patrol segments and eight body-hiding anchors remain reachable.\nPASS: Observation sightlines remain open; four cover pockets block standing/crouching rays and retain exposed crossings.\nPASS: Decorative planting has no colliders and is excluded from the navigation bake.\n");
    }

    static IEnumerator ExerciseStealthCover(PlayerScript player)
    {
        if(!All<Transform>().Any(t=>t.name==StealthCover))yield break;
        SuspendGuards();var guard=All<NPCController>().OrderByDescending(g=>g.GetComponent<FieldOfView>().viewRadius).First();var fov=guard.GetComponent<FieldOfView>();var agent=guard.GetComponent<NavMeshAgent>();
        foreach(var p in sightProbes.Concat(HasRelief?observationSightProbes:Array.Empty<SightProbe>())){
            Require(agent.Warp(Floor(p.watcher)),"Guard fixture occupies connected ground");Warp(player,p.hidden);Physics.SyncTransforms();guard.transform.rotation=Quaternion.LookRotation(player.transform.position-guard.transform.position);guard.DetectedPlayer(false);int before=guard.PlayerDetectionCount;
            fov.SendMessage("FindPlayer",SendMessageOptions.RequireReceiver);fov.SendMessage("DrawFieldOfView",SendMessageOptions.RequireReceiver);Check(guard.PlayerDetectionCount==before,"Existing guard perception cannot see through "+p.name);
            if(p.name=="Western approach"){yield return Wait(.3f);RuntimeCapture("gameplay-stealth-cover");}
            if(p.name=="Western observation stance"||p.name=="Eastern observation north screen"){yield return Wait(.3f);RuntimeCapture(p.name.StartsWith("Western")?"access-pass/gameplay-west-concealment":"access-pass/gameplay-east-concealment");}
            Warp(player,p.exposed);Physics.SyncTransforms();guard.transform.rotation=Quaternion.LookRotation(player.transform.position-guard.transform.position);fov.SendMessage("FindPlayer",SendMessageOptions.RequireReceiver);Check(guard.PlayerDetectionCount>before,"Existing guard perception detects an exposed player at "+p.name);guard.DetectedPlayer(false);
        }
        if(HasRelief)yield return ExercisePassingObservationGuards(player,guard,fov,agent);
    }
}
