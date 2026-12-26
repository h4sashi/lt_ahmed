using System.IO;
using SleepySailor.ColdStateUI;
using SleepySailor.ColdStateUI.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LtAhmed.MissionFailedUI.Editor
{
    public static class MissionFailedPrefabBuilder
    {
        public const string PrefabPath = "Assets/LtAhmedMissionFailedUI/Resources/LtAhmedMissionFailed.prefab";

        [MenuItem("Tools/Lt. Ahmed/Build Mission Failed Prefab")]
        public static void Build() => BuildPrefab();

        public static GameObject BuildPrefab()
        {
            ColdPage.Prepare();
            var root = new GameObject("MissionFailedCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 300;
                UICanvasScaling.Configure(root.GetComponent<CanvasScaler>());
                var view = root.AddComponent<MissionFailedController>();
                var overlay = ColdPage.Fill(root.transform, "Overlay");
                view.overlay = overlay.gameObject.AddComponent<CanvasGroup>();
                view.overlay.alpha = 0; view.overlay.interactable = view.overlay.blocksRaycasts = false;
                // The failure camera keeps playing behind this, so the shade is what makes the text readable.
                ColdPage.Shade(overlay, "Dimmer", new Color32(16, 15, 14, 176), true);
                var fade = ColdPage.Fill(overlay, "Edge Fade").gameObject.AddComponent<ColdFade>();
                fade.color = new Color32(16, 15, 14, 190); fade.raycastTarget = false;
                view.safeArea = ColdPage.Frame(overlay, 1240);

                var page = ColdPage.Add("16-mission-failed", view.safeArea, ColdPage.Side.Left);
                view.reason = ColdPage.Room(page.Text("Operative killed in action"), 1040, 100);
                view.reason.alignment = TMPro.TextAlignmentOptions.TopLeft;
                view.retry = page.Button("RETRY"); view.loadout = page.Button("CHANGE LOADOUT"); view.mainMenu = page.Button("MAIN MENU");
                view.status = ColdPage.NewText(view.safeArea, "Status", "", 100, 680, 1040, 44, 30, 500, ColdTheme.Muted);
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); AssetDatabase.SaveAssets();
                Debug.Log("Mission Failed prefab: " + PrefabPath); return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
