using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object=UnityEngine.Object;

// The army vehicles and what the tasks need. Nobody lives here any more.
public static partial class MistReconstruction
{
    static readonly Vector3 ValveAt=new Vector3(60.7f,0,13),TapAt=new Vector3(51,0,12.8f),FuseAt=new Vector3(89.4f,0,17.4f),AlarmAt=new Vector3(96.6f,0,49),CanAt=new Vector3(116.6f,0,84.4f),GeneratorAt=new Vector3(161,0,77.6f),StallAt=new Vector3(94,0,91.6f),SchoolAt=new Vector3(47,0,94);
    static TownLife life;static Transform town;static GameObject water,station,can,tools,canStanding,toolsStanding,fuseLamp,alarmLamp;

    // ---- Things with collision, before the ground is baked
    static void Stalls()
    {
        foreach(var (x,z,a) in new[]{(12f,30.4f,180f),(94,95.6f,180)}){var stall=P("SM_Prop_Cart_Stall_01",x,z,a,1.15f);var size=Bounds(stall);stall.transform.position+=Vector3.forward*(z-size.max.z);int k=0;foreach(var (dx,dz) in new[]{(-2.7f,-1.8f),(-3.2f,-.9f),(2.8f,-1.7f),(3.3f,-.8f)})Centred("SM_Prop_Basket_0"+(++k),x+dx,z+dz,k*50,1.5f);}
        var tap=Group("Water tap",world);var steel=Material("Tap steel",new Color(.34f,.37f,.40f));Box("Pipe",tap,new Vector3(52.5f,.85f,12.6f),new Vector3(.16f,1.7f,.16f),steel);Box("Pipe to the tank",tap,new Vector3(52.8f,.18f,12.6f),new Vector3(.8f,.14f,.14f),steel);Box("Spout",tap,new Vector3(52.2f,1.6f,12.6f),new Vector3(.6f,.13f,.13f),steel);Box("Concrete",tap,new Vector3(52,.1f,12.6f),new Vector3(1.5f,.2f,1.5f),Slabs());
        // The valve is a red wheel on a pipe, on the other side.
        var red=Material("Valve red",new Color(.62f,.12f,.09f));var valve=Group("Valve",world);valve.position=new Vector3(59.5f,0,13);Box("Pipe",valve,new Vector3(0,.7f,0),new Vector3(.22f,1.4f,.22f),steel);var wheel=Group("Wheel",valve);wheel.localPosition=new Vector3(.22f,1.35f,0);for(int i=0;i<8;i++){float a=i*Mathf.PI/4;var q=Box("Rim",wheel,new Vector3(0,Mathf.Cos(a)*.42f,Mathf.Sin(a)*.42f),new Vector3(.09f,.09f,.36f),red);q.transform.localRotation=Quaternion.Euler(i*45,0,0);}foreach(float a in new[]{0f,90}){var q=Box("Spoke",wheel,Vector3.zero,new Vector3(.06f,.8f,.07f),red);q.transform.localRotation=Quaternion.Euler(a,0,0);}
        P("SM_Prop_Generator_Small_01",161,79.6f,0,1.7f);
        // The fuse box and the alarm box, each on its post; the school's register on a table outside.
        foreach(var (name,at,c) in new[]{("Fuse box",new Vector3(89.4f,0,15.9f),new Color(.24f,.30f,.28f)),("Alarm box",new Vector3(96.6f,0,47.6f),new Color(.40f,.16f,.12f))}){var g=Group(name,world);g.position=at;Box("Post",g,new Vector3(0,1.1f,-.2f),new Vector3(.18f,2.2f,.18f),steel);Box("Box",g,new Vector3(0,1.75f,0),new Vector3(1.1f,1.4f,.4f),Material(name,c));Box("Door",g,new Vector3(-.62f,1.75f,.42f),new Vector3(.08f,1.3f,.8f),Material(name,c));Box("Inside",g,new Vector3(0,1.75f,.21f),new Vector3(.9f,1.2f,.02f),Dark());for(int i=0;i<3;i++)Box("Fuse",g,new Vector3(-.26f+i*.26f,1.85f,.25f),new Vector3(.12f,.4f,.08f),steel);Box("Cable",g,new Vector3(.3f,.5f,-.1f),new Vector3(.07f,1.1f,.07f),Material("Wire black",new Color(.07f,.07f,.07f)));}
        P("SM_Prop_Table_01",47,96.2f,0,1.5f);
    }
    // ---- After the ground is baked
    static void Town()
    {
        town=Group("Town life",world);life=town.gameObject.AddComponent<TownLife>();blocked.Clear();Traffic();TaskThings();foreach(var t in town.GetComponentsInChildren<Transform>(true))t.gameObject.isStatic=false;File.WriteAllText(Evidence+"/town.txt",life.cars.Length+" cars\n"+string.Join("\n",blocked));Require(blocked.Count==0,"Something is in the way:\n"+string.Join("\n",blocked));
    }
    static readonly List<string> blocked=new List<string>();
    static void Traffic()
    {
        var cars=new List<TownLife.Car>();var glows=new List<Transform>();var small=world.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&!(r is ParticleSystemRenderer)&&!r.transform.IsChildOf(town)&&!r.transform.IsChildOf(car.transform)&&r.bounds.size.x<22&&r.bounds.size.z<22&&r.bounds.min.y<2.4f&&r.bounds.max.y>.35f&&!r.name.StartsWith("Soft light")&&r.name!="Mist sheet"&&!r.name.Contains("Grass")).ToArray();
        void Lane(Vector3 from,Vector3 to,params (string model,float along,float speed)[] list)
        {
            var way=(to-from).normalized;var side=Vector3.Cross(Vector3.up,way);foreach(var r in small){var b=r.bounds;var q=b.center-from;float a=Vector3.Dot(q,way),s=Mathf.Abs(Vector3.Dot(q,side)),half=Mathf.Abs(side.x)>.5f?b.extents.x:b.extents.z;if(a>0&&a<Vector3.Distance(from,to)&&s-half<1.6f)blocked.Add(from.ToString("F0")+": "+r.name+" "+b.center.ToString("F1")+" "+b.size.ToString("F1"));}
            foreach(var (model,along,speed) in list)
            {
                var root=Group("Army / "+model.Substring(7),town);var body=Prop("Military/"+model,root,Vector3.zero,0,1,false);var b=Bounds(body);{float k=Mathf.Min(1.5f,3.1f/Mathf.Min(b.size.x,b.size.z));body.transform.localScale*=k;b=Bounds(body);}if(b.size.x>b.size.z){body.transform.rotation=Quaternion.Euler(0,90,0);b=Bounds(body);}body.transform.position+=new Vector3(-b.center.x,-b.min.y,-b.center.z);b=Bounds(body);
                var box=root.gameObject.AddComponent<BoxCollider>();box.center=Vector3.up*b.size.y/2;box.size=b.size;var rb=root.gameObject.AddComponent<Rigidbody>();rb.isKinematic=true;var stop=root.gameObject.AddComponent<NavMeshObstacle>();stop.shape=NavMeshObstacleShape.Box;stop.center=box.center;stop.size=b.size+new Vector3(.3f,0,.3f);stop.carving=true;stop.carveOnlyStationary=true;stop.carvingTimeToStationary=.6f;
                foreach(int e in new[]{-1,1}){Box("Lamp",root,new Vector3(e*b.size.x*.34f,b.size.y*.42f,b.size.z/2),new Vector3(.34f,.24f,.1f),Glow("Car lamp",new Color(1,.93f,.74f),1.6f));Box("Tail lamp",root,new Vector3(e*b.size.x*.36f,b.size.y*.45f,-b.size.z/2),new Vector3(.3f,.2f,.1f),Glow("Tail lamp",new Color(.9f,.10f,.07f),1.4f));var g=Sprite("Car glow",root,Vector3.zero,2.6f,Halo("Car glow",new Color(1,.90f,.66f,.40f)));g.localPosition=new Vector3(e*b.size.x*.34f,b.size.y*.42f,b.size.z/2+.1f);glows.Add(g);}
                // What its headlights reach is exactly what is drawn: 14 long and 6 wide.
                float front=b.size.z/2+.15f;var zone=Group("Light zone / headlights",root);zone.localPosition=new Vector3(0,0,front+7);zone.gameObject.layer=2;var area=zone.gameObject.AddComponent<BoxCollider>();area.isTrigger=true;area.size=new Vector3(6,2,14);var lit=zone.gameObject.AddComponent<LightZone>();var eye=Group("Headlights",root);eye.localPosition=new Vector3(0,1.5f,front);lit.lamp=eye;lit.blocks=1;
                var beam=MeshObject("Headlights on the road",root,cardMesh,AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Headlights on the road.mat"));beam.transform.localPosition=new Vector3(0,.085f,front+7);beam.transform.localScale=new Vector3(3,1,7);
                foreach(var t in root.GetComponentsInChildren<Renderer>())if(!t.transform.IsChildOf(body.transform))t.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var wheels=body.GetComponentsInChildren<Transform>().Where(t=>t!=body.transform&&t.name.ToLower().Contains("wheel")&&!t.name.ToLower().Contains("steer")).ToArray();float radius=wheels.Length>0&&wheels[0].GetComponent<Renderer>()!=null?wheels[0].GetComponent<Renderer>().bounds.extents.y:.55f;Require(b.size.x<3.6f,model+" is too wide for its lane: "+b.size);
                cars.Add(new TownLife.Car{body=root,from=from,to=to,along=along,speed=speed,length=b.size.z,width=b.size.x,wheels=wheels,wheelRadius=radius,zone=lit});root.SetPositionAndRotation(from+way*along,Quaternion.LookRotation(way));
            }
        }
        // Army vehicles search four streets, one way each. Nobody drives on the main road: that is where the armoured car is.
        Lane(new Vector3(-60,0,20.9f),new Vector3(245,0,20.9f),("SM_Veh_Truck_01_Canopy",84,5.4f),("SM_Veh_Light_Armored_Car_01",235,5.6f));
        Lane(new Vector3(245,0,89.8f),new Vector3(-60,0,89.8f),("SM_Veh_Pickup_Technical_01",70,5.8f),("SM_Veh_Truck_01_Canopy",220,5.4f));
        Lane(new Vector3(142.6f,0,-70),new Vector3(142.6f,0,165),("SM_Veh_Light_Armored_Car_01",60,5.6f),("SM_Veh_Pickup_Technical_01",175,5.8f));
        Lane(new Vector3(82.5f,0,165),new Vector3(82.5f,0,-70),("SM_Veh_Pickup_Technical_01",40,5.8f),("SM_Veh_Light_Armored_Car_01",155,5.6f));
        life.cars=cars.ToArray();life.glows=glows.ToArray();
    }
    static void TaskThings()
    {
        var wet=Material("Tap water",new Color(.62f,.78f,.88f),true);water=Group("Running water",town).gameObject;Box("Stream",water.transform,new Vector3(51.96f,.86f,12.6f),new Vector3(.10f,1.36f,.10f),wet);var pool=PoolAt(water.transform,new Vector3(51.6f,0,12.5f),1.7f,1.4f,Halo("Tap puddle",new Color(.55f,.70f,.80f,.55f),-40));pool.name="Puddle";
        station=Group("Generator runs",town).gameObject;station.transform.position=new Vector3(161,1,79.6f);Box("Lamp on the generator",station.transform,new Vector3(0,1.3f,-.6f),new Vector3(.3f,.3f,.3f),Glow("Generator lamp",new Color(.45f,1,.55f),2.4f));
        GameObject Case(string name){var g=Group(name,town);var red=Material("Valve red",new Color(.62f,.12f,.09f));var steel=Material("Tap steel",new Color(.34f,.37f,.40f));Box("Case",g,new Vector3(0,.22f,0),new Vector3(.95f,.44f,.42f),red);Box("Lid",g,new Vector3(0,.47f,0),new Vector3(.97f,.06f,.44f),steel);Box("Grip",g,new Vector3(0,.68f,0),new Vector3(.5f,.06f,.06f),steel);foreach(int s in new[]{-1,1})Box("Holder",g,new Vector3(s*.24f,.58f,0),new Vector3(.05f,.2f,.05f),steel);return g.gameObject;}
        // Small lamps say what works: green on the fuse box when it is repaired, red on the alarm box until its wires are cut.
        fuseLamp=Box("Fuse lamp",town,new Vector3(89.4f,2.62f,15.9f),new Vector3(.24f,.24f,.24f),Glow("Generator lamp",new Color(.45f,1,.55f),2.4f));alarmLamp=Box("Alarm lamp",town,new Vector3(96.6f,2.62f,47.6f),new Vector3(.24f,.24f,.24f),Glow("Alarm lamp",new Color(1,.16f,.10f),2.6f));
        Box("Register",town,new Vector3(47,Bounds(world.GetComponentsInChildren<Transform>().First(t=>t.name.StartsWith("SM_Prop_Table_01")).gameObject).max.y+.05f,96.2f),new Vector3(.9f,.08f,.65f),Material("Paper",new Color(.82f,.78f,.68f)),false,12);
        GameObject Thing(string model,string name,float scale){var g=Prop(model,town,Vector3.zero,0,scale,false);g.name=name;return g;}
        can=Thing("SM_Prop_GasCan_01","Fuel can, carried",1.5f);canStanding=Thing("SM_Prop_GasCan_01","Fuel can",1.5f);canStanding.transform.SetPositionAndRotation(new Vector3(117.4f,.03f,84.4f),Quaternion.Euler(0,40,0));tools=Case("Tool box, carried");toolsStanding=Case("Tool box");var c=Centred("SM_Prop_Stool_01",51.2f,14.6f,0,1.5f);toolsStanding.transform.position=new Vector3(51.2f,Bounds(c).max.y+.01f,14.6f);
    }
    static void Townspeople(Transform root,MissionFlowController flow,GuardLookouts lookouts)
    {
        life.flow=flow;life.lookouts=lookouts;life.patrol=car;TownLife.Change Then(string id,string who,string words,GameObject[] on=null,GameObject[] off=null)=>new TownLife.Change{stageId=id,who=who,words=words,on=on??new GameObject[0],off=off??new GameObject[0]};
        life.changes=new[]{
            Then(TownLife.Valve,"WATER TOWER","The water stops. The fuse box can dry. Now it needs new wires.",null,new[]{water}),
            Then(TownLife.ToolBox,"","",null,new[]{toolsStanding}),
            Then(TownLife.FuseBox,"FUSE BOX","Power again on 2nd Street. Under the broken bridge an amber light blinks.",new[]{fuseLamp}),
            Then(TownLife.AlarmBox,"ALARM BOX","The wires are cut. When the armoured car calls, only one guard hears it now.",null,new[]{alarmLamp}),
            Then(TownLife.Can,"","",null,new[]{canStanding}),
            Then(TownLife.Generator,"","",new[]{station}),
            Then(TownLife.Tickets,"FIVE FOOD TICKETS","“LARYNX TRANSPORT. ONE MEAL.”\nAll five are stamped. They were here, and alive."),
            Then(TownLife.Register,"SCHOOL REGISTER","“Guests for one night: 5.” The next page is torn out. The way out is 1st Street, to the north.")};
        life.loads=new[]{new TownLife.Load{thing=tools.transform,from=TownLife.ToolBox,to=TownLife.FuseBox,drop=.72f},new TownLife.Load{thing=can.transform,from=TownLife.Can,to=TownLife.Generator,drop=.95f}};
        var c=Overlay("What the player finds",root,out var words,null);c.sortingOrder=71;var panel=(RectTransform)words.transform.parent;panel.anchorMin=new Vector2(.26f,.235f);panel.anchorMax=new Vector2(.74f,.36f);words.fontSize=25;words.richText=true;words.enableWordWrapping=true;foreach(var g in c.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))g.raycastTarget=false;life.speech=c;life.words=words;c.gameObject.SetActive(false);
    }
}
