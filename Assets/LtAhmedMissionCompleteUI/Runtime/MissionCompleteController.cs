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
  bool savePending; string nextLabel, nextSubtitleLabel; TMP_Text nextSubtitle;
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
   currentReward=RewardState.NotApplicable; UpdateRewards(attemptId,r.rewardState,r.coins,r.xp);
   DisplayCollectedCoins(r.collectedCoins); status.text=""; Buttons(true);
   if(gameplayHud){hudWasActive=gameplayHud.activeSelf;gameplayHud.SetActive(false);} if(completionBlur){blurWasActive=completionBlur.activeSelf;completionBlur.SetActive(true);}
   overlay.blocksRaycasts=true;overlay.interactable=false;if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
   if(reducedMotion||fadeSeconds<=0)Finish();else fade=StartCoroutine(Fade());if(!savePending)onCompleted.Invoke();return true;
  }
  void DisplayCollectedCoins(int amount){
   bool collected=amount>=0; var row=coins.transform.parent;
   foreach(string name in new[]{"XpIcon","XP","XPLabel","Divider"}){var child=row.Find(name);if(child)child.gameObject.SetActive(!collected);}
   var label=row.Find("CoinsLabel").GetComponent<TMP_Text>();label.text=collected?"COINS COLLECTED":"COINS";
   label.rectTransform.sizeDelta=new Vector2(collected?430:150,40);
   coins.rectTransform.sizeDelta=new Vector2(collected?430:150,75);
   if(collected){coins.text=Count(amount);rewardStatus.text="FIELD COLLECTION";}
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
  void Focus(){if(EventSystem.current)EventSystem.current.SetSelectedGameObject(((hasNext||savePending)?next:missionSelect).gameObject);}
  void Buttons(bool v){
   next.gameObject.SetActive(hasNext || savePending);
   next.interactable=v&&(hasNext || savePending);missionSelect.interactable=v&&!savePending;mainMenu.interactable=v;
   var n=missionSelect.navigation;n.selectOnUp=hasNext?next:mainMenu;missionSelect.navigation=n;
   n=mainMenu.navigation;n.selectOnDown=hasNext?next:missionSelect;mainMenu.navigation=n;
   n=next.navigation;n.selectOnUp=mainMenu;next.navigation=n;
  }
  public void Next()=>Request(savePending?onRetrySaveRequested:onNextRequested,hasNext||savePending);public void SelectMission()=>Request(onMissionSelectRequested,!savePending);public void MainMenu()=>Request(onMainMenuRequested,true);
  void Request(UnityEvent action,bool allowed){if(!shown||pending||!allowed||!overlay.interactable)return;pending=true;Buttons(false);status.text="LOADING…";try{action.Invoke();}catch(Exception e){Debug.LogException(e,this);NavigationFailed("Unable to continue. Try again.");}}
  public void NavigationFailed(string message){if(!shown||!pending)return;pending=false;Buttons(true);status.text=SafeText(message,"Unable to continue. Try again.");Focus();}
  public void SetStatus(string message){status.text=message;}
  public void ShowSaveError(Result r,string message){
   savePending=true;
   if(!shown)Show(r);
   pending=false;
   var label=next.GetComponentInChildren<TMP_Text>(true);
   if(label){if(nextLabel==null)nextLabel=label.text;label.text="RETRY SAVE";}
   foreach(var text in next.GetComponentsInChildren<TMP_Text>(true))
    if(text!=label && text.text.Contains("NEXT MISSION")){nextSubtitle=text;nextSubtitleLabel=text.text;text.text="SAVE MISSION RESULT";break;}
   status.text=message;Buttons(true);
  }
  public void ConfirmSaved(Result r){
   if(!shown||!savePending||r==null||r.attemptId!=attemptId)return;
   savePending=false;pending=false;hasNext=r.hasNextMission;
   var label=next.GetComponentInChildren<TMP_Text>(true);if(label&&nextLabel!=null)label.text=nextLabel;
   if(nextSubtitle)nextSubtitle.text=nextSubtitleLabel;
   status.text="RESULT SAVED";Buttons(true);Focus();onCompleted.Invoke();
  }
  public void ResetOverlay(){if(nextLabel!=null){var label=next.GetComponentInChildren<TMP_Text>(true);if(label)label.text=nextLabel;}if(nextSubtitle)nextSubtitle.text=nextSubtitleLabel;if(fade!=null){StopCoroutine(fade);fade=null;}if(shown){if(gameplayHud)gameplayHud.SetActive(hudWasActive);if(completionBlur)completionBlur.SetActive(blurWasActive);}shown=pending=savePending=false;attemptId=null;Visible(false);}
  void OnDestroy(){if(next)next.onClick.RemoveListener(Next);if(missionSelect)missionSelect.onClick.RemoveListener(SelectMission);if(mainMenu)mainMenu.onClick.RemoveListener(MainMenu);}
 }
}
