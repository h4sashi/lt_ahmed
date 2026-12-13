using SixPathStudios.DailyRewards;
using LtAhmed.Progression;
using TMPro;
using UnityEngine;

namespace SixPathStudios.MainMenuUI
{
    // Keeps the imported presentation connected to the existing account, wallet and daily reward service.
    public sealed class MainMenuGameBridge : MonoBehaviour
    {
        public MainMenuView view;
        public NewMenuManager controller;
        public TMP_Text accountName, rewardHint;
        public Rewarder rewarder;
        float nextRefresh;

        void Start()
        {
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
            var account = PlayFabManager.Instance;
            if (view.playerName != null)
                view.playerName.text = account != null && !string.IsNullOrEmpty(account.StorePlayerId)
                    ? account.Username : "NOT SIGNED IN";
            view.SetCurrency((CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentCurrency
                : PlayerPrefs.GetInt("PlayerCurrency", 3000)).ToString("N0"));
            var playerXP = PlayFabPlayerXPService.Instance;
            if (view.playerRank != null)
            {
                string rank = account != null && !string.IsNullOrEmpty(account.StorePlayerId)
                    ? account.RankText : "SIGN IN TO VIEW RANK";
                view.playerRank.text = account != null && playerXP != null && playerXP.PlayerId == account.StorePlayerId && playerXP.XP.HasValue
                    ? rank + "  •  " + playerXP.XP.Value.ToString("N0") + " XP" : rank;
            }
            // No rank thresholds are approved, so a percentage bar would imply invented progress.
            if (view.xpFill != null) view.xpFill.enabled = false;
            var rewards = DailyRewardsService.Instance;
            bool ready = rewards != null && rewards.CanClaim;
            view.SetRewardAvailable(ready);
            if (rewardHint != null)
                rewardHint.text = rewards == null || !rewards.IsSignedIn ? "SIGN IN FOR DAILY REWARDS"
                    : !rewards.IsReady ? "CONNECTING TO REWARDS" : ready ? "CLAIM YOUR REWARDS"
                    : "NEXT REWARD IN " + System.TimeSpan.FromSeconds(rewards.SecondsUntilReset).ToString(@"hh\:mm\:ss");
        }

        public void ClaimReward()
        {
            if (controller == null || controller.CurrentPage != "Home" || controller.IsTransitioning || controller.IsDeparting) return;
            controller.OnAction("Rewards");
        }
    }
}
