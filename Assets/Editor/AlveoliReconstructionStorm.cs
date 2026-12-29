using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The mood of ALVEOLI ABYSS: a dark storm, warm lamps, wet ground and water that splashes where it lands.
public static partial class AlveoliReconstruction
{
    static PitStorm storm;static Light daylight;
    static Texture2D Painted(string name,int w,int h,Func<float,float,float> alpha)
    {
        string path=Folder+"/"+name+".png";var t=new Texture2D(w,h,TextureFormat.RGBA32,false);for(int y=0;y<h;y++)for(int x=0;x<w;x++)t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(alpha((x+.5f)/w,(y+.5f)/h))));t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
        var i=(TextureImporter)AssetImporter.GetAtPath(path);i.wrapMode=TextureWrapMode.Clamp;i.alphaIsTransparency=true;i.mipmapEnabled=true;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Water(string name,Texture2D picture)
    {
        string path=Folder+"/"+name+".mat";var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");Require(shader!=null,"Particle shader");var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;m.SetTexture("_BaseMap",picture);m.SetColor("_BaseColor",Color.white);m.SetFloat("_Surface",1);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_SrcBlendAlpha",1);m.SetFloat("_DstBlendAlpha",(float)BlendMode.OneMinusSrcAlpha);m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);m.SetOverrideTag("RenderType","Transparent");m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.renderQueue=(int)RenderQueue.Transparent;EditorUtility.SetDirty(m);return m;
    }
    static ParticleSystem Drops(string name,Transform root,Material m,int most,Color color,float grow)
    {
        var p=Group(name,root).gameObject.AddComponent<ParticleSystem>();p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=p.main;main.loop=true;main.startSpeed=0;main.maxParticles=most;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=color;main.playOnAwake=true;var e=p.emission;e.enabled=false;var s=p.shape;s.enabled=false;
        var size=p.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,grow),new Keyframe(.5f,.8f),new Keyframe(1,1)));var fade=p.colorOverLifetime;fade.enabled=true;var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.75f,.35f),new GradientAlphaKey(0,1)});fade.color=g;
        var r=p.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return p;
    }
    static void Storm()
    {
        // Late dusk under a storm: little light from above, and that is blue. The lamps and the doors carry the picture.
        var sun=RenderSettings.sun;daylight=sun;sun.color=new Color(.58f,.72f,.90f);sun.intensity=.62f;sun.shadowStrength=.7f;
        RenderSettings.ambientSkyColor=new Color(.265f,.33f,.395f);RenderSettings.ambientEquatorColor=new Color(.21f,.245f,.27f);RenderSettings.ambientGroundColor=new Color(.10f,.105f,.11f);
        // The fog colour is the one set for all levels. Only the distance changes, so the far side of the pit sinks into the rain.
        RenderSettings.fogStartDistance=60;RenderSettings.fogEndDistance=300;
        var sky=RenderSettings.skybox;sky.SetColor("_Zenith",new Color(.115f,.15f,.18f));sky.SetColor("_Shade",new Color(.135f,.17f,.20f));sky.SetColor("_Lit",new Color(.22f,.27f,.31f));sky.SetColor("_Glow",new Color(.20f,.245f,.28f));sky.SetFloat("_Cover",.82f);EditorUtility.SetDirty(sky);
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(Folder+"/Alveoli grade.asset");T Part<T>()where T:VolumeComponent{if(profile.TryGet<T>(out var c))return c;c=profile.Add<T>();AssetDatabase.AddObjectToAsset(c,profile);return c;}
        var tone=Part<ColorAdjustments>();tone.active=true;tone.postExposure.Override(.88f);tone.contrast.Override(16);tone.saturation.Override(-8);tone.colorFilter.Override(new Color(.93f,.98f,1));var white=Part<WhiteBalance>();white.active=true;white.temperature.Override(-9);var edge=Part<Vignette>();edge.active=true;edge.color.Override(new Color(.01f,.02f,.03f));edge.intensity.Override(.33f);edge.smoothness.Override(.55f);var bloom=Part<Bloom>();bloom.active=true;bloom.threshold.Override(1);bloom.intensity.Override(.45f);bloom.scatter.Override(.62f);foreach(var c in profile.components)EditorUtility.SetDirty(c);EditorUtility.SetDirty(profile);
        // Everything that lies open is wet; standing water shines.
        foreach(var r in world.GetComponentsInChildren<MeshRenderer>(true)){string n=r.name;bool ground=n.Contains(" top")||n.StartsWith("Patches")||n.Contains("road")||n.Contains("path")||n.Contains("ramp")||n.Contains("above the store");if(ground)foreach(var m in r.sharedMaterials)if(m!=null&&m.HasProperty("_Smoothness")&&AssetDatabase.GetAssetPath(m).StartsWith(Folder)){m.SetFloat("_Smoothness",m.name=="Puddle"?.94f:.44f);EditorUtility.SetDirty(m);}}
        var puddle=Material("Puddle",new Color(.17f,.235f,.285f));puddle.SetFloat("_Smoothness",.94f);var pool=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Light pool.mat");var warm=pool.GetColor("_BaseColor");warm.a=.56f;pool.SetColor("_BaseColor",warm);EditorUtility.SetDirty(pool);

        // Water: long thin streaks, a ring where a drop lands and a small crown above it.
        var root=Group("Storm",world);if(rain!=null)rain.gameObject.SetActive(false);
        float Soft(float v)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(v));
        var streak=Water("Rain streak",Painted("Rain streak",16,64,(x,y)=>Soft(1-Mathf.Abs(x-.5f)*2.3f)*Soft(y*3)*Soft((1-y)*1.6f)));
        var ring=Water("Rain ring",Painted("Rain ring",96,96,(x,y)=>{float d=new Vector2(x-.5f,y-.5f).magnitude*2;return Soft(1-Mathf.Abs(d-.84f)/.13f)+.45f*Soft(1-Mathf.Abs(d-.5f)/.1f);}));
        var crown=Water("Rain crown",Painted("Rain crown",64,64,(x,y)=>{float a=0;foreach(var (tx,ty,w) in new[]{(.12f,.62f,.05f),(.34f,.86f,.05f),(.5f,.70f,.045f),(.67f,.90f,.05f),(.90f,.58f,.05f)}){float k=Mathf.Clamp01(y/ty);float cx=Mathf.Lerp(.5f+(tx-.5f)*.35f,tx,k);if(y<ty)a=Mathf.Max(a,Soft(1-Mathf.Abs(x-cx)/(w*(1.25f-.6f*k)))*.8f);a=Mathf.Max(a,Soft(1.4f-new Vector2(x-tx,y-ty).magnitude/w));}return a;}));
        var fall=Drops("Rain",root,streak,1100,new Color(.74f,.84f,.92f,.42f),1);var main=fall.main;main.startSize=new ParticleSystem.MinMaxCurve(.035f,.06f);main.startLifetime=.62f;var emit=fall.emission;emit.enabled=true;emit.rateOverTime=1700;var box=fall.shape;box.enabled=true;box.shapeType=ParticleSystemShapeType.Box;box.scale=new Vector3(42,5,34);var move=fall.velocityOverLifetime;move.enabled=true;move.space=ParticleSystemSimulationSpace.World;move.x=3.2f;move.y=-26;move.z=-1;var grow=fall.sizeOverLifetime;grow.enabled=false;var fade=fall.colorOverLifetime;fade.enabled=false;
        var look=fall.GetComponent<ParticleSystemRenderer>();look.renderMode=ParticleSystemRenderMode.Stretch;look.velocityScale=.055f;look.lengthScale=1;
        var rings=Drops("Rings on the ground",root,ring,520,new Color(.80f,.90f,.96f,.62f),.18f);rings.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.HorizontalBillboard;
        var crowns=Drops("Splashes",root,crown,260,new Color(.88f,.95f,1,.8f),.45f);crowns.GetComponent<ParticleSystemRenderer>().pivot=new Vector3(0,.45f,0);
        rain=fall.transform;var lamp=Group("The lamp nearest the player",root).gameObject.AddComponent<Light>();lamp.type=LightType.Point;lamp.color=new Color(1,.74f,.42f);lamp.range=13;lamp.intensity=0;lamp.shadows=LightShadows.None;
        storm=root.gameObject.AddComponent<PitStorm>();storm.rings=rings;storm.crowns=crowns;storm.sky=sun;storm.lamp=lamp;storm.lamps=Posts1.Select(p=>new Vector3(p.x,H(p.x,p.z)+5.6f,p.z-.4f)).Concat(DoorX.Select(x=>new Vector3(x,FloorY+4.6f,66.8f))).Concat(new[]{new Vector3(23,LedgeY+4.2f,75.4f),new Vector3(139.8f,LedgeY+4.2f,41.4f),new Vector3(135,LedgeY+4.2f,79.8f)}).ToArray();storm.puddles=Puddles.Select(p=>new Vector4(p.x,p.z,p.a,p.b)).ToArray();
        storm.shelters=new[]{new Bounds(new Vector3(88,0,75.6f),new Vector3(11,60,11))}.Concat(new[]{new Bounds(new Vector3(24,0,76.5f),new Vector3(10.4f,60,8)),new Bounds(new Vector3(139.8f,0,42.6f),new Vector3(7.8f,60,7.4f)),new Bounds(new Vector3(134.7f,0,80.8f),new Vector3(8.6f,60,7.2f))}).ToArray();
    }
}
