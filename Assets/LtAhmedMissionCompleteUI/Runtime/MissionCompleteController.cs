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
   public int collectedCoins = -1;
  }
  public CanvasGroup overlay; public RectTransform safeArea;
  public TMP_Text missionName, objective, eliminations, detections, elapsed, coins, xp, rewardStatus, status;
  public Image thumbnail; public Button next, missionSelect, mainMenu;
  public GameObject gameplayHud, completionBlur;
  public UnityEvent onCompleted = new UnityEvent(), onNextRequested = new UnityEvent(), onMissionSelectRequested = new UnityEvent(), onMainMenuRequested = new UnityEvent();
  public UnityEvent onRetrySaveRequested = new UnityEvent();
  [Tooltip("Coins show when the mission reports them; XP shows when the mission earns it.")]
  public RectTransform coinsColumn, xpColumn;
  const float FourthColumn = 747, FifthColumn = 960;
  bool savePending; long collected = -1;
  public bool reducedMotion; [Min(0)] public float fadeSeconds = .22f;
  bool shown, pending, hasNext, hudWasActive, blurWasActive; string attemptId; Coroutine fade;
  RewardState currentReward;
  public bool IsShown => shown;
  void Awake(){ next.onClick.AddListener(Next); missionSelect.onClick.AddListener(SelectMission); mainMenu.onClick.AddListener(MainMenu); Visible(false); }
  void Visible(bool v){overlay.alpha=v?1:0;overlay.interactable=v;overlay.blocksRaycasts=v;}
  static string Count(long n)=>n<0?"—":n.ToString("N0");
  static string TimeLabel(int s)=>s<0?"—":$"{s/60:00}:{s%60:00}";
  static string SafeText(string s,string fallback)=>string.IsNullOrWhiteSpace(s)?fallback:s;
  // Only call after the authoritative mission lifecycle commits success.
  public bool Show(Result r){
   if(shown || r==null || string.IsNullOrWhiteSpace(r.attemptId))return false;
   shown=true; pending=false; attemptId=r.attemptId; hasNext=r.hasNextMission;
   missionName.text=SafeText(r.missionName,"Current operation"); if(objective)objective.text=SafeText(r.objective,"Objective completed.");
   if(thumbnail){thumbnail.sprite=r.thumbnail;thumbnail.enabled=r.thumbnail!=null;}
   eliminations.text=Count(r.eliminations); detections.text=Count(r.detections); elapsed.text=TimeLabel(r.elapsedSeconds);
   collected=r.collectedCoins; currentReward=RewardState.NotApplicable; UpdateRewards(attemptId,r.rewardState,r.coins,r.xp);
   status.text=""; Buttons(true);
   if(gameplayHud){hudWasActive=gameplayHud.activeSelf;gameplayHud.SetActive(false);} if(completionBlur){blurWasActive=completionBlur.activeSelf;completionBlur.SetActive(true);}
   overlay.blocksRaycasts=true;overlay.interactable=false;if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
   if(reducedMotion||fadeSeconds<=0)Finish();else fade=StartCoroutine(Fade());if(!savePending)onCompleted.Invoke();return true;
  }
  // Presentation only. Caller verifies receipt identity and server authorization before invoking.
  public bool UpdateRewards(string id,RewardState state,long coinAmount,long xpAmount){
   if(!shown||!string.Equals(attemptId,id,StringComparison.Ordinal))return false;
   if(currentReward==RewardState.Confirmed)return false;
   currentReward=state; bool waiting=state==RewardState.Pending||savePending;
   long found=collected>=0?collected:state==RewardState.Confirmed?coinAmount:-1;
   coins.text=found<0?"—":waiting?"Saving":Count(found);
   xp.text=waiting?"Saving":state==RewardState.Confirmed&&xpAmount>=0?Count(xpAmount):"—";
   rewardStatus.text=state==RewardState.Unavailable?"XP not confirmed":state==RewardState.NotApplicable?"NO REWARDS AVAILABLE":"XP earned";
   if(coinsColumn)coinsColumn.gameObject.SetActive(found>=0);
   if(xpColumn){xpColumn.gameObject.SetActive(state!=RewardState.NotApplicable);var p=xpColumn.anchoredPosition;p.x=found>=0?FifthColumn:FourthColumn;xpColumn.anchoredPosition=p;}
   return true;
  }
  IEnumerator Fade(){float t=0;overlay.alpha=0;while(t<fadeSeconds){t+=Time.unscaledDeltaTime;overlay.alpha=Mathf.Clamp01(t/fadeSeconds);yield return null;}Finish();fade=null;}
  void Finish(){Visible(true);Focus();}
  void Focus(){if(EventSystem.current)EventSystem.current.SetSelectedGameObject(next.gameObject);}
  // One yellow plate, always there: the next mission, the mission list after the last one, or saving again.
  void Buttons(bool v){
   next.transform.Find("Label").GetComponent<TMP_Text>().text=savePending?"TRY AGAIN":hasNext?"NEXT MISSION":"MISSIONS";
   next.interactable=v; missionSelect.gameObject.SetActive(hasNext||savePending); missionSelect.interactable=v&&!savePending; mainMenu.interactable=v;
  }
  public void Next(){if(savePending)Request(onRetrySaveRequested,true);else if(hasNext)Request(onNextRequested,true);else SelectMission();}
  public void SelectMission()=>Request(onMissionSelectRequested,!savePending);public void MainMenu()=>Request(onMainMenuRequested,true);
  void Request(UnityEvent action,bool allowed){if(!shown||pending||!allowed||!overlay.interactable)return;pending=true;Buttons(false);status.text="Loading";try{action.Invoke();}catch(Exception e){Debug.LogException(e,this);NavigationFailed("Unable to continue. Try again.");}}
  public void NavigationFailed(string message){if(!shown||!pending)return;pending=false;Buttons(true);status.text=SafeText(message,"Unable to continue. Try again.");Focus();}
  public void SetStatus(string message){status.text=message;}
  public void ShowSaveError(Result r,string message){
   savePending=true;
   if(!shown)Show(r);
   pending=false;
   status.text=message;Buttons(true);
  }
  public void ConfirmSaved(Result r){
   if(!shown||!savePending||r==null||r.attemptId!=attemptId)return;
   savePending=false;pending=false;hasNext=r.hasNextMission;
   collected=r.collectedCoins; currentReward=RewardState.NotApplicable; UpdateRewards(attemptId,r.rewardState,r.coins,r.xp);
   status.text="Result saved";Buttons(true);Focus();onCompleted.Invoke();
  }
  public void ResetOverlay(){if(fade!=null){StopCoroutine(fade);fade=null;}if(shown){if(gameplayHud)gameplayHud.SetActive(hudWasActive);if(completionBlur)completionBlur.SetActive(blurWasActive);}shown=pending=savePending=false;attemptId=null;Visible(false);}
  void OnDestroy(){if(next)next.onClick.RemoveListener(Next);if(missionSelect)missionSelect.onClick.RemoveListener(SelectMission);if(mainMenu)mainMenu.onClick.RemoveListener(MainMenu);}
 }
}
