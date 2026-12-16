using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

public static partial class PaperTrailReconstruction
{
    // Scene-only migration: legacy menus must not disable their shared gameplay Canvas.
    static void RepairMobileHud()
    {
        Open();var manager=All<GameManager>().Single();var player=All<PlayerScript>().Single();var health=player.GetComponent<PlayerHealth>();
        var stick=All<PlayerJoystick>().Single();var hud=stick.GetComponentInParent<Canvas>(true);Require(hud!=null,"Missing mobile HUD Canvas.");
        var log=new StringBuilder();
        void Isolate(GameObject legacy,string role)
        {
            if(legacy==null)return;
            Require(legacy!=hud.gameObject,"Legacy "+role+" points directly at the gameplay HUD; cannot isolate safely.");
            var previous=legacy.GetComponentInParent<Canvas>(true);
            if(previous==hud){
                var own=legacy.GetComponent<Canvas>();if(own==null)own=legacy.AddComponent<Canvas>();
                own.overrideSorting=true;own.sortingOrder=30;own.enabled=false;
                var raycaster=legacy.GetComponent<GraphicRaycaster>();if(raycaster==null)raycaster=legacy.AddComponent<GraphicRaycaster>();raycaster.enabled=false;
                legacy.SetActive(false);
                log.AppendLine("Isolated legacy "+role+": "+legacy.name+" on its own disabled Canvas/raycaster.");
            }
        }
        foreach(var pause in All<PauseScript>())Isolate(pause.pauseCanvas,"pause");
        Isolate(manager.missionCompleteCanvas,"completion");Isolate(health.gameOverUI,"failure");
        hud.enabled=true;var hudRaycaster=hud.GetComponent<GraphicRaycaster>();if(hudRaycaster==null)hudRaycaster=hud.gameObject.AddComponent<GraphicRaycaster>();hudRaycaster.enabled=true;
        if(manager.topContainer!=null)manager.topContainer.SetActive(true);
        if(health.topContainer!=null)health.topContainer.SetActive(true);
        Require(health.abilityUI!=null,"Missing authored mobile control container.");health.abilityUI.SetActive(true);
        // This mission uses its Timeline briefing rather than the obsolete tutorial progression.
        foreach(var tutorial in All<TutorialManager>()){tutorial.enabled=false;if(tutorial.tutorialCanvas!=null)tutorial.tutorialCanvas.SetActive(false);if(tutorial.abilityUI!=null)tutorial.abilityUI.SetActive(true);if(tutorial.zoomUI!=null)tutorial.zoomUI.SetActive(true);}
        for(var t=stick.transform.parent;t!=null;t=t.parent)t.gameObject.SetActive(true);
        log.AppendLine("Gameplay HUD Canvas and raycaster enabled; top HUD and bottom action/joystick containers active. Cinematic continues to hide/restore Canvas state.");
        Save();File.WriteAllText(Evidence+"/mobile-hud-repair.txt",log.ToString());
    }
    static IEnumerator MobileHudCheck(PlayerScript player,string scenario)
    {
        bool previous=player.enableClickToMove;player.SetClickToMove(false);yield return null;yield return null;Canvas.ForceUpdateCanvases();
        var stick=All<PlayerJoystick>().Single();var canvas=stick.GetComponentInParent<Canvas>(true);
        Check(stick.isActiveAndEnabled&&canvas.isActiveAndEnabled&&canvas.GetComponent<GraphicRaycaster>().isActiveAndEnabled,"Visible joystick and enabled HUD raycaster after "+scenario);
        var bounds=SixPathStudios.ControlsUI.HudControlLayout.ScreenBounds((RectTransform)stick.transform);
        Check(bounds.width>30&&bounds.height>30&&new Rect(0,0,Screen.width,Screen.height).Contains(bounds.center),"Joystick has visible on-screen bounds after "+scenario);
        Check(stick.GetComponentsInChildren<Graphic>().Any(g=>g.isActiveAndEnabled&&g.color.a>.01f&&g.canvasRenderer.GetAlpha()>.01f),"Joystick artwork renders after "+scenario);
        var buttons=canvas.GetComponentsInChildren<Button>(true);
        var zoom=buttons.First(b=>Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Any(i=>b.onClick.GetPersistentTarget(i) is CameraZoom&&b.onClick.GetPersistentMethodName(i)=="ExecuteZoom"));
        var stone=buttons.First(b=>b.name=="StoneBtn");
        foreach(var button in new[]{zoom,stone}){
            var rect=SixPathStudios.ControlsUI.HudControlLayout.ScreenBounds((RectTransform)button.transform);
            Check(button.isActiveAndEnabled&&button.IsInteractable()&&rect.width>10&&new Rect(0,0,Screen.width,Screen.height).Contains(rect.center),"Visible actionable "+button.name+" after "+scenario);
            var hits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=rect.center},hits);
            Check(hits.Count>0&&hits[0].gameObject.transform.IsChildOf(button.transform),"Touch raycast reaches "+button.name+" after "+scenario);
        }
        var data=new PointerEventData(EventSystem.current){pointerId=-1,button=PointerEventData.InputButton.Left,position=bounds.center+Vector2.up*bounds.height*.25f};
        var stickHits=new System.Collections.Generic.List<RaycastResult>();EventSystem.current.RaycastAll(data,stickHits);Check(stickHits.Count>0&&stickHits[0].gameObject.transform.IsChildOf(stick.transform),"Touch raycast reaches joystick after "+scenario);
        var initial=player.transform.position;ExecuteEvents.Execute(stick.gameObject,data,ExecuteEvents.pointerDownHandler);Check(stick.Value.y>.1f,"Joystick pointer input accepted after "+scenario);
        yield return Wait(.4f);ExecuteEvents.Execute(stick.gameObject,data,ExecuteEvents.pointerUpHandler);Check(Vector3.Distance(initial,player.transform.position)>.2f,"Joystick actually moves player after "+scenario);
        RuntimeCapture("mobile-hud-"+scenario);player.SetClickToMove(previous);
    }
}
