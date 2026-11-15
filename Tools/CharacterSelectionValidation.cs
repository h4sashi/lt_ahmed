using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CharacterSelectionValidation
{
    static readonly string[] ExpectedIds = { "ahmed", "dial", "lowtide", "rook", "switch", "yaaz", "kenji", "papyrus", "octane", "taji", "kairo" };
    static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
    static readonly List<Action> restore = new List<Action>();
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static NewMenuManager menu;
    static CharacterSelectionScreen screen;
    static CharacterSelector selector;
    static GameObject fixture;
    static Camera camera;
    static Canvas canvas;
    static RenderTexture target;
    static string error;
    static int checks;
    static double deadline;
    static T Get<T>(object obj, string name) => (T)obj.GetType().GetField(name, Private).GetValue(obj);
    static void Check(bool ok, string message) { if (!ok) throw new Exception(message); checks++; Debug.Log("PASS: " + message); }
    static IEnumerator Wait(float seconds) { float end = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < end) yield return null; }
    static IEnumerator Settled()
    {
        yield return Wait(.7f);
        float end = Time.realtimeSinceStartup + 8;
        while(menu.IsTransitioning && Time.realtimeSinceStartup < end) yield return null;
        yield return null;
    }
    static void SaveInt(string key,int value)
    {
        bool exists = PlayerPrefs.HasKey(key); int old = PlayerPrefs.GetInt(key);
        restore.Add(() => { if (exists) PlayerPrefs.SetInt(key, old); else PlayerPrefs.DeleteKey(key); }); PlayerPrefs.SetInt(key,value);
    }
    static void SaveString(string key,string value)
    {
        bool exists=PlayerPrefs.HasKey(key);string old=PlayerPrefs.GetString(key);
        restore.Add(()=>{if(exists)PlayerPrefs.SetString(key,old);else PlayerPrefs.DeleteKey(key);});PlayerPrefs.SetString(key,value);
    }
    public static void Run()
    {
        CharacterSelectionSetup.WriteFixture();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SaveInt("PlayerCurrency",3000); SaveInt("SelectedCharacterIndex",0);
        for (int i=0; i<12; i++) SaveInt("CharacterPurchased_"+i,i==0?1:0);
        SaveString("SelectedCharacterId", "ahmed");
        foreach(string id in ExpectedIds)SaveInt("CharacterPurchased_"+id,id=="ahmed"?1:0);
        PlayerPrefs.DeleteKey("CharacterPurchased_rook");
        PlayerPrefs.DeleteKey("CharacterPurchased_switch");
        PlayerPrefs.DeleteKey("CharacterPurchased_yaaz");
        PlayerPrefs.DeleteKey("CharacterPurchased_kenji");
        PlayerPrefs.DeleteKey("CharacterPurchased_papyrus");
        PlayerPrefs.DeleteKey("CharacterPurchased_octane");
        PlayerPrefs.DeleteKey("CharacterPurchased_taji");
        PlayerPrefs.DeleteKey("CharacterPurchased_kairo");
        PlayerPrefs.SetInt("CharacterPurchased_3",1); // An old fourth-slot purchase must not unlock a new operative.
        PlayerPrefs.SetInt("CharacterPurchased_4",1);
        PlayerPrefs.SetInt("CharacterPurchased_5",1);
        PlayerPrefs.SetInt("CharacterPurchased_6",1);
        PlayerPrefs.SetInt("CharacterPurchased_7",1);
        PlayerPrefs.SetInt("CharacterPurchased_8",1);
        PlayerPrefs.SetInt("CharacterPurchased_9",1);
        PlayerPrefs.SetInt("CharacterPurchased_10",1);
        Application.logMessageReceived += (message,stack,type) => { if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) error=message+"\n"+stack; };
        EditorSettings.enterPlayModeOptionsEnabled=true;
        EditorSettings.enterPlayModeOptions=EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline=EditorApplication.timeSinceStartup+200;
        routines.Push(Tests()); EditorApplication.update+=Tick; EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try
        {
            if(error!=null)throw new Exception(error);
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timed out");
            while(routines.Count>0)
            {
                var current=routines.Peek();
                if(!current.MoveNext()){routines.Pop();continue;}
                if(current.Current is IEnumerator nested){routines.Push(nested);continue;}
                return;
            }
            Finish(0,"PASS: "+checks+" native character selection checks");
        }
        catch(Exception e){Finish(1,"FAIL: "+e);}
    }
    static void Finish(int code,string message)
    {
        foreach(var action in restore)action(); PlayerPrefs.Save(); Time.timeScale=1;
        File.WriteAllText("/private/tmp/lt-ahmed-character-result.txt",message+"\n");
        EditorApplication.update-=Tick; EditorApplication.Exit(code);
    }
    static void Size(int w,int h)
    {
        if(target!=null){camera.targetTexture=null;Object.DestroyImmediate(target);}
        target=new RenderTexture(w,h,24);camera.targetTexture=target;
        Canvas.ForceUpdateCanvases(); typeof(NewMenuManager).GetMethod("Layout",Private).Invoke(menu,null);
        Canvas.ForceUpdateCanvases();screen.Layout();Canvas.ForceUpdateCanvases();
    }
    static void Capture(string name)
    {
        Canvas.ForceUpdateCanvases();RenderModel();camera.Render(); var old=RenderTexture.active;RenderTexture.active=target;
        var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
        image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);image.Apply();
        File.WriteAllBytes("/private/tmp/lt-ahmed-character-"+name+".png",image.EncodeToPNG());
        RenderTexture.active=old;Object.DestroyImmediate(image);
    }
    static void RenderModel()
    {
        // Batch mode has no continuously repainting Game view.
        var preview=Get<CharacterModelPreview>(screen,"modelPreview");
        if(preview!=null)
        {
            var previewCamera=Get<Camera>(preview,"camera");
            if(previewCamera!=null && previewCamera.enabled) previewCamera.Render();
        }
    }
    static void Click(Button button)
    {
        // Refresh RectMask2D clipping after scrolling; batch mode has no repaint loop.
        Canvas.ForceUpdateCanvases();
        var rect=(RectTransform)button.transform;
        var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
        var pointer=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
        Check(hits.Count>0 && hits[0].gameObject.GetComponentInParent<Button>()==button,button.name+" receives pointer clicks at "+point+", hits="+string.Join(",",hits.Take(4).Select(h=>h.gameObject.name))+", scroll="+screen.Roster.content.anchoredPosition);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.pointerClickHandler);
    }
    static bool Inside(RectTransform child,RectTransform parent)
    {
        var points=new Vector3[4];child.GetWorldCorners(points);
        return points.All(p=>{var v=parent.InverseTransformPoint(p);return parent.rect.xMin-1<=v.x&&v.x<=parent.rect.xMax+1&&parent.rect.yMin-1<=v.y&&v.y<=parent.rect.yMax+1;});
    }
    static void CheckLiveModel(int index)
    {
        var character = selector.characters[index];
        var image = Get<RawImage>(screen,"modelImage");
        var texture = image.texture as RenderTexture;
        Check(image.gameObject.activeInHierarchy && texture != null && texture.IsCreated(), character.name+" has a live render texture");
        var body = character.character.GetComponentInChildren<SkinnedMeshRenderer>();
        Check(body != null && body.sharedMesh != null && body.gameObject.activeInHierarchy && body.gameObject.layer == 30, character.name+" uses the authored skinned body");
        var selected = new HashSet<GameObject>(character.extraItems.Concat(new[]{character.character}));
        Check(selector.characters.SelectMany(c=>c.extraItems.Concat(new[]{c.character})).Distinct().All(go=>go.activeSelf == selected.Contains(go)), character.name+" activates exactly the configured body and accessories");
        Check(character.extraItems.SelectMany(go=>go.GetComponentsInChildren<Renderer>()).All(r=>r.gameObject.layer==30), character.name+" accessories share the preview render layer");
        Check(selector.characterParent.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).All(r=>r.gameObject.layer==30), character.name+" includes active shared equipment from the rig");
        var previewCamera=Get<Camera>(Get<CharacterModelPreview>(screen,"modelPreview"),"camera");
        var rig=character.character.GetComponentInChildren<Animator>();
        Check(rig!=null && rig.isHuman && rig.avatar.isValid, character.name+" has a valid native humanoid rig");
        var head=rig.GetBoneTransform(HumanBodyBones.Head);
        var neck=rig.GetBoneTransform(HumanBodyBones.Neck);
        var headPoint=previewCamera.WorldToViewportPoint(head.position);
        var neckPoint=previewCamera.WorldToViewportPoint(neck.position);
        var hips=rig.GetBoneTransform(HumanBodyBones.Hips);
        Check(headPoint.x>.2f && headPoint.x<.8f && headPoint.y>.35f && headPoint.y<.95f && neckPoint.y>0 && previewCamera.WorldToViewportPoint(hips.position).y<neckPoint.y, character.name+" keeps the head and shoulders visible with the authored preview crop");
        RenderModel();
        var previous = RenderTexture.active; RenderTexture.active = texture;
        var pixels = new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);
        pixels.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);pixels.Apply();
        var colors = pixels.GetPixels32();
        RenderTexture.active=previous;
        Check(colors.Count(c=>c.a>200)>500 && colors[colors.Length-texture.width].a==0 && colors[colors.Length-1].a==0, character.name+" renders visible geometry with transparent space above the shoulders");
        Check(colors.Count(c=>c.r>200 && c.b>200 && c.g<40 && c.a>200)<100, character.name+" renders without missing shader magenta");
        Object.DestroyImmediate(pixels);
    }
    static IEnumerator CheckPreviewSettings()
    {
        var settings=Get<CharacterModelPreview.Settings>(screen,"previewSettings");
        string original=JsonUtility.ToJson(settings);
        restore.Add(()=>JsonUtility.FromJsonOverwrite(original,settings));
        var preview=Get<CharacterModelPreview>(screen,"modelPreview");
        var previewCamera=Get<Camera>(preview,"camera");
        var keyLight=Get<Light>(preview,"light");
        float originalSize=previewCamera.orthographicSize;
        float originalZoom=settings.zoom;
        settings.zoom=1.25f;
        settings.portraitOffset=new Vector2(.04f,.03f);
        settings.lightEnabled=false;
        yield return Wait(.1f);
        // The helmet bounds also move slightly with the live idle animation.
        Check(Mathf.Abs(previewCamera.orthographicSize-originalSize*originalZoom/1.25f)<originalSize*.05f,"Inspector zoom changes the live portrait scale (before="+originalSize+", after="+previewCamera.orthographicSize+")");
        var head=selector.characters[0].character.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
        Check(previewCamera.WorldToViewportPoint(head.position).x>.5f,"Positive portrait X offset moves the character right");
        Check(!keyLight.enabled,"Inspector can disable the preview key light");
        Quaternion oldRotation=previewCamera.transform.rotation;
        settings.cameraYaw=12;settings.cameraPitch=5;
        settings.lightEnabled=true;settings.lightIntensity=2.2f;settings.lightColor=Color.white;
        settings.lightAngles=new Vector3(15,20,0);settings.lightShadows=LightShadows.Hard;settings.shadowStrength=.35f;
        yield return Wait(.1f);
        Check(Quaternion.Angle(oldRotation,previewCamera.transform.rotation)>5,"Inspector camera angles update the live view");
        Check(keyLight.enabled&&Mathf.Approximately(keyLight.intensity,2.2f)&&keyLight.color==Color.white&&keyLight.shadows==LightShadows.Hard&&Mathf.Approximately(keyLight.shadowStrength,.35f),"Inspector intensity, color and shadow controls update the preview light");
        Check(Quaternion.Angle(keyLight.transform.rotation,previewCamera.transform.rotation*Quaternion.Euler(settings.lightAngles))<.01f,"Inspector light angles are applied relative to the camera");
        JsonUtility.FromJsonOverwrite(original,settings);yield return Wait(.1f);
    }
    static IEnumerator Tests()
    {
        yield return null;
        fixture=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fixtures/TacticalMenu.prefab"));
        menu=fixture.GetComponentInChildren<NewMenuManager>(true); selector=Get<CharacterSelector>(menu,"characters");
        screen=Get<CharacterSelectionScreen>(menu,"characterScreen");
        if(screen==null)
        {
            screen=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Fixtures/CharacterSelection.prefab"),menu.transform).GetComponent<CharacterSelectionScreen>();
            var serialized=new SerializedObject(menu);serialized.FindProperty("characterScreen").objectReferenceValue=screen;serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        Check(Get<CharacterSelectionScreen.RosterRow[]>(screen,"rows").Length==selector.characters.Length&&screen.dossiers.Length==selector.characters.Length,"Authored dossier rows and references match the catalog");
        Check(fixture.GetComponentsInChildren<Transform>(true).All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"Authored scene and screen contain no missing scripts");
        fixture.SetActive(true);yield return Wait(.6f);
        var originalLayers=selector.characterParent.GetComponentsInChildren<Renderer>(true).ToDictionary(r=>r.gameObject,r=>r.gameObject.layer);
        var animator=selector.characterParent.GetComponent<Animator>();
        var originalCulling=animator.cullingMode;
        camera=new GameObject("Character UI Validation Camera",typeof(Camera)).GetComponent<Camera>();camera.orthographic=true;camera.cullingMask=1<<5;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
        canvas=menu.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;
        Size(1672,941);
        Check(menu.CurrentPage=="Home"&&!screen.gameObject.activeInHierarchy,"Home remains the initial menu");
        menu.OnAction("Character");yield return Settled();
        Check(menu.CurrentPage=="Character"&&screen.gameObject.activeInHierarchy&&selector.PresentationOwnsInput,"Character action opens the native screen and grants it input: page="+menu.CurrentPage+", active="+screen.gameObject.activeInHierarchy+", owns="+selector.PresentationOwnsInput+", transition="+menu.IsTransitioning+", reference="+(Get<CharacterSelectionScreen>(menu,"characterScreen")==screen));
        Check(screen.VisibleCount==ExpectedIds.Length&&selector.CurrentIndex==0&&!screen.SelectControl.interactable,"All eleven imported characters load with Ahmed selected");
        Check(!selector.IsPurchased(3),"Rook does not inherit ownership from the old numeric fourth slot");
        Check(!selector.IsPurchased(4),"Switch does not inherit ownership from the old numeric fifth slot");
        Check(screen.dossiers[4].role=="SPECIALIST","Switch appears in the specialist role filter");
        Check(!selector.IsPurchased(5),"Yaaz does not inherit ownership from the old numeric sixth slot");
        Check(screen.dossiers[5].role=="SUPPORT","Yaaz appears in the support role filter");
        Check(!selector.IsPurchased(6),"Kenji does not inherit ownership from the old numeric seventh slot");
        Check(screen.dossiers[6].role=="SPECIALIST","Kenji appears in the specialist role filter");
        var kenjiSource=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Model/Ahmed New Models/Kenji/kenji.fbx");
        var kenjiAvatar=kenjiSource.GetComponentInChildren<Animator>(true).avatar;
        Check(kenjiAvatar!=null&&kenjiAvatar.isValid&&kenjiAvatar.isHuman,"Replacement Kenji source has a valid humanoid avatar");
        Check(selector.catalog.characters[6].model.GetComponentInChildren<Animator>(true).avatar==kenjiAvatar,"Kenji catalog prefab uses the replacement source avatar");
        var kenjiPreview=selector.characters[6].character;
        Check(kenjiPreview.GetComponentInChildren<Animator>(true).avatar==kenjiAvatar&&kenjiPreview.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(skin=>skin.sharedMesh).SequenceEqual(kenjiSource.GetComponentsInChildren<SkinnedMeshRenderer>(true).Select(skin=>skin.sharedMesh)),"Kenji menu preview uses the replacement avatar and meshes");
        Check(!selector.IsPurchased(7),"Papyrus does not inherit ownership from the old numeric eighth slot");
        Check(screen.dossiers[7].role=="OPERATIVE","Papyrus appears in the operative role filter");
        Check(!selector.IsPurchased(8),"Octane does not inherit ownership from the old numeric ninth slot");
        Check(screen.dossiers[8].role=="SPECIALIST","Octane appears in the specialist role filter");
        Check(!selector.IsPurchased(9)&&selector.characters[9].legacyPurchaseIndex==-1,"Taji does not inherit old numeric-slot purchases");
        Check(!selector.IsPurchased(10)&&selector.characters[10].legacyPurchaseIndex==-1,"Kairo does not inherit old numeric-slot purchases");
        Check(screen.dossiers[9].role=="OPERATIVE"&&screen.dossiers[10].role=="SPECIALIST","Taji and Kairo have the correct role filters");
        Check(!Get<Button>(menu,"backButton").gameObject.activeSelf&&!Get<RectTransform>(menu,"header").gameObject.activeSelf,"Legacy chrome is hidden on character selection");
        Check(screen.GetComponentsInChildren<RawImage>(true).Where(g=>g.name!="Live Operative Preview").All(g=>g.texture!=null&&g.uvRect.width>0&&g.uvRect.height>0),"All supplied atlas graphics have valid serialized textures and crops");
        Capture("1672x941");
        Check(Get<RawImage>(screen,"hero")==null || !Get<RawImage>(screen,"hero").gameObject.activeSelf,"The central illustration is retired for Ahmed too");
        Check(screen.transform.Find("Character Select Reference Frame/Midnight Outpost").GetComponent<RawImage>().texture==screen.backdrop,"The original outpost image remains behind the model");
        for(int i=0;i<selector.characters.Length;i++)
        {
            screen.Preview(i);yield return Wait(.2f);CheckLiveModel(i);
            Capture("model-"+i);
        }
        screen.Preview(0);yield return null;
        int originalQuality=QualitySettings.GetQualityLevel();
        restore.Add(()=>QualitySettings.SetQualityLevel(originalQuality,true));
        for(int quality=0;quality<QualitySettings.names.Length;quality++)
        {
            QualitySettings.SetQualityLevel(quality,true);yield return Wait(.2f);
            CheckLiveModel(0);
            Check(true,"Live preview works with "+QualitySettings.names[quality]+" quality");
        }
        QualitySettings.SetQualityLevel(originalQuality,true);yield return null;
        yield return CheckPreviewSettings();
        var tabs=Get<Button[]>(screen,"tabs");
        for(int i=1;i<4;i++)
        {
            Click(tabs[i]);yield return null;
            Check(screen.ActiveFilter==i&&screen.VisibleCount>0&&screen.VisibleCount<selector.characters.Length,"Role filter "+i+" displays the matching roster");
        }
        Click(tabs[0]);Canvas.ForceUpdateCanvases();yield return Wait(.2f);
        var rows=Get<CharacterSelectionScreen.RosterRow[]>(screen,"rows");
        Click(rows[1].button);yield return null;
        Check(selector.CurrentIndex==1&&PlayerPrefs.GetInt("SelectedCharacterIndex")==0&&CurrencyManager.Instance.CurrentCurrency==3000,"Previewing a locked operative does not equip or spend credits");
        selector.SaveSelectedCharacter();Check(PlayerPrefs.GetInt("SelectedCharacterIndex")==0,"Locked operatives cannot be equipped through the selector API");
        Click(screen.SelectControl);yield return null;
        Check(selector.IsPurchased(1)&&PlayerPrefs.GetInt("SelectedCharacterIndex")==1&&CurrencyManager.Instance.CurrentCurrency==2200,"Unlock purchases once and persists the selected operative");
        selector.OnPurchaseButton();Check(CurrencyManager.Instance.CurrentCurrency==2200,"Repeated purchase cannot charge an owned operative");
        screen.Roster.verticalNormalizedPosition=0;Canvas.ForceUpdateCanvases();yield return null;
        CurrencyManager.Instance.TryPurchase(2200);
        screen.Preview(2);yield return null;
        Click(rows[2].button);yield return null;
        Click(screen.SelectControl);yield return null;
        Check(!selector.IsPurchased(2)&&PlayerPrefs.GetInt("SelectedCharacterIndex")==1&&CurrencyManager.Instance.CurrentCurrency==0,"Insufficient funds preserve currency, ownership and equipped character");
        Check(Get<TMPro.TMP_Text>(screen,"notice").text.Contains("INSUFFICIENT"),"Failed purchase shows visible feedback");
        CurrencyManager.Instance.AddCurrency(2200);
        screen.Preview(3);yield return null;
        Click(screen.SelectControl);yield return null;
        Check(selector.IsPurchased(3)&&PlayerPrefs.GetString("SelectedCharacterId")=="rook"&&PlayerPrefs.GetInt("SelectedCharacterIndex")==3&&CurrencyManager.Instance.CurrentCurrency==1000,"Rook unlocks for 1200 credits and saves both selection keys");
        selector.OnPurchaseButton();Check(CurrencyManager.Instance.CurrentCurrency==1000,"Rook cannot charge twice after purchase");
        Capture("rook-equipped");
        menu.OnAction("Back");yield return Settled();
        var portraits=Get<GameObject[]>(menu,"selectedPortraits");
        Check(portraits.Length==ExpectedIds.Length&&portraits.Select((p,i)=>p.activeSelf==(i==3)).All(v=>v)&&Get<TMPro.TMP_Text>(menu,"characterName").text=="ROOK","Home shows Rook's name and fourth equipped portrait");
        for(int i=0;i<portraits.Length;i++)
            Check(portraits[i].transform.parent.GetComponent<RawImage>().texture==selector.characters[i].portrait,"Home portrait "+i+" uses the actual character artwork");
        Click(portraits[3].transform.parent.GetComponent<Button>());yield return Settled();
        Check(selector.CurrentIndex==3&&screen.gameObject.activeInHierarchy,"Fourth home portrait opens Rook's dossier");
        menu.OnAction("Back");yield return Settled();menu.OnAction("Character");yield return Settled();
        Check(selector.CurrentIndex==3,"Reopening character selection restores equipped Rook");
        screen.Preview(4);yield return null;
        Check(Inside(rows[4].root,screen.Roster.viewport),"Previewing Switch scrolls the fifth roster row fully into view");
        Click(rows[4].button);yield return null;
        Click(screen.SelectControl);yield return null;
        Check(!selector.IsPurchased(4)&&PlayerPrefs.GetString("SelectedCharacterId")=="rook"&&CurrencyManager.Instance.CurrentCurrency==1000,"Insufficient credits leave Switch locked and Rook equipped");
        CurrencyManager.Instance.AddCurrency(400);
        Click(screen.SelectControl);yield return null;
        Check(selector.IsPurchased(4)&&PlayerPrefs.GetString("SelectedCharacterId")=="switch"&&PlayerPrefs.GetInt("SelectedCharacterIndex")==4&&CurrencyManager.Instance.CurrentCurrency==0,"Switch unlocks for 1400 credits and saves both selection keys");
        selector.OnPurchaseButton();Check(CurrencyManager.Instance.CurrentCurrency==0,"Switch cannot charge twice after purchase");
        Capture("switch-equipped");
        menu.OnAction("Back");yield return Settled();
        Check(portraits.Select((p,i)=>p.activeSelf==(i==4)).All(v=>v)&&Get<TMPro.TMP_Text>(menu,"characterName").text=="SWITCH","Home shows Switch's name and fifth equipped portrait");
        foreach(var portrait in portraits)
        {
            var rect=(RectTransform)portrait.transform.parent;
            Check(rect.rect.width>=44&&rect.rect.height>=44&&Inside(rect,(RectTransform)rect.parent),"Each of the eleven home shortcuts fits the grid and retains a usable click area");
            foreach(RectTransform edge in portrait.transform)
                Check(Inside(edge,rect),"Equipped portrait outline stays inside the shortcut");
        }
        var portraitGrid=(RectTransform)portraits[0].transform.parent.parent;
        Check(Inside(portraitGrid,(RectTransform)portraitGrid.parent),"The eleven-portrait grid fits inside the home character card");
        var homeChevron=portraitGrid.parent.Find("leftArrow") as RectTransform;
        Check(homeChevron!=null&&homeChevron.anchoredPosition.x+homeChevron.rect.width<=portraitGrid.anchoredPosition.x,"Home portrait grid leaves the navigation chevron unobstructed");
        Capture("switch-home");
        Click(portraits[4].transform.parent.GetComponent<Button>());yield return Settled();
        Check(selector.CurrentIndex==4&&Inside(rows[4].root,screen.Roster.viewport),"Fifth home shortcut opens Switch with the roster row visible");
        menu.OnAction("Back");yield return Settled();menu.OnAction("Character");yield return Settled();
        Check(selector.CurrentIndex==4&&Inside(rows[4].root,screen.Roster.viewport),"Reopening restores equipped Switch and scrolls to its row");
        screen.Preview(5);yield return null;
        Check(Inside(rows[5].root,screen.Roster.viewport),"Previewing Yaaz scrolls the sixth roster row fully into view");
        Click(rows[5].button);yield return null;
        Click(screen.SelectControl);yield return null;
        Check(!selector.IsPurchased(5)&&PlayerPrefs.GetString("SelectedCharacterId")=="switch"&&CurrencyManager.Instance.CurrentCurrency==0,"Insufficient credits leave Yaaz locked and Switch equipped");
        CurrencyManager.Instance.AddCurrency(1600);
        Click(screen.SelectControl);yield return null;
        Check(selector.IsPurchased(5)&&PlayerPrefs.GetString("SelectedCharacterId")=="yaaz"&&PlayerPrefs.GetInt("SelectedCharacterIndex")==5&&CurrencyManager.Instance.CurrentCurrency==0,"Yaaz unlocks for 1600 credits and saves both selection keys");
        selector.OnPurchaseButton();Check(CurrencyManager.Instance.CurrentCurrency==0,"Yaaz cannot charge twice after purchase");
        Capture("yaaz-equipped");
        menu.OnAction("Back");yield return Settled();
        Check(portraits.Select((p,i)=>p.activeSelf==(i==5)).All(v=>v)&&Get<TMPro.TMP_Text>(menu,"characterName").text=="YAAZ","Home shows Yaaz's name and sixth equipped portrait");
        Capture("yaaz-home");
        Click(portraits[5].transform.parent.GetComponent<Button>());yield return Settled();
        Check(selector.CurrentIndex==5&&Inside(rows[5].root,screen.Roster.viewport),"Sixth home shortcut opens Yaaz with the roster row visible");
        menu.OnAction("Back");yield return Settled();menu.OnAction("Character");yield return Settled();
        Check(selector.CurrentIndex==5&&Inside(rows[5].root,screen.Roster.viewport),"Reopening restores equipped Yaaz and scrolls to its row");
        Click(tabs[3]);yield return null;
        Check(rows[5].root.gameObject.activeSelf&&!rows[4].root.gameObject.activeSelf&&screen.VisibleCount==2,"Support filter includes Yaaz and Lowtide");
        Click(tabs[0]);yield return null;
        screen.Preview(6);yield return null;
        Check(Inside(rows[6].root,screen.Roster.viewport),"Previewing Kenji scrolls the seventh roster row fully into view");
        Click(rows[6].button);yield return null;
        Click(screen.SelectControl);yield return null;
        Check(!selector.IsPurchased(6)&&PlayerPrefs.GetString("SelectedCharacterId")=="yaaz"&&CurrencyManager.Instance.CurrentCurrency==0,"Insufficient credits leave Kenji locked and Yaaz equipped");
        CurrencyManager.Instance.AddCurrency(1800);
        Click(screen.SelectControl);yield return null;
        Check(selector.IsPurchased(6)&&PlayerPrefs.GetString("SelectedCharacterId")=="kenji"&&PlayerPrefs.GetInt("SelectedCharacterIndex")==6&&CurrencyManager.Instance.CurrentCurrency==0,"Kenji unlocks for 1800 credits and saves both selection keys");
        selector.OnPurchaseButton();Check(CurrencyManager.Instance.CurrentCurrency==0,"Kenji cannot charge twice after purchase");
        Capture("kenji-equipped");
        menu.OnAction("Back");yield return Settled();
        Check(portraits.Select((p,i)=>p.activeSelf==(i==6)).All(v=>v)&&Get<TMPro.TMP_Text>(menu,"characterName").text=="KENJI","Home shows Kenji's name and seventh equipped portrait");
        Capture("kenji-home");
        Click(portraits[6].transform.parent.GetComponent<Button>());yield return Settled();
        Check(selector.CurrentIndex==6&&Inside(rows[6].root,screen.Roster.viewport),"Seventh home shortcut opens Kenji with the roster row visible");
        menu.OnAction("Back");yield return Settled();menu.OnAction("Character");yield return Settled();
        Check(selector.CurrentIndex==6&&Inside(rows[6].root,screen.Roster.viewport),"Reopening restores equipped Kenji and scrolls to his row");
        Click(tabs[2]);yield return null;
        Check(rows[6].root.gameObject.activeSelf&&!rows[5].root.gameObject.activeSelf,"Specialist filter includes Kenji and excludes support operatives");
        Click(tabs[0]);yield return null;
        screen.Preview(7);yield return null;
        Check(Inside(rows[7].root,screen.Roster.viewport),"Previewing Papyrus scrolls the eighth roster row fully into view");
        Click(rows[7].button);yield return null;
        Click(screen.SelectControl);yield return null;
        Check(!selector.IsPurchased(7)&&PlayerPrefs.GetString("SelectedCharacterId")=="kenji"&&CurrencyManager.Instance.CurrentCurrency==0,"Insufficient credits leave Papyrus locked and Kenji equipped");
        selector.SaveSelectedCharacter();
        Check(PlayerPrefs.GetString("SelectedCharacterId")=="kenji","Locked Papyrus cannot be equipped through the selector API");
        CurrencyManager.Instance.AddCurrency(2000);
        Click(screen.SelectControl);yield return null;
        Check(selector.IsPurchased(7)&&PlayerPrefs.GetString("SelectedCharacterId")=="papyrus"&&PlayerPrefs.GetInt("SelectedCharacterIndex")==7&&CurrencyManager.Instance.CurrentCurrency==0,"Papyrus unlocks for 2000 credits and saves both selection keys");
        selector.OnPurchaseButton();Check(CurrencyManager.Instance.CurrentCurrency==0,"Papyrus cannot charge twice after purchase");
        Capture("papyrus-equipped");
        menu.OnAction("Back");yield return Settled();
        Check(portraits.Select((p,i)=>p.activeSelf==(i==7)).All(v=>v)&&Get<TMPro.TMP_Text>(menu,"characterName").text=="PAPYRUS","Home shows Papyrus's name and eighth equipped portrait");
        Capture("papyrus-home");
        Click(portraits[7].transform.parent.GetComponent<Button>());yield return Settled();
        Check(selector.CurrentIndex==7&&Inside(rows[7].root,screen.Roster.viewport),"Eighth home shortcut opens Papyrus with the roster row visible");
        menu.OnAction("Back");yield return Settled();menu.OnAction("Character");yield return Settled();
        Check(selector.CurrentIndex==7&&Inside(rows[7].root,screen.Roster.viewport),"Reopening restores equipped Papyrus and scrolls to the eighth row");
        Click(tabs[1]);yield return null;
        Check(rows[7].root.gameObject.activeSelf&&!rows[6].root.gameObject.activeSelf,"Operative filter includes Papyrus and excludes specialists");
        Click(tabs[0]);yield return null;
        screen.Preview(8);yield return null;
        Check(Inside(rows[8].root,screen.Roster.viewport),"Previewing Octane scrolls the ninth roster row fully into view");
        Click(rows[8].button);yield return null;
        Click(screen.SelectControl);yield return null;
        Check(!selector.IsPurchased(8)&&PlayerPrefs.GetString("SelectedCharacterId")=="papyrus"&&CurrencyManager.Instance.CurrentCurrency==0,"Insufficient credits leave Octane locked and Papyrus equipped");
        selector.SaveSelectedCharacter();
        Check(PlayerPrefs.GetString("SelectedCharacterId")=="papyrus","Locked Octane cannot be equipped through the selector API");
        CurrencyManager.Instance.AddCurrency(2200);
        Click(screen.SelectControl);yield return null;
        Check(selector.IsPurchased(8)&&PlayerPrefs.GetString("SelectedCharacterId")=="octane"&&PlayerPrefs.GetInt("SelectedCharacterIndex")==8&&CurrencyManager.Instance.CurrentCurrency==0,"Octane unlocks for 2200 credits and saves both selection keys");
        selector.OnPurchaseButton();Check(CurrencyManager.Instance.CurrentCurrency==0,"Octane cannot charge twice after purchase");
        Capture("octane-equipped");
        menu.OnAction("Back");yield return Settled();
        Check(portraits.Select((p,i)=>p.activeSelf==(i==8)).All(v=>v)&&Get<TMPro.TMP_Text>(menu,"characterName").text=="OCTANE","Home shows Octane's name and ninth equipped portrait");
        Capture("octane-home");
        Click(portraits[8].transform.parent.GetComponent<Button>());yield return Settled();
        Check(selector.CurrentIndex==8&&Inside(rows[8].root,screen.Roster.viewport),"Ninth home shortcut opens Octane with the roster row visible");
        menu.OnAction("Back");yield return Settled();menu.OnAction("Character");yield return Settled();
        Check(selector.CurrentIndex==8&&Inside(rows[8].root,screen.Roster.viewport),"Reopening restores equipped Octane and scrolls to the ninth row");
        Click(tabs[2]);yield return null;
        Check(rows[8].root.gameObject.activeSelf&&!rows[7].root.gameObject.activeSelf,"Specialist filter includes Octane and excludes recon operatives");
        Click(tabs[0]);yield return null;
        foreach(int index in new[]{9,10})
        {
            var character=selector.characters[index];
            string previous=PlayerPrefs.GetString("SelectedCharacterId");
            screen.Preview(index);yield return null;
            Check(Inside(rows[index].root,screen.Roster.viewport),character.name+" scrolls fully into view");
            Click(rows[index].button);yield return null;
            CheckLiveModel(index);
            Click(screen.SelectControl);yield return null;
            Check(!selector.IsPurchased(index)&&PlayerPrefs.GetString("SelectedCharacterId")==previous&&CurrencyManager.Instance.CurrentCurrency==0,character.name+" stays locked with insufficient credits");
            selector.SaveSelectedCharacter();
            Check(PlayerPrefs.GetString("SelectedCharacterId")==previous,character.name+" cannot equip while locked");
            int price=index==9?2400:2600;
            Check(character.price==price,character.name+" follows the roster price progression");
            CurrencyManager.Instance.AddCurrency(price);
            Click(screen.SelectControl);yield return null;
            Check(selector.IsPurchased(index)&&PlayerPrefs.GetString("SelectedCharacterId")==character.id&&PlayerPrefs.GetInt("SelectedCharacterIndex")==index&&CurrencyManager.Instance.CurrentCurrency==0,character.name+" unlocks and persists both selection keys");
            selector.OnPurchaseButton();Check(CurrencyManager.Instance.CurrentCurrency==0,character.name+" cannot charge twice");
            Capture(character.id+"-equipped");
            menu.OnAction("Back");yield return Settled();
            Check(portraits.Select((p,i)=>p.activeSelf==(i==index)).All(v=>v)&&Get<TMPro.TMP_Text>(menu,"characterName").text==character.name,character.name+" appears on the home card with the equipped portrait");
            Capture(character.id+"-home");
            Click(portraits[index].transform.parent.GetComponent<Button>());yield return Settled();
            Check(selector.CurrentIndex==index&&Inside(rows[index].root,screen.Roster.viewport),character.name+" home shortcut opens the visible dossier");
            menu.OnAction("Back");yield return Settled();menu.OnAction("Character");yield return Settled();
            Check(selector.CurrentIndex==index&&Inside(rows[index].root,screen.Roster.viewport),character.name+" selection survives reopening");
            Click(tabs[index==9?1:2]);yield return null;
            Check(rows[index].root.gameObject.activeSelf&&!rows[index==9?10:9].root.gameObject.activeSelf,character.name+" appears in its role filter");
            Click(tabs[0]);yield return null;
        }
        screen.Preview(0);screen.Roster.verticalNormalizedPosition=1;yield return null;
        Click(screen.SelectControl);yield return null;
        Check(PlayerPrefs.GetInt("SelectedCharacterIndex")==0&&CurrencyManager.Instance.CurrentCurrency==0,"An owned operative equips without another charge");
        for(int i=0;i<3;i++){Click(Get<Button[]>(screen,"skills")[i]);Check(!string.IsNullOrEmpty(Get<TMPro.TMP_Text>(screen,"notice").text),"Skill "+i+" reveals its fieldcraft note");}
        Get<TMPro.TMP_Text>(screen,"notice").text="";
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2340,1080),new Vector2Int(1024,768),new Vector2Int(900,1600)})
        {
            Size(size.x,size.y);yield return Wait(.1f);
            var frame=Get<RectTransform>(screen,"frame");
            Check(Inside(frame,(RectTransform)screen.transform)&&Inside(Get<RectTransform>(screen,"detailPanel"),frame),size+" keeps roster, dossier and controls inside the screen");
            Capture(size.x+"x"+size.y);
        }
        Size(1672,941);Click(Get<Button>(screen,"back"));yield return Settled();
        Check(menu.CurrentPage=="Home"&&!screen.gameObject.activeInHierarchy&&!selector.PresentationOwnsInput,"Back restores home and releases character UI input");
        Check(originalLayers.All(pair=>pair.Key.layer==pair.Value) && animator.cullingMode==originalCulling,"Leaving restores all body/accessory layers and shared rig culling");
        Check(Get<RawImage>(screen,"modelImage").texture==null,"Leaving clears the displayed render texture");
        menu.OnAction("Character1");yield return Settled();
        Check(selector.CurrentIndex==1&&screen.gameObject.activeInHierarchy,"Home portrait shortcuts open the matching dossier");
        Click(Get<Button>(screen,"shop"));yield return Settled();
        Check(menu.CurrentPage=="Shop"&&!screen.gameObject.activeInHierarchy,"Character shop shortcut opens the existing shop");
        menu.OnAction("Back");yield return Settled();menu.OnAction("Character");yield return Settled();
        Check(selector.CurrentIndex==0,"Reopening character selection restores the equipped operative");
        Click(Get<Button>(screen,"settings"));yield return Settled();
        Check(menu.CurrentPage=="Settings"&&!screen.gameObject.activeInHierarchy,"Character settings shortcut opens existing settings");
        menu.OnAction("Back");yield return Settled();
        Check(menu.CurrentPage=="Home"&&Get<RectTransform>(menu,"header").gameObject.activeSelf,"Settings returns to the intact home menu");
        menu.OnAction("Character1");yield return Settled();
        CheckLiveModel(1);
        menu.OnAction("Back");yield return Settled();
        Check(originalLayers.All(pair=>pair.Key.layer==pair.Value),"Repeated visits restore the model render layers");
        var activationRoot=new GameObject("Saved selection activation check");activationRoot.SetActive(false);
        var activator=activationRoot.AddComponent<CharacterActivator>();activator.characters=new Character[12];
        for(int i=0;i<12;i++)
        {
            var body=new GameObject("Body "+i);body.transform.SetParent(activationRoot.transform);
            var accessory=new GameObject("Accessory "+i);accessory.transform.SetParent(activationRoot.transform);
            activator.characters[i]=new Character{character=body,extraItems=new[]{accessory}};
        }
        foreach(int saved in new[]{0,1,7,11})
        {
            PlayerPrefs.SetInt("SelectedCharacterIndex",saved);
            typeof(CharacterActivator).GetMethod("LoadAndActivateCharacter",Private).Invoke(activator,null);
            Check(activator.characters.Select((c,i)=>c.character.activeSelf==(i==saved)&&c.extraItems[0].activeSelf==(i==saved)).All(v=>v),"Gameplay activates saved operative "+saved+" and their accessories");
        }
        Object.Destroy(activationRoot);
        yield return CheckNewGameplayModels();
    }
    static IEnumerator CheckNewGameplayModels()
    {
        var catalog=Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath);
        Check(catalog!=null && catalog.characters.Select(c=>c.id).SequenceEqual(ExpectedIds),"Menu and gameplay share the eleven-character catalog");
        typeof(TakedownValidation).GetMethod("SetupNavigation",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
        var actor=new GameObject("Catalog gameplay check");actor.SetActive(false);actor.tag="Player";actor.layer=7;
        var legacy=actor.AddComponent<Animator>();legacy.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
        var capsule=actor.AddComponent<CapsuleCollider>();capsule.height=3.8f;capsule.center=Vector3.up*1.9f;
        var player=actor.AddComponent<PlayerScript>();player.enableClickToMove=false;
        var health=actor.AddComponent<PlayerHealth>();health.enabled=false;
        var quantity=new GameObject("Health");quantity.transform.SetParent(actor.transform);health.healthBhv=quantity.AddComponent<Minimalist.Bar.Quantity.QuantityBhv>();
        var sound=new GameObject("Stab Sound",typeof(AudioSource));sound.transform.SetParent(actor.transform);
        var icon=new GameObject("MinimapIcon");icon.transform.SetParent(actor.transform);
        var dagger=GameObject.CreatePrimitive(PrimitiveType.Cube);dagger.name="menato kunai";dagger.transform.SetParent(actor.transform);dagger.transform.localScale=Vector3.one*.1f;
        actor.SetActive(true);
        var activator=actor.GetComponent<CharacterActivator>();
        Check(activator!=null&&activator.catalog==catalog&&activator.ActiveModel!=null,"Mission players without a serialized activator apply the shared roster during Awake");
        for(int i=0;i<catalog.characters.Length;i++)
        {
            PlayerPrefs.SetString("SelectedCharacterId",catalog.characters[i].id);
            PlayerPrefs.SetInt("SelectedCharacterIndex",99); // The stable ID must win over an obsolete numeric slot.
            Check(catalog.SavedIndex==i,"Stable saved ID resolves "+catalog.characters[i].displayName);
            activator.ApplyCatalogCharacter(catalog.SavedIndex);yield return null;
            var rig=player.CharacterAnimator;
            Check(rig!=null && rig.isHuman && rig.avatar.isValid && rig.transform.IsChildOf(activator.ActiveModel.transform),"Gameplay uses "+catalog.characters[i].displayName+" native humanoid Animator");
            if(catalog.characters[i].id=="kenji")
                Check(rig.avatar==AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Model/Ahmed New Models/Kenji/kenji.fbx").GetComponentInChildren<Animator>(true).avatar,"Saved Kenji selection activates the replacement source avatar in gameplay");
            var alignment=Resources.Load<PairedTakedownAlignment>("PairedTakedownAlignment");
            Check(alignment!=null&&PairedTakedownAlignmentSetup.Pairs.All(pair=>alignment.poses.Any(pose=>pose.avatar==rig.avatar&&pose.state==pair+"_Att")),catalog.characters[i].displayName+" has contact calibration for all eight paired takedowns");
            Check(!legacy.enabled,"Legacy root Animator cannot compete with the selected model");
            Check(health.healthBhv==quantity.GetComponent<Minimalist.Bar.Quantity.QuantityBhv>() && sound.transform.IsChildOf(actor.transform) && icon.transform.IsChildOf(actor.transform),"Health, stab audio, and minimap objects survive selecting "+catalog.characters[i].displayName);
            Check(dagger.transform.parent==rig.GetBoneTransform(HumanBodyBones.RightHand) && dagger.activeInHierarchy,"Menato Kunai follows "+catalog.characters[i].displayName+" right hand");
            var skin=activator.ActiveModel.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(skin!=null && skin.sharedMesh!=null && skin.bones.All(b=>b!=null) && skin.gameObject.layer==7,"Selected gameplay skin and all bones remain connected on the Player layer");
            foreach(string state in new[]{"Idle","Walk","Stabbing","Death"})
            {
                int hash=Animator.StringToHash("Base Layer."+state);Check(rig.HasState(0,hash),catalog.characters[i].displayName+" supports "+state);
                rig.Play(hash,0,.3f);rig.Update(0f);
            }
            foreach(var takedown in player.takedowns)
            {
                int hash=Animator.StringToHash(takedown.AttackerStatePath);Check(rig.HasState(0,hash),catalog.characters[i].displayName+" supports "+takedown.displayName);
                rig.Play(hash,0,.35f);rig.Update(0f);
                var baked=new Mesh();skin.BakeMesh(baked);Check(float.IsFinite(baked.bounds.size.magnitude) && baked.bounds.size.magnitude>.01f,catalog.characters[i].displayName+" skin deforms during takedowns");Object.Destroy(baked);
            }
            rig.Play("Base Layer.Idle",0,0);rig.Update(0);
        }
        Object.Destroy(actor);yield return null;
    }

}
