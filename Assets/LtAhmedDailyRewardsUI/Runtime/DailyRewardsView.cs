using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SixPathStudios.DailyRewards
{
    public sealed class DailyRewardsView : MonoBehaviour
    {
        public Button backButton, claimButton;
        public TMP_Text balance, heading, currentDay, currentAmount, claimLabel, progress, message;
        public TMP_Text[] amounts, states, dayLabels;
        public Image[] frames, headers, bands;
        public GameObject[] checks;
        public Sprite defaultFrame, availableFrame, bonusFrame, defaultHeader, availableHeader, bonusHeader,
            defaultBand, availableBand;
        float nextRefresh;

        void OnEnable()
        {
            claimButton.onClick.AddListener(Claim);
            DailyRewardsService.Instance?.Refresh();
            Render();
        }
        void OnDisable() { claimButton.onClick.RemoveListener(Claim); }
        void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .2f;
            Render();
        }
        void Claim()
        {
            var service = DailyRewardsService.Instance;
            if (!claimButton.interactable || service == null || service.IsBusy) return;
            if (service.CanClaim) service.Claim(); else service.Refresh();
            Render();
        }
        public void Render()
        {
            var service = DailyRewardsService.Instance;
            var data = service?.State;
            bool ready = service != null && service.IsReady;
            balance.text = ready ? data.Balance.ToString("N0") : "—";
            heading.text = ready && !data.CanClaim ? "TODAY'S REWARD CLAIMED" : "TODAY'S REWARD";
            currentDay.text = ready ? "DAY " + data.CurrentDay : "DAILY REWARDS";
            currentAmount.text = ready ? data.DailyCoins[data.CurrentDay - 1].ToString("N0") : "—";
            progress.text = ready ? data.ClaimedCount + " / 7 REWARDS CLAIMED" : "7 DAY REWARD ROTATION";
            message.text = service == null ? "Sign in to PlayFab to collect daily rewards." : service.Message;
            if (ready && string.IsNullOrEmpty(message.text)) message.text = "Miss a day? Your progress stays.";
            claimButton.interactable = service != null && service.IsSignedIn && !service.IsBusy && (!ready || service.CanClaim);
            claimLabel.text = service == null || !service.IsSignedIn ? "SIGN IN TO CLAIM"
                : service.IsBusy ? "SYNCING…" : !ready ? "RETRY CONNECTION"
                : service.CanClaim ? "CLAIM REWARD" : "NEXT IN " + TimeSpan.FromSeconds(Math.Ceiling(service.SecondsUntilReset)).ToString(@"hh\:mm\:ss");
            for (int i = 0; i < 7; i++)
            {
                bool claimed = ready && i < data.ClaimedCount;
                bool available = ready && service.CanClaim && i == data.CurrentDay - 1;
                amounts[i].text = ready ? data.DailyCoins[i].ToString("N0") : "—";
                states[i].text = !ready ? "CONNECT TO VIEW" : claimed ? "CLAIMED" : available ? "AVAILABLE" : "UPCOMING";
                states[i].color = new Color32(244, 242, 235, 255);
                if (dayLabels != null && i < dayLabels.Length && dayLabels[i] != null)
                    dayLabels[i].color = available ? new Color32(18, 18, 14, 255) : new Color32(244, 242, 235, 255);
                frames[i].sprite = available ? availableFrame : i == 6 ? bonusFrame : defaultFrame;
                headers[i].sprite = available ? availableHeader : i == 6 ? bonusHeader : defaultHeader;
                bands[i].sprite = available ? availableBand : defaultBand;
                if (checks[i] != null) checks[i].SetActive(claimed);
            }
        }
    }
}
