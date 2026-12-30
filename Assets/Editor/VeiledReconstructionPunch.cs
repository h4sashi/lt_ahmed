using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Looks at a pair of moves on the real bodies of the fight, without playing: a strip of pictures and how far each fist is from the head.
public static partial class VeiledReconstruction
{
    static void PunchProbe()
    {
        Open();var cine=All<MissionCinematicController>().Single();var fight=cine.fight;var log=new System.Text.StringBuilder();
        foreach(var (name,far) in new[]{("TriplePunch",2.15f),("TripleSlap",2.15f)})
        {
            string Find(string n)=>AssetDatabase.FindAssets(n+" t:Model").Select(AssetDatabase.GUIDToAssetPath).First(p=>System.IO.Path.GetFileNameWithoutExtension(p)==n);
            AnimationClip Clip(string n)=>AssetDatabase.LoadAllAssetsAtPath(Find(n)).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
            var hit=Clip("AS_AB_T_"+name);var hurt=Clip("AS_AB_T_"+name+"_React");log.AppendLine(name+": "+hit.length.ToString("F2")+" / "+hurt.length.ToString("F2")+" s, human "+hit.isHumanMotion+" "+hurt.isHumanMotion);
            var root=new GameObject("Probe");root.transform.position=new Vector3(0,300,0);var model=cine.player.GetComponentsInChildren<Animator>(true).First(a=>a.isHuman).gameObject;
            Animator Body(GameObject from){var g=Object.Instantiate(from,root.transform);g.SetActive(true);var a=g.GetComponentInChildren<Animator>(true);a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;CharacterVisualScale.FitStanding(g.transform,a,g.GetComponentsInChildren<Renderer>(),CharacterVisualScale.GameplayHeight,300);foreach(var s in g.GetComponentsInChildren<SkinnedMeshRenderer>())s.updateWhenOffscreen=true;return a;}
            var guard=Body(fight.guards[0].animator.gameObject);var man=Body(model);
            var graph=PlayableGraph.Create("Probe");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);AnimationClipPlayable On(Animator a,AnimationClip c){var p=AnimationClipPlayable.Create(graph,c);p.SetApplyFootIK(false);p.SetApplyPlayableIK(false);AnimationPlayableOutput.Create(graph,a.name,a).SetSourcePlayable(p);return p;}
            var one=On(guard,hit);var two=On(man,hurt);var eye=new GameObject("Eye").AddComponent<Camera>();eye.transform.SetParent(root.transform);eye.clearFlags=CameraClearFlags.SolidColor;eye.backgroundColor=new Color(.55f,.58f,.62f);eye.fieldOfView=34;var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1;sun.transform.SetParent(root.transform);sun.transform.rotation=Quaternion.Euler(40,30,0);
            const int across=8,down=6,w=240,h=240;var sheet=new Texture2D(across*w,down*h,TextureFormat.RGB24,false);var rt=new RenderTexture(w,h,24);eye.targetTexture=rt;
            for(int i=0;i<across*down;i++)
            {
                float at=i/(float)(across*down-1)*.98f;one.SetTime(at*hit.length);two.SetTime(at*hurt.length);man.transform.SetPositionAndRotation(new Vector3(0,300,0),Quaternion.identity);guard.transform.SetPositionAndRotation(new Vector3(0,300,far),Quaternion.Euler(0,180,0));graph.Evaluate();
                Vector3 B(Animator a,HumanBodyBones b)=>a.GetBoneTransform(b).position;Vector3 head=B(man,HumanBodyBones.Head),l=B(guard,HumanBodyBones.LeftHand),r=B(guard,HumanBodyBones.RightHand),a0=B(man,HumanBodyBones.Hips),a1=B(guard,HumanBodyBones.Hips);var mid=(a0+a1)*.5f;mid.y=301.1f;
                log.AppendLine(i.ToString("00")+" at "+at.ToString("F3")+": left fist "+(l-head).ToString("F2")+" "+(l-head).magnitude.ToString("F2")+", right fist "+(r-head).ToString("F2")+" "+(r-head).magnitude.ToString("F2")+", hips apart "+Vector3.Distance(a0,a1).ToString("F2")+", head "+(head-new Vector3(0,300,0)).ToString("F2"));
                eye.transform.SetPositionAndRotation(mid+new Vector3(5.6f,.35f,0),Quaternion.LookRotation(new Vector3(-5.6f,-.25f,0)));RenderPipeline.SubmitRenderRequest(eye,new RenderPipeline.StandardRequest{destination=rt});var old=RenderTexture.active;RenderTexture.active=rt;sheet.ReadPixels(new Rect(0,0,w,h),i%across*w,(down-1-i/across)*h);RenderTexture.active=old;
            }
            sheet.Apply();System.IO.File.WriteAllBytes(Evidence+"/punch-probe-"+name+".png",sheet.EncodeToPNG());graph.Destroy();eye.targetTexture=null;Object.DestroyImmediate(root);Object.DestroyImmediate(rt);
        }
        System.IO.File.WriteAllText(Evidence+"/punch-probe.txt",log.ToString());
    }
}
