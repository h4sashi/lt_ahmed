using System.IO;
using SleepySailor.ColdStateUI;
using SleepySailor.ColdStateUI.EditorTools;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LtAhmed.MissionCompleteUI.Editor
{
    public static class MissionCompletePrefabBuilder
    {
        const string PrefabPath = "Assets/LtAhmedMissionCompleteUI/Resources/LtAhmedMissionComplete.prefab";

        [MenuItem("Tools/Lt. Ahmed/Build Mission Complete Prefab")]
        public static void Build() => BuildPrefab();

        public static GameObject BuildPrefab()
        {
            ColdPage.Prepare();
            var root = new GameObject("MissionCompleteCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
                UICanvasScaling.Configure(root.GetComponent<CanvasScaler>());
                var view = root.AddComponent<MissionCompleteController>();
                var overlay = ColdPage.Fill(root.transform, "Overlay");
                view.overlay = overlay.gameObject.AddComponent<CanvasGroup>();
                view.overlay.alpha = 0; view.overlay.interactable = view.overlay.blocksRaycasts = false;
                ColdPage.Shade(overlay, "Backing", ColdTheme.Ink, true);
                ColdPage.Still(overlay, "still-02.jpg"); // The campfire, until its live scene is built.
                var fade = ColdPage.Fill(overlay, "Edge Fade").gameObject.AddComponent<ColdFade>();
                fade.color = new Color32(16, 15, 14, 240); fade.raycastTarget = false;
                view.safeArea = ColdPage.Frame(overlay, 1240);

                var page = ColdPage.Add("15-mission-complete", view.safeArea, ColdPage.Side.Left);
                view.missionName = ColdPage.Room(page.Text("Larynx Labyrinth"), 900);
                view.eliminations = ColdPage.Room(page.Text("8"), 170); view.detections = ColdPage.Room(page.Text("0"), 220);
                view.elapsed = ColdPage.Room(page.Text("11:42"), 210); view.coins = ColdPage.Room(page.Text("60"), 200);
                view.coinsColumn = Column(view.safeArea, "Coins", 747, view.coins.rectTransform, page.Text("Coins found").rectTransform);
                view.xpColumn = Column(view.safeArea, "XP", 960);
                view.xp = ColdPage.NewText(view.xpColumn, "Value", "—", 0, 0, 200, 107, 84, 700, ColdTheme.Text);
                view.rewardStatus = ColdPage.NewText(view.xpColumn, "Label", "XP earned", 0, 99, 260, 42, 30, 500, ColdTheme.Muted);
                ColdPage.Room(view.xp, 200);
                // Mastery results and save messages: up to three short lines between the numbers and the buttons.
                view.status = ColdPage.NewText(view.safeArea, "Status", "", 100, 484, 1100, 104, 26, 500, ColdTheme.Muted);
                ColdPage.Room(view.status, 1100, 104, 18);

                view.next = page.Button("NEXT MISSION"); view.missionSelect = page.Button("MISSIONS"); view.mainMenu = page.Button("MAIN MENU");
                ColdPage.Link(view.next, null, null, null, view.missionSelect);
                ColdPage.Link(view.missionSelect, null, null, view.next, view.mainMenu);
                ColdPage.Link(view.mainMenu, null, null, view.next, null);
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); AssetDatabase.SaveAssets();
                Debug.Log("Mission Complete prefab: " + PrefabPath); return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }

        static RectTransform Column(Transform frame, string name, float x, params RectTransform[] contents)
        {
            var column = ColdScreenBuilder.Child(frame, name); ColdTheme.Place(column, x, 330, 260, 141);
            foreach (var item in contents) { var at = item.anchoredPosition; item.SetParent(column, false); item.anchoredPosition = at - new Vector2(x, -330); }
            return column;
        }
    }
}
