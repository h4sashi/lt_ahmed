using UnityEngine;
namespace LtAhmed.MissionCompleteUI {
 [ExecuteAlways] public sealed class MissionCompleteLayout : MonoBehaviour {
  public Vector2 referenceSize=new Vector2(1920,1080);
  void LateUpdate(){var r=(RectTransform)transform;var p=r.parent as RectTransform;if(!p)return;float s=Mathf.Min(p.rect.width/referenceSize.x,p.rect.height/referenceSize.y);if(s>0)r.localScale=new Vector3(s,s,1);}
 }
}
