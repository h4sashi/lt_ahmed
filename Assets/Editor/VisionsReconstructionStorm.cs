using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The mood of VISIONS & VAPOUR: steady rain that lands on wet concrete.
public static partial class VisionsReconstruction
{
    static PitStorm storm;
    static Texture2D Painted(string name,int w,int h,Func<float,float,float> alpha)
    {
        string path=Folder+"/"+Safe(name)+".png";var t=new Texture2D(w,h,TextureFormat.RGBA32,false);for(int y=0;y<h;y++)for(int x=0;x<w;x++)t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(alpha((x+.5f)/w,(y+.5f)/h))));t.Apply();File.WriteAllBytes(path,t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path);
        var i=(TextureImporter)AssetImporter.GetAtPath(path);i.wrapMode=TextureWrapMode.Clamp;i.alphaIsTransparency=true;i.mipmapEnabled=true;i.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material Water(string name,Texture2D picture)
    {
        string path=Folder+"/"+Safe(name)+".mat";var shader=Shader.Find("Universal Render Pipeline/Particles/Unlit");Require(shader!=null,"Particle shader");var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}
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
        // Water: long thin streaks, a ring where a drop lands and a small crown above it.
        var root=Group("Rain",world);
        float Soft(float v)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(v));
        var streak=Water("Rain streak",Painted("Rain streak",16,64,(x,y)=>Soft(1-Mathf.Abs(x-.5f)*2.3f)*Soft(y*3)*Soft((1-y)*1.6f)));
        var ring=Water("Rain ring",Painted("Rain ring",96,96,(x,y)=>{float d=new Vector2(x-.5f,y-.5f).magnitude*2;return Soft(1-Mathf.Abs(d-.84f)/.13f)+.45f*Soft(1-Mathf.Abs(d-.5f)/.1f);}));
        var crown=Water("Rain crown",Painted("Rain crown",64,64,(x,y)=>{float a=0;foreach(var (tx,ty,w) in new[]{(.12f,.62f,.05f),(.34f,.86f,.05f),(.5f,.70f,.045f),(.67f,.90f,.05f),(.90f,.58f,.05f)}){float k=Mathf.Clamp01(y/ty);float cx=Mathf.Lerp(.5f+(tx-.5f)*.35f,tx,k);if(y<ty)a=Mathf.Max(a,Soft(1-Mathf.Abs(x-cx)/(w*(1.25f-.6f*k)))*.8f);a=Mathf.Max(a,Soft(1.4f-new Vector2(x-tx,y-ty).magnitude/w));}return a;}));
        var fall=Drops("Rain",root,streak,900,new Color(.72f,.82f,.92f,.36f),1);var main=fall.main;main.startSize=new ParticleSystem.MinMaxCurve(.035f,.06f);main.startLifetime=.62f;var emit=fall.emission;emit.enabled=true;emit.rateOverTime=1350;var box=fall.shape;box.enabled=true;box.shapeType=ParticleSystemShapeType.Box;box.scale=new Vector3(42,5,34);var move=fall.velocityOverLifetime;move.enabled=true;move.space=ParticleSystemSimulationSpace.World;move.x=1.2f;move.y=-26;move.z=-.4f;var grow=fall.sizeOverLifetime;grow.enabled=false;var fade=fall.colorOverLifetime;fade.enabled=false;
        var look=fall.GetComponent<ParticleSystemRenderer>();look.renderMode=ParticleSystemRenderMode.Stretch;look.velocityScale=.055f;look.lengthScale=1;
        var rings=Drops("Rings on the ground",root,ring,520,new Color(.80f,.90f,.96f,.62f),.18f);rings.GetComponent<ParticleSystemRenderer>().renderMode=ParticleSystemRenderMode.HorizontalBillboard;
        var crowns=Drops("Splashes",root,crown,260,new Color(.88f,.95f,1,.8f),.45f);crowns.GetComponent<ParticleSystemRenderer>().pivot=new Vector3(0,.45f,0);
        rain=fall.transform;storm=root.gameObject.AddComponent<PitStorm>();storm.rings=rings;storm.crowns=crowns;storm.drops=300;storm.puddleRings=24;storm.puddles=Puddles.Select(p=>new Vector4(p.x,p.z,p.a,p.b)).ToArray();storm.shelters=Roofs;
    }
    static Bounds[] Roofs=>new[]{new Bounds(new Vector3((X0+X1)/2,0,(Z0+Z1)/2),new Vector3(X1-X0,60,Z1-Z0)),new Bounds(new Vector3(158,0,88),new Vector3(28,60,35))};
}
