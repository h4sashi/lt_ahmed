using System;
using System.IO;
using System.Linq;
using TMPro;
using SixPathStudios.ControlsUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SixPathStudios.PauseUI;
using SixPathStudios.PauseUI.Editor;
using Object = UnityEngine.Object;

namespace SixPathStudios.SettingsUI.Editor
{
    [InitializeOnLoad]
    public static class SettingsUIValidation
    {
        private const string Folder = "Library/SettingsUI";
        private const string StageKey = "LtAhmed.SettingsValidation.Stage";
        private const string BackupKey = "LtAhmed.SettingsValidation.Backup";
        private static double since;
        private static int lastStage;
        private static GameObject fixture;
        [Serializable] private class PreferencesBackup
        {
            public bool musicExists, effectsExists, qualityExists, fpsExists, movementExists;
            public float music, effects, quality;
            public int fps, movement;
        }
        static SettingsUIValidation() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += OnPlayMode; }

        private static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(Folder + "/Build.request"))
            {
                File.Delete(Folder + "/Build.request");
                try { BuildAndValidate(); }
                catch (Exception error) { File.WriteAllText(Folder + "/Build.txt", "FAIL: " + error); Debug.LogException(error); }
            }
            if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists(Folder + "/Play.request"))
            {
                File.Delete(Folder + "/Play.request"); BeginPlayValidation();
            }
            int stage = SessionState.GetInt(StageKey, 0);
            if (stage == 0 || !EditorApplication.isPlaying) return;
            if (stage != lastStage) { lastStage = stage; since = EditorApplication.timeSinceStartup; }
            double elapsed = EditorApplication.timeSinceStartup - since;
            try
            {
                if (stage == 1 && elapsed > 2)
                {
                    fixture = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuBuilder.PrefabPath));
                    SessionState.SetInt(StageKey, 2);
                }
                else if (stage == 2 && elapsed > 1)
                {
                    ValidateRuntime(fixture.GetComponent<PauseMenuView>());
                    File.AppendAllText(Folder + "/Play.txt", "PASS: Native settings runtime validation.\n");
                    Finish();
                }
                else if (elapsed > 30) throw new Exception("Settings validation timed out.");
            }
            catch (Exception error) { File.AppendAllText(Folder + "/Play.txt", "FAIL: " + error); Finish(); }
        }

        [MenuItem("Tools/Lt. Ahmed/Settings UI/Build and Validate Pause Settings")]
        public static void BuildAndValidate()
        {
            Directory.CreateDirectory(Folder);
            PauseMenuBuilder.Build();
            PauseMenuValidation.Validate();
            PauseMenuSceneValidation.Validate();
            RenderPanels();
            File.WriteAllText(Folder + "/Build.txt", "PASS: Shared pause prefab, all playable scene references, Audio/Graphics/Controls layout and text fit.\n");
        }

        private static void RenderPanels()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            var previous = RenderTexture.active;
            RenderTexture target = null;
            Texture2D pixels = null;
            try
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuBuilder.PrefabPath), scene);
                var pause = root.GetComponent<PauseMenuView>();
                var cameraObject = new GameObject("Settings Preview Camera", typeof(Camera));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(cameraObject,scene);
                var camera = cameraObject.GetComponent<Camera>();
                camera.scene = scene; camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.19f,.17f,.16f); camera.orthographic = true;
                camera.transform.position = new Vector3(0,0,-10);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
                target = new RenderTexture(1672,941,24); camera.targetTexture = target;
                pause.Show(); pause.RequestSettings();
                Canvas.ForceUpdateCanvases(); root.GetComponentInChildren<PauseSafeArea>().SendMessage("OnEnable");
                foreach (SettingsAudioView.Section section in Enum.GetValues(typeof(SettingsAudioView.Section)))
                {
                    pause.settingsView.ShowSection(section);
                    if (section == SettingsAudioView.Section.Controls) pause.settingsView.controlsView.SetValueWithoutNotify(1);
                    pause.settingsView.SetValuesWithoutNotify(.5f,1);
                    pause.settingsView.SetGraphicsWithoutNotify(1,60);
                    Canvas.ForceUpdateCanvases();
                    foreach (var text in root.GetComponentsInChildren<TMP_Text>())
                    {
                        text.ForceMeshUpdate();
                        if (text.isTextOverflowing) throw new Exception(section + ": text overflow: " + text.name + " " + text.text);
                    }
                    camera.Render(); RenderTexture.active = target;
                    pixels = new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
                    pixels.ReadPixels(new Rect(0,0,target.width,target.height),0,0); pixels.Apply();
                    File.WriteAllBytes(Folder + "/" + section + ".png",pixels.EncodeToPNG());
                    Object.DestroyImmediate(pixels); pixels = null;
                }
            }
            finally
            {
                RenderTexture.active = previous; EditorSceneManager.ClosePreviewScene(scene);
                if (target != null) { target.Release(); Object.DestroyImmediate(target); }
                if (pixels != null) Object.DestroyImmediate(pixels);
            }
        }

        [MenuItem("Tools/Lt. Ahmed/Settings UI/Validate Runtime")]
        public static void BeginPlayValidation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new Exception("Exit Play mode first.");
            Directory.CreateDirectory(Folder);
            var backup = new PreferencesBackup {
                musicExists = PlayerPrefs.HasKey(SettingsPreferences.MusicKey), music = PlayerPrefs.GetFloat(SettingsPreferences.MusicKey),
                effectsExists = PlayerPrefs.HasKey(SettingsPreferences.EffectsKey), effects = PlayerPrefs.GetFloat(SettingsPreferences.EffectsKey),
                qualityExists = PlayerPrefs.HasKey(SettingsPreferences.QualityKey), quality = PlayerPrefs.GetFloat(SettingsPreferences.QualityKey),
                fpsExists = PlayerPrefs.HasKey(SettingsPreferences.FrameRateKey), fps = PlayerPrefs.GetInt(SettingsPreferences.FrameRateKey),
                movementExists = PlayerPrefs.HasKey(ControlsPreferences.MovementKey), movement = PlayerPrefs.GetInt(ControlsPreferences.MovementKey)
            };
            SessionState.SetString(BackupKey,JsonUtility.ToJson(backup));
            File.WriteAllText(Folder + "/Play.txt", "Starting native settings runtime validation.\n");
            SessionState.SetInt(StageKey,1); EditorApplication.isPlaying = true;
        }

        private static void ValidateRuntime(PauseMenuView pause)
        {
            var settings = pause.GetComponent<SettingsPreferences>();
            var view = pause.settingsView;
            float master = AudioListener.volume;
            Time.timeScale = 0; pause.Show(); pause.RequestSettings();
            Check(pause.IsSubmenuOpen && !pause.mainContent.activeSelf && view.audioContent.activeInHierarchy,
                "Settings opens Audio and hides the pause home");
            view.musicSlider.value = .37f; view.soundEffectsSlider.value = .23f;
            Check(view.musicPercent.text == "37%" && view.soundEffectsPercent.text == "23%", "Sliders update live percentages");
            Check(settings.mixer.GetFloat(SettingsPreferences.MusicParameter,out float music) &&
                Mathf.Abs(music - SettingsAudioMixerBridge.ToDecibels(.37f)) < .01f &&
                settings.mixer.GetFloat(SettingsPreferences.EffectsParameter,out float effects) &&
                Mathf.Abs(effects - SettingsAudioMixerBridge.ToDecibels(.23f)) < .01f && AudioListener.volume == master,
                "Music and sound effects have independent mixer gains");
            var musicSource = new GameObject("Test Music",typeof(AudioSource)).GetComponent<AudioSource>();
            var effectsSource = new GameObject("Test Effect",typeof(AudioSource)).GetComponent<AudioSource>();
            musicSource.transform.SetParent(pause.transform); effectsSource.transform.SetParent(pause.transform);
            settings.RouteSceneAudio();
            Check(musicSource.outputAudioMixerGroup == settings.musicGroup && effectsSource.outputAudioMixerGroup == settings.effectsGroup,
                "Music and effects route into separate groups");
            var transient = new GameObject("New Effect",typeof(AudioSource)).GetComponent<AudioSource>();
            transient.transform.SetParent(pause.transform); SettingsPreferences.RouteNewEffect(transient);
            Check(transient.outputAudioMixerGroup == settings.effectsGroup, "Newly created impact sounds route before playback");
            view.musicSlider.value = 0;
            Check(settings.mixer.GetFloat(SettingsPreferences.MusicParameter,out music) && music <= -80 &&
                settings.mixer.GetFloat(SettingsPreferences.EffectsParameter,out effects) && effects > -80,
                "Zero Music mutes only the music group");
            view.ResetAudio();
            Check(view.MusicVolume == .5f && view.SoundEffectsVolume == 1, "Reset Audio restores 50% Music and 100% Sound Effects");
            view.RequestGraphics();
            Check(view.graphicsContent.activeInHierarchy && !view.audioContent.activeSelf, "Graphics tab changes the active page");
            for (int i=0;i<3;i++)
            {
                view.qualityOptions[i].button.onClick.Invoke();
                Check(QualitySettings.GetQualityLevel() == i && settings.Quality == i, "Quality option " + i + " applies its Unity/URP preset");
            }
            view.frameRateOptions[0].button.onClick.Invoke();
            Check(Application.targetFrameRate == 30 && QualitySettings.vSyncCount == 0, "30 FPS applies independently of quality");
            view.frameRateOptions[1].button.onClick.Invoke();
            Check(Application.targetFrameRate == 60, "60 FPS applies immediately");
            view.ResetCurrent();
            Check(QualitySettings.GetQualityLevel() == 1 && Application.targetFrameRate == 60, "Reset Graphics restores Medium / 60 FPS");
            view.RequestControls();
            var controls = view.controlsView;
            var movementPreferences = pause.GetComponent<ControlsPreferences>();
            Check(controls.IsVisible && controls.gameObject.activeInHierarchy && !view.resetButton.gameObject.activeSelf &&
                controls.resetButton.gameObject.activeInHierarchy, "Controls tab shows movement cards and Reset Controls");
            // Start from Joystick so both card clicks exercise an actual change.
            movementPreferences.SetMovement(1);
            controls.choices[0].button.onClick.Invoke();
            Check(controls.CurrentMovement == ControlsSettingsView.MovementType.ClickToMove &&
                PlayerPrefs.GetInt(ControlsPreferences.MovementKey) == 0 &&
                controls.choices[0].indicator.sprite == controls.checkedIcon && controls.choices[1].indicator.sprite == controls.emptyIcon,
                "Click to Move updates the card state and saves the choice");
            var player = Object.FindFirstObjectByType<PlayerScript>();
            PlayerJoystick joystick = player != null
                ? new SerializedObject(player).FindProperty("joystick").objectReferenceValue as PlayerJoystick : null;
            if (player != null) Check(player.enableClickToMove && joystick != null && !joystick.gameObject.activeSelf,
                "Click to Move applies immediately and hides the gameplay joystick");
            controls.choices[1].button.onClick.Invoke();
            Check(controls.CurrentMovement == ControlsSettingsView.MovementType.Joystick &&
                PlayerPrefs.GetInt(ControlsPreferences.MovementKey) == 1, "Joystick applies and saves immediately");
            if (player != null) Check(!player.enableClickToMove && joystick.gameObject.activeSelf,
                "Joystick applies immediately and restores the gameplay joystick");
            controls.choices[0].button.onClick.Invoke();
            controls.resetButton.onClick.Invoke();
            Check(controls.CurrentMovement == ControlsSettingsView.MovementType.Joystick &&
                movementPreferences.Movement == ControlsSettingsView.MovementType.Joystick, "Reset Controls restores Joystick");
            Check(view.backButton.navigation.selectOnRight == controls.choices[0].button &&
                controls.choices[0].button.navigation.selectOnRight == controls.choices[1].button &&
                controls.resetButton.navigation.selectOnUp == controls.choices[0].button,
                "Directional navigation reaches both cards and Reset Controls");
            view.tabs[0].button.onClick.Invoke();
            Check(view.audioContent.activeInHierarchy && !view.controlsContent.activeSelf, "Audio tab returns from movement choices");
            view.RequestControls();
            view.tabs[2].button.onClick.Invoke();
            Check(view.graphicsContent.activeInHierarchy && !view.controlsContent.activeSelf, "Graphics tab returns from movement choices");
            pause.CloseSubmenu(); pause.RequestControls();
            Check(controls.IsVisible && !view.audioContent.activeSelf, "Pause home Controls opens the movement page directly");
            Check(Time.timeScale == 0, "Changing settings and tabs keeps gameplay paused");
            view.backButton.onClick.Invoke();
            Check(!pause.IsSubmenuOpen && pause.mainContent.activeSelf && Time.timeScale == 0, "Back returns to the paused menu");
            pause.RequestSettings();
            Check(view.CurrentSection == SettingsAudioView.Section.Audio, "Reopening settings starts on Audio");
            Check(PlayerPrefs.GetFloat(SettingsPreferences.MusicKey) == .5f && PlayerPrefs.GetFloat(SettingsPreferences.EffectsKey) == 1 &&
                PlayerPrefs.GetFloat(SettingsPreferences.QualityKey) == 1 && PlayerPrefs.GetInt(SettingsPreferences.FrameRateKey) == 60,
                "Settings persist using saved preferences");
            pause.Hide(); pause.Show();
            Check(!pause.IsSubmenuOpen && pause.mainContent.activeSelf, "Reopening pause resets submenu state");
            Object.Destroy(fixture); fixture = null;
            var reopened = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuBuilder.PrefabPath));
            var loaded = reopened.GetComponent<SettingsPreferences>();
            Check(loaded.MusicVolume == .5f && loaded.EffectsVolume == 1 && loaded.Quality == 1 && loaded.FrameRate == 60,
                "A fresh pause menu reloads saved settings");
            Check(reopened.GetComponent<ControlsPreferences>().Movement == ControlsSettingsView.MovementType.Joystick,
                "A fresh pause menu reloads the saved movement selection");
            Object.Destroy(reopened);
        }
        private static void Check(bool passed,string message)
        {
            if (!passed) throw new Exception(message);
            File.AppendAllText(Folder + "/Play.txt","PASS: " + message + "\n");
        }
        private static void Finish()
        {
            SessionState.SetInt(StageKey,0); Time.timeScale = 1;
            if (fixture != null) Object.Destroy(fixture);
            RestorePreferences(); EditorApplication.isPlaying = false;
        }
        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode) { SessionState.SetInt(StageKey,0); RestorePreferences(); }
        }
        private static void RestorePreferences()
        {
            string json = SessionState.GetString(BackupKey,"");
            if (string.IsNullOrEmpty(json)) return;
            var b = JsonUtility.FromJson<PreferencesBackup>(json);
            Restore(SettingsPreferences.MusicKey,b.musicExists,b.music);
            Restore(SettingsPreferences.EffectsKey,b.effectsExists,b.effects);
            Restore(SettingsPreferences.QualityKey,b.qualityExists,b.quality);
            if (b.fpsExists) PlayerPrefs.SetInt(SettingsPreferences.FrameRateKey,b.fps); else PlayerPrefs.DeleteKey(SettingsPreferences.FrameRateKey);
            if (b.movementExists) PlayerPrefs.SetInt(ControlsPreferences.MovementKey,b.movement); else PlayerPrefs.DeleteKey(ControlsPreferences.MovementKey);
            PlayerPrefs.Save(); SessionState.EraseString(BackupKey);
        }
        private static void Restore(string key,bool exists,float value)
        {
            if (exists) PlayerPrefs.SetFloat(key,value); else PlayerPrefs.DeleteKey(key);
        }
    }
}
