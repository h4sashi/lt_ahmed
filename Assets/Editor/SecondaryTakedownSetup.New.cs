using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The takedowns added on 31 December 2026: Bounce Jump, Launch Slam and Slide Spin.
public static partial class SecondaryTakedownSetup
{
    static readonly string[] NewNames={"BounceJump","LaunchSlam","SlideSpin"};
    static void MeasureNew()
    {
        var log=new StringBuilder();foreach(var n in NewNames){
            string name="AS_AB_T_"+n;MakeHumanoid(name);var scene=EditorSceneManager.NewPreviewScene();
            try{
                var a=Player(scene);var v=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"),scene);v.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);a.transform.SetPositionAndRotation(new Vector3(0,0,2.45f),Quaternion.Euler(0,180,0));foreach(var c in v.GetComponentsInChildren<Canvas>(true))c.gameObject.SetActive(false);
                using(var pa=new Puppet(a,Clip(Pack+name+".fbx")))using(var pv=new Puppet(v,Clip(Pack+name+"_React.fbx"))){
                    log.AppendLine("== "+n+" "+pa.clip.length+" / "+pv.clip.length+" | phase | low foot | my hips | his hips, his head y | LFoot RFoot LKnee RKnee LHand RHand to him");
                    var limbs=new[]{HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftHand,HumanBodyBones.RightHand};var body=new[]{HumanBodyBones.Head,HumanBodyBones.Chest,HumanBodyBones.Hips};
                    for(int i=0;i<=50;i++){float t=i/50f;pa.At(t);pv.At(t);log.AppendLine(t.ToString("F2")+" | "+Mathf.Min(pa.Bone(limbs[0]).y,pa.Bone(limbs[1]).y).ToString("F1")+" | "+pa.Bone(HumanBodyBones.Hips).ToString("F1")+" | "+pv.Bone(HumanBodyBones.Hips).ToString("F1")+" "+pv.Bone(HumanBodyBones.Head).y.ToString("F1")+" | "+string.Join(" ",limbs.Select(b=>body.Min(q=>Vector3.Distance(pa.Bone(b),pv.Bone(q))).ToString("F1")))+(pa.Bone(HumanBodyBones.Head).y>4.4f?" top "+pa.Bone(HumanBodyBones.Head).y.ToString("F1"):""));}
                    for(int i=0;i<16;i++){float t=i/15f;pa.At(t);pv.At(t);Picture(scene,"new-"+n+"-"+i.ToString("00"),(pa.Bone(HumanBodyBones.Hips)+pv.Bone(HumanBodyBones.Hips))/2);}
                }
            }finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        File.WriteAllText(Evidence+"/new-measure.txt",log.ToString());
    }
    static SecondaryTakedowns.SoundCue S(string folder,string name,float phase,float volume=1)=>Cue(Sound(folder,name),phase,volume);
    const string Stomp="Head Stomp/Sfx ",Ddt="Reverse DDT/ReverseSFX",Knife="Clavicle Knife /Sfx",Neck="Neck Break/Sfx";
    static SecondaryTakedowns.Move Fresh(int id,string label,string clip)=>new SecondaryTakedowns.Move{pair=new PairedTakedown{displayName=label,animatorId=id,attackerState="AS_AB_T_"+clip,victimState="AS_AB_T_"+clip+"_React",overrideAlignment=true,attackerOffset=new Vector3(0,0,2.45f),hitText=label+"!"},airStart=0,airEnd=0,sideShot=true,framesBodies=true,followPlayer=Vector4.zero};
    // The player leaps onto the guard's shoulders, springs off them and drops both feet onto them from high above.
    static SecondaryTakedowns.Move BounceJump()
    {
        var m=Fresh(30,"Bounce Jump","BounceJump");m.timing=new[]{new Vector2(0,0),new Vector2(1.254f,.38f),new Vector2(1.36f,.40f),new Vector2(3.26f,.545f),new Vector2(3.38f,.565f),new Vector2(4.8155f,1)};m.headroom=8;m.clearBeyond=5.2f;m.clearFloor=new[]{new Vector2(0,3.2f)};
        m.sounds=new[]{S(Stomp,"Tactical_clothing",0,.6f),S(Ddt,"A_quick_aerial_body",.115f),S(Stomp,"Muffled_initial_impa",.215f),S(Knife,"A_suppressed_male_gr",.25f,.8f),S(Ddt,"A_quick_aerial_body",.385f),S(Ddt,"Quick_tactical_cloth",.47f),S(Stomp,"Sharp,_dry_bone-brea",.558f,.7f),S(Ddt,"A_powerful_double-bo",.565f),S(Stomp,"Heavy_body_falling",.605f),S(Neck,"A_limp_human_body_co",.625f,.5f),S(Stomp,"Tactical_clothing",.86f,.4f)};return m;
    }
    // A kick doubles the guard over; the player sprints after them, takes them by the neck in the air and slams them down.
    static SecondaryTakedowns.Move LaunchSlam()
    {
        var m=Fresh(31,"Launch Slam","LaunchSlam");m.timing=new[]{new Vector2(0,0),new Vector2(1.4583f,.35f),new Vector2(1.57f,.37f),new Vector2(3.30f,.465f),new Vector2(3.40f,.485f),new Vector2(3.6875f,.554f),new Vector2(4.50f,.82f),new Vector2(5.25f,1)};m.headroom=4.8f;m.clearBeyond=8.4f;m.clearFloor=new[]{new Vector2(0,3.4f),new Vector2(1,2.8f)};
        m.sounds=new[]{S(Stomp,"Tactical_clothing",0,.6f),S(Ddt,"A_quick_aerial_body",.11f),S(Stomp,"Muffled_initial_impa",.125f),S(Knife,"A_suppressed_male_gr",.15f,.8f),S(Ddt,"A_quick_aerial_body",.30f),S(Knife,"A_forceful_body_grab",.335f),S(Ddt,"Quick_tactical_cloth",.42f),S(Ddt,"A_powerful_double-bo",.478f),S(Stomp,"Heavy_body_falling",.485f),S(Stomp,"Sharp,_dry_bone-brea",.492f,.7f),S(Stomp,"Tactical_clothing",.83f,.4f)};return m;
    }
    // A spinning kick throws the guard aside; the player slides in and kicks them off the floor, high and far.
    // It needs more clear floor than any other move, to the guard's left.
    static SecondaryTakedowns.Move SlideSpin()
    {
        var m=Fresh(32,"Slide Spin","SlideSpin");m.timing=new[]{new Vector2(0,0),new Vector2(1.96f,.56f),new Vector2(2.07f,.58f),new Vector2(3.86f,.70f),new Vector2(3.98f,.72f),new Vector2(4.96f,1)};m.headroom=5.2f;m.clearBeyond=1;m.clearFloor=new[]{new Vector2(1.9f,.2f),new Vector2(-4.7f,5.6f),new Vector2(-6.2f,7.4f),new Vector2(-8.4f,12.5f),new Vector2(-1.7f,6.6f)};
        m.sounds=new[]{S(Stomp,"Tactical_clothing",0,.6f),S(Ddt,"A_quick_aerial_body",.15f),S(Stomp,"Muffled_initial_impa",.17f),S(Knife,"A_suppressed_male_gr",.19f,.8f),S(Stomp,"Heavy_body_falling",.36f,.7f),S(Ddt,"Quick_tactical_cloth",.48f),S(Ddt,"A_quick_aerial_body",.605f),S(Ddt,"A_powerful_double-bo",.622f),S(Stomp,"Sharp,_dry_bone-brea",.627f,.7f),S(Stomp,"Heavy_body_falling",.80f),S(Neck,"A_limp_human_body_co",.82f,.5f)};return m;
    }
    // Adds the three and leaves every other takedown, and any value already tuned on these, as it is.
    static void BuildNew()
    {
        var asset=AssetDatabase.LoadAssetAtPath<SecondaryTakedowns>(AssetPath);
        foreach(var (made,phase,way) in new[]{(BounceJump(),.48f,Vector2.up),(LaunchSlam(),.42f,Vector2.left),(SlideSpin(),.65f,Vector2.right)}){
            MakeHumanoid(made.pair.attackerState);if(asset.moves.All(m=>m.pair.animatorId!=made.pair.animatorId))asset.moves=asset.moves.Append(made).ToArray();
            var move=asset.moves.First(m=>m.pair.animatorId==made.pair.animatorId);Connect(move.pair,Clip(Pack+made.pair.attackerState+".fbx"),Clip(Pack+made.pair.victimState+".fbx"));move.path=Path12(move);move.choose=way;
            var path="Assets/Sprites/Takedowns/"+move.pair.displayName+".png";Silhouette(move,phase,path);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=true;importer.maxTextureSize=256;importer.SaveAndReimport();move.icon=AssetDatabase.LoadAssetAtPath<Sprite>(path);}
        EditorUtility.SetDirty(asset);AssetDatabase.SaveAssets();Vfx();
    }
}
