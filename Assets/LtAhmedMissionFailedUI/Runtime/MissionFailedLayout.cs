using UnityEngine;
namespace LtAhmed.MissionFailedUI {
 [ExecuteAlways] public sealed class MissionFailedLayout : MonoBehaviour {
  public Vector2 referenceSize=new Vector2(1920,1080);
  void OnEnable(){Canvas.willRenderCanvases+=Refit;Refit();}
  void OnDisable(){Canvas.willRenderCanvases-=Refit;}
  void LateUpdate()=>Refit();
  // Canvas layout can resize FitRoot after LateUpdate, especially on rotation.
  public void Refit(){var r=(RectTransform)transform;var p=r.parent as RectTransform;if(!p)return;float s=Mathf.Min(p.rect.width/referenceSize.x,p.rect.height/referenceSize.y);if(s>0)r.localScale=new Vector3(s,s,1);}
 }
}
