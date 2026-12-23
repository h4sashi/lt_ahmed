using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static partial class SecondaryTakedownSetup
{
    public const string AssetPath="Assets/Resources/SecondaryTakedowns.asset";
    const string PlayerController="Assets/Animation/playerAnim.controller",EnemyController="Assets/Animation/enemyAnim.controller";
    static partial void RunMore(string command)
    {
        if(command=="build")Build();else if(command=="reference")Reference();else if(command.EndsWith("playtest"))BeginPlay(command);else throw new ArgumentException(command);
    }
    static AudioClip Sound(string folder,string start)
    {
        var root="Assets/Sound/Stab FX/"+folder;var path=Directory.GetFiles(root,"*.wav").FirstOrDefault(p=>Path.GetFileName(p).StartsWith(start));
        return path!=null?AssetDatabase.LoadAssetAtPath<AudioClip>(path.Replace('\\','/')):throw new FileNotFoundException(root+"/"+start);
    }
    static SecondaryTakedowns.SoundCue Cue(AudioClip clip,float phase,float volume=1)=>new SecondaryTakedowns.SoundCue{clip=clip,phase=phase,volume=volume};
    // First-time set-up. An existing asset keeps every value tuned in the Inspector.
    static void Build()
    {
        MakeHumanoid("AS_AB_T_DiveDrop");
        var asset=AssetDatabase.LoadAssetAtPath<SecondaryTakedowns>(AssetPath);
        if(asset==null){
            asset=ScriptableObject.CreateInstance<SecondaryTakedowns>();
            asset.failed=new PairedTakedown{displayName="Failed Takedown",animatorId=20,attackerState="Paired_H2H_Stealth_FailedAttack_Att",victimState="Paired_H2H_Stealth_FailedAttack_Vic",overrideAlignment=true,attackerOffset=new Vector3(0,0,-.7f),hitText=""};
            asset.failedSounds=new[]{Cue(Sound("Clavicle Knife /Sfx","A_forceful_body_grab"),.14f),Cue(Sound("Clavicle Knife /Sfx","Brief_physical_strug"),.32f),Cue(Sound("Reverse DDT/ReverseSFX","Quick_tactical_cloth"),.64f)};
            asset.moves=new[]{new SecondaryTakedowns.Move{
                pair=new PairedTakedown{displayName="Dive Drop",animatorId=21,attackerState="AS_AB_T_DiveDrop",victimState="AS_AB_T_DiveDrop_React",overrideAlignment=true,attackerOffset=new Vector3(0,0,2.35f),hitText="Dive Drop!"},
                sounds=new[]{Cue(Sound("Head Stomp/Sfx ","Muffled_initial_impa"),.16f),Cue(Sound("Reverse DDT/ReverseSFX","A_quick_aerial_body"),.24f),Cue(Sound("Reverse DDT/ReverseSFX","Rapid_backward_body"),.55f),Cue(Sound("Head Stomp/Sfx ","Heavy_body_falling"),.655f),Cue(Sound("Head Stomp/Sfx ","Sharp,_dry_bone-brea"),.67f,.8f)}}};
            asset.buttonPlate=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Ahmed/Radial_HUD/Skills/Leg_Sweep_Plate.png");asset.buttonRing=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Ahmed/Radial_HUD/Selection/Selected_Rim.png");asset.font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Sprites/All New/Desktop Fonts/TMP/BarlowCondensed-Medium SDF.asset");
            AssetDatabase.CreateAsset(asset,AssetPath);
        }
        Connect(asset.failed,Clip(Stealth+"Paired_H2H_Stealth_FailedAttack_Att.FBX"),Clip(Stealth+"Paired_H2H_Stealth_FailedAttack_Vic.FBX"));
        Connect(asset.moves.First(m=>m.pair.animatorId==21).pair,Clip(Pack+"AS_AB_T_DiveDrop.fbx"),Clip(Pack+"AS_AB_T_DiveDrop_React.fbx"));
        EditorUtility.SetDirty(asset);AssetDatabase.SaveAssets();
    }
    // Pacing, camera and sound taken from the reference clip flip_stomp_slowmo.
    static void Reference()
    {
        var asset=AssetDatabase.LoadAssetAtPath<SecondaryTakedowns>(AssetPath);var sound=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/diveDropsfx.wav");if(sound==null)throw new FileNotFoundException("diveDropsfx");
        var dive=asset.moves.First(m=>m.pair.animatorId==21);dive.timing=new[]{new Vector2(0,0),new Vector2(.93f,.3f),new Vector2(1.05f,.326f),new Vector2(1.2f,.342f),new Vector2(3.75f,.543f),new Vector2(3.9f,.562f),new Vector2(4.02f,.595f),new Vector2(5.28f,1)};
        dive.sideShot=true;dive.followPlayer=new Vector4(.25f,.35f,.5f,.62f);dive.sounds=new[]{Cue(sound,0)};EditorUtility.SetDirty(asset);AssetDatabase.SaveAssets();
    }
    static void Connect(PairedTakedown pair,AnimationClip attack,AnimationClip react)
    {
        foreach(var (path,name,clip,attacker) in new[]{(PlayerController,pair.attackerState,attack,true),(EnemyController,pair.victimState,react,false)}){
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);var machine=controller.layers[0].stateMachine;var state=machine.states.Select(s=>s.state).FirstOrDefault(s=>s.name==name);
            if(state==null)state=machine.AddState(name,new Vector3(attacker?900:700,60*machine.states.Length,0));
            state.motion=clip;state.writeDefaultValues=true;state.iKOnFeet=false;state.speed=1;EditorUtility.SetDirty(state);
            if(!PairedTakedownSetupEditor.AddRoute(controller,pair,attacker))throw new InvalidOperationException("No route: "+name);EditorUtility.SetDirty(machine);EditorUtility.SetDirty(controller);}
    }

    // Select one or more attacker animations of the pack in the Project window, then use this menu.
    [MenuItem("Tools/Takedowns/Add Selected Clip As Secondary Takedown",true)]
    static bool CanAdd()=>!Application.isPlaying&&SelectedNames().Any();
    static IEnumerable<string> SelectedNames()=>Selection.objects.Select(AssetDatabase.GetAssetPath).Where(p=>p.StartsWith(Pack)&&p.EndsWith(".fbx")).Select(Path.GetFileNameWithoutExtension).Select(n=>n.EndsWith("_React")?n.Substring(0,n.Length-6):n).Distinct().Where(n=>File.Exists(Pack+n+"_React.fbx"));
    [MenuItem("Tools/Takedowns/Add Selected Clip As Secondary Takedown")]
    static void AddSelected()
    {
        var asset=AssetDatabase.LoadAssetAtPath<SecondaryTakedowns>(AssetPath);if(asset==null)throw new FileNotFoundException(AssetPath);
        foreach(var name in SelectedNames().ToArray()){
            if(asset.moves.Any(m=>m.pair.attackerState==name)){Debug.Log(name+" is already a secondary takedown.",asset);continue;}
            MakeHumanoid(name);var label=ObjectNames.NicifyVariableName(name.Replace("AS_AB_T_",""));
            // Added switched off: the distance and the airborne range differ per animation and need setting first.
            var move=new SecondaryTakedowns.Move{enabled=false,pair=new PairedTakedown{displayName=label,animatorId=asset.Pairs.Max(p=>p.animatorId)+1,attackerState=name,victimState=name+"_React",overrideAlignment=true,attackerOffset=new Vector3(0,0,2.35f),hitText=label+"!"},airStart=0,airEnd=0,sounds=new SecondaryTakedowns.SoundCue[0]};
            Undo.RecordObject(asset,"Add secondary takedown");asset.moves=asset.moves.Append(move).ToArray();Connect(move.pair,Clip(Pack+name+".fbx"),Clip(Pack+name+"_React.fbx"));Debug.Log("Added "+label+". Set its distance and airborne range on the asset, then enable it.",asset);}
        EditorUtility.SetDirty(asset);AssetDatabase.SaveAssets();Selection.activeObject=asset;
    }
}
