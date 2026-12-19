using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static partial class PaperTrailReconstruction
{
    static bool tacticalMapOnly;
    const string MapEvidence="Docs/CampaignRedesign/Evidence/tactical-map";
    static void BuildTacticalMapLabels()
    {
        Open();Directory.CreateDirectory(MapEvidence);Directory.CreateDirectory(MapEvidence+"/document-extraction");
        foreach(var room in Rooms.Where(r=>r.z>=0)){
            var target=world.Cast<Transform>().Single(t=>t.name==room.name);
            var area=target.GetComponent<TacticalMapArea>()??target.gameObject.AddComponent<TacticalMapArea>();
            area.title=room.name.Substring(3);
            if(area.title=="Director suite")area.title="Director's Office";
            if(area.title=="Administrative offices")area.title="Offices";
            if(area.title=="Public circulation")area.title="Public";
            if(area.title=="Service corridor")area.title="Service";
            if(area.title=="Extraction loading bay")area.title="Extraction";
            area.localAnchor=target.InverseTransformPoint(new Vector3(room.x+room.w*.5f,0,room.z+room.d*.5f));area.size=new Vector2(room.w,room.d);EditorUtility.SetDirty(area);
        }
        Save();ValidateTacticalMapScenes();
    }
    static void ValidateTacticalMapScenes()
    {
        Directory.CreateDirectory(MapEvidence);validation.Clear();count=0;var report=new StringBuilder();
        string managerGuid=AssetDatabase.AssetPathToGUID("Assets/Scripts/GameManager.cs");
        string followGuid=AssetDatabase.AssetPathToGUID("Assets/Scripts/MinimapFollow.cs");int scenes=0;
        foreach(var path in Directory.GetFiles("Assets/Scenes","*.unity").OrderBy(p=>p)){
            string text=File.ReadAllText(path);if(!text.Contains(managerGuid))continue;
            Check(text.Split(new[]{followGuid},System.StringSplitOptions.None).Length==2,"Shared minimap installation hook exists once in "+Path.GetFileName(path));
            report.AppendLine(path);scenes++;
        }
        Check(scenes==30,"All 30 existing mission scenes use the shared minimap implementation");
        Check(LayerMask.LayerToName(TacticalMapRendering.Layer)=="TacticalMap","Dedicated map-only render layer is configured");
        Check(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/line 1.prefab").layer==TacticalMapRendering.Layer,"Shared green route prefab uses the map-only layer");
        Open();Check(All<TacticalMapArea>().Length==11,"Paper Trail has eleven authored interior area names");
        File.WriteAllText(MapEvidence+"/scene-coverage.txt",report.ToString());File.WriteAllText(MapEvidence+"/edit-validation.txt",validation+"PASS: "+count+" scene/asset checks. Runtime interaction checks are separate.\n");
    }
    static void ClickMapButton(TacticalMapView map)
    {
        var rect=(RectTransform)map.MapButton.transform;var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        var pointer=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=point};
        var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
        Check(hits.Count>0&&hits[0].gameObject==map.MapButton.gameObject,"Actual top-left minimap hit target receives UI raycasts");
        ExecuteEvents.Execute(map.MapButton.gameObject,pointer,ExecuteEvents.pointerClickHandler);
    }
    static int MiniGreenPixels(Camera camera)
    {
        var old=RenderTexture.active;camera.Render();RenderTexture.active=camera.targetTexture;
        var image=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGB24,false);
        try{image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);image.Apply();return image.GetPixels32().Count(c=>c.g>90&&c.g>c.r*1.5f&&c.g>c.b*1.5f);}
        finally{RenderTexture.active=old;Object.Destroy(image);}
    }
    static IEnumerator TacticalMapScenario()
    {
        yield return Wait(1);var manager=Manager;manager.missionCinematic.Skip();yield return Wait(.4f);
        var map=Object.FindFirstObjectByType<TacticalMapView>();
        Check(map!=null&&map.CanOpen&&Object.FindObjectsByType<TacticalMapView>(FindObjectsSortMode.None).Length==1,"Paper Trail installs exactly one shared tactical map");
        ClickMapButton(map);yield return null;
        Check(map.IsOpen&&Time.timeScale==0&&!manager.authoredMission.CanAct,"Clicking minimap opens the translucent map and suspends gameplay");
        Check(map.MapGraphic.guards.Count>0,"Expanded map includes live enemy positions");
        Check(map.AreaCount>=11&&map.MapGraphic.vertices.Length>0&&map.MapGraphic.triangles.Length>0,"Expanded map contains the real floor plan and authored room labels");
        Check(map.MapGraphic.GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.text=="Maintenance")&&map.MapGraphic.GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.text=="Director's Office"),"Maintenance and Director's Office labels are readable map UI");
        var detailsButton=map.MapGraphic.GetComponentsInChildren<Button>().First(b=>b.name=="Area / Maintenance");detailsButton.onClick.Invoke();
        Check(map.SelectedDetails.ToUpperInvariant().Contains("MAINTENANCE"),"Tapping an area exposes its sign details");RuntimeCapture("expanded-areas",1280,720);
        Check(TacticalMapView.BlocksPauseInput(manager.gameObject.scene),"Escape is owned by the map while it is open");map.CloseButton.onClick.Invoke();yield return null;
        Check(!map.IsOpen&&Time.timeScale==1&&manager.authoredMission.CanAct,"Close restores the existing gameplay state");
        Suspend(manager.missionCinematic.guards);
        Interact(manager.authoredMission,"archive-index");Interact(manager.authoredMission,"classified-file");manager.authoredMission.closing.Skip();yield return Wait(.4f);
        var guide=manager.authoredMission.extraction.GetComponent<ArrowTrigger>();var line=guide.GuidanceRenderer;var mini=Object.FindFirstObjectByType<MinimapFollow>().GetComponent<Camera>();
        Check(line!=null&&line.enabled&&line.gameObject.layer==TacticalMapRendering.Layer,"Green extraction guide uses the dedicated map layer");
        TacticalMapRendering.Configure(Camera.main);TacticalMapRendering.Configure(mini);
        Check((Camera.main.cullingMask&(1<<TacticalMapRendering.Layer))==0&&(mini.cullingMask&(1<<TacticalMapRendering.Layer))!=0,"Gameplay excludes the route while minimap includes it");
        int withRoute=MiniGreenPixels(mini);line.enabled=false;int withoutRoute=MiniGreenPixels(mini);line.enabled=true;
        Check(withRoute>withoutRoute,"Native minimap render contains the green route ("+withRoute+" versus "+withoutRoute+" green pixels)");
        ClickMapButton(map);yield return null;yield return null;
        Check(map.MapGraphic.routes.Count>0&&map.MapGraphic.routes[0].Length>1,"Expanded map retains its green path while paused guidance is suspended");RuntimeCapture("expanded-extraction-route",1280,720);
        map.Close();yield return Wait(.2f);Check(guide.GuidanceRenderer.enabled,"Closing map restores live minimap guidance");RuntimeCapture("gameplay-route-hidden",1280,720);
        map.Open();manager.FailMission("Validation / tactical map interrupted");yield return null;yield return null;
        Check(!map.IsOpen&&manager.MissionFailed,"Mission failure closes the expanded map without resuming the mission");
        yield return Reload();yield return Wait(.5f);Manager.missionCinematic.Skip();yield return Wait(.3f);map=Object.FindFirstObjectByType<TacticalMapView>();
        Check(!map.IsOpen&&Time.timeScale==1&&Object.FindObjectsByType<TacticalMapView>(FindObjectsSortMode.None).Length==1,"Retry has one fresh closed map and no stuck pause");
        map.Open();
        EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/BOARDROOM BREACH.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;yield return Wait(1);
        map=Object.FindFirstObjectByType<TacticalMapView>();
        // Legacy missions activate their minimap and controls after the existing briefing.
        for(int i=0;i<20&&(map==null||!map.CanOpen);i++){
            foreach(var dialogue in All<DialogueManager>().Where(d=>d.isActiveAndEnabled))dialogue.DisplayNextSentence();
            yield return Wait(.05f);map=Object.FindFirstObjectByType<TacticalMapView>();
        }
        Check(map!=null&&map.CanOpen&&Time.timeScale==1,"Legacy Boardroom scene installs the same map after a scene transition: map="+(map!=null)+", canOpen="+(map!=null&&map.CanOpen)+", scale="+Time.timeScale+", cinematic="+Manager.CinematicBlocksGameplay+", ended="+Manager.MissionEnded);
        ClickMapButton(map);yield return null;Check(map.IsOpen&&map.MapGraphic.vertices.Length>0,"Expanded floor plan works in a second mission without a Paper Trail adapter");RuntimeCapture("boardroom-expanded-map",1280,720);
        map.Close();yield return null;Check(Time.timeScale==1&&!map.IsOpen,"Second mission map closes cleanly");
    }
}
