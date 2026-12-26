using System;
using SleepySailor.ColdStateUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SixPathStudios.DailyRewards
{
    public sealed class DailyRewardsView : MonoBehaviour
    {
        public Button backButton, claimButton;
        public TMP_Text balance, claimLabel, message;
        [Header("One entry per day")]
        public TMP_Text[] amounts, states, dayLabels;
        public ColdShape[] plates;
        public Graphic[] pictures;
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
            var service = DailyRewardsService.Instance; var data = service?.State;
            bool ready = service != null && service.IsReady, signedIn = service != null && service.IsSignedIn;
            balance.text = ready ? data.Balance.ToString("N0") : "0";
            // Yellow only when the server says there is something to claim.
            bool claim = service != null && service.CanClaim, retry = signedIn && !service.IsBusy && !ready;
            string label = !signedIn ? "SIGN IN TO CLAIM" : service.IsBusy ? "ONE MOMENT" : !ready ? "TRY AGAIN"
                : claim ? "CLAIM " + data.DailyCoins[data.CurrentDay - 1].ToString("N0") + " COINS"
                : "NEXT IN " + TimeSpan.FromSeconds(Math.Ceiling(service.SecondsUntilReset)).ToString(@"hh\:mm\:ss");
            claimLabel.text = label; claimButton.interactable = claim || retry;
            ColdTheme.PaintButton((ColdShape)claimButton.targetGraphic, claimLabel, claim);
            message.text = ready && string.IsNullOrEmpty(service.Message) ? "Miss a day and you keep your place." : !signedIn ? "Sign in to collect daily coins." : service.Message;
            for (int i = 0; i < 7; i++)
            {
                bool claimed = ready && i < data.ClaimedCount, today = claim && i == data.CurrentDay - 1;
                amounts[i].text = ready ? data.DailyCoins[i].ToString("N0") : ""; states[i].text = claimed ? "Claimed" : today ? "Today" : "";
                var color = claimed || !ready ? ColdTheme.Muted : ColdTheme.Text; amounts[i].color = states[i].color = dayLabels[i].color = color;
                plates[i].color = today ? new Color(ColdTheme.Text.r, ColdTheme.Text.g, ColdTheme.Text.b, .2f) : ColdTheme.Panel;
                pictures[i].color = claimed ? new Color(.5f, .5f, .5f, 1) : Color.white;
            }
        }
    }
}
