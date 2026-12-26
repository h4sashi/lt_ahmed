using System;
using System.IO;
using SixPathStudios.DailyRewards;
using SleepySailor.ColdStateUI;
using SleepySailor.ColdStateUI.EditorTools;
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
        Directory.CreateDirectory(Root + "/Generated"); ColdKitBuilder.Ensure();
        var root = new GameObject("Daily Rewards", typeof(RectTransform)); root.SetActive(false);
        try
        {
            NewMenuManager.Stretch((RectTransform)root.transform);
            var view = root.AddComponent<DailyRewardsView>(); const string Screen = "22-daily-rewards";
            var frame = ColdPage.Frame(root.transform, 1688, false); // Seven days side by side need the full width.
            var top = ColdPage.Add(Screen, frame, ColdPage.Side.Auto, 0, 1); view.backButton = top.Button("Back");
            // Challenges and Mail have no server yet, so Daily stands alone with a plain heading.
            var heading = ColdUI.Text(frame, "Heading", "DAILY REWARDS", 136, 45, 600, 62, 52, 800, ColdTheme.Text, true); heading.raycastTarget = false;
            var wallet = ColdPage.Add(Screen, frame, ColdPage.Side.Auto, 9, 10);
            view.balance = ColdPage.Room(wallet.Text("475"), 160, 0, 24); view.balance.alignment = TextAlignmentOptions.MidlineRight; view.balance.rectTransform.anchoredPosition -= new Vector2(117, 0);
            wallet.Rect("Coins", "image").gameObject.AddComponent<ColdBeside>().label = view.balance;
            view.amounts = new TMP_Text[7]; view.states = new TMP_Text[7]; view.dayLabels = new TMP_Text[7]; view.plates = new ColdShape[7]; view.pictures = new Graphic[7];
            var kit = ColdKit.Get;
            for (int i = 0; i < 7; i++)
            {
                var place = ColdUI.Rect(frame, "Day " + (i + 1), 88 + i * 217.7f, 158, 206, 300);
                place.anchorMin = place.anchorMax = new Vector2(.5f, 1); place.anchoredPosition = new Vector2(88 + i * 217.7f - 844, -158);
                var plate = view.plates[i] = ColdUI.Shape(place, ColdShape.Kind.CutCorner, 24, ColdTheme.Panel);
                view.dayLabels[i] = ColdUI.Text(plate.transform, "Day", "Day " + (i + 1), 20, 22, 160, 36, 30, 700, ColdTheme.Text);
                view.pictures[i] = i == 6 ? ColdUI.Art(plate.transform, "Coins", kit.coinStack, 28, 91, 150, 104, true) : ColdUI.Art(plate.transform, "Coin", kit.coin, 61, 91, 84, 104, true);
                view.amounts[i] = ColdUI.Text(plate.transform, "Amount", "", 20, 224, 90, 58, 48, 700, ColdTheme.Text);
                view.states[i] = ColdUI.Text(plate.transform, "State", "", 86, 244, 102, 34, 28, 500, ColdTheme.Muted, false, TextAlignmentOptions.MidlineRight);
            }
            var claim = ColdPage.Add(Screen, frame, ColdPage.Side.Left, 43, 45); view.claimButton = claim.Button("CLAIM 35 COINS");
            view.claimLabel = ColdPage.Label(view.claimButton); var words = view.claimLabel.rectTransform; ColdTheme.Place(words, 40, 24, 320, 56); view.claimLabel.alignment = TextAlignmentOptions.Midline;
            view.claimLabel.enableAutoSizing = true; view.claimLabel.fontSizeMax = 42; view.claimLabel.fontSizeMin = 28;
            view.message = ColdPage.Room(claim.Text("Miss a day and you keep your place."), 1080, 0, 24);
            // Remove every example value before shipping the prefab.
            view.Render(); root.SetActive(true);
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { Object.DestroyImmediate(root); }
    }
}
