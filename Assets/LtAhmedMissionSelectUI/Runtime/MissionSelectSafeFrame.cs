using UnityEngine;
namespace LtAhmed.MissionSelectUI {
 [ExecuteAlways] public sealed class MissionSelectSafeFrame:MonoBehaviour {
  public RectTransform safe;
  public bool useScreenSafeArea=true;
  void OnEnable(){Canvas.preWillRenderCanvases+=Fit;Fit();}
  void OnDisable(){Canvas.preWillRenderCanvases-=Fit;}
  void LateUpdate()=>Fit();
  void Fit(){if(!safe||Screen.width<=0||Screen.height<=0)return;var a=Screen.safeArea;safe.anchorMin=useScreenSafeArea?new Vector2(a.xMin/Screen.width,a.yMin/Screen.height):Vector2.zero;safe.anchorMax=useScreenSafeArea?new Vector2(a.xMax/Screen.width,a.yMax/Screen.height):Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;float s=Mathf.Min(safe.rect.width/1920f,safe.rect.height/1080f);transform.localScale=Vector3.one*Mathf.Max(.001f,s);}
 }
}
