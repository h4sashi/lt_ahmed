using Gley.DailyRewards;
using Gley.DailyRewards.Internal;
using TMPro;
using UnityEngine;

namespace SixPathStudios.MainMenuUI
{
    // Keeps the imported presentation connected to the existing account, wallet and reward timer.
    public sealed class MainMenuGameBridge : MonoBehaviour
    {
        public MainMenuView view;
        public NewMenuManager controller;
        public TMP_Text accountName, rewardHint;
        public Rewarder rewarder;
        bool rewardInitialized;
        float nextRefresh;

        void Start()
        {
            if (rewarder != null)
                TimerButtonManager.Instance.Initialize(TimerButtonIDs.RewardButton,
                    (remaining, interactable, complete) => rewardInitialized = true);
            RefreshData();
        }

        void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .3f;
            RefreshData();
        }

        void RefreshData()
        {
            if (view == null) return;
            if (view.playerName != null)
                view.playerName.text = accountName != null && !string.IsNullOrWhiteSpace(accountName.text) && accountName.text != "UNKNOWN"
                    ? accountName.text : "LT. AHMED";
            view.SetCurrency((CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentCurrency
                : PlayerPrefs.GetInt("PlayerCurrency", 3000)).ToString("N0"));
            bool ready = rewardInitialized && TimerButtonManager.Instance.TimeExpired(TimerButtonIDs.RewardButton);
            view.SetRewardAvailable(ready);
            if (rewardHint != null)
                rewardHint.text = !rewardInitialized ? "REWARDS UNAVAILABLE" : ready ? "CLAIM YOUR REWARDS"
                    : "AVAILABLE IN " + TimerButtonManager.Instance.GetRemainingTime(TimerButtonIDs.RewardButton);
        }

        public void ClaimReward()
        {
            if (controller == null || controller.CurrentPage != "Home" || controller.IsTransitioning || controller.IsDeparting) return;
            if (!rewardInitialized || CurrencyManager.Instance == null)
            {
                controller.ShowNotice("DAILY REWARD", "Rewards are currently unavailable.");
                return;
            }
            // The existing Rewarder receives this callback and credits the wallet once.
            TimerButtonManager.Instance.ButtonClicked(TimerButtonIDs.RewardButton, claimed =>
            {
                TimerButtonManager.Instance.Initialize(TimerButtonIDs.RewardButton, null);
                RefreshData();
                controller.ShowNotice("DAILY REWARD", claimed ? rewarder.reward + " coins added to your balance."
                    : "Your next reward is available in " + TimerButtonManager.Instance.GetRemainingTime(TimerButtonIDs.RewardButton) + ".");
            });
        }
    }
}
