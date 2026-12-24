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
        if(command=="build")Build();else if(command=="icons")Icons();else if(command=="reference")Reference();else if(command.EndsWith("playtest"))BeginPlay(command);else throw new ArgumentException(command);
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
        MakeHumanoid("AS_AB_T_DiveDrop");MakeHumanoid("AS_AB_T_BodyColide");MakeHumanoid("AS_AB_T_HorizontalToss");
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
        if(asset.moves.All(m=>m.pair.animatorId!=22))asset.moves=asset.moves.Append(BodyCollide()).ToArray();
        if(asset.moves.All(m=>m.pair.animatorId!=23))asset.moves=asset.moves.Append(HorizontalToss()).ToArray();
        Connect(asset.failed,Clip(Stealth+"Paired_H2H_Stealth_FailedAttack_Att.FBX"),Clip(Stealth+"Paired_H2H_Stealth_FailedAttack_Vic.FBX"));
        Connect(asset.moves.First(m=>m.pair.animatorId==21).pair,Clip(Pack+"AS_AB_T_DiveDrop.fbx"),Clip(Pack+"AS_AB_T_DiveDrop_React.fbx"));
        Connect(asset.moves.First(m=>m.pair.animatorId==22).pair,Clip(Pack+"AS_AB_T_BodyColide.fbx"),Clip(Pack+"AS_AB_T_BodyColide_React.fbx"));
        Connect(asset.moves.First(m=>m.pair.animatorId==23).pair,Clip(Pack+"AS_AB_T_HorizontalToss.fbx"),Clip(Pack+"AS_AB_T_HorizontalToss_React.fbx"));
        EditorUtility.SetDirty(asset);AssetDatabase.SaveAssets();
    }
    // Silhouettes for the hold button, taken from the moves themselves: the player solid, the guard faint.
    static void Icons()
    {
        const string folder="Assets/Sprites/Takedowns";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Sprites","Takedowns");var asset=AssetDatabase.LoadAssetAtPath<SecondaryTakedowns>(AssetPath);
        foreach(var (id,phase,way) in new[]{(21,.2f,Vector2.up),(22,.42f,Vector2.left),(23,.36f,Vector2.right)}){
            var move=asset.moves.First(m=>m.pair.animatorId==id);var path=folder+"/"+move.pair.displayName+".png";Silhouette(move,phase,path);AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=true;importer.maxTextureSize=256;importer.SaveAndReimport();
            move.icon=AssetDatabase.LoadAssetAtPath<Sprite>(path);move.choose=way;}
        EditorUtility.SetDirty(asset);AssetDatabase.SaveAssets();
    }
    static void Silhouette(SecondaryTakedowns.Move move,float phase,string path)
    {
        const int size=256;var scene=UnityEditor.SceneManagement.EditorSceneManager.NewPreviewScene();var made=new List<UnityEngine.Object>();
        try{
            var a=Player(scene);var v=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"),scene);v.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);a.transform.SetPositionAndRotation(move.pair.attackerOffset,Quaternion.Euler(0,move.attackerYaw,0));
            using(var pa=new Puppet(a,Clip(Pack+move.pair.attackerState+".fbx")))using(var pv=new Puppet(v,Clip(Pack+move.pair.victimState+".fbx"))){
                pa.At(phase);pv.At(phase);var box=new Bounds(pa.Bone(HumanBodyBones.Hips),Vector3.zero);
                foreach(var (body,puppet,tone) in new[]{(a,pa,1f),(v,pv,.42f)}){var paint=new Material(Shader.Find("Universal Render Pipeline/Unlit"));made.Add(paint);paint.SetColor("_BaseColor",new Color(tone,tone,tone));foreach(var r in body.GetComponentsInChildren<Renderer>()){r.enabled=r is SkinnedMeshRenderer;r.sharedMaterials=r.sharedMaterials.Select(_=>paint).ToArray();if(r is SkinnedMeshRenderer s)s.forceMatrixRecalculationPerRender=true;}foreach(HumanBodyBones b in new[]{HumanBodyBones.Head,HumanBodyBones.LeftHand,HumanBodyBones.RightHand,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot,HumanBodyBones.Hips})box.Encapsulate(puppet.Bone(b));}
                var go=new GameObject("cam");UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,scene);var cam=go.AddComponent<Camera>();cam.scene=scene;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;cam.orthographic=true;cam.orthographicSize=Mathf.Max(box.extents.y,box.extents.z)+.35f;go.transform.position=box.center+Vector3.right*20;go.transform.LookAt(box.center);
                var rt=new RenderTexture(size,size,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){antiAliasing=8};made.Add(rt);cam.targetTexture=rt;UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,new UnityEngine.Rendering.RenderPipeline.StandardRequest{destination=rt});
                var old=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);made.Add(tex);tex.ReadPixels(new Rect(0,0,size,size),0,0);RenderTexture.active=old;cam.targetTexture=null;tex.SetPixels(tex.GetPixels().Select(c=>new Color(1,1,1,c.r)).ToArray());tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());}
        }finally{foreach(var o in made)UnityEngine.Object.DestroyImmediate(o);UnityEditor.SceneManagement.EditorSceneManager.ClosePreviewScene(scene);}
    }
    // The player leaps, swings round the guard's neck and slams them face first. Never higher than the
    // guard's reach, so it also fits under a roof where the Dive Drop does not.
    static SecondaryTakedowns.Move BodyCollide()=>new SecondaryTakedowns.Move{
        // The pack stands every pair 1.484 m apart; this is that distance at gameplay size.
        pair=new PairedTakedown{displayName="Body Collide",animatorId=22,attackerState="AS_AB_T_BodyColide",victimState="AS_AB_T_BodyColide_React",overrideAlignment=true,attackerOffset=new Vector3(0,0,2.45f),hitText="Body Collide!"},
        airStart=0,airEnd=0,sideShot=true,followPlayer=Vector4.zero,
        // Normal speed into the grab, about a fifth of it round the neck, normal again before the slam.
        timing=new[]{new Vector2(0,0),new Vector2(.5f,.19f),new Vector2(.62f,.225f),new Vector2(.78f,.245f),new Vector2(3.1f,.44f),new Vector2(3.25f,.465f),new Vector2(3.4f,.51f),new Vector2(3.65f,.605f),new Vector2(4.675f,1)},
        headroom=4.2f,clearBeyond=1.8f,clearFloor=new[]{new Vector2(-1.3f,0),new Vector2(1.6f,.3f),new Vector2(2.2f,3.1f),new Vector2(.9f,3.2f)},
        // Placed so each sound's own peak falls on its frame.
        sounds=new[]{Cue(Sound("Head Stomp/Sfx ","Tactical_clothing"),0,.6f),Cue(Sound("Reverse DDT/ReverseSFX","A_quick_aerial_body"),.16f),Cue(Sound("Clavicle Knife /Sfx","A_forceful_body_grab"),.19f),Cue(Sound("Clavicle Knife /Sfx","A_suppressed_male_gr"),.3f,.8f),Cue(Sound("Reverse DDT/ReverseSFX","Quick_tactical_cloth"),.449f),Cue(Sound("Head Stomp/Sfx ","Sharp,_dry_bone-brea"),.495f,.7f),Cue(Sound("Reverse DDT/ReverseSFX","A_powerful_double-bo"),.58f),Cue(Sound("Head Stomp/Sfx ","Heavy_body_falling"),.615f),Cue(Sound("Neck Break/Sfx","A_limp_human_body_co"),.757f,.5f)}};
    // The player leaps flat, locks their legs round the guard's neck and spins, hurling the guard almost
    // nine metres to the guard's right. It needs a long clear strip of floor on that side.
    static SecondaryTakedowns.Move HorizontalToss()=>new SecondaryTakedowns.Move{
        pair=new PairedTakedown{displayName="Horizontal Toss",animatorId=23,attackerState="AS_AB_T_HorizontalToss",victimState="AS_AB_T_HorizontalToss_React",overrideAlignment=true,attackerOffset=new Vector3(0,0,2.45f),hitText="Horizontal Toss!"},
        airStart=0,airEnd=0,sideShot=true,followPlayer=Vector4.zero,swing=new Vector3(.24f,.48f,70),
        // Normal speed into the leap, about a quarter of it for the leg lock and spin, normal again from the release.
        timing=new[]{new Vector2(0,0),new Vector2(.5f,.19f),new Vector2(.62f,.23f),new Vector2(.78f,.25f),new Vector2(3.3f,.47f),new Vector2(3.5f,.5f),new Vector2(3.65f,.54f),new Vector2(3.835f,.61f),new Vector2(4.862f,1)},
        headroom=5.8f,clearBeyond=.8f,clearFloor=new[]{new Vector2(4.6f,1.8f),new Vector2(10f,.9f)},
        // Placed so each sound's own peak falls on its frame.
        sounds=new[]{Cue(Sound("Head Stomp/Sfx ","Tactical_clothing"),0,.6f),Cue(Sound("Reverse DDT/ReverseSFX","A_quick_aerial_body"),.182f),Cue(Sound("Clavicle Knife /Sfx","A_forceful_body_grab"),.312f),Cue(Sound("Clavicle Knife /Sfx","A_suppressed_male_gr"),.338f,.8f),Cue(Sound("Reverse DDT/ReverseSFX","Quick_tactical_cloth"),.421f),Cue(Sound("Reverse DDT/ReverseSFX","A_quick_aerial_body"),.497f),Cue(Sound("Reverse DDT/ReverseSFX","A_powerful_double-bo"),.547f),Cue(Sound("Head Stomp/Sfx ","Heavy_body_falling"),.615f),Cue(Sound("Neck Break/Sfx","A_limp_human_body_co"),.678f,.5f)}};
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
