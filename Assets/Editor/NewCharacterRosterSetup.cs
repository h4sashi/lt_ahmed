using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class NewCharacterRosterSetup
{
    const string Source = "Assets/Model/Ahmed New Models";
    const string Generated = "Assets/Prefabs/PlayableCharacters";
    const string Request = "Library/NewCharacterRoster.request";
    const string Report = "Library/NewCharacterRoster.txt";
    const string CatalogPath = "Assets/Resources/PlayableCharacters.asset";
    static readonly string[] Names = { "Ahmed", "Dial", "Lowtide" };
    [InitializeOnLoadMethod] static void Schedule() { if(File.Exists(Request)) EditorApplication.update += Ready; }
    static void Ready()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)return;
        EditorApplication.update-=Ready;
        try { Setup(); File.Delete(Request); }
        catch(Exception e){File.WriteAllText(Report,"FAIL: "+e);Debug.LogException(e);}
    }
    [MenuItem("Tools/Lt Ahmed/Use Ahmed New Models Roster")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Set up the roster outside Play mode.");
        Directory.CreateDirectory(Generated);Directory.CreateDirectory("Assets/Materials/PlayableCharacters");
        Directory.CreateDirectory("Assets/Sprites/PlayableCharacters");Directory.CreateDirectory("Assets/Resources");AssetDatabase.Refresh();
        var catalog=AssetDatabase.LoadAssetAtPath<PlayableCharacterCatalog>(CatalogPath);
        if(catalog==null){catalog=ScriptableObject.CreateInstance<PlayableCharacterCatalog>();AssetDatabase.CreateAsset(catalog,CatalogPath);}
        var entries=new PlayableCharacterCatalog.Entry[3];
        for(int i=0;i<Names.Length;i++)entries[i]=BuildModel(Names[i],i);
        catalog.characters=entries;EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
        Scene original=SceneManager.GetActiveScene();
        Scene menu=SceneManager.GetSceneByPath("Assets/Scenes/Game_Menu.unity");bool opened=!menu.isLoaded;
        if(opened)menu=EditorSceneManager.OpenScene("Assets/Scenes/Game_Menu.unity",OpenSceneMode.Additive);
        try { ConfigureMenu(menu,catalog);EditorSceneManager.MarkSceneDirty(menu);EditorSceneManager.SaveScene(menu); }
        finally { if(original.isLoaded)SceneManager.SetActiveScene(original);if(opened)EditorSceneManager.CloseScene(menu,true); }
        // The current standalone Ahmed player no longer has the legacy activator.
        foreach(PlayerScript player in Object.FindObjectsByType<PlayerScript>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(!player.gameObject.scene.IsValid()||!player.CompareTag("Player"))continue;
            var activator=player.GetComponent<CharacterActivator>();
            if(activator==null)activator=Undo.AddComponent<CharacterActivator>(player.gameObject);
            Undo.RecordObject(activator,"Connect new playable character roster");activator.catalog=catalog;
            EditorUtility.SetDirty(activator);EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            EditorSceneManager.SaveScene(player.gameObject.scene);
        }
        AssetDatabase.SaveAssets();
        File.WriteAllText(Report,"PASS: CharacterSelect and Character Selection now use Ahmed, Dial, and Lowtide. Generated humanoid prefabs, textured materials, real model portraits, shared gameplay catalog, and three-entry menu roster.\n");
        Debug.Log(File.ReadAllText(Report));
    }
    static PlayableCharacterCatalog.Entry BuildModel(string name,int index)
    {
        string path=Source+"/"+name+"/"+name+".fbx";
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(source==null)throw new InvalidOperationException("Missing character: "+path);
        var animator=source.GetComponentInChildren<Animator>();
        if(animator==null||animator.avatar==null||!animator.avatar.isValid||!animator.avatar.isHuman)
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);
            var names=new HashSet<string>(source.GetComponentsInChildren<Transform>(true).Select(t=>t.name));
            var human=new List<HumanBone>();
            foreach(HumanBodyBones bone in Enum.GetValues(typeof(HumanBodyBones)))
            {
                if(bone==HumanBodyBones.LastBone)continue;
                string candidate=BoneName(bone,names);
                if(candidate!=null)human.Add(new HumanBone{boneName=candidate,humanName=HumanTrait.BoneName[(int)bone],limit=new HumanLimit{useDefaultValues=true}});
            }
            var description=importer.humanDescription;description.human=human.ToArray();
            importer.animationType=ModelImporterAnimationType.Human;importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription=description;importer.SaveAndReimport();
            source=AssetDatabase.LoadAssetAtPath<GameObject>(path);animator=source.GetComponentInChildren<Animator>();
        }
        if(animator==null||animator.avatar==null||!animator.avatar.isValid||!animator.avatar.isHuman)
            throw new InvalidOperationException(name+" could not create a valid humanoid avatar.");
        string materialPath="Assets/Materials/PlayableCharacters/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,materialPath);}
        material.SetTexture("_BaseMap",Texture(name,"basecolor"));material.SetColor("_BaseColor",Color.white);
        var normal=Texture(name,"normal");
        if(normal!=null)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(normal));
            if(importer.textureType!=TextureImporterType.NormalMap){importer.textureType=TextureImporterType.NormalMap;importer.SaveAndReimport();normal=AssetDatabase.LoadAssetAtPath<Texture2D>(importer.assetPath);}
            material.SetTexture("_BumpMap",normal);material.EnableKeyword("_NORMALMAP");
        }
        material.SetFloat("_Smoothness",.28f);material.SetFloat("_Metallic",.1f);EditorUtility.SetDirty(material);
        var scene=EditorSceneManager.NewPreviewScene();GameObject root=null;GameObject prefab;
        try
        {
            root=new GameObject(name);SceneManager.MoveGameObjectToScene(root,scene);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(source,scene);model.transform.SetParent(root.transform,false);
            var rig=model.GetComponentInChildren<Animator>();rig.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
            rig.applyRootMotion=false;rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;rig.Rebind();rig.Update(0f);
            var renderers=model.GetComponentsInChildren<Renderer>();
            foreach(Renderer renderer in renderers){renderer.sharedMaterials=renderer.sharedMaterials.Select(_=>material).ToArray();renderer.renderingLayerMask=257;}
            Bounds bounds=BoundsOf(renderers);float ratio=2.2f/Mathf.Max(.001f,bounds.size.y);
            model.transform.localScale*=ratio;bounds=BoundsOf(renderers);model.transform.localPosition-=Vector3.up*bounds.min.y;
            prefab=PrefabUtility.SaveAsPrefabAsset(root,Generated+"/"+name+".prefab");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
        Texture2D portrait=Portrait(prefab,name);
        return new PlayableCharacterCatalog.Entry{id=name.ToLowerInvariant(),displayName=index==0?"LT. AHMED":name.ToUpperInvariant(),alias=index==0?"Field Operative":index==1?"Recon Specialist":"Field Support",price=index==0?0:index==1?800:1000,model=prefab,portrait=portrait};
    }
    static string BoneName(HumanBodyBones bone,HashSet<string> names)
    {
        string name=bone.ToString(),dial=name,mixamo=name;
        foreach(string side in new[]{"Left","Right"})if(name.StartsWith(side,StringComparison.Ordinal))
        {
            string rest=name.Substring(side.Length);dial=side+"_"+rest;
            if(rest=="UpperLeg")mixamo=side+"UpLeg";
            else if(rest=="LowerLeg")mixamo=side+"Leg";
            else if(rest=="UpperArm")mixamo=side+"Arm";
            else if(rest=="LowerArm")mixamo=side+"ForeArm";
            else if(rest=="Toes")mixamo=side+"ToeBase";
            foreach(string finger in new[]{"Thumb","Index","Middle","Ring","Little"})
                if(rest.StartsWith(finger,StringComparison.Ordinal))
                {
                    string segment=rest.Substring(finger.Length);int number=segment=="Proximal"?1:segment=="Intermediate"?2:3;
                    mixamo=side+"Hand"+(finger=="Little"?"Pinky":finger)+number;
                    dial=side+"_"+(finger=="Little"?"Pinky":finger)+segment;
                }
        }
        if(name=="Chest")mixamo="Spine1";else if(name=="UpperChest")mixamo="Spine2";
        foreach(string candidate in new[]{name,dial,"mixamorig:"+mixamo,mixamo})if(names.Contains(candidate))return candidate;
        return null;
    }
    static Texture2D Texture(string name,string suffix)
    {
        string path=Directory.GetFiles(Source+"/"+name,"*.png",SearchOption.AllDirectories).FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p).EndsWith(suffix,StringComparison.OrdinalIgnoreCase));
        return path==null?null:AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Bounds BoundsOf(Renderer[] renderers){Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);return bounds;}
    static Texture2D Portrait(GameObject prefab,string name)
    {
        var preview=new PreviewRenderUtility();
        try
        {
            var root=Object.Instantiate(prefab);preview.AddSingleGO(root);
            var rig=root.GetComponentInChildren<Animator>();rig.Rebind();rig.Update(0f);
            Transform head=rig.GetBoneTransform(HumanBodyBones.Head),neck=rig.GetBoneTransform(HumanBodyBones.Neck);
            float top=head.position.y+.24f,bottom=neck.position.y-.15f;
            Vector3 focus=head.position;focus.y=(top+bottom)*.5f;
            preview.camera.orthographic=true;preview.camera.orthographicSize=(top-bottom)*.56f;
            preview.camera.transform.SetPositionAndRotation(focus+Vector3.forward*5,Quaternion.LookRotation(Vector3.back));
            preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=15;preview.camera.backgroundColor=new Color(.055f,.065f,.07f,1);
            preview.lights[0].intensity=1.5f;preview.lights[0].transform.rotation=Quaternion.Euler(30,200,0);
            preview.lights[1].intensity=.6f;preview.ambientColor=new Color(.3f,.3f,.3f);
            preview.BeginStaticPreview(new Rect(0,0,356,256));preview.Render(true);
            var image=preview.EndStaticPreview();string path="Assets/Sprites/PlayableCharacters/"+name+".png";
            File.WriteAllBytes(path,image.EncodeToPNG());Object.DestroyImmediate(image);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        finally {preview.Cleanup();}
    }
    static void ConfigureMenu(Scene scene,PlayableCharacterCatalog catalog)
    {
        var selectors=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CharacterSelector>(true)).ToArray();
        foreach(var selector in selectors)
        {
            Undo.RegisterFullObjectHierarchyUndo(selector.characterParent,"Replace Synty character roster");
            foreach(Transform child in selector.characterParent.transform)child.gameObject.SetActive(false);
            var oldAnimator=selector.characterParent.GetComponent<Animator>();if(oldAnimator!=null)oldAnimator.enabled=false;
            var oldActivator=selector.characterParent.GetComponent<CharacterActivator>();if(oldActivator!=null)oldActivator.enabled=false;
            var oldModels=selector.characterParent.transform.Find("New Character Models");if(oldModels!=null)Object.DestroyImmediate(oldModels.gameObject);
            var models=new GameObject("New Character Models");SceneManager.MoveGameObjectToScene(models,scene);models.transform.SetParent(selector.characterParent.transform,false);
            var roster=new Character[catalog.characters.Length];
            for(int i=0;i<roster.Length;i++)
            {
                var entry=catalog.characters[i];var model=(GameObject)PrefabUtility.InstantiatePrefab(entry.model,scene);model.transform.SetParent(models.transform,false);model.SetActive(i==0);
                roster[i]=new Character{id=entry.id,name=entry.displayName,alias=entry.alias,price=entry.price,portrait=entry.portrait,character=model,extraItems=Array.Empty<GameObject>()};
            }
            Undo.RecordObject(selector,"Use new character catalog");selector.catalog=catalog;selector.characters=roster;EditorUtility.SetDirty(selector);
            foreach(var screen in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CharacterSelectionScreen>(true)))ConfigureScreen(screen,roster);
            if(selector.nameText!=null)selector.nameText.text=roster[0].name;if(selector.aliasText!=null)selector.aliasText.text=roster[0].alias;
        }
        // Replace the home card portraits as well as the character-screen roster.
        foreach(var manager in scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<NewMenuManager>(true)))
        {
            var so=new SerializedObject(manager);var cards=so.FindProperty("selectedPortraits");
            for(int i=0;i<cards.arraySize&&i<catalog.characters.Length;i++)
            {
                var card=(GameObject)cards.GetArrayElementAtIndex(i).objectReferenceValue;if(card==null)continue;
                var graphic=card.transform.parent.GetComponent<Image>();
                if(graphic!=null){graphic.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(catalog.characters[i].portrait));graphic.type=Image.Type.Simple;EditorUtility.SetDirty(graphic);}
            }
        }
    }
    static void ConfigureScreen(CharacterSelectionScreen screen,Character[] roster)
    {
        Undo.RegisterFullObjectHierarchyUndo(screen.gameObject,"Update new character dossiers");
        screen.dossiers=CharacterSelectionScreen.CreateDossiers(roster);
        var so=new SerializedObject(screen);var rows=so.FindProperty("rows");
        for(int i=rows.arraySize-1;i>=roster.Length;i--){var root=(RectTransform)rows.GetArrayElementAtIndex(i).FindPropertyRelative("root").objectReferenceValue;if(root!=null)Object.DestroyImmediate(root.gameObject);}
        rows.arraySize=roster.Length;
        for(int i=0;i<roster.Length;i++)
        {
            var row=rows.GetArrayElementAtIndex(i);var root=(RectTransform)row.FindPropertyRelative("root").objectReferenceValue;root.name="Operative "+i+" - "+roster[i].name;
            ((TMP_Text)row.FindPropertyRelative("name").objectReferenceValue).text=roster[i].name;
            ((TMP_Text)row.FindPropertyRelative("role").objectReferenceValue).text=screen.dossiers[i].role;
            ((TMP_Text)row.FindPropertyRelative("level").objectReferenceValue).text="LV. "+screen.dossiers[i].level;
            var image=(RawImage)row.FindPropertyRelative("portrait").objectReferenceValue;image.texture=roster[i].portrait;image.uvRect=new Rect(0,0,1,1);
        }
        so.ApplyModifiedProperties();
        var tabs=so.FindProperty("tabs");var tab=(UnityEngine.UI.Button)tabs.GetArrayElementAtIndex(0).objectReferenceValue;tab.GetComponentInChildren<TMP_Text>().text="ALL "+roster.Length;
        ((TMP_Text)so.FindProperty("count").objectReferenceValue).text=roster.Length+" / "+roster.Length+"   C H A R A C T E R S";
        ((TMP_Text)so.FindProperty("title").objectReferenceValue).text=roster[0].name;
        ((TMP_Text)so.FindProperty("description").objectReferenceValue).text=screen.dossiers[0].description;
        EditorUtility.SetDirty(screen);
    }
}
