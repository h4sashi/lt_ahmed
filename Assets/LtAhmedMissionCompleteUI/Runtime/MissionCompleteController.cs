using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace LtAhmed.MissionCompleteUI {
 public sealed class MissionCompleteController : MonoBehaviour {
  public enum RewardState { NotApplicable, Pending, Confirmed, Unavailable }
  [Serializable] public sealed class Result {
   public string attemptId, missionName, objective;
   public Sprite thumbnail;
   public int eliminations = -1, detections = -1, elapsedSeconds = -1;
   public bool hasNextMission;
   public RewardState rewardState;
   public long coins = -1, xp = -1;
  }
  public CanvasGroup overlay; public RectTransform safeArea;
  public TMP_Text missionName, objective, eliminations, detections, elapsed, coins, xp, rewardStatus, status;
  public Image thumbnail; public Button next, missionSelect, mainMenu;
  public GameObject gameplayHud, completionBlur;
  public UnityEvent onCompleted = new UnityEvent(), onNextRequested = new UnityEvent(), onMissionSelectRequested = new UnityEvent(), onMainMenuRequested = new UnityEvent();
  public bool reducedMotion; [Min(0)] public float fadeSeconds = .22f;
  bool shown, pending, hasNext, hudWasActive, blurWasActive; string attemptId; Coroutine fade; Rect lastSafe; Vector2Int lastSize;
  RewardState currentReward;
  public bool IsShown => shown;
  void Awake(){ next.onClick.AddListener(Next); missionSelect.onClick.AddListener(SelectMission); mainMenu.onClick.AddListener(MainMenu); Visible(false); Safe(); }
  void Update(){ if(lastSafe!=Screen.safeArea || lastSize.x!=Screen.width || lastSize.y!=Screen.height) Safe(); }
  void Safe(){ if(!safeArea || Screen.width<=0 || Screen.height<=0)return; lastSafe=Screen.safeArea;lastSize=new Vector2Int(Screen.width,Screen.height);safeArea.anchorMin=new Vector2(lastSafe.xMin/Screen.width,lastSafe.yMin/Screen.height);safeArea.anchorMax=new Vector2(lastSafe.xMax/Screen.width,lastSafe.yMax/Screen.height);safeArea.offsetMin=safeArea.offsetMax=Vector2.zero; }
  void Visible(bool v){overlay.alpha=v?1:0;overlay.interactable=v;overlay.blocksRaycasts=v;}
  static string Count(long n)=>n<0?"—":n.ToString("N0");
  static string TimeLabel(int s)=>s<0?"—":$"{s/60:00}:{s%60:00}";
  static string SafeText(string s,string fallback)=>string.IsNullOrWhiteSpace(s)?fallback:s;
  // Only call after the authoritative mission lifecycle commits success.
  public bool Show(Result r){
   if(shown || r==null || string.IsNullOrWhiteSpace(r.attemptId))return false;
   shown=true; pending=false; attemptId=r.attemptId; hasNext=r.hasNextMission;
   missionName.text=SafeText(r.missionName,"CURRENT OPERATION"); objective.text=SafeText(r.objective,"Objective completed.");
   thumbnail.sprite=r.thumbnail;thumbnail.enabled=r.thumbnail!=null;
   eliminations.text=Count(r.eliminations); detections.text=Count(r.detections); elapsed.text=TimeLabel(r.elapsedSeconds);
   currentReward=RewardState.NotApplicable; UpdateRewards(attemptId,r.rewardState,r.coins,r.xp); status.text=""; Buttons(true);
   if(gameplayHud){hudWasActive=gameplayHud.activeSelf;gameplayHud.SetActive(false);} if(completionBlur){blurWasActive=completionBlur.activeSelf;completionBlur.SetActive(true);}
   overlay.blocksRaycasts=true;overlay.interactable=false;if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
   if(reducedMotion||fadeSeconds<=0)Finish();else fade=StartCoroutine(Fade());onCompleted.Invoke();return true;
  }
  // Presentation only. Caller verifies receipt identity and server authorization before invoking.
  public bool UpdateRewards(string id,RewardState state,long coinAmount,long xpAmount){
   if(!shown||!string.Equals(attemptId,id,StringComparison.Ordinal))return false;
   if(currentReward==RewardState.Confirmed)return false;
   currentReward=state; coins.text=state==RewardState.Confirmed&&coinAmount>=0?"+"+Count(coinAmount):"—";xp.text=state==RewardState.Confirmed&&xpAmount>=0?"+"+Count(xpAmount):"—";
   rewardStatus.text=state==RewardState.Pending?"CONFIRMING REWARDS…":state==RewardState.Unavailable?"REWARDS NOT CONFIRMED":state==RewardState.NotApplicable?"NO REWARDS AVAILABLE": "REWARDS";return true;
  }
  IEnumerator Fade(){float t=0;overlay.alpha=0;while(t<fadeSeconds){t+=Time.unscaledDeltaTime;overlay.alpha=Mathf.Clamp01(t/fadeSeconds);yield return null;}Finish();fade=null;}
  void Finish(){Visible(true);Focus();}
  void Focus(){if(EventSystem.current)EventSystem.current.SetSelectedGameObject((hasNext?next:missionSelect).gameObject);}
  void Buttons(bool v){next.interactable=v&&hasNext;missionSelect.interactable=mainMenu.interactable=v;}
  public void Next()=>Request(onNextRequested,hasNext);public void SelectMission()=>Request(onMissionSelectRequested,true);public void MainMenu()=>Request(onMainMenuRequested,true);
  void Request(UnityEvent action,bool allowed){if(!shown||pending||!allowed||!overlay.interactable)return;pending=true;Buttons(false);status.text="LOADING…";try{action.Invoke();}catch(Exception e){Debug.LogException(e,this);NavigationFailed("Unable to continue. Try again.");}}
  public void NavigationFailed(string message){if(!shown||!pending)return;pending=false;Buttons(true);status.text=SafeText(message,"Unable to continue. Try again.");Focus();}
  public void ResetOverlay(){if(fade!=null){StopCoroutine(fade);fade=null;}if(shown){if(gameplayHud)gameplayHud.SetActive(hudWasActive);if(completionBlur)completionBlur.SetActive(blurWasActive);}shown=pending=false;attemptId=null;Visible(false);}
  void OnDestroy(){if(next)next.onClick.RemoveListener(Next);if(missionSelect)missionSelect.onClick.RemoveListener(SelectMission);if(mainMenu)mainMenu.onClick.RemoveListener(MainMenu);}
 }
}
