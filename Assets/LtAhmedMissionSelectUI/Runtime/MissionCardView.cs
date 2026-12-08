using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LtAhmed.MissionSelectUI {
 public sealed class MissionCardView : MonoBehaviour {
  public Image art, border, lockIcon; public TMP_Text number, title, objective, state, actionLabel;
  public Button select, deploy; public Sprite normal, selected, locked;
  public void Render(MissionSelectData d,bool active,bool canLaunch) {
   number.text=d.levelNumber.ToString("00"); title.text=d.title; objective.text=d.objective;
   art.sprite=d.thumbnail; art.enabled=d.thumbnail!=null;
   bool blocked=d.access==MissionAccess.Locked||d.access==MissionAccess.Unknown;
   art.color=blocked?new Color(.38f,.38f,.38f):active?Color.white:new Color(.78f,.78f,.78f);
   border.sprite=active?selected:blocked?locked:normal;
   lockIcon.enabled=blocked; state.text=d.access==MissionAccess.Completed?"COMPLETED":d.access==MissionAccess.Available?"AVAILABLE":d.access==MissionAccess.Locked?"LOCKED":"UNAVAILABLE";
   state.color=d.access==MissionAccess.Completed?new Color(.39f,.84f,.18f):d.access==MissionAccess.Available?new Color(1,.82f,.10f):new Color(.75f,.73f,.69f);
   actionLabel.text=d.access==MissionAccess.Completed?"REPLAY":"DEPLOY";
   deploy.gameObject.SetActive(active&&!blocked); deploy.interactable=canLaunch&&!blocked;
  }
 }
}
