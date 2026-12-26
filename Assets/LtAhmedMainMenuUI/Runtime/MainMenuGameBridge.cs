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
                    ? account.Username : "Not signed in";
            view.SetCurrency((CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentCurrency
                : PlayerPrefs.GetInt("PlayerCurrency", 3000)).ToString("N0"));
            var playerXP = PlayFabPlayerXPService.Instance;
            if (view.playerRank != null)
            {
                bool signedIn = account != null && !string.IsNullOrEmpty(account.StorePlayerId);
                view.playerRank.text = !signedIn ? "Sign in to earn XP" : playerXP != null && playerXP.PlayerId == account.StorePlayerId && playerXP.XP.HasValue
                    ? playerXP.XP.Value.ToString("N0") + " XP" : account.RankText;
            }
            // No rank thresholds are approved, so a percentage bar would imply invented progress.
            if (view.xpFill != null) view.xpFill.enabled = false;
            var rewards = DailyRewardsService.Instance;
            bool ready = rewards != null && rewards.CanClaim;
            view.SetRewardAvailable(ready);
            var hint = view.rewardHint != null ? view.rewardHint : rewardHint;
            if (hint != null)
                hint.text = rewards == null || !rewards.IsSignedIn ? "Sign in to collect"
                    : !rewards.IsReady ? "Connecting" : ready ? "Day " + rewards.State.CurrentDay + ", " + rewards.State.DailyCoins[rewards.State.CurrentDay - 1] + " coins"
                    : "Next in " + System.TimeSpan.FromSeconds(rewards.SecondsUntilReset).ToString(@"hh\:mm\:ss");
        }

        public void ClaimReward()
        {
            if (controller == null || controller.CurrentPage != "Home" || controller.IsTransitioning || controller.IsDeparting) return;
            controller.OnAction("Rewards");
        }
    }
}
