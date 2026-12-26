using System;
using SleepySailor.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI
{
    /// <summary>What the three shop tabs share: the lane, Back, the tabs, the balance, the main button and its note.</summary>
    public sealed class ColdShopPage
    {
        public RectTransform frame;
        public ColdLane lane;
        public Button back, main;
        public TMP_Text balance, note;
        static readonly string[] names = { "BUNDLES", "TAKEDOWNS", "WEAPONS" }, actions = { "ShopBundles", "Shop", "ShopWeapons" };
        static readonly float[] left = { 140, 320, 543 }, width = { 128, 171, 137 };
        readonly Button[] tabs = new Button[3];

        public static ColdShopPage Build(Transform root, Func<NewMenuManager> menu, Action buy)
        {
            var page = new ColdShopPage(); page.lane = ColdLane.Build(root); page.lane.room = new Vector2(76, 496);
            page.lane.output.gameObject.AddComponent<DeploymentPreviewGesture>().Initialize(page.lane.Rotate);
            var frame = page.frame = ColdUI.Frame(root, false); var kit = ColdUI.Kit;
            page.back = ColdUI.Icon(frame, "Back", kit?.back, 40, 24, () => menu()?.OnAction("Back"));
            for (int i = 0; i < 3; i++)
            {
                string action = actions[i];
                var hit = ColdUI.Shape(ColdUI.Rect(frame, "Tab" + names[i], left[i] - 14, 24, width[i] + 40, 88), ColdShape.Kind.Box, 0, Color.clear);
                var label = ColdUI.Text(hit.transform, "Label", names[i], 14, 20, width[i] + 24, 48, 40, 800, ColdTheme.Text, true);
                ColdUI.Bar(hit.transform, 16, 72, 69, ColdTheme.Yellow);
                page.tabs[i] = ColdUI.Control(hit, () => menu()?.OnAction(action)); page.tabs[i].targetGraphic = label;
            }
            page.balance = ColdUI.Text(frame, "WalletBalance", "", 1464, 48, 160, 41, 34, 700, ColdTheme.Text, false, TextAlignmentOptions.MidlineRight);
            ColdUI.Art(frame, "Coins", kit?.coin, 1533, 50, 36, 36, true).gameObject.AddComponent<ColdBeside>().label = page.balance;
            page.main = ColdUI.Button(frame, "BuyButton", 1216, 628, 408, 104, 46, true, buy);
            page.note = ColdUI.Text(frame, "Note", "", 924, 738, 700, 32, 26, 500, ColdTheme.Muted, false, TextAlignmentOptions.MidlineRight);
            return page;
        }
        public void Open(int tab)
        {
            for (int i = 0; i < 3; i++)
            {
                var label = tabs[i].GetComponentInChildren<TMP_Text>(); bool on = i == tab;
                label.color = on ? ColdTheme.Text : ColdTheme.Muted; if (ColdUI.Kit != null) label.font = ColdUI.Kit.Font(on ? 800 : 700, true);
                tabs[i].transform.Find("Bar").gameObject.SetActive(on);
            }
        }
        /// <summary>With tiles along the bottom the subject stands above them, a little smaller.</summary>
        public void Tiles(bool shown) { lane.most = shown ? .86f : 1; lane.floor = shown ? 612 : 0; }
        public void ShowBalance()
        {
            int coins = CurrencyManager.Instance != null ? CurrencyManager.Instance.CurrentCurrency : 0; balance.text = coins.ToString("N0");
        }
    }
}
