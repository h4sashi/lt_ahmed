using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    const string CampaignEvidence=Evidence+"/reimplementation";
    const string CampaignWorld="GENESIS / approved mountain checkpoint";
    static Material CampaignMaterial(string name,Color colour)
    {
        var path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
        m.color=colour;m.SetFloat("_Smoothness",.04f);EditorUtility.SetDirty(m);return m;
    }
    static Mesh SaveMesh(string name,List<Vector3> vertices,List<int> triangles)
    {
        var m=new Mesh{name=name,indexFormat=IndexFormat.UInt32};m.SetVertices(vertices);m.SetTriangles(triangles,0);m.RecalculateNormals();m.RecalculateBounds();
        var path=Folder+"/"+name+".asset";var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(saved==null){saved=m;AssetDatabase.CreateAsset(saved,path);}else{EditorUtility.CopySerialized(m,saved);Object.DestroyImmediate(m);EditorUtility.SetDirty(saved);}return saved;
    }
    static GameObject MeshObject(string name,Transform parent,Mesh mesh,Material material)
    {
        var t=Group(name,parent);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;return t.gameObject;
    }
    static float MountainHeight(float x,float z)
    {
        float dx=Mathf.Max(0,Mathf.Abs(x)-33),dz=Mathf.Max(0,Mathf.Abs(z+34)-55);
        float distance=Mathf.Max(dx,dz);if(distance<3)return -.16f;
        float asymmetry=1+Mathf.Sin(z*.041f+x*.016f)*.32f+Mathf.Sin(x*.087f)*.18f;
        float terraces=Mathf.Min(distance*.16f,22)*asymmetry;
        return -.25f+terraces+Mathf.PerlinNoise(x*.035f+100,z*.028f+100)*Mathf.Min(distance*.04f,3);
    }
    static void CampaignEnvironment()
    {
        Open();Directory.CreateDirectory(CampaignEvidence);assetUse.Clear();font=All<TMPro.TMP_Text>().Select(t=>t.font).First(f=>f!=null);
        foreach(var name in new[]{PolishRoot,CampaignWorld}){var old=All<Transform>().FirstOrDefault(t=>t.name==name);if(old!=null)Object.DestroyImmediate(old.gameObject);}
        layout=All<Transform>().Single(t=>t.name==LayoutName);architecture=layout.Cast<Transform>().Single(t=>t.name=="Architecture / new floor plan");
        foreach(var light in layout.Cast<Transform>().Where(t=>t.name=="Exterior moon-white pool").ToArray())Object.DestroyImmediate(light.gameObject);
        layout.Cast<Transform>().Single(t=>t.name=="New site grading / perimeter apron").gameObject.SetActive(false);
        foreach(var t in All<Transform>().Where(t=>t.parent==null&&(t.name.StartsWith("Chopper")||t.name.StartsWith("Concealment for BodyHide"))))t.gameObject.SetActive(false);
        var root=Group(CampaignWorld,null);root.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
        var land=Group("Asymmetric terraced valley / continuous natural horizon",root);
        var earth=CampaignMaterial("Valley earth",new Color(.19f,.22f,.19f));var rock=CampaignMaterial("Moonlit slate",new Color(.28f,.33f,.38f));
        var random=new System.Random(41971);var vs=new List<Vector3>();var ts=new List<int>();
        // A contiguous faceted terrain skin continues under the full compound and beyond every camera.
        for(int x=-320;x<320;x+=10)for(int z=-354;z<286;z+=10){
            var a=new Vector3(x,MountainHeight(x,z),z);var b=new Vector3(x+10,MountainHeight(x+10,z),z);
            var c=new Vector3(x,MountainHeight(x,z+10),z+10);var d=new Vector3(x+10,MountainHeight(x+10,z+10),z+10);
            Tri(a,c,b);Tri(b,c,d);
        }
        MeshObject("Continuous low-poly valley",land,SaveMesh("GenesisValley",vs,ts),earth);
        void Tri(Vector3 a,Vector3 b,Vector3 c){int n=vs.Count;vs.Add(a);vs.Add(b);vs.Add(c);ts.Add(n);ts.Add(n+1);ts.Add(n+2);}
        var cliffs=Group("Layered cliff faces / irregular shoulders",root);
        for(int i=0;i<70;i++){
            bool west=i%2==0;float z=-111+(i/2)*4.1f;float x=(west?-1:1)*(42+Mathf.Sin(i*.47f)*4+(i%3)*3);
            float y=MountainHeight(x,z);var go=Fit("SM_Env_Rock_03",cliffs,new Vector3(x,y+1.2f,z),new Vector3(10+i%4*2,5+i%3*2,12+i%4),i*67%360,false);
            foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterial=rock;
        }
        for(int i=0;i<28;i++){
            float x=-75+i*5.4f;float z=i%2==0?-105:35; if(z>20&&Mathf.Abs(x)<24)continue;
            Fit("SM_Env_Rock_03",cliffs,new Vector3(x,MountainHeight(x,z)+2,z),new Vector3(10,z>20?3:7+i%4*2,12),i*91%360,false);
        }
        var mountains=Group("Distant broken ridges",root);
        for(int i=0;i<18;i++){
            float angle=i*Mathf.PI*2/18;float x=Mathf.Cos(angle)*(140+i%3*20),z=-34+Mathf.Sin(angle)*(150+i%4*12);
            var go=Fit("SM_Env_Mountain_01",mountains,new Vector3(x,18+i%5*4,z),new Vector3(105+i%3*8,19+i%5*4,95+i%3*7),i*79%360,false);
            foreach(var r in go.GetComponentsInChildren<Renderer>())r.sharedMaterial=rock;
        }
        var woodland=Group("Olive woodland / brush / dry grass",root);
        for(int i=0;i<210;i++){
            float x=(i%2==0?-1:1)*(39+(float)random.NextDouble()*48),z=-115+(float)random.NextDouble()*156;
            float y=MountainHeight(x,z)-.4f;string tree=i%9==0?"SM_Generic_TreeDead_01":"SM_Env_Tree_Round_03";
            if(i%3!=2)Fit(tree,woodland,new Vector3(x,y+5,z),new Vector3(7+i%4,9+i%5,7+i%3),random.Next(360),false);
            Fit(i%3==0?"SM_Env_Bush_02":"SM_Env_Bush_Small_02",woodland,new Vector3(x+2,y+.6f,z+2),new Vector3(3,1.6f,3),random.Next(360),false);
            if(i%3==0)Prop("SM_Generic_Grass_Patch_02",woodland,new Vector3(x-2,y,z-2),random.Next(360),2,false);
        }
        // Replace the sealed wall silhouette with broken masonry. Invisible physical containment
        // retains the old boundary, with an actual opening onto the ground exit lane.
        var perimeter=architecture.Cast<Transform>().Single(t=>t.name=="Fortified perimeter / continuous containment");
        foreach(var r in perimeter.GetComponentsInChildren<Renderer>())r.enabled=false;
        foreach(var c in perimeter.GetComponentsInChildren<Collider>())if(Mathf.Abs(c.bounds.center.z-20)<1&&Mathf.Abs(c.bounds.center.x)<5)c.enabled=false;
        var ruins=Group("Broken stone perimeter / hillside ruins",root);
        for(int i=0;i<28;i++){
            float z=-86+i*3.8f;
            foreach(float x in new[]{-32f,32f})Fit(i%5==0?"SM_Prop_BaseWall_Broken_02":"SM_Prop_BaseWall_Broken_01",ruins,new Vector3(x,.8f,z),new Vector3(.7f,1.6f+(i%3)*.32f,3.8f),90,false);
        }
        for(int i=0;i<16;i++){
            float x=-30+i*4;
            Fit("SM_Prop_BaseWall_Broken_01",ruins,new Vector3(x,1,-88),new Vector3(4,2,.7f),0,false);
            if(Mathf.Abs(x)>6)Fit("SM_Prop_BaseWall_Broken_02",ruins,new Vector3(x,.8f,20),new Vector3(4,1.6f,.7f),0,false);
        }
        foreach(var p in new[]{new Vector3(-52,0,-76),new Vector3(49,0,-42),new Vector3(47,0,12)}){
            float y=MountainHeight(p.x,p.z);Fit("SM_Bld_Archway_01",ruins,p+Vector3.up*(y+2),new Vector3(9,5,1.1f),20,false);
            Fit("SM_Prop_BaseWall_Broken_02",ruins,p+new Vector3(-6,y+1,0),new Vector3(7,2.8f,1),0,false);
        }
        var checkpoint=Group("Abandoned communications checkpoint / ground exit",layout);
        // Remove this generated pass cleanly on a repeated build.
        var oldCheckpoints=layout.Cast<Transform>().Where(t=>t.name==checkpoint.name&&t!=checkpoint).ToArray();foreach(var t in oldCheckpoints)Object.DestroyImmediate(t.gameObject);
        Fit("SM_Bld_CamoNet_Tent_01",checkpoint,new Vector3(18,3,10),new Vector3(12,6,10),0,false);
        Fit("SM_Bld_CamoNet_Tent_02",checkpoint,new Vector3(27,2.5f,1),new Vector3(8,5,8),0,false);
        Desk(checkpoint,new Vector3(17,0,11),180,true);Prop("SM_Prop_Radio_01",checkpoint,new Vector3(18,1.1f,11),-15,1.2f,false);
        Prop("SM_Prop_Generator_Small_01",checkpoint,new Vector3(24,0,15),0,1.1f,true);
        Fit("SM_Bld_WoodenShack_01",checkpoint,new Vector3(-9,2.2f,16),new Vector3(6,4.4f,6),0,true);
        Prop("SM_Prop_Barrier_01",checkpoint,new Vector3(3,0,18),0,1.2f,false);
        Prop("SM_Prop_Barricade_01",checkpoint,new Vector3(-3,0,18),0,1,false);
        Fit("SM_Prop_GuardTower_01",checkpoint,new Vector3(-25,6,-82),new Vector3(7,12,7),0,false);
        Prop("SM_Prop_RadioTower_01",checkpoint,new Vector3(25,0,4),0,.7f,false);
        Fit("SM_Bld_WaterTank_01",root,new Vector3(37,5,-14),new Vector3(7,10,7),0,false);
        Prop("SM_Veh_Light_Armored_Car_01_Destroyed",root,new Vector3(-38,1,-34),32,1.1f,false);
        Prop("SM_Veh_Truck_01_Destroyed",root,new Vector3(-38,1,-16),-14,.8f,false);
        foreach(var p in new[]{new Vector3(-30,0,-52),new Vector3(30,0,-7),new Vector3(30,0,-62)}){
            Prop("SM_Env_Road_Lights_01",root,p,0,.65f,false);
            var light=Group("Exterior moon-white pool",layout);light.position=p+Vector3.up*4;var point=light.gameObject.AddComponent<Light>();point.type=LightType.Point;point.color=new Color(.6f,.75f,1);point.range=10;point.intensity=30;point.shadows=LightShadows.None;
        }
        Sign(checkpoint,"GENESIS / COMMS CHECKPOINT\nD-17 / LAST CONTACT 03:15",new Vector3(13,2.4f,18),180,13);
        // Existing prefabs provide all narrative dressing; small loose objects have no collision.
        var debris=Group("Loose debris / papers / cardboard / rubble",root);
        for(int i=0;i<180;i++){
            float x=-30+(float)random.NextDouble()*60,z=-86+(float)random.NextDouble()*102;
            if(Wings.Any(w=>x>w.x+2&&x<w.x+w.w-2&&z>w.z+2&&z<w.z+w.d-2))continue;
            string prefab=i%7==0?"SM_Prop_Rubble_Pile_03":i%4==0?"SM_Prop_CardboardBox_01":i%3==0?"SM_Prop_Rubbish_Bottle_01":"SM_Prop_Rubbish_Papers_03";
            Prop(prefab,debris,new Vector3(x,.02f,z),random.Next(360),i%7==0?.55f:.7f,false);
            if(i%2==0)Prop("SM_Generic_Grass_Patch_02",debris,new Vector3(x,.01f,z+.5f),random.Next(360),.65f,false);
        }
        var equipment=Group("Perimeter supplies / abandoned vehicles",layout);
        var oldEquipment=layout.Cast<Transform>().Where(t=>t.name==equipment.name&&t!=equipment).ToArray();foreach(var t in oldEquipment)Object.DestroyImmediate(t.gameObject);
        foreach(var p in new[]{new Vector3(29,0,-9),new Vector3(28,0,-49),new Vector3(-29,0,-52),new Vector3(-29,0,8),new Vector3(27,0,-78)}){
            Prop("SM_Prop_Pallet_01",equipment,p,0,1,false);
            Prop("SM_Prop_Barrel_01",equipment,p+new Vector3(0,0,1),0,1,true);Prop("SM_Prop_Barrel_01",equipment,p+new Vector3(1,0,1),0,1,true);
            Prop("SM_Prop_CardboardBox_01",debris,p+new Vector3(-1,0,0),12,1,false);
        }
        // Grounded road and branching wear marks, built as a single mesh over the retained floor.
        var asphalt=CampaignMaterial("Cracked blue-grey pavement",new Color(.23f,.26f,.28f));
        foreach(var f in architecture.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Batched production floor")))f.GetComponent<Renderer>().sharedMaterial=asphalt;
        var cracks=new List<Vector3>();var indices=new List<int>();
        for(int i=0;i<460;i++){
            float x=-31+(float)random.NextDouble()*62,z=-86+(float)random.NextDouble()*105;
            if(Wings.Any(w=>x>w.x&&x<w.x+w.w&&z>w.z&&z<w.z+w.d))continue;
            var p=new Vector3(x,.018f,z);for(int j=0;j<3;j++){var next=p+new Vector3((float)random.NextDouble()*2-1,0,(float)random.NextDouble()*2-1);Ribbon(p,next,.027f+(float)random.NextDouble()*.025f);p=next;}
        }
        MeshObject("Branching pavement fractures / noncolliding",root,SaveMesh("GenesisPavementCracks",cracks,indices),CampaignMaterial("Pavement fissures",new Color(.06f,.07f,.075f)));
        void Ribbon(Vector3 a,Vector3 b,float width){var side=Vector3.Cross((b-a).normalized,Vector3.up)*width;int n=cracks.Count;cracks.Add(a-side);cracks.Add(a+side);cracks.Add(b+side);cracks.Add(b-side);indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
        // Mood is scene-owned; no pipeline, shared material or global quality changes.
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.4f,.45f,.53f);RenderSettings.ambientEquatorColor=new Color(.29f,.33f,.38f);RenderSettings.ambientGroundColor=new Color(.08f,.1f,.12f);RenderSettings.fog=false;
        foreach(var l in All<Light>().Where(l=>l.type==LightType.Directional)){l.color=new Color(.65f,.73f,.88f);l.intensity=.95f;l.transform.rotation=Quaternion.Euler(43,-38,0);l.shadows=LightShadows.Soft;}
        foreach(var l in layout.GetComponentsInChildren<Light>()){l.intensity=35;l.range=9;l.shadows=LightShadows.None;}
        TaskLight(checkpoint,new Vector3(16,3,11),false);TaskLight(checkpoint,new Vector3(-7,3,16),false);
        var cold=Group("Cold roadside lamp",checkpoint);cold.position=new Vector3(0,4,17);var lamp=cold.gameObject.AddComponent<Light>();lamp.color=new Color(.56f,.75f,1);lamp.range=12;lamp.intensity=35;
        CampaignSurfaceDetail(root);
        foreach(var t in root.GetComponentsInChildren<Transform>())GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);
        foreach(var r in root.GetComponentsInChildren<Renderer>()){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;}
        foreach(var t in woodland.Cast<Transform>()){
            if(t.GetComponent<LODGroup>()!=null)continue;var rs=t.GetComponentsInChildren<Renderer>();if(rs.Length==0)continue;
            var lod=t.gameObject.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.008f,rs)});lod.RecalculateBounds();
        }
        surface=layout.GetComponent<NavMeshSurface>();BakeLayout();Save();CampaignCapture();
        File.WriteAllText(CampaignEvidence+"/environment-assets.txt",string.Join("\n",assetUse.Distinct().OrderBy(p=>p)));
    }
    static void CampaignCapture()
    {
        Open();All<LtAhmed.Missions.PaperTrailArchitecturalPresentation>().Single().SetEnclosed(false);
        Capture("approved-reference-overhead",new Vector3(5,85,135),new Vector3(0,0,-34),true,32);
        Capture("approved-reference-entry",new Vector3(20,14,35),new Vector3(0,2,-13));
        Capture("approved-reference-courtyard",new Vector3(0,13,1),new Vector3(0,1,-43));
        Capture("approved-reference-listening",new Vector3(-3,22,-7),new Vector3(-20,0,-29));
        Capture("approved-reference-operations",new Vector3(31,23,-36),new Vector3(6,0,-64));
        Capture("approved-reference-ground-exit",new Vector3(-18,12,31),new Vector3(14,1,9));
    }
    static void CampaignReview()
    {
        Open();
        foreach(var sign in All<TMPro.TextMeshPro>().Where(t=>t.text=="EXFIL / INSERTION COURT"||t.text.StartsWith("GENESIS / COMMS CHECKPOINT")))sign.gameObject.SetActive(false);
        Save();CampaignCapture();
        const string thumbnail="Assets/LtAhmedMissionFailedUI/Resources/MissionSnapshots/GENESIS OF BREATH.png";
        File.Copy(Evidence+"/approved-reference-entry.png",thumbnail,true);AssetDatabase.ImportAsset(thumbnail);
        CampaignValidate();
        // Run only the existing isolated logic suite, never the all-campaign scene audit.
        var type=typeof(CampaignProgressionValidation);var flags=System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic;
        var report=(System.Text.StringBuilder)type.GetField("report",flags).GetValue(null);report.Clear();type.GetField("checks",flags).SetValue(null,0);
        CampaignProgressionValidation.RunLogic();
        File.WriteAllText(CampaignEvidence+"/progression-logic-validation.txt",report+"PASS: "+type.GetField("checks",flags).GetValue(null)+" existing isolated progression logic checks. No other mission scenes opened.\n");
    }
}
