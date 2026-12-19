using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.PauseUI.Editor
{
    [InitializeOnLoad]
    public static class PauseMenuPlayValidation
    {
        private const string StageKey = "LtAhmed.PauseUI.PlayValidation";
        private static double since;
        private static int lastStage = -1;
        private static Camera gameplayCamera;
        private static Vector3 cameraPosition;
        private static Quaternion cameraRotation;
        private static bool playerCouldAcceptInput;
        static PauseMenuPlayValidation() { EditorApplication.update += Tick; }

        [MenuItem("Tools/Lt. Ahmed/Pause UI/Playtest Current Scene")]
        public static void Begin()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Exit Play mode first.");
            Directory.CreateDirectory("Library/PauseUI");
            File.WriteAllText("Library/PauseUI/PlayValidation.txt", "Starting pause-menu integration test.\n");
            SessionState.SetInt(StageKey, 1);
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            const string request = "Library/PauseUI/Play.request";
            if (!EditorApplication.isCompiling && !EditorApplication.isUpdating &&
                !EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(request))
            {
                File.Delete(request);
                Begin();
            }
            int stage = SessionState.GetInt(StageKey, 0);
            if (stage == 0 || !EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (lastStage != stage) { lastStage = stage; since = EditorApplication.timeSinceStartup; }
            double elapsed = EditorApplication.timeSinceStartup - since;
            try
            {
                if (stage == 1 && elapsed > 3)
                {
                    EditorApplication.isPaused = false;
                    gameplayCamera = Camera.main;
                    if (gameplayCamera != null) { cameraPosition = gameplayCamera.transform.position; cameraRotation = gameplayCamera.transform.rotation; }
                    playerCouldAcceptInput = Object.FindFirstObjectByType<PlayerScript>().CanAcceptGameplayInput;
                    var pauseButton = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(b => b.name == "PauseButton");
                    pauseButton.onClick.Invoke();
                    Check(Object.FindFirstObjectByType<PauseScript>().isPaused, "The existing HUD pause button reaches PauseScript");
                    SessionState.SetInt(StageKey, 2);
                }
                else if (stage == 2 && elapsed > 4)
                {
                    var view = Object.FindFirstObjectByType<PauseMenuView>();
                    var pause = Object.FindFirstObjectByType<PauseScript>();
                    Check(view != null && view.IsVisible && view.visibility.blocksRaycasts, "New menu opens over gameplay and receives input");
                    Check(Time.timeScale == 0, "Gameplay time freezes");
                    Check(!pause.pauseCanvas.GetComponentInParent<Canvas>().enabled, "Legacy menu is hidden");
                    Check(!Object.FindFirstObjectByType<PlayerScript>().CanAcceptGameplayInput, "Player input is suspended");
                    Check(view.backgroundBlur != null && view.backgroundBlur.IsCaptured, "Blurred gameplay frame is captured behind the menu");
                    Check(gameplayCamera != null && gameplayCamera.isActiveAndEnabled &&
                        Vector3.Distance(cameraPosition, gameplayCamera.transform.position) < .01f &&
                        Quaternion.Angle(cameraRotation, gameplayCamera.transform.rotation) < .1f,
                        "Gameplay camera keeps its pose while paused");
                    view.RequestSettings();
                    Check(view.IsSubmenuOpen && Time.timeScale == 0, "Settings works while paused");
                    view.settingsView.tabs[1].button.onClick.Invoke();
                    Check(view.settingsView.controlsView.IsVisible && view.settingsView.controlsContent.activeInHierarchy,
                        "HUD layout controls work while paused");
                    view.CloseSubmenu();
                    ScreenCapture.CaptureScreenshot("Library/PauseUI/InGame.png");
                    SessionState.SetInt(StageKey, 3);
                }
                else if (stage == 3 && elapsed > .5)
                {
                    Object.FindFirstObjectByType<PauseMenuView>().resumeButton.onClick.Invoke();
                    SessionState.SetInt(StageKey, 4);
                }
                else if (stage == 4 && elapsed > 1)
                {
                    var view = Object.FindFirstObjectByType<PauseMenuView>();
                    Check(!view.IsVisible && !view.visibility.blocksRaycasts, "Resume hides the overlay and releases input");
                    Check(Time.timeScale == 1 && Object.FindFirstObjectByType<PlayerScript>().CanAcceptGameplayInput == playerCouldAcceptInput,
                        "Resume restores simulation and the prior player input state");
                    // Exercise a resume during the camera blend, before the delayed freeze.
                    Object.FindFirstObjectByType<PauseScript>().Pause();
                    SessionState.SetInt(StageKey, 5);
                }
                else if (stage == 5 && elapsed > .1)
                {
                    Object.FindFirstObjectByType<PauseMenuView>().resumeButton.onClick.Invoke();
                    SessionState.SetInt(StageKey, 6);
                }
                else if (stage == 6 && elapsed > 4)
                {
                    Check(Time.timeScale == 1 && !Object.FindFirstObjectByType<PauseMenuView>().IsVisible,
                        "Quick pause/resume cannot trigger a late freeze");
                    ValidateZDomainAdapter();
                    Finish(null);
                }
            }
            catch (Exception error) { Finish(error.ToString()); }
        }

        private static void ValidateZDomainAdapter()
        {
            // The optional ZDomain package may have been removed from the project.
            var adapterType = Type.GetType("ZPauseManager, Assembly-CSharp");
            if (adapterType == null) return;
            var existingViews = Object.FindObjectsByType<PauseMenuView>(FindObjectsSortMode.None);
            var fixture = new GameObject("ZDomain Pause Validation");
            try
            {
                var controller = fixture.AddComponent(adapterType);
                adapterType.GetField("pauseMenuPrefab").SetValue(controller, AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuBuilder.PrefabPath).GetComponent<PauseMenuView>());
                var pauseButton = new GameObject("Pause HUD");
                pauseButton.transform.SetParent(fixture.transform);
                var gameplayHUD = new GameObject("Initially Hidden HUD");
                gameplayHUD.transform.SetParent(fixture.transform);
                gameplayHUD.SetActive(false);
                adapterType.GetField("pauseButton").SetValue(controller, pauseButton);
                adapterType.GetField("gameplayHUD").SetValue(controller, gameplayHUD);
                var pause = adapterType.GetMethod("Pause");
                pause.Invoke(controller, null);
                var view = Object.FindObjectsByType<PauseMenuView>(FindObjectsSortMode.None).Except(existingViews).Single();
                Check(view.IsVisible && Time.timeScale == 0 && !pauseButton.activeSelf,
                    "ZDomain opens the shared menu and suspends its HUD");
                Check(view.backgroundBlur.IsCaptured, "ZDomain captures the gameplay blur");
                view.RequestSettings(); view.settingsView.tabs[1].button.onClick.Invoke();
                Check(view.IsSubmenuOpen && view.settingsView.controlsView.LayoutPanel != null,
                    "ZDomain opens the shared HUD layout editor");
                view.CloseSubmenu();
                view.resumeButton.onClick.Invoke();
                Check(!view.IsVisible && !view.backgroundBlur.IsCaptured && Time.timeScale == 1 &&
                    pauseButton.activeSelf && !gameplayHUD.activeSelf,
                    "ZDomain Resume clears blur and restores each HUD's previous state");
                pause.Invoke(controller, null);
                view.resumeButton.onClick.Invoke();
                Check(Time.timeScale == 1 && !view.IsVisible, "ZDomain supports repeated pause/resume");
            }
            finally { Object.Destroy(fixture); }
        }

        private static void Check(bool passed, string message)
        {
            if (!passed) throw new Exception(message);
            File.AppendAllText("Library/PauseUI/PlayValidation.txt", "PASS: " + message + "\n");
        }
        private static void Finish(string error)
        {
            File.AppendAllText("Library/PauseUI/PlayValidation.txt", error == null ? "PASS: Native pause/resume integration.\n" : "FAIL: " + error + "\n");
            SessionState.SetInt(StageKey, 0);
            Time.timeScale = 1;
            EditorApplication.isPlaying = false;
        }
    }
}
