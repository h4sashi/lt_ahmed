using System;
using System.Collections.Generic;
using System.IO;
using LtAhmed.MissionCompleteUI;
using LtAhmed.MissionCompleteUI.Editor;
using LtAhmed.MissionFailedUI;
using LtAhmed.MissionFailedUI.Editor;
using LtAhmed.MissionSelectUI;
using LtAhmed.MissionSelectUI.Editor;
using LtAhmed.Progression;
using SixPathStudios.MainMenuUI;
using SixPathStudios.MainMenuUI.Editor;
using SixPathStudios.PauseUI;
using SixPathStudios.PauseUI.Editor;
using SixPathStudios.SettingsUI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SleepySailor.ColdStateUI.EditorTools
{
    /// <summary>Rebuilds every redesigned screen and saves a picture of each, to compare with the pack's Screens folder.</summary>
    [InitializeOnLoad]
    public static class ColdStateBuild
    {
        const string Folder = "Library/ColdState", Request = Folder + "/Build.request", Refresh = Folder + "/Refresh.request", Install = Folder + "/Install.request", OpenScene = Folder + "/Open.request", Report = "Logs/cold-state/build.txt", Previews = "Logs/cold-state";
        static ColdStateBuild() { EditorApplication.update += Tick; }

        static void Tick()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(Refresh)) { File.Delete(Refresh); AssetDatabase.Refresh(); return; }
            if (File.Exists(Request)) { string only = File.ReadAllText(Request); File.Delete(Request); Try(() => Build(only)); return; }
            if (File.Exists(OpenScene))
            {
                // Some checks need a mission open. Never leaves a scene that has unsaved work.
                string path = File.ReadAllText(OpenScene).Trim(); File.Delete(OpenScene); bool unsaved = false; for (int i = 0; i < SceneManager.sceneCount; i++) unsaved |= Unsaved(SceneManager.GetSceneAt(i));
                Try(() => { if (unsaved) throw new InvalidOperationException("Save the open scene first."); EditorSceneManager.OpenScene(path); File.WriteAllText(Report, "OPENED " + path + "\n"); }); return;
            }
            if (File.Exists(Install)) { string only = File.ReadAllText(Install); File.Delete(Install); Try(() => InstallIntoScenes(only)); }
        }

        /// <summary>True when the open scene really differs from its file. Unity can mark a scene as changed when nothing in it is.</summary>
        static bool Unsaved(Scene scene)
        {
            if (!scene.isDirty) return false; if (string.IsNullOrEmpty(scene.path)) return true;
            string copy = Folder + "/" + scene.name + ".unsaved.unity"; EditorSceneManager.SaveScene(scene, copy, true);
            return File.ReadAllText(copy) != File.ReadAllText(scene.path);
        }

        static void Try(Action work)
        {
            Directory.CreateDirectory(Previews);
            try { work(); }
            catch (Exception error) { File.WriteAllText(Report, "FAIL\n" + error); Debug.LogException(error); }
        }

        [MenuItem("Tools/Cold State/1. Build Redesigned Screens")]
        public static void BuildAll() => Build("");

        /// <summary>Builds the named groups, or everything when the text is empty: menu, shop, stages, login, game.</summary>
        static void Build(string only)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play mode first.");
            Directory.CreateDirectory(Previews); ColdKitBuilder.Ensure();
            bool Wants(string group) => string.IsNullOrWhiteSpace(only) || only.Contains(group);
            if (Wants("menu")) BuildMenu();
            if (Wants("shop")) { SixPathStudios.TakedownsUI.Editor.TakedownShopBuilder.Build(); SixPathStudios.BundlesUI.Editor.BundleShopBuilder.Build(); }
            if (Wants("stages")) ColdStageBuilder.Build(only);
            if (Wants("login"))
            {
                LoginScreenSetup.BuildPrefab(); LoginScreenSetup.BuildPlayerIdentityPrefab(); var yard = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ColdStateUI/Stills/still-01.jpg");
                void Login(string name, string page) => Preview(AssetDatabase.LoadAssetAtPath<GameObject>(LoginScreenSetup.PrefabPath), name, root =>
                {
                    var form = root.transform.Find("Frame/Form"); if (page == null) return;
                    form.Find("Login Options").gameObject.SetActive(false); var pages = form.Find("Account Forms"); pages.gameObject.SetActive(true);
                    foreach (string other in new[] { "Sign In", "Create Account", "Password Reset" }) pages.Find(other).gameObject.SetActive(other == page);
                });
                Login("01-login", null); Login("01-login-email", "Sign In"); Login("01-login-register", "Create Account");
                foreach (string window in new[] { "Player Profile", "Username Setup" }) Preview(AssetDatabase.LoadAssetAtPath<GameObject>(LoginScreenSetup.IdentityPrefabPath), "account-" + window.ToLowerInvariant().Replace(' ', '-'), root => root.transform.Find(window).gameObject.SetActive(true), yard);
            }
            if (Wants("game")) BuildGame();
            File.WriteAllText(Report, "PASS " + DateTime.Now.ToString("s") + " " + only + "\n");
            Debug.Log("Cold State screens built. Pictures are in " + Previews);
        }

        static void BuildMenu()
        {
            Preview(MainMenuBuilder.BuildPrefab(), "02-main-menu", root =>
            {
                var view = root.GetComponent<MainMenuView>(); view.SetContinueAvailable(true); view.SetRewardAvailable(true);
                view.SetFeatured("PAPER TRAIL PROTOCOL", "Get in, take the documents, leave.", Resources.Load<Sprite>("MissionSnapshots/PAPER TRAIL PROTOCOL"), 0);
            }, ColdKit.Get.campfire);
            Preview(MissionSelectPrefabBuilder.BuildPrefab(), "03-missions", root =>
            {
                var view = root.GetComponent<MissionSelectController>(); 
                foreach (var band in root.GetComponentsInChildren<ColdBand>()) band.Fit();
                Canvas.ForceUpdateCanvases(); view.SetOnline(true); view.SetMissions(SampleMissions(), "4");
            }, ColdKit.Get.campfire);
        }

        static List<MissionSelectData> SampleMissions()
        {
            var list = new List<MissionSelectData>();
            foreach (var mission in CampaignProgressionManager.Catalog.missions)
                if (mission.availableInRelease) list.Add(new MissionSelectData { id = mission.campaignOrder.ToString(), levelNumber = mission.campaignOrder, title = mission.displayName,
                    objective = mission.description, thumbnail = mission.Thumbnail, reward = "First clear, " + mission.campaignOrder * 50 + " XP", access = MissionAccess.Available });
            return list;
        }

        static void BuildGame()
        {
            PauseMenuBuilder.Build();
            var complete = MissionCompletePrefabBuilder.BuildPrefab();
            var failed = MissionFailedPrefabBuilder.BuildPrefab();
            var pause = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuBuilder.PrefabPath);

            Preview(pause, "14-pause", root => root.GetComponent<PauseMenuView>().visibility.alpha = 1);
            foreach (SettingsAudioView.Section section in Enum.GetValues(typeof(SettingsAudioView.Section)))
                Preview(pause, "settings-" + section.ToString().ToLowerInvariant(), root =>
                {
                    var view = root.GetComponent<PauseMenuView>(); view.visibility.alpha = 1;
                    view.mainContent.SetActive(false); view.submenu.SetActive(true);
                    view.settingsView.ShowSection(section); view.settingsView.controlsView.SetValueWithoutNotify(1);
                    view.settingsView.SetValuesWithoutNotify(.5f, 1); view.settingsView.SetGraphicsWithoutNotify(1, 60);
                });
            Preview(complete, "15-mission-complete", root =>
            {
                var view = root.GetComponent<MissionCompleteController>(); view.overlay.alpha = 1; view.xpColumn.gameObject.SetActive(false);
            });
            Preview(failed, "16-mission-failed", root => root.GetComponent<MissionFailedController>().overlay.alpha = 1);
            Preview(failed, "17-mission-failed-checkpoint", root =>
            {
                var view = root.GetComponent<MissionFailedController>(); view.overlay.alpha = 1;
                view.AddContinue("CONTINUE FROM CHECKPOINT", "RESTART MISSION");
            });
        }

        [MenuItem("Tools/Cold State/2. Install In Game Menu")]
        public static void InstallMenu() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) InstallIntoScenes(""); }

        /// <summary>Replaces the old pages in the scenes. Unsaved scene work is never saved or thrown away here.</summary>
        static void InstallIntoScenes(string only)
        {
            const string Menu = "Assets/Scenes/Game_Menu.unity";
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty && !(only.Contains("keep-unsaved") && SceneManager.GetSceneAt(i).path == Menu))
                {
                    // A copy outside the project, so the unsaved work can be compared with the file on disk.
                    EditorSceneManager.SaveScene(SceneManager.GetSceneAt(i), "Library/ColdState/" + SceneManager.GetSceneAt(i).name + ".unsaved.unity", true);
                    throw new InvalidOperationException("Save or discard the changes in " + SceneManager.GetSceneAt(i).name + " first.");
                }
            bool Wants(string group) => string.IsNullOrWhiteSpace(only) || only.Contains(group);
            if (SceneManager.sceneCount != 1 || SceneManager.GetActiveScene().path != Menu) EditorSceneManager.OpenScene(Menu);
            if (Wants("home")) MainMenuRevampSetup.Install();
            if (Wants("settings")) MainMenuSettingsSetup.Install();
            if (Wants("login")) { LoginScreenSetup.BuildPlayerIdentityPrefab(); LoginScreenSetup.Install(); }
            if (Wants("rewards")) DailyRewardsSetup.Install();
            if (Wants("character")) { CharacterSelectionSetup.Setup(); EditorSceneManager.SaveOpenScenes(); }
            File.WriteAllText(Report, "INSTALLED " + DateTime.Now.ToString("s") + " " + only + "\n");
        }

        static void Preview(GameObject prefab, string name, Action<GameObject> prepare, Texture behind = null)
        {
            var scene = EditorSceneManager.NewPreviewScene(); var active = RenderTexture.active;
            var target = new RenderTexture(1688, 780, 24); var pixels = new Texture2D(1688, 780, TextureFormat.RGB24, false);
            try
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var eye = new GameObject("Preview Camera", typeof(Camera)); EditorSceneManager.MoveGameObjectToScene(eye, scene);
                var camera = eye.GetComponent<Camera>(); camera.scene = scene; camera.orthographic = true; camera.targetTexture = target;
                camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.35f, .3f, .25f);
                var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 1;
                prepare(root);
                if (behind != null)
                {
                    var still = ColdUI.Fill(root.transform, "Preview Still"); still.SetAsFirstSibling();
                    var picture = still.gameObject.AddComponent<RawImage>(); picture.texture = behind; still.gameObject.AddComponent<ColdCover>();
                }
                Canvas.ForceUpdateCanvases();
                foreach (var frame in root.GetComponentsInChildren<ColdFrame>()) frame.Fit();
                Canvas.ForceUpdateCanvases();
                camera.Render(); RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 1688, 780), 0, 0); pixels.Apply();
                File.WriteAllBytes(Previews + "/" + name + ".png", pixels.EncodeToPNG());
                camera.targetTexture = null;
            }
            finally
            {
                RenderTexture.active = active; Object.DestroyImmediate(target); Object.DestroyImmediate(pixels);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
