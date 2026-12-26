using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LtAhmed.MissionSelectUI {
 public sealed class MissionSelectController : MonoBehaviour {
  public RectTransform viewport, content; public MissionSwipeScroll scroll; public MissionCardView cardTemplate;
  [Header("The selected mission")] public MissionCardView detail; public Button previous, next; public float sideScale=.9f;
  [Header("Page")] public Button back; public TMP_Text balance, message; public Image background;
  public float stride=680, cardWidth=640, snapSeconds=.18f;
  public bool reducedMotion;
  public event Action<string> DeployRequested; public event Action BackRequested;
  readonly List<MissionSelectData> data=new List<MissionSelectData>(); readonly List<MissionCardView> cards=new List<MissionCardView>();
  int index=-1; bool dragging, snapping, busy, online; float target, wheelWait, dragStart; float lastWidth=-1;
  public string SelectedId=>index>=0&&index<data.Count?data[index].id:null;
  void OnEnable(){scroll.DragStarted+=Begin;scroll.DragFinished+=End;scroll.WheelMoved+=Wheel;back.onClick.AddListener(Back);if(previous)previous.onClick.AddListener(Earlier);if(next)next.onClick.AddListener(Later);if(detail&&detail.deploy)detail.deploy.onClick.AddListener(LaunchSelected);}
  void OnDisable(){scroll.DragStarted-=Begin;scroll.DragFinished-=End;scroll.WheelMoved-=Wheel;back.onClick.RemoveListener(Back);if(previous)previous.onClick.RemoveListener(Earlier);if(next)next.onClick.RemoveListener(Later);if(detail&&detail.deploy)detail.deploy.onClick.RemoveListener(LaunchSelected);dragging=snapping=false;wheelWait=0;scroll.StopMovement();}
  void Earlier()=>Select(index-1); void Later()=>Select(index+1); void LaunchSelected()=>Launch(index);
  public void SetBalance(long? coins){if(balance==null)return;balance.text=coins.HasValue&&coins.Value>=0?coins.Value.ToString("N0",CultureInfo.InvariantCulture):"—";}
  public void SetOnline(bool value){online=value;Refresh();}
  public void SetMissions(IEnumerable<MissionSelectData> missions,string preferredId=null){
   if(busy)throw new InvalidOperationException("Cannot replace the catalog during navigation.");
   var old=preferredId??SelectedId;var next=new List<MissionSelectData>();var ids=new HashSet<string>(StringComparer.Ordinal);
   if(missions!=null)foreach(var d in missions){if(d==null||string.IsNullOrWhiteSpace(d.id)||string.IsNullOrWhiteSpace(d.title)||d.levelNumber<1||!ids.Add(d.id))throw new ArgumentException("Invalid or duplicate mission data");next.Add(new MissionSelectData{id=d.id,title=d.title,objective=d.objective??"",reward=d.reward??"",levelNumber=d.levelNumber,thumbnail=d.thumbnail,access=d.access});}
   foreach(var c in cards){c.gameObject.SetActive(false);Destroy(c.gameObject);}cards.Clear();data.Clear();data.AddRange(next);scroll.StopMovement();dragging=snapping=false;wheelWait=0;
   for(int i=0;i<data.Count;i++){int captured=i;var v=Instantiate(cardTemplate,content,false);v.gameObject.SetActive(true);v.select.onClick.AddListener(()=>Select(captured));if(v.deploy)v.deploy.onClick.AddListener(()=>Launch(captured));cards.Add(v);}
   index=data.FindIndex(d=>d.id==old);if(index<0)index=data.FindIndex(d=>d.access==MissionAccess.Available);if(index<0&&data.Count>0)index=0;
   message.text=data.Count==0?"No missions available.":"";Layout();Refresh();
  }
  void Layout(){lastWidth=viewport.rect.width;float w=Mathf.Max(1,lastWidth);content.sizeDelta=new Vector2(w+Mathf.Max(0,cards.Count-1)*stride,0);for(int i=0;i<cards.Count;i++){var r=(RectTransform)cards[i].transform;r.anchoredPosition=new Vector2(w*.5f+i*stride,0);}SetPosition(Mathf.Max(0,index)*stride);}
  void SetPosition(float x){var p=content.anchoredPosition;p.x=-x;content.anchoredPosition=p;}
  void Begin(){dragStart=-content.anchoredPosition.x;dragging=true;snapping=false;wheelWait=0;}
  void End(){dragging=false;float delta=-content.anchoredPosition.x-dragStart; if(cards.Count>0&&Mathf.Abs(delta)>stride*.15f&&Mathf.Abs(delta)<stride*.5f)Select(Mathf.Clamp(Mathf.RoundToInt(dragStart/stride)+(delta>0?1:-1),0,cards.Count-1));else SnapNearest();}
  void Wheel(){snapping=false;wheelWait=.12f;}
  void SnapNearest(){if(cards.Count>0)Select(Mathf.Clamp(Mathf.RoundToInt(-content.anchoredPosition.x/stride),0,cards.Count-1));}
  public void Select(int i){if(busy||i<0||i>=cards.Count)return;index=i;scroll.StopMovement();target=i*stride;snapping=true;Refresh();if(reducedMotion){SetPosition(target);snapping=false;}}
  void Refresh(){for(int i=0;i<cards.Count;i++){var v=cards[i];v.Render(data[i],i==index,online&&!busy);v.transform.localScale=Vector3.one*(i==index?1f:sideScale);}bool chosen=index>=0&&index<data.Count;if(detail){detail.gameObject.SetActive(chosen);if(chosen)detail.Render(data[index],true,online&&!busy);}if(previous)previous.interactable=!busy&&index>0;if(next)next.interactable=!busy&&index<data.Count-1;back.interactable=!busy;scroll.horizontal=!busy;}
  void Update(){if(Mathf.Abs(lastWidth-viewport.rect.width)>.5f)Layout();if(wheelWait>0){wheelWait-=Time.unscaledDeltaTime;if(wheelWait<=0)SnapNearest();}if(snapping&&!dragging){float x=-content.anchoredPosition.x;float t=1-Mathf.Exp(-Time.unscaledDeltaTime*5/Mathf.Max(.01f,snapSeconds));x=Mathf.Lerp(x,target,t);if(Mathf.Abs(x-target)<.5f){x=target;snapping=false;}SetPosition(x);}}
  void Launch(int i){if(busy||dragging||!online||i!=index||i<0||i>=data.Count)return;var d=data[i];if(d.access!=MissionAccess.Available&&d.access!=MissionAccess.Completed)return;if(DeployRequested==null){message.text="Missions are not ready yet. Try again.";return;}busy=true;message.text="";Refresh();try{DeployRequested.Invoke(d.id);}catch(Exception e){Debug.LogException(e);NavigationFailed("Couldn't load the mission. Try again.");}}
  void Back(){if(busy)return;if(BackRequested==null){message.text="The menu is not ready yet. Try again.";return;}busy=true;Refresh();try{BackRequested.Invoke();}catch(Exception e){Debug.LogException(e);NavigationFailed("Couldn't go back. Try again.");}}
  public void NavigationFailed(string reason){busy=false;message.text=string.IsNullOrWhiteSpace(reason)?"Try again.":reason;Refresh();}
  public void ResetNavigation(){busy=false;message.text="";Refresh();}
 }
}
