using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SleepySailor.ColdStateUI.EditorTools
{
    /// <summary>Shows a level's new HUD while the editor is not playing. The scene keeps its own controls: this hides them,
    /// draws a dressed copy, and takes both back before a save, before Play and before scripts reload.
    /// Turn it off with Tools > Cold State > New HUD in open levels, to edit the original controls.</summary>
    [InitializeOnLoad]
    public static class ColdHudPreview
    {
        const string Menu = "Tools/Cold State/New HUD in open levels", Key = "ColdHudPreview.Off", CopyName = "Cold State HUD preview (not saved)", Request = "Library/ColdHudPreview.request";
        static readonly List<Canvas> hidden = new List<Canvas>(); static readonly List<GameObject> copies = new List<GameObject>(); static double next; static int shownFor;

        static ColdHudPreview()
        {
            foreach (var old in Resources.FindObjectsOfTypeAll<GameObject>().Where(o => o.name == CopyName).ToArray()) Object.DestroyImmediate(old);
            EditorApplication.update += Tick; EditorSceneManager.sceneSaving += (scene, path) => Clear(); EditorSceneManager.sceneClosing += (scene, removing) => Clear(); EditorSceneManager.sceneOpened += (scene, mode) => { Clear(); next = EditorApplication.timeSinceStartup + .4; };
            EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.ExitingEditMode) Clear(); }; AssemblyReloadEvents.beforeAssemblyReload += Clear; EditorApplication.quitting += Clear;
        }
        [MenuItem(Menu)] static void Toggle() { EditorPrefs.SetBool(Key, !EditorPrefs.GetBool(Key)); Clear(); next = 0; }
        [MenuItem(Menu, true)] static bool Mark() { UnityEditor.Menu.SetChecked(Menu, !EditorPrefs.GetBool(Key)); return true; }

        static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer || EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + .5; var scene = SceneManager.GetActiveScene();
            if (File.Exists(Request)) { Answer(scene); return; }
            if (EditorPrefs.GetBool(Key) || copies.Count > 0 && shownFor == scene.handle && copies.All(c => c != null)) return;
            Show(scene);
        }
        static void Show(Scene scene)
        {
            Clear(); shownFor = scene.handle; if (!scene.isLoaded || ColdUI.Kit == null) return; var roots = scene.GetRootGameObjects(); if (!roots.Any(r => r.GetComponentInChildren<PlayerScript>(true) != null)) return;
            var canvases = roots.SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).Where(c => c.isRootCanvas && c.enabled && (c.isActiveAndEnabled || c.name == "MinimapCanvas") && c.renderMode != RenderMode.WorldSpace).ToArray(); if (canvases.Length == 0) return;
            int guards = roots.Sum(r => r.GetComponentsInChildren<NPCController>().Length);
            foreach (var canvas in canvases)
            {
                var copy = Object.Instantiate(canvas.gameObject); copy.name = canvas.name; copy.hideFlags = HideFlags.HideAndDontSave; copies.Add(copy); hidden.Add(canvas);
                // Some levels are saved with the HUD off until the opening dialogue ends; the picture shows it as it is in play.
                foreach (Transform part in copy.transform) if (part.name == "TopContainer" || part.name == "BottomContainer") part.gameObject.SetActive(true);
            }
            try { ColdHud.Preview(copies.ToArray(), guards); }
            catch (System.Exception problem) { Debug.LogWarning("The new HUD could not be shown for " + scene.name + ": " + problem.Message); Clear(); shownFor = scene.handle; return; }
            // A picture only: nothing in the copy may answer to a click or to another tool that searches the scene.
            foreach (var copy in copies)
            {
                foreach (var brief in copy.GetComponentsInChildren<ObjectivePresentation>(true)) brief.gameObject.SetActive(false);
                for (int pass = 0; pass < 4; pass++) foreach (var part in copy.GetComponentsInChildren<MonoBehaviour>(true).Reverse()) if (part != null && !(part is Graphic || part is CanvasScaler || part is ColdFrame || part is ColdBleed || part is Mask || part is RectMask2D || part is LayoutGroup || part is LayoutElement || part is ContentSizeFitter)) try { Object.DestroyImmediate(part); } catch (System.Exception) { }
                foreach (var t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags = HideFlags.HideAndDontSave; copy.name = CopyName;
            }
            foreach (var canvas in hidden) canvas.enabled = false; EditorApplication.QueuePlayerLoopUpdate(); UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
        static void Clear()
        {
            foreach (var canvas in hidden) if (canvas != null) canvas.enabled = true; hidden.Clear(); foreach (var copy in copies) if (copy != null) Object.DestroyImmediate(copy); copies.Clear(); shownFor = 0;
        }

        // For checks: a list of scenes; each is opened, shown, drawn to a picture and compared with its file.
        static void Answer(Scene scene)
        {
            var paths = File.ReadAllLines(Request).Where(p => p != "").ToArray(); File.Delete(Request); var report = new List<string>(); Directory.CreateDirectory("Library/ColdHudPreview"); Clear(); bool changed = scene.isDirty;
            void Check(Scene open)
            {
                Show(open); string line = open.name + ": copies " + copies.Count + ", unsaved changes before " + changed + ", with preview " + open.isDirty; if (copies.Count > 0) Draw("Library/ColdHudPreview/" + open.name + ".png");
                var were = hidden.ToArray(); Clear(); report.Add(line + ", restored " + were.Count(c => c.enabled) + " of " + were.Length + ", after " + open.isDirty + ", fog " + RenderSettings.fog + " " + ColorUtility.ToHtmlStringRGB(RenderSettings.fogColor));
            }
            // Other levels are opened beside the current one, so nothing unsaved in it can be lost.
            Check(scene);
            foreach (var path in paths)
            {
                var open = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); SceneManager.SetActiveScene(open); changed = open.isDirty; Check(open);
                SceneManager.SetActiveScene(scene); EditorSceneManager.CloseScene(open, true);
            }
            File.WriteAllText("Library/ColdHudPreview.txt", string.Join("\n", report));
        }
        static void Draw(string file)
        {
            var here = SceneManager.GetActiveScene(); var eye = Camera.allCameras.FirstOrDefault(c => c.gameObject.scene == here && c.CompareTag("MainCamera")); if (eye == null) return; var drawn = copies.SelectMany(c => c.GetComponentsInChildren<Canvas>(true)).Where(c => c.isRootCanvas).ToArray(); var target = new RenderTexture(1280, 592, 24); var before = eye.targetTexture; eye.targetTexture = target;
            foreach (var c in drawn) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = eye; c.planeDistance = eye.nearClipPlane + .5f; } Canvas.ForceUpdateCanvases();
            foreach (var fit in drawn.SelectMany(c => c.GetComponentsInChildren<ColdBleed>(true))) fit.Fit(); foreach (var fit in drawn.SelectMany(c => c.GetComponentsInChildren<ColdFrame>(true))) { fit.useScreenSafeArea = false; fit.Fit(); } Canvas.ForceUpdateCanvases();
            eye.Render(); RenderTexture.active = target; var picture = new Texture2D(1280, 592, TextureFormat.RGB24, false); picture.ReadPixels(new Rect(0, 0, 1280, 592), 0, 0); File.WriteAllBytes(file, picture.EncodeToPNG()); RenderTexture.active = null; eye.targetTexture = before; Object.DestroyImmediate(picture); Object.DestroyImmediate(target);
            foreach (var c in drawn) c.renderMode = RenderMode.ScreenSpaceOverlay;
        }
    }
}
