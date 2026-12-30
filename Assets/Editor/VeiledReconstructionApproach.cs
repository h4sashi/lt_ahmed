using System;
using System.Collections.Generic;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Where the player comes running from: the ground outside the west fence, a deserted settlement in the south and the road to the gate.
public static partial class VeiledReconstruction
{
    // Nothing solid may stand where they run and fight, or where the camera moves with them.
    static bool KeptFree(float x,float z,float r)=>Within(x,z,-28-r,-12-r,-9.6f+r,22+r)||Within(x,z,-19.5f-r,-32-r,-9.6f+r,46+r)||z>32-r&&z<51+r;
    static void Approach()
    {
        var luck=new System.Random(77);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());int left=0;
        // The strip itself was open country before; what grew there by chance goes.
        foreach(Transform t in dressing.Cast<Transform>().ToArray()){var rs=t.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);if(b.size.x<14&&b.size.z<14&&b.size.y>.3f&&b.center.x<-8&&b.center.x>-20&&b.center.z>-34&&b.center.z<34&&Mathf.Abs(b.center.x+15)<4.5f+b.extents.x*.4f){Object.DestroyImmediate(t.gameObject);left++;}}
        void Put(string name,float x,float z,float yaw,float s=1.5f){Require(!KeptFree(x,z,.2f),"In the way of the run: "+name+" "+x+" "+z);P(name,x,z,yaw,s,false);}
        // The settlement behind the player: huts, tents, a burnt truck, what people left.
        Put("SM_Bld_Shack_01",-33,-47,28);Put("SM_Bld_Shack_02",2,-49,-24);Put("SM_Bld_Shack_03",-14,-66,4);Put("SM_Bld_Shack_01",-52,-60,60);Put("SM_Bld_Shack_02",-40,-72,14);Put("SM_Bld_Tent_Refugee_01",-41,-36,62,1.3f);Put("SM_Bld_Tent_Refugee_Damaged_01",-3,-37,-70,1.3f);Put("SM_Bld_Tent_Shelter_01",-26,-55,10,1.3f);
        Put("SM_Veh_Truck_01_Destroyed",-24.6f,-38.5f,58);Put("SM_Veh_Car_Small_Destroyed_01",-6.4f,-28,-32);Put("SM_Prop_Cart_Wood_01",-31,-34,-40);Put("SM_Prop_TireStack_01",-22.4f,-33.4f,0);Put("SM_Prop_Tire_01",-21.6f,-30.6f,30);
        foreach(var (n,x,z,a) in new[]{("SM_Prop_Sack_01",-29.4f,-41.6f,20f),("SM_Prop_Sack_02",-30.6f,-41f,80),("SM_Prop_Crate_Wood_01",-28.6f,-43,12),("SM_Prop_Crate_Wood_02",-7,-43,-20),("SM_Prop_Barrel_02",-21.8f,-36,0),("SM_Prop_Barrel_02",-8.6f,-34.4f,40),("SM_Prop_Rubbish_Bag_01",-2.6f,-42,0),("SM_Prop_WoodPlank_01",-22.6f,-41,70),("SM_Prop_Sign_Billboard_01",-34,-24,38)})Put(n,x,z,a);
        // Along the fence, behind the fight.
        Put("SM_Veh_Pickup_Small_Destroyed_01",-5,-7.6f,24);Put("SM_Prop_TireStack_01",-3.2f,-1.6f,0);Put("SM_Prop_Tire_01",-7,-2,50);Put("SM_Prop_Barrel_02",-3.2f,2.4f,0,1.9f);Put("SM_Prop_Barrel_02",-4.6f,3.1f,70,1.9f);Put("SM_Prop_Crate_Stack_01",-3.6f,17,4,1.65f);Put("SM_Prop_Pallet_Loaded_01",-4.4f,23.4f,-9,1.65f);Put("SM_Prop_Crate_Wood_01",-6.6f,20,30);Put("SM_Prop_Sack_Large_01",-6.4f,15.2f,10);Put("SM_Prop_Barrier_01",-6.4f,-17.6f,84,1.6f);Put("SM_Prop_Barrier_01",-6.8f,-21.6f,96,1.6f);
        // The post by the road, seen over the player's shoulder.
        Put("SM_Bld_Tent_Sandbags_01",-31,27,200,1.3f);Put("SM_Prop_Barrier_01",-22.6f,30.6f,4,1.6f);Put("SM_Prop_Barrier_01",-6.4f,30.8f,-5,1.6f);Put("SM_Prop_Barrel_02",-24.8f,28.6f,0,1.9f);Put("SM_Veh_SUV_01",-36,55.4f,70,1.55f);Put("SM_Prop_Crate_Stack_01",-25.6f,53.6f,12,1.65f);
        // A line of poles along the old track, with sagging wires.
        {var v=new List<Vector3>();var t=new List<int>();var tops=new List<Vector3>();for(int i=0;i<6;i++){float z=-84+i*22+(i==5?-1:0),x=-30.4f+(i%2)*.6f;float y=8.6f;var pole=Material("Old wood",new Color(.23f,.17f,.13f));Box("Pole",dressing,new Vector3(x,y/2,z),new Vector3(.26f,y,.26f),pole);Box("Cross arm",dressing,new Vector3(x,y-.7f,z),new Vector3(2.2f,.16f,.18f),pole);tops.Add(new Vector3(x,y-.55f,z));}
        for(int i=1;i<tops.Count;i++)foreach(float e in new[]{-.95f,.95f}){Vector3 last=Vector3.zero;for(int k=0;k<=8;k++){float s=k/8f;var p=Vector3.Lerp(tops[i-1],tops[i],s)+new Vector3(e,-1.1f*4*s*(1-s),0);if(k>0)Beam(v,t,last,p,.05f);last=p;}}Shape("Old wires",dressing,v,t,Material("Lamp pole",new Color(.17f,.15f,.14f)));}
        // Trees, bushes, grass and stones, thicker towards the south.
        var stand=new List<Vector2>();bool Room(float x,float z,float r){if(KeptFree(x,z,r*.5f)||stand.Any(q=>(q-new Vector2(x,z)).magnitude<r))return false;stand.Add(new Vector2(x,z));return true;}
        for(int i=0,k=0;i<900&&k<22;i++){float x=U(-84,34),z=U(-110,-40);if(new Vector2(x+15,z).magnitude<44||!Room(x,z,9))continue;k++;Plant(k%5==0?"Military/SM_Generic_TreeDead_01":Savanna[k%Savanna.Length],x,z,U(7,11),false,false);}
        for(int i=0,k=0;i<900&&k<20;i++){float x=U(-62,24),z=U(-62,28);if(x>-1.6f&&z>-3||!Room(x,z,5.5f))continue;k++;Plant("SM_Env_Bush_Large_01",x,z,U(1.5f,3),false,false);}
        for(int i=0,k=0;i<2400&&k<95;i++){float x=U(-50,16),z=U(-56,30);if(x>-.8f&&z>-1.6f||Within(x,z,-17.6f,-60,-12.4f,34)||Within(x,z,-20,2,-10,15))continue;k++;Plant("SM_Env_Grass_01",x,z,U(.5f,1.25f),false,false);}
        for(int i=0,k=0;i<900&&k<24;i++){float x=U(-50,12),z=U(-58,28),s=U(.5f,1.9f);if(x>-1.6f&&z>-3||!Room(x,z,2.4f))continue;k++;Stone(new Vector3(x,0,z),s,false,new Color(.50f,.39f,.30f));}
        System.IO.File.WriteAllText(Evidence+"/approach.txt",left+" plants taken off the strip\n");
    }
    // ---- What moves. All of it hangs under the staged fighters and is switched off with them.
    static void Lively(OpeningFight fight,Transform stage)
    {
        var root=Group("What moves around them",stage);var s=root.gameObject.AddComponent<FightScenery>();s.fight=fight;var luck=new System.Random(9);float U(float a,float b)=>Mathf.Lerp(a,b,(float)luck.NextDouble());
        var feather=Material("Bird",new Color(.10f,.085f,.075f),false,true);feather.SetFloat("_Cull",0);Mesh wing=SaveMesh("VeiledBirdWing",new List<Vector3>{new Vector3(0,0,.16f),new Vector3(0,0,-.20f),new Vector3(.42f,.04f,-.14f),new Vector3(.46f,.04f,.10f),new Vector3(.86f,0,-.16f)},new[]{new List<int>{0,3,2,0,2,1,3,4,2}});
        Mesh trunk;{var v=new List<Vector3>();var t=new List<int>();Cube(v,t,Vector3.zero,new Vector3(.17f,.15f,.42f));Cube(v,t,new Vector3(0,.07f,.27f),new Vector3(.11f,.11f,.16f));Cube(v,t,new Vector3(0,.01f,-.31f),new Vector3(.13f,.03f,.26f));trunk=SaveMesh("VeiledBirdBody",v,new[]{t});}
        FightScenery.Bird Bird(Vector3 at,float size,float circle){var b=Group("Bird",root);b.position=at;b.localScale=Vector3.one*size;MeshObject("Body",b,trunk,feather);Transform Wing(int e){var w=Group(e<0?"Left wing":"Right wing",b);var g=MeshObject("Wing",w,wing,feather);g.transform.localScale=new Vector3(e,1,1);return w;}return new FightScenery.Bird{body=b,left=Wing(-1),right=Wing(1),circle=circle};}
        var flock=new List<FightScenery.Bird>();foreach(var q in L(-20.5f,-3,-21.6f,-1.4f,-19.8f,.8f,-22,2.2f,-9.4f,1.2f,-8.4f,3.4f,-9.8f,5,-20.6f,6.4f,-22.6f,7.4f,-8,7.4f,-19.6f,9.6f,-9.2f,10.2f,-21.4f,12,-8.6f,13))flock.Add(Bird(q+Vector3.up*.16f,U(1.05f,1.35f),0));
        for(int i=0;i<6;i++)flock.Add(Bird(new Vector3(-31+i%2*5,17+i%3*1.8f,-52-i%2*4),2.1f,8+i%3*3));s.birds=flock.ToArray();
        // Dry bushes rolling with the wind: thin stalks round a ball.
        Mesh tumble;{var v=new List<Vector3>();var t=new List<int>();for(int i=0;i<46;i++){Vector3 a=UnityOnBall(luck),b=(a+UnityOnBall(luck)*.95f).normalized;var mid=(a+b).normalized*U(.75f,1.02f);Beam(v,t,a*U(.8f,1),mid,.055f);Beam(v,t,mid,b*U(.8f,1),.055f);}tumble=SaveMesh("VeiledTumbleweed",v,new[]{t});}
        var straw=Material("Dry stalks",new Color(.50f,.36f,.21f),false,true);s.rollers=new[]{(-33f,-24f,3.6f,.62f),(-27,-29,4.4f,.5f),(-42,-33,5,.7f),(-31,18.4f,4.2f,.6f),(-38,25,5,.55f),(-25,-14.5f,3.4f,.45f)}.Select(q=>{var g=MeshObject("Dry bush",root,tumble,straw).transform;g.position=new Vector3(q.Item1,q.Item4,q.Item2);g.localScale=Vector3.one*q.Item4;return new FightScenery.Roller{ball=g,speed=q.Item3,size=q.Item4};}).ToArray();
        // Smoke from the wreck and two small fires. Pictures only: a real lamp would be one too many here.
        var puff=Water("Dust puff",Painted("Dust puff",128,128,(x,y)=>{float r=new Vector2(x-.5f,y-.5f).magnitude*2;return Mathf.Pow(Mathf.Clamp01(1-r),1.7f)*(.6f+.4f*Mathf.PerlinNoise(x*6+2,y*6+5));}));
        void Smoke(Vector3 at,float wide,float dark){var p=Drops("Smoke",root,puff,46,new Color(dark,dark*.93f,dark*.86f,.50f),2.6f);p.transform.position=at;p.transform.rotation=Quaternion.identity;var m=p.main;m.loop=true;m.playOnAwake=true;m.prewarm=true;m.simulationSpace=ParticleSystemSimulationSpace.World;m.startLifetime=new ParticleSystem.MinMaxCurve(5,8);m.startSpeed=0;m.gravityModifier=0;m.startSize=new ParticleSystem.MinMaxCurve(wide,wide*1.7f);m.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);var e=p.emission;e.enabled=true;e.rateOverTime=5;var h=p.shape;h.enabled=true;h.shapeType=ParticleSystemShapeType.Sphere;h.radius=wide*.25f;var w=p.velocityOverLifetime;w.enabled=true;w.space=ParticleSystemSimulationSpace.World;w.x=new ParticleSystem.MinMaxCurve(.7f,1.3f);w.y=new ParticleSystem.MinMaxCurve(1.5f,2.3f);w.z=new ParticleSystem.MinMaxCurve(-.2f,.2f);}
        Smoke(new Vector3(-24.6f,1.9f,-38.5f),1.7f,.13f);Smoke(new Vector3(-5,1.5f,-7.2f),.9f,.17f);Smoke(new Vector3(-31.6f,1.2f,-39.6f),.6f,.30f);
        var tongue=Additive("Flame",Painted("Flame",64,128,(x,y)=>{float w=Mathf.Sin(Mathf.Clamp01(y*1.02f)*Mathf.PI)*(.62f-.40f*y)+.03f;return Mathf.Clamp01(1.25f-Mathf.Abs(x-.5f+.05f*Mathf.Sin(y*9))/Mathf.Max(.02f,w))*Mathf.Clamp01(y*9)*Mathf.Clamp01((1-y)*3);}),new Color(1,.50f,.14f,.95f));tongue.SetFloat("_Cull",0);var card=SaveMesh("VeiledFlameCard",new List<Vector3>{new Vector3(-.5f,0,0),new Vector3(-.5f,1,0),new Vector3(.5f,1,0),new Vector3(.5f,0,0)},new[]{new List<int>{0,1,2,0,2,3}},new List<Vector2>{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)});
        var burn=new List<Transform>();void Fire(Vector3 at,float high){foreach(var (dx,k) in new[]{(0f,1f),(-.24f,.7f),(.26f,.62f)}){var g=MeshObject("Flame",root,card,tongue).transform;g.position=at+new Vector3(dx*high,0,dx*high*.6f);g.localScale=new Vector3(high*.55f*k,high*k,1);g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;burn.Add(g);}PoolAt(root,new Vector3(at.x,0,at.z),high*2.4f,high*2.4f,Additive("Fire pool",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Light pool.png"),new Color(1,.46f,.16f,.40f)));}
        Fire(new Vector3(-24.4f,1.2f,-37.9f),2.2f);Fire(new Vector3(-5.2f,1.05f,-7.4f),1.5f);{var pit=Prop("SM_Prop_FirePit_01",root,new Vector3(-31.6f,0,-39.6f),0,1.5f,false);Fire(new Vector3(-31.6f,.35f,-39.6f),1.3f);var drum=Prop("SM_Prop_Barrel_02",root,new Vector3(-6.2f,0,8.4f),20,1.9f,false);Fire(new Vector3(-6.2f,Bounds(drum).max.y-.1f,8.4f),1.2f);}s.flames=burn.ToArray();
        // Flags by the road and in the settlement.
        var cloth=Material("Faded cloth",new Color(.52f,.20f,.13f),false,true);cloth.SetFloat("_Cull",0);var strip=new List<Vector3>();var ix=new List<int>();for(int i=0;i<=5;i++){float x=i*.42f,z=Mathf.Sin(i*1.25f)*.10f*i*.4f,drop=i*.05f;strip.Add(new Vector3(x,-drop,z));strip.Add(new Vector3(x,-1.25f-drop*.4f,z+.04f*i));if(i>0){int k=i*2;ix.AddRange(new[]{k-2,k,k+1,k-2,k+1,k-1});}}var sheet=SaveMesh("VeiledFlag",strip,new[]{ix});
        s.flags=L(-22.4f,29.4f,-7.4f,29.4f,-37.4f,-33,-2,-32).Select(q=>{Box("Flag pole",root,q+Vector3.up*2.9f,new Vector3(.12f,5.8f,.12f),Steel()).isStatic=false;var f=Group("Flag",root);f.position=q+new Vector3(.06f,5.7f,0);MeshObject("Cloth",f,sheet,cloth);return f;}).ToArray();
        // A truck on the road to the gate, headlights on, dust behind it.
        {var car=Group("Truck on the road",root);foreach(var n in new[]{"SM_Veh_Truck_01","SM_Veh_Truck_01_Canopy"}){var g=Prop(n,car,Vector3.zero,0,1.5f,false);if(n.EndsWith("Canopy"))g.transform.position=new Vector3(0,1.25f*1.5f,-1.15f*1.5f);}var b=Bounds(car.gameObject);foreach(int e in new[]{-1,1}){var lamp=Box("Headlight",car,new Vector3(e*b.extents.x*.62f,1.5f,b.max.z+.02f),new Vector3(.36f,.30f,.08f),Glow("Lamp head",new Color(1,.93f,.76f),3));var ray=MeshObject("Headlight beam",car,coneMesh,beam);ray.transform.position=new Vector3(e*b.extents.x*.62f,.2f,b.max.z+9);ray.transform.rotation=Quaternion.FromToRotation(Vector3.up,new Vector3(0,1.3f,-9).normalized);ray.transform.localScale=new Vector3(1.7f,9,1.7f);ray.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;}
        var trail=Drops("Dust behind the truck",car,puff,50,new Color(.62f,.46f,.32f,.42f),2.4f);trail.transform.localPosition=new Vector3(0,.5f,b.min.z);var m=trail.main;m.loop=true;m.playOnAwake=true;m.simulationSpace=ParticleSystemSimulationSpace.World;m.startLifetime=new ParticleSystem.MinMaxCurve(2.4f,4);m.startSpeed=0;m.gravityModifier=0;m.startSize=new ParticleSystem.MinMaxCurve(1.6f,3.2f);var em=trail.emission;em.enabled=true;em.rateOverTime=0;em.rateOverDistance=1.1f;var sh=trail.shape;sh.enabled=true;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(3,.3f,.6f);
        s.truck=car;s.truckFrom=new Vector3(-66,.012f,44.4f);s.truckTo=new Vector3(-27,.012f,44.4f);s.truckSpeed=8.5f;car.position=s.truckFrom;}
        foreach(var q in root.GetComponentsInChildren<Transform>(true))q.gameObject.isStatic=false;
    }
    static Vector3 UnityOnBall(System.Random r){float y=(float)r.NextDouble()*2-1,a=(float)r.NextDouble()*Mathf.PI*2,k=Mathf.Sqrt(1-y*y);return new Vector3(Mathf.Cos(a)*k,y,Mathf.Sin(a)*k);}
}
