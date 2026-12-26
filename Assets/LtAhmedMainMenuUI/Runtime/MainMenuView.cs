using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SixPathStudios.MainMenuUI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class MainMenuView : MonoBehaviour
    {
        [Serializable] public sealed class IntEvent : UnityEvent<int> { }
        public CanvasGroup visibility, continueVisuals;
        [Header("Cold State design")]
        public TMP_Text continueLabel, rewardHint;
        public RawImage portrait;
        public SleepySailor.ColdStateUI.ColdArt featuredPicture;
        [Header("Shared")]
        public Button firstButton, continueButton;
        public TMP_Text playerName, playerRank, currencyBalance, continueHint, featuredTitle, featuredDescription;
        public Image avatar, xpFill, featuredArt, optionalBackground;
        public Image[] pageIndicators;
        public GameObject rewardBadge;
        public bool startVisible=true;
        [Tooltip("Enable only after your save system confirms a resumable game.")]
        public bool hasContinue;
        [Tooltip("Display only; reward claiming and validation belong to your game.")]
        public bool rewardAvailable;
        public UnityEvent newGameRequested=new UnityEvent();
        public UnityEvent continueRequested=new UnityEvent();
        public UnityEvent missionsRequested=new UnityEvent();
        public UnityEvent characterRequested=new UnityEvent();
        public UnityEvent shopRequested=new UnityEvent();
        public UnityEvent rewardRequested=new UnityEvent();
        public UnityEvent challengesRequested=new UnityEvent();
        public UnityEvent settingsRequested=new UnityEvent();
        public UnityEvent friendsRequested=new UnityEvent();
        public UnityEvent featuredRequested=new UnityEvent();
        public IntEvent featuredPageRequested=new IntEvent();
        public bool IsVisible { get; private set; }
        private bool initialized;
        private void Awake(){Initialize();}
        private void Initialize()
        {
            if(initialized)return;initialized=true;
            if(visibility==null)visibility=GetComponent<CanvasGroup>();
            SetVisible(startVisible);SetContinueAvailable(hasContinue);SetRewardAvailable(rewardAvailable);
        }
        public void Show(){Initialize();SetVisible(true);}
        public void Hide(){Initialize();SetVisible(false);}
        public void FocusFirst(){if(IsVisible && firstButton!=null)firstButton.Select();}
        private void SetVisible(bool value)
        {
            IsVisible=value;
            if(!value && EventSystem.current!=null){var selected=EventSystem.current.currentSelectedGameObject;if(selected!=null && selected.transform.IsChildOf(transform))EventSystem.current.SetSelectedGameObject(null);}
            if(visibility==null)return;
            visibility.alpha=value?1:0;visibility.interactable=value;visibility.blocksRaycasts=value;
        }
        public void SetProfile(string displayName,string rankText,float xp01,Sprite portrait=null)
        {
            if(playerName!=null)playerName.text=displayName??string.Empty;
            if(playerRank!=null)playerRank.text=rankText??string.Empty;
            if(xpFill!=null)xpFill.fillAmount=Mathf.Clamp01(xp01);
            if(avatar!=null && portrait!=null)avatar.sprite=portrait;
        }
        public void SetCurrency(string formattedBalance){if(currencyBalance!=null)currencyBalance.text=formattedBalance??string.Empty;}
        public void SetContinueAvailable(bool value){hasContinue=value;if(continueButton!=null)continueButton.interactable=value;if(continueVisuals!=null)continueVisuals.alpha=value?1f:.45f;}
        public void SetContinueTitle(string value){if(continueLabel!=null)continueLabel.text=value??string.Empty;}
        public void SetPortrait(Texture value){if(portrait==null)return;portrait.texture=value;portrait.enabled=value!=null;}
        public void SetContinueLabel(string value){if(continueHint!=null)continueHint.text=value??string.Empty;}
        public void SetRewardAvailable(bool value){rewardAvailable=value;if(rewardBadge!=null)rewardBadge.SetActive(value);}
        public void SetStaticBackground(bool value){if(optionalBackground!=null)optionalBackground.enabled=value;}
        public void SetFeatured(string title,string description,Sprite artwork,int page)
        {
            if(featuredTitle!=null)featuredTitle.text=title??string.Empty;
            if(featuredDescription!=null)featuredDescription.text=description??string.Empty;
            if(featuredArt!=null && artwork!=null)featuredArt.sprite=artwork;
            if(featuredPicture!=null){featuredPicture.Set(artwork);featuredPicture.enabled=artwork!=null;}
            if(pageIndicators==null)return;
            for(int i=0;i<pageIndicators.Length;i++)if(pageIndicators[i]!=null)pageIndicators[i].color=i==page?new Color32(255,224,0,255):new Color32(102,102,102,255);
        }
        // Persistent integer bindings are assigned by MainMenuBuilder.
        public void InvokeAction(int action)
        {
            if(!IsVisible || visibility == null || !visibility.interactable)return;
            switch(action)
            {
                case 0:newGameRequested.Invoke();break;
                case 1:if(hasContinue)continueRequested.Invoke();break;
                case 2:missionsRequested.Invoke();break;
                case 3:characterRequested.Invoke();break;
                case 4:shopRequested.Invoke();break;
                case 5:rewardRequested.Invoke();break;
                case 6:challengesRequested.Invoke();break;
                case 7:settingsRequested.Invoke();break;
                case 8:friendsRequested.Invoke();break;
                case 9:featuredRequested.Invoke();break;
                default:if(action>=10 && action<=13)featuredPageRequested.Invoke(action-10);break;
            }
        }
    }
}
