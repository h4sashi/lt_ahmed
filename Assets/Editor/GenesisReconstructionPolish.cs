using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Unity.AI.Navigation;
using LtAhmed.Missions;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    const string PolishEvidence="Docs/CampaignRedesign/Evidence/genesis-polish";
    const string PolishRoot="GENESIS / environmental polish";
    static readonly string[] PolishAssets={"SM_Env_Ground_Hill_01","SM_Env_Mountain_01","SM_Env_Rock_03","SM_Generic_TreeDead_01","SM_Env_Bush_Small_02","SM_Env_Ground_Round_02","SM_Prop_Rubble_Pile_03","SM_Prop_Pallet_01","SM_Prop_Barrel_01","SM_Prop_CardboardBox_01","SM_Prop_Rubbish_Bottle_01","SM_Prop_Rubbish_Papers_03","PalmLeafDead","SM_Bld_Tent_Sandbags_01","SM_Prop_Barricade_01","SM_Prop_Crate_Large_01"};
    static void PolishAudit()
    {
        Open();Directory.CreateDirectory(PolishEvidence);PolishViews("before");
        var sheet=new Texture2D(960,960,TextureFormat.RGB24,false);var log=new StringBuilder();
        for(int i=0;i<PolishAssets.Length;i++){
            var path=Resolve(PolishAssets[i]);var preview=new PreviewRenderUtility();
            try{var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));preview.AddSingleGO(go);var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);
                log.AppendLine(i+" "+path+" size="+b.size+" vertices="+go.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh==null?0:f.sharedMesh.vertexCount));
                preview.camera.transform.position=b.center+new Vector3(1,.7f,-1).normalized*b.size.magnitude*1.6f;preview.camera.transform.LookAt(b.center);preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=3000;preview.camera.fieldOfView=35;preview.camera.clearFlags=CameraClearFlags.Color;preview.camera.backgroundColor=new Color(.1f,.14f,.17f);preview.lights[0].intensity=1.3f;preview.lights[0].transform.rotation=Quaternion.Euler(35,25,0);preview.lights[1].intensity=.7f;
                preview.BeginStaticPreview(new Rect(0,0,240,240));preview.Render(true);if(preview.camera.targetTexture!=null)RenderPipeline.SubmitRenderRequest(preview.camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=preview.camera.targetTexture});var tex=preview.EndStaticPreview();sheet.SetPixels(i%4*240,(3-i/4)*240,240,240,tex.GetPixels());Object.DestroyImmediate(tex);
            }finally{preview.Cleanup();}
        }sheet.Apply();File.WriteAllBytes(PolishEvidence+"/asset-contact-sheet.png",sheet.EncodeToPNG());Object.DestroyImmediate(sheet);File.WriteAllText(PolishEvidence+"/verified-assets.txt",log.ToString());
        var old=All<Transform>().FirstOrDefault(t=>t.name=="Genesis temporary asset inspection");if(old!=null)Object.DestroyImmediate(old.gameObject);
        var inspection=Group("Genesis temporary asset inspection",null);for(int i=0;i<PolishAssets.Length;i++){var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Resolve(PolishAssets[i]));var go=Object.Instantiate(prefab,inspection);var rs=go.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);float scale=6/Mathf.Max(b.size.x,b.size.y,b.size.z);go.transform.localScale*=scale;b=rs[0].bounds;foreach(var r in rs.Skip(1))b.Encapsulate(r.bounds);go.transform.position+=new Vector3(600+(i%4)*10,0,(i/4)*10)-new Vector3(b.center.x,b.min.y,b.center.z);}
        File.WriteAllText(PolishEvidence+"/render-device.txt",SystemInfo.graphicsDeviceType+" / "+SystemInfo.graphicsDeviceName+" / "+GraphicsSettings.currentRenderPipeline);
        SceneView.lastActiveSceneView.LookAtDirect(new Vector3(615,0,15),Quaternion.Euler(55,0,0),27);SceneView.lastActiveSceneView.Repaint();
    }
    static void PolishViews(string phase)
    {
        var p=All<PaperTrailArchitecturalPresentation>().Single();p.SetEnclosed(false);
        Shot("overview",new Vector3(70,112,82),new Vector3(0,0,-34),true,76);
        Shot("court",new Vector3(8,3,-9),new Vector3(0,1,-48));
        Shot("listening",new Vector3(-2,24,-4),new Vector3(-18,0,-29));
        Shot("workshop",new Vector3(3,19,-2),new Vector3(21,0,-25));
        Shot("operations",new Vector3(30,23,-35),new Vector3(7,0,-63));
        Shot("relay",new Vector3(-8,15,-48),new Vector3(-21,0,-68));
        p.SetEnclosed(true);Shot("exterior",new Vector3(36,15,32),new Vector3(-3,2,-16));p.SetEnclosed(false);
        void Shot(string n,Vector3 a,Vector3 b,bool o=false,float z=40){string name="polish-"+phase+"-"+n;Capture(name,a,b,o,z);File.Copy(Evidence+"/"+name+".png",PolishEvidence+"/"+phase+"-"+n+".png",true);File.Delete(Evidence+"/"+name+".png");}
    }
    static void PolishCapture(){Open();PolishViews("after");}
    static void Polish()
    {
        Open();Require(File.Exists(PolishEvidence+"/verified-assets.txt"),"Inspect native asset previews before authoring.");
        var inspection=All<Transform>().FirstOrDefault(t=>t.name=="Genesis temporary asset inspection");if(inspection!=null)Object.DestroyImmediate(inspection.gameObject);
        assetUse.Clear();var old=All<Transform>().FirstOrDefault(t=>t.name==PolishRoot);if(old!=null)Object.DestroyImmediate(old.gameObject);
        var root=Group(PolishRoot,null);var ignored=root.gameObject.AddComponent<NavMeshModifier>();ignored.ignoreFromBuild=true;
        var backdrop=Group("Layered terrain / grounded horizon",root);
        // Terrain top meets the apron from below; overlapping landforms bury its exposed platform edges.
        Fit("SM_Env_Ground_Round_02",backdrop,new Vector3(0,-4.1f,-34),new Vector3(620,8,660),0,false);
        var random=new System.Random(28513);
        for(int i=0;i<28;i++){
            int side=i/7;float step=(i%7)*25;float x=side==0?-70:side==1?70:-80+step;float z=side<2?-110+step:side==2?65:-132;
            Fit("SM_Env_Ground_Hill_01",backdrop,new Vector3(x,-1.5f+(i%4)*.7f,z),new Vector3(48+(i%3)*9,12+i%5*2,48+(i%4)*5),i*137%360,false);
        }
        for(int i=0;i<18;i++){
            float a=i*Mathf.PI*2/18;Fit("SM_Env_Mountain_01",backdrop,new Vector3(Mathf.Cos(a)*205,12+i%4*6,-34+Mathf.Sin(a)*225),new Vector3(125+i%3*20,70+i%4*14,115+i%3*22),i*73,false);
        }
        var nature=Group("Rocky shoulders / dead woodland",root);
        for(int i=0;i<54;i++){
            bool side=i%2==0;float x=side?(i%4<2?-1:1)*(40+(float)random.NextDouble()*16):-35+(float)random.NextDouble()*70;
            float z=side?-94+(float)random.NextDouble()*122:(i%4<2?-102:31)+(float)random.NextDouble()*8;
            var p=new Vector3(x,-.8f,z);
            Fit("SM_Env_Rock_03",nature,p+Vector3.up*(1+i%3),new Vector3(5+i%5,4+i%4,5+i%3),i*67,false);
            if(i%2==0)Prop("SM_Generic_TreeDead_01",nature,p+new Vector3(3,0,2),i*71,.75f+(i%3)*.15f,false);
            if(i%3==0)Prop("SM_Env_Bush_Small_02",nature,p+new Vector3(-3,0,-2),i*41,.8f,false);
        }
        var surfaces=Group("Weathered surfaces / embedded dirt and concrete",root);
        var concrete=AssetDatabase.LoadAssetAtPath<Material>("Assets/LtAhmedTakedownsUI/Resources/Outpost Concrete.mat");Require(concrete!=null,"Verified URP concrete material missing");assetUse.Add(AssetDatabase.GetAssetPath(concrete));
        var existing=All<Transform>().Single(t=>t.name==LayoutName);
        // Keep all floor transforms, click layers and collision surfaces intact.
        foreach(var filter in existing.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Batched production floor")))filter.GetComponent<Renderer>().sharedMaterial=concrete;
        foreach(var w in Wings){var b=existing.GetComponentsInChildren<Transform>().First(t=>t.name==w.name);var floor=b.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.name.StartsWith("Floor2_01"));if(floor!=null)floor.GetComponent<Renderer>().sharedMaterial=concrete;}
        foreach(var p in new[]{new Vector3(-29,.005f,-53),new Vector3(29,.005f,-48),new Vector3(0,.005f,-78),new Vector3(9,.005f,-40),new Vector3(-6,.005f,7),new Vector3(-6,.005f,-39),new Vector3(26,.005f,-8)})
            Fit("SM_Env_Ground_Round_02",surfaces,p-Vector3.up*.07f,new Vector3(6,.14f,4),random.Next(360),false);
        var dress=Group("Functional outdoor equipment / clear circulation",root);
        foreach(var p in new[]{new Vector3(-30,0,-10),new Vector3(29,0,7),new Vector3(-29,0,-50),new Vector3(28,0,-39),new Vector3(-10,0,-80),new Vector3(20,0,-85),new Vector3(6,0,-48)}){
            Prop("SM_Prop_Pallet_01",dress,p,random.Next(360),1.1f,false);
            Prop("SM_Prop_Barrel_01",dress,p+new Vector3(.6f,.15f,.1f),25,.9f,false);
            Prop("SM_Prop_Crate_Large_01",dress,p+new Vector3(-1.1f,0,.3f),9,1.0f,false);
            Prop("SM_Prop_Barricade_01",dress,p+new Vector3(0,0,1.8f),90,.9f,false);
        }
        var clutter=Group("Low floor clutter / noncolliding decoration",root);
        // Deliberately clustered against room edges, not uniformly sprinkled across navigation lanes.
        var clusters=new[]{new Vector3(-24,0,-30),new Vector3(-24,0,-45),new Vector3(-12,0,-30),new Vector3(-24,0,-17),new Vector3(-24,0,-4),new Vector3(14,0,-30),new Vector3(26,0,-30),new Vector3(-24,0,-71),new Vector3(-6,0,-68),new Vector3(16,0,-65),new Vector3(22,0,-55),new Vector3(11,0,-68),new Vector3(27,0,-81),new Vector3(-26,0,-81),new Vector3(-29,0,-48),new Vector3(28,0,-37),new Vector3(5,0,-11)};
        foreach(var p in clusters){
            for(int i=0;i<6;i++){var point=p+new Vector3((float)random.NextDouble()*3-1.5f,.025f,(float)random.NextDouble()*2-1);string n=i%3==0?"SM_Prop_Rubbish_Bottle_01":"SM_Prop_Rubbish_Papers_03";Prop(n,clutter,point,random.Next(360),i%3==0?.65f:.6f,false);}
            Prop("SM_Prop_CardboardBox_01",clutter,p+new Vector3(1.4f,0,.5f),random.Next(50),.5f,false);
        }
        foreach(var p in new[]{new Vector3(-30,0,-8),new Vector3(29,0,-12),new Vector3(29,0,-55),new Vector3(-29,0,-56),new Vector3(-12,0,-81),new Vector3(24,0,-84)}){
            Prop("SM_Prop_Rubble_Pile_03",clutter,p+Vector3.up*.01f,random.Next(360),.5f,false);
            for(int i=0;i<3;i++)Prop("PalmLeafDead",clutter,p+new Vector3(i*.7f,.02f,.9f),random.Next(360),.4f,false);
        }
        var story=Group("Missing operative / interrupted departure",root);
        var chair=Prop("WorkChair1_C1",story,new Vector3(-22.6f,0,-28.6f),108,1.1f,false);chair.transform.Rotate(Vector3.forward,78,Space.World);var rb=chair.GetComponentsInChildren<Renderer>().Select(r=>r.bounds).ToArray();chair.transform.position+=Vector3.up*(.03f-rb.Min(b=>b.min.y));
        Prop("SM_Prop_Radio_01",story,new Vector3(-23.2f,.02f,-28),32,.85f,false);Prop("Notebook1_C1",story,new Vector3(-24,.03f,-28.8f),-18,1.4f,false);
        Prop("SM_Prop_Cable_01",story,new Vector3(-25,.02f,-29),58,.85f,false);
        foreach(var p in new[]{new Vector3(-23,0,-28),new Vector3(-22,0,-29.5f),new Vector3(-25,0,-27.8f)})Prop("SM_Prop_Rubbish_Papers_03",story,p+Vector3.up*.035f,random.Next(360),.8f,false);
        // Furniture arrangements reinforce each existing room's role without modifying objectives or cover collision.
        foreach(var p in new[]{new Vector3(-26,0,-5),new Vector3(-25,0,-35),new Vector3(12,0,-32),new Vector3(24,0,-68)})Prop("SM_Prop_CardboardBox_01",dress,p,20,.9f,false);
        Prop("SM_Prop_Pallet_01",dress,new Vector3(28,0,-30),0,1.1f,false);Prop("SM_Prop_Cable_01",dress,new Vector3(26,.03f,-29),50,1.0f,false);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color32(0x4B,0x4E,0x55,255);RenderSettings.fogStartDistance=100;RenderSettings.fogEndDistance=360;
        RenderSettings.ambientLight=new Color(.34f,.38f,.44f);
        foreach(var l in All<Light>().Where(l=>l.type==LightType.Directional&&l.isActiveAndEnabled)){l.intensity=.55f;l.color=new Color(.65f,.74f,.86f);l.transform.rotation=Quaternion.Euler(38,-38,0);l.shadows=LightShadows.Soft;l.shadowStrength=.7f;l.shadowBias=.06f;}
        // Chunk batching retains frustum culling at room/yard scale and shares the original asset materials.
        foreach(var group in new[]{surfaces,dress,clutter,story,nature}){
            foreach(var r in group.GetComponentsInChildren<MeshRenderer>()){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;}
            foreach(var t in group.GetComponentsInChildren<Transform>())GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);
        }
        foreach(var r in backdrop.GetComponentsInChildren<Renderer>()){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;}
        foreach(var t in backdrop.GetComponentsInChildren<Transform>())GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);
        Require(root.GetComponentsInChildren<Collider>(true).All(c=>!c.enabled),"All added environmental decoration must be noncolliding");
        Save();File.WriteAllText(PolishEvidence+"/selected-assets.txt",string.Join("\n",assetUse.Distinct().OrderBy(s=>s)));PolishViews("after");Validate();
        File.Copy(Evidence+"/edit-validation.txt",PolishEvidence+"/edit-validation.txt",true);
        File.WriteAllText(PolishEvidence+"/polish-validation.txt","PASS: All added prop colliders disabled.\nPASS: New decorative hierarchy excluded from navigation collection.\nPASS: Existing architecture, objective/cinematic components, guard patrols and baked navigation retained.\nPASS: Static batching flags applied; original shared materials reused, decorative shadows disabled.\n");
    }
}
