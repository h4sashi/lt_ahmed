using System;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

// Cloudy night in the GENESIS / WINDPIPE palette, and both boats at the size of the people in them.
public static partial class LarynxReconstruction
{
    static void Atmosphere()
    {
        var noise=CloudTexture("Larynx clouds",512,(u,v)=>{float a=Fbm(u,v,4,6,11),b=Fbm(u,v,8,5,47);return new Color(a,b,a,1);});
        // Soft and never dark: guards must stay easy to read inside a cloud shadow.
        var shade=CloudTexture("Larynx cloud shadow",256,(u,v)=>{float n=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.62f,Fbm(u,v,3,4,83)));float k=Mathf.Lerp(1,.6f,n);return new Color(k,k,k,1);});
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(Folder+"/LarynxCloudSky.shader");Require(shader!=null&&!ShaderUtil.ShaderHasError(shader),"Cloud sky shader compiles.");
        string path=Folder+"/Larynx cloud sky.mat";var sky=AssetDatabase.LoadAssetAtPath<Material>(path);if(sky==null){sky=new Material(shader);AssetDatabase.CreateAsset(sky,path);}sky.shader=shader;sky.SetTexture("_Clouds",noise);sky.SetColor("_Zenith",new Color(.10f,.15f,.26f));sky.SetColor("_Shade",new Color(.16f,.19f,.25f));sky.SetColor("_Lit",new Color(.47f,.53f,.63f));sky.SetColor("_Glow",new Color(.50f,.62f,.85f));EditorUtility.SetDirty(sky);RenderSettings.skybox=sky;
        // Between the two earlier levels: Genesis has a .95 moon, Windpipe .42; both use cool ambient and amber work lights.
        var sun=RenderSettings.sun;Require(sun!=null,"Larynx moon.");sun.name="Cool moonlight";sun.color=new Color(.61f,.71f,.89f);sun.intensity=.85f;sun.shadowStrength=.75f;
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.29f,.34f,.43f);RenderSettings.ambientEquatorColor=new Color(.2f,.235f,.3f);RenderSettings.ambientGroundColor=new Color(.065f,.08f,.105f);
        foreach(var l in All<Light>().Where(l=>l.name=="Flood pool"||l.name=="Interior lamp"))l.color=new Color(1,.7f,.38f);
        var sea=Named("Plane").GetComponent<Renderer>().sharedMaterial;Require(AssetDatabase.GetAssetPath(sea).StartsWith(Folder),"Larynx has its own sea material.");sea.color=new Color(.10f,.19f,.25f);EditorUtility.SetDirty(sea);
        sun.cookie=shade;
        var data=sun.GetComponent<UniversalAdditionalLightData>();if(data==null)data=sun.gameObject.AddComponent<UniversalAdditionalLightData>();data.lightCookieSize=new Vector2(130,130);data.lightCookieOffset=Vector2.zero;if(sun.GetComponent<CloudShadowDrift>()==null)sun.gameObject.AddComponent<CloudShadowDrift>();EditorUtility.SetDirty(data);EditorUtility.SetDirty(sun);
        Grade(sun.transform.parent);
    }
    static void Grade(Transform parent)
    {
        string path=Folder+"/Larynx grade.asset";var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);if(profile==null){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);}
        T Effect<T>() where T:VolumeComponent{if(!profile.TryGet<T>(out var e)){e=profile.Add<T>();e.name=typeof(T).Name;AssetDatabase.AddObjectToAsset(e,profile);}e.active=true;EditorUtility.SetDirty(e);return e;}
        var c=Effect<ColorAdjustments>();c.contrast.Override(8);c.saturation.Override(0);c.postExposure.Override(.3f);
        // Cool shadows against the warm floodlights.
        var s=Effect<SplitToning>();s.shadows.Override(new Color(.40f,.49f,.60f));s.highlights.Override(new Color(.60f,.53f,.43f));s.balance.Override(0);
        var v=Effect<Vignette>();v.intensity.Override(.25f);v.smoothness.Override(.5f);
        var b=Effect<Bloom>();b.threshold.Override(.92f);b.intensity.Override(.22f);b.scatter.Override(.6f);b.tint.Override(new Color(1,.92f,.8f));b.downscale.Override(BloomDownscaleMode.Quarter);b.maxIterations.Override(4);
        EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();
        var t=parent.Find("Cinematic grade");if(t==null)t=Group("Cinematic grade",parent);t.gameObject.layer=0;var volume=t.GetComponent<Volume>();if(volume==null)volume=t.gameObject.AddComponent<Volume>();volume.isGlobal=true;volume.priority=1;volume.sharedProfile=profile;EditorUtility.SetDirty(volume);
    }
    static Texture2D CloudTexture(string name,int size,Func<float,float,Color> pixel)
    {
        string path=Folder+"/"+name+".png";
        if(!File.Exists(path)){var t=new Texture2D(size,size,TextureFormat.RGB24,false,true);for(int y=0;y<size;y++)for(int x=0;x<size;x++)t.SetPixel(x,y,pixel((float)x/size,(float)y/size));t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);}
        var i=(TextureImporter)AssetImporter.GetAtPath(path);if(i.sRGBTexture||i.wrapMode!=TextureWrapMode.Repeat){i.sRGBTexture=false;i.wrapMode=TextureWrapMode.Repeat;i.mipmapEnabled=true;i.filterMode=FilterMode.Bilinear;i.textureCompression=TextureImporterCompression.CompressedHQ;i.SaveAndReimport();}
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    // Value noise on a wrapped lattice, so both textures tile without a seam.
    static float Fbm(float u,float v,int cells,int octaves,int seed)
    {
        float H(int x,int y,int n,int k){x=(x%n+n)%n;y=(y%n+n)%n;uint h=(uint)(x*374761393+y*668265263+k*974634777);h=(h^(h>>13))*1274126177u;return((h^(h>>16))&0xffff)/65535f;}
        float sum=0,amp=.5f,total=0;for(int o=0;o<octaves;o++,cells*=2,amp*=.5f){float x=u*cells,y=v*cells;int ix=Mathf.FloorToInt(x),iy=Mathf.FloorToInt(y);float fx=x-ix,fy=y-iy;fx=fx*fx*(3-2*fx);fy=fy*fy*(3-2*fy);sum+=amp*Mathf.Lerp(Mathf.Lerp(H(ix,iy,cells,seed+o),H(ix+1,iy,cells,seed+o),fx),Mathf.Lerp(H(ix,iy+1,cells,seed+o),H(ix+1,iy+1,cells,seed+o),fx),fy);total+=amp;}
        return sum/total;
    }

    static readonly Vector3 BoatAuthored=new Vector3(-97.59f,0,100.41324f);const float BoatAuthoredScale=3.5f,BoatScale=1.7f;static readonly Vector3 LaunchAuthored=new Vector3(12.200001f,0,-20.600006f);
    // Shrinks the boat around the waterline, keeps its near side against the pier, and restages the arrival around it.
    static void ArrivalBoat(MissionCinematicController cine)
    {
        var boat=cine.GetComponent<LarynxIsland>().westBoat;var hull=boat.GetComponentInChildren<MeshRenderer>();float sea=Named("Plane").position.y,k=BoatScale/BoatAuthoredScale;
        boat.localPosition=BoatAuthored;boat.localScale=Vector3.one*BoatAuthoredScale;Physics.SyncTransforms();var was=boat.position;var big=hull.bounds;
        boat.localScale=Vector3.one*BoatScale;boat.position=new Vector3(was.x,sea+(was.y-sea)*k-.5f,was.z);var small=hull.bounds;boat.position+=new Vector3(big.max.x-small.max.x,0,Insertion.z-small.center.z);Physics.SyncTransforms();small=hull.bounds;
        westBoat=boat;var stand=boat.position+(new Vector3(-55.6f,0,-91)-was)*k;float deck=Deck(boat,stand.x,stand.z),pier=GroundAt(Insertion.x,Insertion.z);
        var hero=cine.actorStaging[0];float startZ=stand.z+cine.GetComponent<LarynxIsland>().arrivalOffset.z;AnimationCurve Step(params (float t,float v)[] f){var c=new AnimationCurve(f.Select(x=>new Keyframe(x.t,x.v)).ToArray());for(int i=0;i<c.length;i++){AnimationUtility.SetKeyLeftTangentMode(c,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(c,i,AnimationUtility.TangentMode.Linear);}return c;}
        hero.start=new Vector3(stand.x,deck,startZ);hero.end=new Vector3(stand.x,deck,stand.z);hero.groundedRootHeight=Step((0,deck),(9,deck),(9.05f,pier),(36,pier));hero.xPosition=Step((0,stand.x),(9,stand.x),(9.05f,Insertion.x),(36,Insertion.x));hero.zPosition=Step((0,startZ),(7,stand.z),(9,stand.z),(9.05f,Insertion.z),(36,Insertion.z));
        // From the open water, low: the boat comes up the frame and settles against the pier.
        var eye=new Vector3(small.center.x-8.5f,deck+3.4f,small.center.z+2.5f);cine.shots[0].transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new Vector3(small.center.x,deck+1.2f,small.center.z-8)-eye));
        // The floodlight over the mooring follows the smaller boat; its mirror image on the sea was a white blot.
        var pool=All<Light>().Where(l=>l.name=="Flood pool").OrderBy(l=>(l.transform.position-new Vector3(-54,7,-88)).sqrMagnitude).First();pool.transform.position=new Vector3(small.center.x,7,small.center.z);
        DeckLamp(boat,stand+new Vector3(-1.2f,deck-stand.y+4.2f,1.6f));
        EditorUtility.SetDirty(cine);File.WriteAllText(Evidence+"/arrival-boat.txt","before "+big+"\nafter "+small+"\nsea "+sea+" deck "+deck+" pier "+pier+" stand "+stand+" person "+CharacterVisualScale.GameplayHeight+"\n");
    }
    static void DeckLamp(Transform boat,Vector3 at)
    {
        var t=boat.Find("Deck lamp");if(t==null)t=Group("Deck lamp",boat);t.position=at;var l=t.GetComponent<Light>();if(l==null)l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.7f,.38f);l.intensity=11;l.range=9;l.shadows=LightShadows.None;
    }
    // Octane's launch, shrunk the same way, with the last cutscene moved to suit. The patch on the locker is its child, so it follows.
    static void DepartureBoat(MissionFlowController flow)
    {
        var island=flow.GetComponent<LarynxIsland>();var boat=island.launch;var hull=boat.GetComponentInChildren<MeshRenderer>(true);float sea=Named("Plane").position.y,k=BoatScale/BoatAuthoredScale;
        boat.localPosition=LaunchAuthored;boat.localScale=Vector3.one*BoatAuthoredScale;Physics.SyncTransforms();var was=boat.position;var big=hull.bounds;
        boat.localScale=Vector3.one*BoatScale;boat.position=new Vector3(was.x,sea+(was.y-sea)*k-.5f,was.z);var small=hull.bounds;boat.position+=new Vector3(Exit.x-small.center.x,0,-204.3f-small.max.z);Physics.SyncTransforms();small=hull.bounds;
        var stand=boat.position+(new Vector3(56.6f,0,-207.4f)-was)*k;float deck=Deck(boat,stand.x,stand.z);stand.y=deck;var sail=island.departureOffset;var end=flow.closing;var hero=end.actorStaging[0];hero.start=stand;hero.end=stand+sail;
        var patch=island.cards.Single(c=>c.sequence==end).panel.transform.position;
        void Film(int i,string clip,Vector3 eye,Vector3 look,float from,float length)
        {
            var cam=end.cameras[i];var a=eye+sail*(from/15);var b=a+sail*(length/15);cam.transform.localPosition=a;cam.transform.rotation=Quaternion.LookRotation(look-eye);var c=AssetDatabase.LoadAssetAtPath<AnimationClip>(Folder+"/"+clip+".anim");Require(c!=null,"Camera move "+clip);c.ClearCurves();
            for(int x=0;x<3;x++)AnimationUtility.SetEditorCurve(c,EditorCurveBinding.FloatCurve(cam.name,typeof(Transform),"m_LocalPosition."+"xyz"[x]),AnimationCurve.Linear(0,a[x],length,b[x]));EditorUtility.SetDirty(c);EditorUtility.SetDirty(cam);
        }
        Film(0,"LarynxDeparture1",stand+new Vector3(3.4f,3.9f,-9.5f),stand+new Vector3(-.6f,3.1f,4),0,6);
        Film(1,"LarynxDeparture2",patch+new Vector3(.06f,.95f,-.6f),patch,6,3.8f);
        Film(2,"LarynxDeparture3",stand+new Vector3(-2,3.3f,4.8f),stand+new Vector3(.1f,2.35f,0),9.8f,5.2f);
        var pool=All<Light>().Where(l=>l.name=="Flood pool").OrderBy(l=>(l.transform.position-new Vector3(52.5f,7,-208)).sqrMagnitude).First();pool.transform.position=new Vector3(small.center.x,7,small.center.z);
        DeckLamp(boat,stand+new Vector3(-1.4f,4.2f,1.2f));
        EditorUtility.SetDirty(end);File.WriteAllText(Evidence+"/departure-boat.txt","before "+big+"\nafter "+small+"\nstand "+stand+" patch "+patch+"\n");
    }
    static void ApplyAtmosphere()
    {
        Require(File.ReadAllText(BuiltHash)==Hash(ScenePath),"The Larynx scene was changed outside this builder; nothing was overwritten.");
        Open();world=All<Transform>().Single(t=>t.name==World);dressing=world.Find("Dressing without collision");Look();Cliffs();ArrivalBoat(All<MissionCinematicController>().Single());DepartureBoat(All<MissionFlowController>().Single());Save();File.WriteAllText(BuiltHash,Hash(ScenePath));
    }
}
