using System.IO;
using LtAhmed.MissionSelectUI;
using SleepySailor.ColdStateUI;
using SleepySailor.ColdStateUI.EditorTools;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LtAhmed.MissionSelectUI.Editor
{
    /// <summary>Builds the Cold State mission carousel from the measurements in layout.json.</summary>
    public static class MissionSelectPrefabBuilder
    {
        const string Objective = "Find out who the food in D-17 is for, th"; // Named by its first 40 letters in layout.json.
        const string Root = "Assets/LtAhmedMissionSelectUI/";

        [MenuItem("Tools/Lt. Ahmed/Build Mission Select Prefab")]
        public static void Build() => BuildPrefab();

        public static GameObject BuildPrefab()
        {
            ColdKitBuilder.Ensure();
            var root = new GameObject("MissionSelectCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.SetActive(false);
            try
            {
                var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
                UICanvasScaling.Configure(root.GetComponent<CanvasScaler>());
                var view = root.AddComponent<MissionSelectController>();

                // The pictures run past the page, to both edges of the screen.
                var carousel = ColdPage.Fill(root.transform, "Carousel"); carousel.offsetMin = new Vector2(-400, 0); carousel.offsetMax = new Vector2(400, 0);
                var frame = ColdPage.Frame(root.transform);
                var band = ColdUI.Rect(frame, "Band", 0, 136, 1688, 380); band.gameObject.AddComponent<ColdBand>().follow = carousel;
                view.scroll = carousel.gameObject.AddComponent<MissionSwipeScroll>(); view.scroll.vertical = false; view.scroll.inertia = false;
                view.scroll.movementType = ScrollRect.MovementType.Clamped; view.scroll.scrollSensitivity = 90;
                view.viewport = ColdPage.Fill(carousel, "Viewport"); var touch = view.viewport.gameObject.AddComponent<ColdShape>(); touch.Set(ColdShape.Kind.Box, 0); touch.color = Color.clear;
                view.content = ColdPage.Fill(view.viewport, "Content"); view.content.anchorMax = new Vector2(0, 1); view.content.pivot = new Vector2(0, .5f);
                view.scroll.viewport = view.viewport; view.scroll.content = view.content;
                view.stride = 914; view.cardWidth = 940; view.sideScale = .851f;

                var card = ColdUI.Rect(view.content, "Mission Picture", 0, 0, 940, 380);
                card.anchorMin = card.anchorMax = new Vector2(0, .5f); card.pivot = Vector2.one * .5f; card.anchoredPosition = Vector2.zero;
                view.cardTemplate = card.gameObject.AddComponent<MissionCardView>();
                var picture = card.gameObject.AddComponent<ColdArt>(); picture.Shape(ColdShape.Kind.Slant, 56); view.cardTemplate.picture = picture;
                view.cardTemplate.select = ColdUI.Control(picture, null); view.cardTemplate.select.navigation = new Navigation { mode = Navigation.Mode.None };
                card.gameObject.SetActive(false);

                var page = ColdPage.Add("03-missions", frame, ColdPage.Side.Auto, 6, 9);
                var heading = ColdPage.Add("03-missions", frame, ColdPage.Side.Auto, 0, 2); heading.Text("MISSIONS").name = "Heading";
                view.back = heading.Button("Back"); view.previous = page.Button("Previous mission"); view.next = page.Button("Next mission");
                var words = ColdPage.Fill(frame, "Selected Mission"); view.detail = words.gameObject.AddComponent<MissionCardView>();
                var detail = ColdPage.Add("03-missions", words, ColdPage.Side.Centre, 10, 15);
                view.detail.number = detail.Text("04"); view.detail.title = ColdPage.Room(detail.Text("LARYNX LABYRINTH"), 550, 0, 40);
                view.detail.objective = ColdPage.Room(detail.Text(Objective), 588, 84, 26);
                view.detail.objective.alignment = TextAlignmentOptions.TopLeft;
                view.detail.state = ColdPage.Room(detail.Text("First clear, 200 XP"), 274, 0, 26); view.detail.state.alignment = TextAlignmentOptions.Midline;
                view.detail.state.rectTransform.anchoredPosition = new Vector2(1010 - 844, view.detail.state.rectTransform.anchoredPosition.y);
                view.detail.deploy = detail.Button("DEPLOY"); view.detail.actionLabel = ColdPage.Label(view.detail.deploy);
                view.message = ColdPage.NewText(frame, "Message", "", 380, 722, 930, 36, 28, 500, ColdTheme.Hex("#FF5A3C"));
                var notice = view.message.rectTransform; notice.anchorMin = notice.anchorMax = new Vector2(.5f, 1); notice.anchoredPosition -= new Vector2(844, 0);
                root.AddComponent<MissionSelectScreen>(); root.SetActive(true);
                Directory.CreateDirectory(Root + "Resources"); string path = Root + "Resources/LtAhmedMissionSelect.prefab";
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path); AssetDatabase.SaveAssets(); return prefab;
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
