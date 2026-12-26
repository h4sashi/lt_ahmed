using System;
using System.IO;
using SleepySailor.ColdStateUI;
using SleepySailor.ColdStateUI.EditorTools;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.MainMenuUI.Editor
{
    /// <summary>Builds the Cold State main menu from the measurements in layout.json.</summary>
    public static class MainMenuBuilder
    {
        const string Output = "Assets/LtAhmedMainMenuUI/Generated";
        public const string PrefabPath = Output + "/LtAhmedMainMenu.prefab";

        [MenuItem("Tools/Lt. Ahmed/Main Menu UI/Build Prefab and Atlas")]
        public static void Build() { BuildPrefab(); }

        public static GameObject BuildPrefab()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode before building the menu.");
            Directory.CreateDirectory(Output); ColdKitBuilder.Ensure();
            var root = new GameObject("LtAhmed Main Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(MainMenuView));
            try
            {
                var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
                UICanvasScaling.Configure(root.GetComponent<CanvasScaler>());
                var view = root.GetComponent<MainMenuView>(); view.visibility = root.GetComponent<CanvasGroup>();
                var frame = ColdPage.Frame(root.transform);
                var page = ColdPage.Add("02-main-menu", frame, ColdPage.Side.Auto, 0, 28);
                var reward = ColdPage.Add("02-main-menu", frame, ColdPage.Side.Auto, 40, 44);

                view.continueButton = view.firstButton = Bind(page, view, "CONTINUE Larynx Labyrinth", "Continue", 1);
                view.continueVisuals = view.continueButton.gameObject.AddComponent<CanvasGroup>();
                view.continueLabel = ColdPage.Room(page.Text("CONTINUE"), 392);
                view.continueHint = ColdPage.Room(page.Text("Larynx Labyrinth"), 380, 0, 24);
                Bind(page, view, "MISSIONS", "Missions", 2); Bind(page, view, "CHARACTER", "Character", 3); Bind(page, view, "SHOP", "Shop", 4);
                Bind(page, view, "Settings", "Settings", 7);

                // Mail has no server yet, so its place goes to the coins.
                Object.DestroyImmediate(page.Rect("Mail, 2 unread", "button").gameObject);
                foreach (var item in new[] { page.Rect("475", "text"), page.Rect("Coins", "image") }) item.anchoredPosition += new Vector2(92, 0);
                view.currencyBalance = ColdPage.Room(page.Text("475"), 160, 0, 24); view.currencyBalance.name = "currencyText";
                // Long balances grow to the left, taking the coin with them.
                view.currencyBalance.alignment = TextAlignmentOptions.MidlineRight; view.currencyBalance.rectTransform.anchoredPosition -= new Vector2(117, 0);
                var coin = page.Rect("Coins", "image"); coin.gameObject.AddComponent<ColdBeside>().label = view.currencyBalance;

                view.portrait = page.Rect("art", "image").GetComponent<RawImage>(); view.portrait.name = "Portrait";
                var behind = ColdUI.Shape(ColdUI.Rect(frame, "Portrait Plate", 96, 664, 72, 72), ColdShape.Kind.Box, 0, new Color(ColdTheme.Text.r, ColdTheme.Text.g, ColdTheme.Text.b, .12f));
                behind.transform.SetSiblingIndex(view.portrait.transform.GetSiblingIndex());
                view.playerName = ColdPage.Room(page.Text("shadow_7"), 330, 0, 24); view.playerRank = ColdPage.Room(page.Text("300 XP"), 330, 0, 24);

                // Two slim cards on the bottom edge, so nothing covers the people around the fire.
                Object.DestroyImmediate(page.Rect("Featured mission, Windpipe Surreal", "button").gameObject); Object.DestroyImmediate(reward.Rect("DAILY REWARD Day 4, 35 coins Claim", "button").gameObject);
                var quiet = new Color(ColdTheme.Ink.r, ColdTheme.Ink.g, ColdTheme.Ink.b, .62f);
                var featured = Small(frame, view, "Featured", 884, 392, 9, quiet);
                view.featuredPicture = ColdUI.Art(featured.transform, "Mission Picture", null, 0, 0, 126, 92);
                ColdUI.Text(featured.transform, "Kind", "Featured mission", 142, 13, 226, 30, 26, 500, ColdTheme.Muted);
                view.featuredTitle = ColdUI.Text(featured.transform, "Mission", "", 142, 43, 226, 38, 30, 800, ColdTheme.Text, true);
                var claim = Small(frame, view, "Reward", 1292, 332, 5, quiet);
                ColdUI.Art(claim.transform, "Coins", ColdUI.Kit.coinStack, 10, 12, 84, 68, true);
                ColdUI.Text(claim.transform, "Kind", "DAILY REWARD", 104, 11, 200, 36, 30, 800, ColdTheme.Text, true);
                view.rewardHint = ColdUI.Text(claim.transform, "Hint", "", 104, 47, 216, 32, 26, 500, ColdTheme.Muted);
                // A small mark in the corner says there is something to collect.
                view.rewardBadge = ColdUI.Shape(ColdUI.Rect(claim.transform, "Ready", 0, 0, 8, 92), ColdShape.Kind.Box, 0, ColdTheme.Yellow).gameObject;

                ColdPage.Link(view.continueButton, null, page.Button("MISSIONS"), null, featured);
                ColdPage.Link(page.Button("MISSIONS"), view.continueButton, page.Button("CHARACTER"), null, featured);
                ColdPage.Link(page.Button("CHARACTER"), page.Button("MISSIONS"), page.Button("SHOP"), null, claim);
                ColdPage.Link(page.Button("SHOP"), page.Button("CHARACTER"), null, null, claim);
                view.SetContinueAvailable(false); view.SetRewardAvailable(false);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); AssetDatabase.SaveAssets(); return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        static Button Small(Transform frame, MainMenuView view, string name, float x, float w, int action, Color color)
        {
            var button = ColdUI.Control(ColdUI.Plate(frame, name, x, 646, w, 92, color), null); UnityEventTools.AddIntPersistentListener(button.onClick, view.InvokeAction, action); return button;
        }
        static Button Bind(ColdPage page, MainMenuView view, string item, string name, int action)
        {
            var button = page.Button(item); UnityEventTools.AddIntPersistentListener(button.onClick, view.InvokeAction, action); button.name = name; return button;
        }
    }
}
