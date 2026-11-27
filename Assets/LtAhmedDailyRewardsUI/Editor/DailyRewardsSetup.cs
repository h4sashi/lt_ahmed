using System;
using System.Collections.Generic;
using System.IO;
using SixPathStudios.DailyRewards;
using SixPathStudios.MainMenuUI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class DailyRewardsSetup
{
    const string Root = "Assets/LtAhmedDailyRewardsUI";
    const string Requests = "Library/DailyRewards";
    public const string PrefabPath = Root + "/Generated/LtAhmedDailyRewards.prefab";
    [Serializable] sealed class Layout { public int referenceWidth, referenceHeight; public Element[] elements; }
    [Serializable] sealed class Element
    {
        public string name, kind, sprite, text, color, font;
        public float x, y, w, h, size;
        public bool sliced;
    }
    static DailyRewardsSetup() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(Requests + "/Install.request")) return;
        File.Delete(Requests + "/Install.request");
        try { Install(); File.WriteAllText(Requests + "/Install.txt", "PASS: Daily rewards installed and wired in Game_Menu.\n"); }
        catch (Exception error) { File.WriteAllText(Requests + "/Install.txt", error.ToString()); Debug.LogException(error); }
    }

    [MenuItem("Tools/Lt. Ahmed/Daily Rewards/Install in Game Menu")]
    public static void Install()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/Scenes/Game_Menu.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open Game_Menu outside Play mode before installing rewards.");
        var controller = Object.FindFirstObjectByType<NewMenuManager>();
        if (controller == null) throw new InvalidOperationException("Missing main menu controller.");
        var data = new SerializedObject(controller);
        var old = data.FindProperty("rewardsView").objectReferenceValue as DailyRewardsView;
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var prefab = BuildPrefab();
        var page = (GameObject)PrefabUtility.InstantiatePrefab(prefab, controller.transform);
        Undo.RegisterCreatedObjectUndo(page, "Install daily rewards");
        NewMenuManager.Stretch((RectTransform)page.transform);
        var view = page.GetComponent<DailyRewardsView>();
        UnityEventTools.AddPersistentListener(view.backButton.onClick, controller.BackToOperations);
        PrefabUtility.RecordPrefabInstancePropertyModifications(view.backButton);
        data.Update(); data.FindProperty("rewardsView").objectReferenceValue = view; data.ApplyModifiedProperties();
        page.SetActive(false);
        PrefabUtility.RecordPrefabInstancePropertyModifications(page);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Tools/Lt. Ahmed/Daily Rewards/Build Prefab")]
    public static void Build() { BuildPrefab(); }

    public static GameObject BuildPrefab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
        Directory.CreateDirectory(Root + "/Generated"); AssetDatabase.Refresh();
        var layout = JsonUtility.FromJson<Layout>(File.ReadAllText(Root + "/Data/LayoutReference.json"));
        var bold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/LtAhmedPauseUI/Generated/BarlowCondensed-ExtraBold SDF.asset");
        var regular = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/LtAhmedPauseUI/Generated/BarlowCondensed-Medium SDF.asset");
        if (bold == null || regular == null) throw new InvalidOperationException("Missing shared Barlow fonts.");
        var root = new GameObject("Daily Rewards", typeof(RectTransform));
        root.SetActive(false);
        try
        {
            var background = root.AddComponent<Image>(); background.color = new Color32(17, 21, 19, 255);
            var safe = Rect("Fit", root.transform, 0, 0, 1, 1); NewMenuManager.Stretch(safe);
            var fit = safe.gameObject.AddComponent<MainMenuSafeArea>(); fit.useScreenSafeArea = false;
            fit.referenceSize = new Vector2(layout.referenceWidth, layout.referenceHeight);
            var design = Rect("Design", safe, 0, 0, layout.referenceWidth, layout.referenceHeight);
            design.anchorMin = design.anchorMax = design.pivot = new Vector2(.5f, .5f); design.anchoredPosition = Vector2.zero;
            fit.designRoot = design;
            var nodes = new Dictionary<string, RectTransform>();
            foreach (var item in layout.elements)
            {
                var rect = Rect(item.name, design, item.x, item.y, item.w, item.h); nodes.Add(item.name, rect);
                ColorUtility.TryParseHtmlString(item.color, out var color);
                if (item.kind == "text")
                {
                    var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
                    label.text = item.text; label.font = item.font.Contains("Medium") ? regular : bold;
                    label.fontSize = item.size; label.enableAutoSizing = true;
                    label.fontSizeMin = item.size * .45f; label.fontSizeMax = item.size;
                    label.color = color; label.raycastTarget = false; label.alignment = TextAlignmentOptions.MidlineLeft;
                    label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Ellipsis;
                }
                else
                {
                    var image = rect.gameObject.AddComponent<Image>(); image.sprite = Sprite(item.sprite);
                    image.color = color; image.type = item.sliced ? Image.Type.Sliced : Image.Type.Simple;
                    image.preserveAspect = item.sprite.StartsWith("coin_") || item.sprite.StartsWith("icon_");
                    image.raycastTarget = item.name == "ClaimButton" || item.name == "BackButton";
                    if (image.raycastTarget)
                    {
                        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
                        var colors = button.colors; colors.disabledColor = new Color(.45f, .45f, .45f, 1); button.colors = colors;
                    }
                }
            }
            var view = root.AddComponent<DailyRewardsView>();
            view.backButton = nodes["BackButton"].GetComponent<Button>(); view.claimButton = nodes["ClaimButton"].GetComponent<Button>();
            view.balance = Label(nodes, "Balance"); view.heading = Label(nodes, "CurrentHeading");
            view.currentDay = Label(nodes, "CurrentDay"); view.currentAmount = Label(nodes, "CurrentAmount");
            view.claimLabel = Label(nodes, "ClaimLabel"); view.progress = Label(nodes, "Progress");
            view.message = Label(nodes, "MissedDayHint");
            view.message.textWrappingMode = TextWrappingModes.Normal;
            view.message.rectTransform.sizeDelta = new Vector2(850, 54);
            view.amounts = new TMP_Text[7]; view.states = new TMP_Text[7]; view.dayLabels = new TMP_Text[7]; view.frames = new Image[7];
            view.headers = new Image[7]; view.bands = new Image[7]; view.checks = new GameObject[7];
            for (int i = 0; i < 7; i++)
            {
                string prefix = i == 6 ? "Bonus" : "Day" + (i + 1);
                view.amounts[i] = Label(nodes, prefix + "Amount"); view.states[i] = Label(nodes, prefix + "State");
                view.dayLabels[i] = Label(nodes, prefix + "Label");
                view.frames[i] = nodes[prefix + "Frame"].GetComponent<Image>();
                view.headers[i] = nodes[prefix + "Header"].GetComponent<Image>();
                view.bands[i] = nodes[prefix + "StatusBand"].GetComponent<Image>();
                if (nodes.TryGetValue(prefix + "Check", out var check)) { view.checks[i] = check.gameObject; check.gameObject.SetActive(false); }
            }
            view.defaultFrame = Sprite("card_default"); view.availableFrame = Sprite("card_available"); view.bonusFrame = Sprite("card_bonus");
            view.defaultHeader = Sprite("header_day_default"); view.availableHeader = Sprite("header_day_available"); view.bonusHeader = Sprite("header_day_bonus");
            view.defaultBand = Sprite("status_default"); view.availableBand = Sprite("status_available");
            // Remove every example value before shipping the prefab.
            view.Render();
            root.SetActive(true);
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { Object.DestroyImmediate(root); }
    }

    static TMP_Text Label(Dictionary<string, RectTransform> nodes, string name) => nodes[name].GetComponent<TMP_Text>();
    static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/" + name + ".png")
        ?? throw new InvalidOperationException("Missing reward sprite: " + name);
    static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height); return rect;
    }
}
