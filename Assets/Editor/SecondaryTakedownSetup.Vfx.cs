using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Kind=SecondaryTakedowns.VfxKind;
using Limb=SecondaryTakedowns.VfxLimb;

// Effects of the secondary takedowns: the shared rig, and which effect plays when.
public static partial class SecondaryTakedownSetup
{
    const string VfxFolder="Assets/VFX/Takedowns",RigPath=VfxFolder+"/Takedown VFX.prefab";
    static SecondaryTakedowns.VfxCue Fx(Kind kind,float phase,Limb limb=Limb.Nearest,float size=1)=>new SecondaryTakedowns.VfxCue{kind=kind,phase=phase,limb=limb,size=size};
    static SecondaryTakedowns.VfxTrail Line(Limb limb,params Vector2[] windows)=>new SecondaryTakedowns.VfxTrail{limb=limb,windows=windows};

    // Each limb's distance to the guard, both hips and the player's lower foot, every hundredth of each move.
    static void VfxMeasure()
    {
        var asset=AssetDatabase.LoadAssetAtPath<SecondaryTakedowns>(AssetPath);var log=new StringBuilder();
        var limbs=new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftHand,HumanBodyBones.RightHand};var body=new[]{HumanBodyBones.Head,HumanBodyBones.Chest,HumanBodyBones.Hips};
        foreach(var move in asset.moves){
            var scene=EditorSceneManager.NewPreviewScene();
            try{
                var a=Player(scene);var v=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"),scene);v.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);a.transform.SetPositionAndRotation(move.pair.attackerOffset,Quaternion.Euler(0,move.attackerYaw,0));
                using(var pa=new Puppet(a,Clip(Pack+move.pair.attackerState+".fbx")))using(var pv=new Puppet(v,Clip(Pack+move.pair.victimState+".fbx"))){
                    log.AppendLine("== "+move.pair.displayName+" length "+pa.clip.length.ToString("F3")+"; phase | lower foot, player hips, guard hips, guard head | LFoot RFoot LKnee RKnee LHand RHand to the guard | feet speed | slow");Vector3 l=default,r=default;
                    for(int i=0;i<=100;i++){float t=i/100f;pa.At(t);pv.At(t);Vector3 nl=pa.Bone(limbs[0]),nr=pa.Bone(limbs[1]);float dt=pa.clip.length/100;
                        log.AppendLine(t.ToString("F2")+" | "+Mathf.Min(nl.y,nr.y).ToString("F2")+" "+pa.Bone(HumanBodyBones.Hips).y.ToString("F2")+" "+pv.Bone(HumanBodyBones.Hips).y.ToString("F2")+" "+pv.Bone(HumanBodyBones.Head).y.ToString("F2")+" | "+string.Join(" ",limbs.Select(b=>body.Min(q=>Vector3.Distance(pa.Bone(b),pv.Bone(q))).ToString("F2")))+" | "+(i==0?"":((nl-l).magnitude/dt).ToString("F0")+" "+((nr-r).magnitude/dt).ToString("F0"))+(move.IsSlowAt(t,pa.clip.length)?" | slow":""));l=nl;r=nr;}
                }
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        File.WriteAllText(Evidence+"/vfx-measure.txt",log.ToString());
    }

    // When each effect plays, read off vfx-measure.txt.
    static readonly Dictionary<int,(SecondaryTakedowns.VfxCue[] cues,SecondaryTakedowns.VfxTrail trail)> VfxPlan=new Dictionary<int,(SecondaryTakedowns.VfxCue[],SecondaryTakedowns.VfxTrail)>{
        // Dive Drop: its second leap starts from the guard's shoulders, so only the first raises dust.
        {21,(new[]{Fx(Kind.TakeOff,.105f),Fx(Kind.Strike,.145f,Limb.Feet),Fx(Kind.Strike,.645f,Limb.Feet),Fx(Kind.GroundImpact,.71f)},Line(Limb.Feet,new Vector2(.27f,.61f)))},
        // Body Collide
        {22,(new[]{Fx(Kind.TakeOff,.165f),Fx(Kind.Strike,.19f,Limb.LeftHand),Fx(Kind.Landing,.555f),Fx(Kind.GroundImpact,.605f)},Line(Limb.Feet,new Vector2(.24f,.52f)))},
        // Horizontal Toss
        {23,(new[]{Fx(Kind.TakeOff,.17f),Fx(Kind.Strike,.325f,Limb.RightFoot),Fx(Kind.Landing,.61f),Fx(Kind.GroundImpact,.62f)},Line(Limb.Feet,new Vector2(.2f,.52f)))},
        // Flip High Kick
        {24,(new[]{Fx(Kind.Strike,.095f,Limb.RightFoot),Fx(Kind.TakeOff,.305f),Fx(Kind.Strike,.55f,Limb.RightFoot),Fx(Kind.Landing,.575f),Fx(Kind.GroundImpact,.77f)},Line(Limb.RightFoot,new Vector2(.36f,.56f)))},
        // Jump Grab
        {25,(new[]{Fx(Kind.TakeOff,.09f),Fx(Kind.Strike,.15f,Limb.LeftFoot),Fx(Kind.Landing,.3f),Fx(Kind.TakeOff,.395f),Fx(Kind.Strike,.575f,Limb.Hands),Fx(Kind.Landing,.7f),Fx(Kind.GroundImpact,.74f)},Line(Limb.Feet,new Vector2(.42f,.62f)))},
        // Roll Air
        {26,(new[]{Fx(Kind.Strike,.235f,Limb.RightFoot),Fx(Kind.TakeOff,.455f),Fx(Kind.Strike,.615f,Limb.Feet),Fx(Kind.GroundImpact,.73f),Fx(Kind.Landing,.78f)},Line(Limb.Feet,new Vector2(.46f,.62f)))},
        // Spin Kick
        {27,(new[]{Fx(Kind.Strike,.175f,Limb.RightFoot),Fx(Kind.TakeOff,.44f),Fx(Kind.Strike,.495f,Limb.LeftFoot),Fx(Kind.Landing,.6f),Fx(Kind.GroundImpact,.66f)},Line(Limb.LeftFoot,new Vector2(.44f,.56f)))},
        // Double Knee
        {28,(new[]{Fx(Kind.TakeOff,.12f),Fx(Kind.Strike,.17f,Limb.RightFoot),Fx(Kind.Strike,.455f,Limb.Knees),Fx(Kind.Landing,.645f),Fx(Kind.GroundImpact,.68f)},Line(Limb.Knees,new Vector2(.14f,.45f)))},
        // Roll Climb
        {29,(new[]{Fx(Kind.TakeOff,.09f),Fx(Kind.Strike,.12f,Limb.RightFoot),Fx(Kind.Landing,.255f),Fx(Kind.TakeOff,.35f),Fx(Kind.Strike,.66f,Limb.Feet),Fx(Kind.GroundImpact,.755f),Fx(Kind.Landing,.81f)},Line(Limb.Feet,new Vector2(.38f,.47f),new Vector2(.66f,.76f)))},
        // Bounce Jump
        {30,(new[]{Fx(Kind.TakeOff,.125f),Fx(Kind.Strike,.24f,Limb.Feet),Fx(Kind.Strike,.58f,Limb.Feet),Fx(Kind.GroundImpact,.625f)},Line(Limb.Feet,new Vector2(.40f,.58f)))},
        // Launch Slam
        {31,(new[]{Fx(Kind.Strike,.14f,Limb.RightFoot),Fx(Kind.TakeOff,.32f),Fx(Kind.Strike,.345f,Limb.LeftHand),Fx(Kind.GroundImpact,.495f),Fx(Kind.Landing,.52f)},Line(Limb.LeftHand,new Vector2(.36f,.48f)))},
        // Slide Spin
        {32,(new[]{Fx(Kind.Strike,.185f,Limb.RightFoot),Fx(Kind.Landing,.51f),Fx(Kind.Strike,.63f,Limb.LeftFoot),Fx(Kind.GroundImpact,.82f)},Line(Limb.LeftFoot,new Vector2(.58f,.70f)))}};

    // Fills in only what is missing; anything already set on the asset or the rig stays.
    [MenuItem("Tools/Takedowns/Fill Missing Takedown Effects")]
    static void Vfx()
    {
        var asset=AssetDatabase.LoadAssetAtPath<SecondaryTakedowns>(AssetPath);if(asset==null)throw new FileNotFoundException(AssetPath);
        if(asset.vfxRig==null)asset.vfxRig=(AssetDatabase.LoadAssetAtPath<GameObject>(RigPath)??BuildRig()).GetComponent<TakedownVfxRig>();
        foreach(var move in asset.moves){
            if(!VfxPlan.TryGetValue(move.pair.animatorId,out var plan))continue;
            if(move.vfx.Length==0)move.vfx=plan.cues;if(move.trail.windows.Length==0)move.trail=plan.trail;}
        EditorUtility.SetDirty(asset);AssetDatabase.SaveAssets();
    }
    static Texture2D Drawn(string name,int width,int height,Func<float,float,float> alpha)
    {
        var path=VfxFolder+"/"+name+".png";
        if(!File.Exists(path)){
            var tex=new Texture2D(width,height,TextureFormat.RGBA32,false);for(int y=0;y<height;y++)for(int x=0;x<width;x++)tex.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(alpha((x+.5f)/width*2-1,(y+.5f)/height*2-1))));
            File.WriteAllBytes(path,tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=true;importer.maxTextureSize=128;importer.SaveAndReimport();}
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Paint(string name,Texture2D texture)
    {
        var path=VfxFolder+"/"+name+".mat";var made=AssetDatabase.LoadAssetAtPath<Material>(path);if(made!=null)return made;
        made=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        if(texture!=null){
            made.SetTexture("_BaseMap",texture);made.SetFloat("_Surface",1);made.SetFloat("_Blend",0);made.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);made.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);made.SetFloat("_SrcBlendAlpha",(float)BlendMode.One);made.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);
            made.SetFloat("_ZWrite",0);made.SetFloat("_Cull",(float)CullMode.Off);made.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");made.SetOverrideTag("RenderType","Transparent");made.renderQueue=(int)RenderQueue.Transparent;}
        AssetDatabase.CreateAsset(made,path);return made;
    }
    // A small broken stone. Its facets are shaded in the mesh, because the material is unlit.
    static Mesh Stone()
    {
        var path=VfxFolder+"/Stone chip.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh!=null)return mesh;
        var p=new[]{new Vector3(-.5f,-.2f,-.3f),new Vector3(.45f,-.3f,-.25f),new Vector3(.1f,-.25f,.5f),new Vector3(-.15f,.35f,-.1f),new Vector3(.3f,.2f,.15f)};var faces=new[]{0,1,2, 0,3,1, 1,3,4, 1,4,2, 2,4,3, 2,3,0};var tones=new[]{.45f,.7f,.85f,.6f,1f,.75f};
        mesh=new Mesh{name="Stone chip"};mesh.vertices=faces.Select(i=>p[i]).ToArray();mesh.triangles=Enumerable.Range(0,faces.Length).ToArray();mesh.colors=Enumerable.Range(0,faces.Length).Select(i=>new Color(tones[i/3],tones[i/3],tones[i/3])).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);return mesh;
    }
    static ParticleSystem Particles(Transform parent,string name,Material material,int most,float gravity)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        // Only TakedownVfx adds particles. Scaled time, so they slow down with the move.
        var main=ps.main;main.playOnAwake=true;main.loop=true;main.maxParticles=most;main.simulationSpace=ParticleSystemSimulationSpace.World;main.useUnscaledTime=false;main.gravityModifier=gravity;main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;main.startSpeed=0;main.scalingMode=ParticleSystemScalingMode.Local;
        var emission=ps.emission;emission.enabled=false;var shape=ps.shape;shape.enabled=false;
        var draw=go.GetComponent<ParticleSystemRenderer>();draw.sharedMaterial=material;draw.shadowCastingMode=ShadowCastingMode.Off;draw.receiveShadows=false;draw.lightProbeUsage=LightProbeUsage.Off;draw.reflectionProbeUsage=ReflectionProbeUsage.Off;return ps;
    }
    static GameObject BuildRig()
    {
        if(!AssetDatabase.IsValidFolder("Assets/VFX"))AssetDatabase.CreateFolder("Assets","VFX");if(!AssetDatabase.IsValidFolder(VfxFolder))AssetDatabase.CreateFolder("Assets/VFX","Takedowns");
        // Soft towards every edge, so it does not end in a hard line where it meets the floor.
        var dustTexture=Drawn("Dust puff",128,128,(x,y)=>{float r=Mathf.Sqrt(x*x+y*y);float cloud=0,weight=.5f,scale=2.2f;for(int i=0;i<4;i++){cloud+=weight*Mathf.PerlinNoise(x*scale+17.3f*i+5,y*scale+9.1f*i+5);weight*=.5f;scale*=2.1f;}float edge=Mathf.Clamp01(1-r-(cloud-.45f)*.35f*r);return Mathf.SmoothStep(0,1,edge*1.05f)*Mathf.Lerp(.35f,1,cloud);});
        var lineTexture=Drawn("Trail",8,32,(x,y)=>Mathf.SmoothStep(0,1,1-Mathf.Abs(y)));
        var dustPaint=Paint("Takedown dust",dustTexture);var linePaint=Paint("Takedown trail",lineTexture);var stonePaint=Paint("Takedown stone",null);
        var root=new GameObject("Takedown VFX");
        try{
            var rig=root.AddComponent<TakedownVfxRig>();
            rig.floorDust=Particles(root.transform,"Floor dust",dustPaint,36,0);rig.floorDust.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.HorizontalBillboard;rig.dust=Particles(root.transform,"Dust",dustPaint,12,-.01f);
            foreach(var layer in new[]{rig.floorDust,rig.dust}){
            var size=layer.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1.7f,new AnimationCurve(new Keyframe(0,.35f,0,2.2f),new Keyframe(1,1,.2f,0)));
            var fade=layer.colorOverLifetime;fade.enabled=true;var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.08f),new GradientAlphaKey(.55f,.45f),new GradientAlphaKey(0,1)});fade.color=g;
            var drag=layer.limitVelocityOverLifetime;drag.enabled=true;drag.limit=1000;drag.dampen=0;drag.drag=2.2f;drag.multiplyDragByParticleSize=false;drag.multiplyDragByParticleVelocity=false;
            var turn=layer.rotationOverLifetime;turn.enabled=true;turn.z=new ParticleSystem.MinMaxCurve(-.35f,.35f);}
            rig.chips=Particles(root.transform,"Stone chips",stonePaint,12,1.6f);var chip=rig.chips.GetComponent<ParticleSystemRenderer>();chip.renderMode=ParticleSystemRenderMode.Mesh;chip.mesh=Stone();chip.enableGPUInstancing=false;chip.alignment=ParticleSystemRenderSpace.World;
            var spin=rig.chips.rotationOverLifetime;spin.enabled=true;spin.separateAxes=true;spin.x=spin.y=spin.z=new ParticleSystem.MinMaxCurve(-9,9);
            var end=rig.chips.sizeOverLifetime;end.enabled=true;end.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,1,0,0),new Keyframe(.88f,1,0,0),new Keyframe(1,0,-8,0)));
            rig.trails=new TrailRenderer[2];
            for(int i=0;i<2;i++){var go=new GameObject("Trail "+(i+1));go.transform.SetParent(root.transform,false);var t=rig.trails[i]=go.AddComponent<TrailRenderer>();t.sharedMaterial=linePaint;t.time=.16f;t.minVertexDistance=.06f;t.widthMultiplier=CharacterVisualScale.GameplayHeight*.03f;t.widthCurve=new AnimationCurve(new Keyframe(0,1,0,-1),new Keyframe(1,0,-1,0));t.numCapVertices=0;t.numCornerVertices=2;t.alignment=LineAlignment.View;t.textureMode=LineTextureMode.Stretch;t.emitting=false;t.autodestruct=false;t.shadowCastingMode=ShadowCastingMode.Off;t.receiveShadows=false;t.lightProbeUsage=LightProbeUsage.Off;t.reflectionProbeUsage=ReflectionProbeUsage.Off;}
            var profilePath=VfxFolder+"/Slow motion look.asset";var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if(profile==null){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,profilePath);
                var vignette=profile.Add<Vignette>();vignette.intensity.Override(.35f);var grade=profile.Add<ColorAdjustments>();grade.saturation.Override(-25);var white=profile.Add<WhiteBalance>();white.temperature.Override(-10);
                foreach(var part in profile.components)AssetDatabase.AddObjectToAsset(part,profile);EditorUtility.SetDirty(profile);AssetDatabase.SaveAssets();}
            var look=new GameObject("Slow motion look");look.transform.SetParent(root.transform,false);var volume=rig.slowLook=look.AddComponent<Volume>();volume.isGlobal=true;volume.priority=50;volume.weight=0;volume.sharedProfile=profile;volume.enabled=false;
            return PrefabUtility.SaveAsPrefabAsset(root,RigPath);
        }finally{UnityEngine.Object.DestroyImmediate(root);}
    }
}
