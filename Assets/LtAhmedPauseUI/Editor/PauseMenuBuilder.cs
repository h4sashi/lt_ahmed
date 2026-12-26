using System;
using System.IO;
using TMPro;
using SixPathStudios.SettingsUI;
using SixPathStudios.SettingsUI.Editor;
using SixPathStudios.ControlsUI;
using SleepySailor.ColdStateUI.EditorTools;
using UnityEngine.Audio;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.PauseUI.Editor
{
    public static class PauseMenuBuilder
    {
        private const string Root = "Assets/LtAhmedPauseUI";
        private const string Output = Root + "/Generated";
        public const string PrefabPath = Root + "/Resources/LtAhmedPauseMenu.prefab";

        [MenuItem("Tools/Lt. Ahmed/Pause UI/Build Prefab and Sprite Atlas")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play Mode before building the pause UI."); return;
            }
            if (Shader.Find("TextMeshPro/Distance Field") == null)
            {
                EditorUtility.DisplayDialog("TextMeshPro resources required",
                    "Import TMP Essential Resources from Window > TextMeshPro, then run this command again.", "OK");
                return;
            }
            Directory.CreateDirectory(Output);
            Directory.CreateDirectory(Root + "/Resources");
            AssetDatabase.Refresh();

            GameObject root = new GameObject("LtAhmed Pause Menu", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup), typeof(PauseMenuView));
            try
            {
                Canvas canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                CanvasScaler scaler = root.GetComponent<CanvasScaler>();
                UICanvasScaling.Configure(scaler);
                PauseMenuView view = root.GetComponent<PauseMenuView>();
                view.visibility = root.GetComponent<CanvasGroup>();
                view.startVisible = false;

                RectTransform backdrop = ColdPage.Fill(root.transform, "Blurred Gameplay");
                RawImage blurredImage = backdrop.gameObject.AddComponent<RawImage>();
                blurredImage.raycastTarget = false;
                blurredImage.enabled = false;
                view.backgroundBlur = root.AddComponent<PauseBackgroundBlur>();
                view.backgroundBlur.background = blurredImage;
                string blurMaterialPath = Output + "/PauseBlur.mat";
                Material blurMaterial = AssetDatabase.LoadAssetAtPath<Material>(blurMaterialPath);
                if (blurMaterial == null)
                {
                    Shader blurShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/PauseBlur.shader");
                    if (blurShader == null) throw new InvalidOperationException("Missing pause blur shader.");
                    blurMaterial = new Material(blurShader);
                    AssetDatabase.CreateAsset(blurMaterial, blurMaterialPath);
                }
                view.backgroundBlur.blurMaterial = blurMaterial;

                ColdPage.Prepare();
                ColdPage.Shade(root.transform, "Screen Dimmer", new Color32(16, 15, 14, 196), true);
                RectTransform home = ColdPage.Fill(root.transform, "Pause Home");
                view.mainContent = home.gameObject;
                var page = ColdPage.Add("14-pause", ColdPage.Frame(home));
                Button[] buttons = {
                    page.Button("RESUME", view.RequestResume), page.Button("RESTART MISSION", view.RequestRestartMission),
                    page.Button("SETTINGS", view.RequestSettings), page.Button("MAIN MENU", view.RequestMainMenu)
                };
                for (int i = 0; i < buttons.Length; i++)
                    ColdPage.Link(buttons[i], buttons[(i + buttons.Length - 1) % buttons.Length], buttons[(i + 1) % buttons.Length]);
                view.resumeButton = buttons[0];
                view.missionTitle = ColdPage.Room(page.Text("LARYNX LABYRINTH"), 620);
                view.objective = ColdPage.Room(page.Text("Read the yard register"), 620, 122);
                view.objective.alignment = TextAlignmentOptions.TopRight;
                BuildSubmenus(root.transform, view);

                string prefabPath = PrefabPath;
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                AssetDatabase.SaveAssets();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Debug.Log("Pause menu built at " + prefabPath + ". PauseScript loads this shared presentation automatically.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void BuildSubmenus(Transform design, PauseMenuView view)
        {
            SettingsPreferences preferences = view.gameObject.AddComponent<SettingsPreferences>();
            preferences.mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/LtAhmedSettingsUI/Generated/PauseSettings.mixer");
            if (preferences.mixer == null) throw new InvalidOperationException("Missing settings audio mixer.");
            preferences.musicGroup = preferences.mixer.FindMatchingGroups("Music")[0];
            preferences.effectsGroup = preferences.mixer.FindMatchingGroups("Sound Effects")[0];
            preferences.musicClips = new[] { AssetDatabase.LoadAssetAtPath<AudioClip>(
                "Assets/Sound/cinematic-sport-action-trailer-infinite-echoes-185198.mp3") };
            var settings = SettingsAudioBuilder.BuildPanel(design, preferences, true);
            view.submenu = settings.gameObject;
            view.settingsView = settings;
            view.controlsText = settings.controlsText;
            var controls = view.gameObject.AddComponent<ControlsPreferences>();
            controls.view = settings.controlsView;
            settings.controlsPreferences = controls;
            UnityEventTools.AddPersistentListener(settings.backRequested, view.CloseSubmenu);
        }
    }
}
