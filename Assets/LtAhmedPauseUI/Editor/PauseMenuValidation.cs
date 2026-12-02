using System;
using System.IO;
using System.Linq;
using TMPro;
using SixPathStudios.SettingsUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SixPathStudios.PauseUI.Editor
{
    public static class PauseMenuValidation
    {
        [MenuItem("Tools/Lt. Ahmed/Pause UI/Validate and Render Preview")]
        public static void Validate()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuBuilder.PrefabPath);
            if (prefab == null) throw new Exception("Build the pause menu first.");
            var scene = EditorSceneManager.NewPreviewScene();
            GameObject root = null;
            RenderTexture target = null;
            Texture2D pixels = null;
            var previous = RenderTexture.active;
            try
            {
                root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var view = root.GetComponent<PauseMenuView>();
                var cameraObject = new GameObject("Preview Camera", typeof(Camera));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.19f, .17f, .16f);
                camera.orthographic = true;
                camera.transform.position = new Vector3(0, 0, -10);
                camera.scene = scene;
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                target = new RenderTexture(1671, 941, 24);
                camera.targetTexture = target;
                view.Show();
                Canvas.ForceUpdateCanvases();
                root.GetComponentInChildren<PauseSafeArea>().SendMessage("OnEnable");
                Canvas.ForceUpdateCanvases();
                foreach (var label in root.GetComponentsInChildren<TMP_Text>()) label.ForceMeshUpdate();
                var menuButtons = view.resumeButton.transform.parent.GetComponentsInChildren<Button>()
                    .Where(b => !b.transform.IsChildOf(view.submenu.transform)).ToArray();
                Require(menuButtons.Length == 4, "Four main menu buttons");
                foreach (var button in menuButtons)
                {
                    Require(button.onClick.GetPersistentEventCount() == 1, button.name + " has a wired action");
                    Require(button.navigation.selectOnDown != null && button.navigation.selectOnUp != null,
                        button.name + " supports directional navigation");
                    // Persistent actions are normally RuntimeOnly; this is a disposable Edit-mode instance.
                    button.onClick.SetPersistentListenerState(0, UnityEngine.Events.UnityEventCallState.EditorAndRuntime);
                }
                Require(!view.missionTitle.isTextOverflowing, "Mission title fits the card");
                foreach (var label in root.GetComponentsInChildren<TMP_Text>())
                    Require(!label.isTextOverflowing, label.name + " fits its bounds (height " + label.rectTransform.rect.height + ", preferred " + label.preferredHeight + ")");
                int resumes = 0;
                view.resumeRequested.AddListener(() => resumes++);
                view.resumeButton.onClick.Invoke();
                Require(resumes == 1, "Resume button dispatches its action");
                view.RequestSettings();
                Require(view.IsSubmenuOpen && view.settingsView.audioContent.activeSelf && !view.controlsText.gameObject.activeInHierarchy,
                    "Settings opens independently");
                Require(!view.mainContent.activeSelf, "Submenu locks obscured navigation");
                Require(view.settingsView.musicSlider != null && view.settingsView.soundEffectsSlider != null,
                    "Independent audio sliders are assigned");
                view.settingsView.RequestGraphics();
                Require(view.settingsView.graphicsContent.activeSelf && !view.settingsView.audioContent.activeSelf,
                    "Graphics switches independently");
                view.settingsView.tabs[1].button.onClick.SetPersistentListenerState(0, UnityEngine.Events.UnityEventCallState.EditorAndRuntime);
                view.settingsView.tabs[1].button.onClick.Invoke();
                Require(view.settingsView.controlsView.IsVisible && view.settingsView.controlsView.choices.Length == 2 &&
                    !view.settingsView.audioContent.activeSelf, "Settings opens its Controls tab");
                view.Hide(); view.Show();
                Require(!view.IsSubmenuOpen && view.mainContent.activeSelf, "Reopening resets submenus and navigation");
                camera.Render();
                RenderTexture.active = target;
                pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                pixels.Apply();
                Directory.CreateDirectory("Library/PauseUI");
                File.WriteAllBytes("Library/PauseUI/Preview.png", pixels.EncodeToPNG());
                File.WriteAllText("Library/PauseUI/Validation.txt", "PASS: Layout, all four actions, navigation, title/text fit, Settings, volume, Controls and reopen state.\nPreview: Library/PauseUI/Preview.png\n");
                Debug.Log("Pause menu native validation passed. Preview: Library/PauseUI/Preview.png");
            }
            finally
            {
                RenderTexture.active = previous;
                EditorSceneManager.ClosePreviewScene(scene);
                if (target != null) { target.Release(); Object.DestroyImmediate(target); }
                if (pixels != null) Object.DestroyImmediate(pixels);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new Exception("Pause menu validation failed: " + message);
        }
    }
}
