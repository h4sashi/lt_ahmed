using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.PackageManager;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using SleepySailor.Studio;

namespace SleepySailor.Studio.Editor
{
    [Serializable] internal class FrameManifest
    { public int width, height, fps, frameCount; public ThemeData[] themes; }
    [Serializable] internal class ThemeData
    { public string name; public TrackData[] tracks; public RectData[] crops, layers; }
    [Serializable] internal class RectData
    { public string name; public int x, y, width, height; }
    [Serializable] internal class TrackData : RectData
    { public string[] frames; }

    // The source PNGs live in Artwork~ so they are not imported twice. All generated
    // assets reside in the consuming project, not in an immutable UPM cache.
    internal sealed class StudioSplashTextureImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(StudioSplashInstaller.Output + "/Artwork/", StringComparison.Ordinal)) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Single;
            t.spritePixelsPerUnit = 100;
            var settings = new TextureImporterSettings();
            t.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            t.SetTextureSettings(settings);
            t.alphaSource = TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency = true;
            t.mipmapEnabled = false;
            t.npotScale = TextureImporterNPOTScale.None;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.maxTextureSize = 1024;
            t.isReadable = false;
            t.sRGBTexture = true;
        }
    }

    public sealed class StudioSplashInstaller : EditorWindow
    {
        internal const string Output = "Assets/SleepySailor/StudioSplash/Generated";
        const string PackageId = "com.sleepysailor.studiosplash";
        enum Edition { Dark, Light, TransparentDark, TransparentLight }
        [SerializeField] Edition edition;
        [SerializeField] bool editableMotion;
        [SerializeField] SceneAsset destination;
        [SerializeField] bool preload = true;
        [SerializeField] bool addToBuild = true;

        [MenuItem("Tools/Sleepy Sailor/Install Studio Splash")]
        public static void Open() => GetWindow<StudioSplashInstaller>("Studio Splash");
        void OnGUI()
        {
            EditorGUILayout.LabelField("Sleepy Sailor Interactive", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Generate real Unity .anim, .controller and .prefab assets from the approved transparent animation. The faithful mode preserves all 135 source frames. Editable mode recreates the motion with separate artwork layers.", MessageType.Info);
            edition = (Edition)EditorGUILayout.EnumPopup("Edition", edition);
            editableMotion = EditorGUILayout.Toggle("Editable motion (approx.)", editableMotion);
            destination = (SceneAsset)EditorGUILayout.ObjectField("Next Scene (optional)", destination, typeof(SceneAsset), false);
            preload = EditorGUILayout.Toggle("Preload next scene", preload);
            addToBuild = EditorGUILayout.Toggle("Add startup to scene list", addToBuild);
            EditorGUILayout.Space();
            if (GUILayout.Button("Generate Prefabs & Animation Clips")) Execute(false);
            if (GUILayout.Button("Generate & Install Startup Scene")) Execute(true);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Output", Output, EditorStyles.wordWrappedLabel);
            EditorGUILayout.HelpBox("Existing generated assets are reused, not overwritten. Verify the scene order in the active Build Profile. Transparent variants need an underlying camera/UI to composite against.", MessageType.None);
        }
        void Execute(bool install)
        {
            try
            {
                GenerateAll();
                string mode = editableMotion ? "Editable" : "Faithful";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(edition, mode));
                if (prefab == null) throw new InvalidOperationException("Generated prefab was not found.");
                if (install) InstallScene(prefab, destination, preload, addToBuild);
                Selection.activeObject = prefab;
                EditorGUIUtility.PingObject(prefab);
                Debug.Log("Sleepy Sailor: generated assets at " + Output);
            }
            catch (Exception ex) { Debug.LogException(ex); EditorUtility.DisplayDialog("Studio Splash", ex.Message, "OK"); }
            finally { EditorUtility.ClearProgressBar(); }
        }

        // Can also be called from CI via -executeMethod after opening a Unity project.
        public static void GenerateAll()
        {
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(StudioSplashInstaller).Assembly);
            if (info == null || info.name != PackageId) throw new InvalidOperationException("Install this folder as a UPM package first.");
            string source = Path.Combine(info.resolvedPath, "Artwork~");
            var m = JsonUtility.FromJson<FrameManifest>(File.ReadAllText(Path.Combine(source, "FrameManifest.json")));
            if (m == null || m.width != 1280 || m.height != 720 || m.fps != 30 || m.frameCount != 135 || m.themes == null || m.themes.Length != 2)
                throw new InvalidDataException("Unexpected frame manifest.");
            Directory.CreateDirectory(Output + "/Artwork");
            Directory.CreateDirectory(Output + "/Animations");
            Directory.CreateDirectory(Output + "/Prefabs");
            Directory.CreateDirectory(Output + "/Scenes");
            foreach (string file in Directory.GetFiles(source, "*.png", SearchOption.AllDirectories))
            {
                string rel = file.Substring(source.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string dest = Path.Combine(Output, "Artwork", rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest));
                if (!File.Exists(dest)) File.Copy(file, dest);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var theme in m.themes)
            {
                EditorUtility.DisplayProgressBar("Studio Splash", "Generating " + theme.name + " animation assets", theme.name == "Dark" ? .35f : .75f);
                BuildTheme(theme, m, false);
                BuildTheme(theme, m, true);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.ClearProgressBar();
        }
        [MenuItem("Tools/Sleepy Sailor/Validate Generated Assets")]
        public static void ValidateGeneratedAssets()
        {
            int checkedCount = 0;
            foreach (Edition edition in Enum.GetValues(typeof(Edition)))
            foreach (string mode in new[] { "Faithful", "Editable" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(edition, mode));
                if (prefab == null) throw new InvalidOperationException("Generate missing prefab: " + edition + " " + mode);
                var instance = UnityEngine.Object.Instantiate(prefab);
                try
                {
                    var animator = instance.GetComponentInChildren<Animator>();
                    var clip = animator.runtimeAnimatorController.animationClips.Single();
                    if (Mathf.Abs(clip.length - StudioSplashController.Duration) > .02f || Mathf.Abs(clip.frameRate - 30f) > .01f)
                        throw new InvalidDataException("Unexpected animation length or rate: " + clip.name);
                    foreach (var binding in AnimationUtility.GetCurveBindings(clip).Concat(AnimationUtility.GetObjectReferenceCurveBindings(clip)))
                        if (AnimationUtility.GetAnimatedObject(animator.gameObject, binding) == null)
                            throw new InvalidDataException("Unresolved binding: " + binding.path + "/" + binding.propertyName);
                    clip.SampleAnimation(animator.gameObject, 4.5f);
                    if (mode == "Faithful")
                    {
                        var image = animator.transform.Find("Frame").GetComponent<Image>();
                        if (image.sprite == null || image.rectTransform.rect.width < 200)
                            throw new InvalidDataException("Final sprite missing or unexpectedly small.");
                    }
                    checkedCount++;
                }
                finally { DestroyImmediate(instance); }
            }
            Debug.Log("Sleepy Sailor: validated " + checkedCount + " generated prefabs, durations and animation binding paths.");
        }
        static string PrefabPath(Edition e, string mode) => Output + "/Prefabs/StudioSplash_" + e + "_" + mode + ".prefab";
        static Sprite LoadSprite(string theme, string folder, string name)
        {
            string path = Output + "/Artwork/" + theme + "/" + folder + "/" + name + ".png";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidDataException("Sprite import failed: " + path);
            return sprite;
        }
        static void BuildTheme(ThemeData theme, FrameManifest m, bool editable)
        {
            string mode = editable ? "Editable" : "Faithful";
            string prefix = Output + "/Animations/StudioIntro_" + theme.name + "_" + mode;
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(prefix + ".anim");
            if (clip == null)
            {
                clip = new AnimationClip { name = "StudioIntro_" + theme.name + "_" + mode, frameRate = m.fps, wrapMode = WrapMode.Once };
                if (editable) BuildEditableClip(clip, theme, m); else BuildFaithfulClip(clip, theme, m);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = false;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, prefix + ".anim");
            }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(prefix + ".controller");
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPathWithClip(prefix + ".controller", clip);
                var sm = controller.layers[0].stateMachine;
                sm.defaultState.name = "Intro";
                EditorUtility.SetDirty(sm.defaultState);
                EditorUtility.SetDirty(controller);
            }
            bool dark = theme.name == "Dark";
            foreach (Edition e in dark ? new[] { Edition.Dark, Edition.TransparentDark } : new[] { Edition.Light, Edition.TransparentLight })
            {
                string path = PrefabPath(e, mode);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) continue;
                GameObject root = CreateRoot(theme, m, controller, editable, e);
                try { PrefabUtility.SaveAsPrefabAsset(root, path); }
                finally { DestroyImmediate(root); }
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) throw new IOException("Prefab save failed: " + path);
            }
        }

        static Vector2 Position(RectData r, FrameManifest m) => new Vector2(r.x + r.width / 2f - m.width / 2f, m.height / 2f - r.y - r.height / 2f);
        static RectTransform Child(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(.5f, .5f);
            rt.localScale = Vector3.one;
            return rt;
        }
        static Image ImageOn(RectTransform rt, Sprite sprite = null)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            return image;
        }
        static RectTransform AddArtwork(Transform parent, RectData r, FrameManifest m, Sprite sprite, string name)
        {
            var rt = Child(parent, name);
            rt.sizeDelta = new Vector2(r.width, r.height);
            rt.anchoredPosition = Position(r, m);
            ImageOn(rt, sprite);
            return rt;
        }
        static GameObject CreateRoot(ThemeData theme, FrameManifest m, AnimatorController controller, bool editable, Edition e)
        {
            var root = new GameObject("SleepySailorSplash", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(m.width, m.height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var bg = Child(root.transform, "Background");
            bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.offsetMin = bg.offsetMax = Vector2.zero;
            var background = ImageOn(bg);
            var stage = Child(root.transform, "Stage");
            stage.sizeDelta = new Vector2(m.width, m.height);
            var motion = Child(stage, "Motion");
            motion.sizeDelta = stage.sizeDelta;
            var animator = motion.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (editable)
            {
                var disc = DiscRect();
                var d = AddArtwork(motion, disc, m, LoadSprite(theme.name, "Layers", "RevealDisc"), "RevealDisc");
                d.gameObject.AddComponent<CanvasGroup>().alpha = 0;
                foreach (var r in theme.layers)
                {
                    var child = AddArtwork(motion, r, m, LoadSprite(theme.name, "Layers", r.name), r.name);
                    child.gameObject.AddComponent<CanvasGroup>().alpha = 0;
                }
            }
            else
            {
                string first = theme.tracks[0].frames[0];
                var r = theme.crops.First(v => v.name == first);
                AddArtwork(motion, r, m, LoadSprite(theme.name, "Faithful", first), "Frame");
            }
            var splash = root.AddComponent<StudioSplashController>();
            splash.backgroundMode = e == Edition.Dark ? StudioSplashController.BackgroundMode.Black : e == Edition.Light ? StudioSplashController.BackgroundMode.White : StudioSplashController.BackgroundMode.Transparent;
            splash.Configure(animator, motion, background);
            return root;
        }

        static void SetFloat(AnimationClip clip, string path, Type type, string property, AnimationCurve curve)
            => AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), curve);
        static AnimationCurve Stepped(List<Keyframe> keys)
        {
            var c = new AnimationCurve(keys.ToArray());
            for (int i = 0; i < c.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.Constant);
            }
            return c;
        }
        static void BuildFaithfulClip(AnimationClip clip, ThemeData theme, FrameManifest m)
        {
            var seq = theme.tracks[0].frames;
            if (seq.Length != m.frameCount) throw new InvalidDataException("Frame count mismatch");
            var crops = theme.crops.ToDictionary(x => x.name);
            var sprites = new List<ObjectReferenceKeyframe>();
            var x = new List<Keyframe>(); var y = new List<Keyframe>();
            var w = new List<Keyframe>(); var h = new List<Keyframe>();
            string prev = null;
            for (int i = 0; i <= m.frameCount; i++)
            {
                string name = seq[Math.Min(i, m.frameCount - 1)];
                if (name == prev && i != m.frameCount) continue;
                prev = name;
                float time = i / (float)m.fps;
                var r = crops[name]; var pos = Position(r, m);
                sprites.Add(new ObjectReferenceKeyframe { time = time, value = LoadSprite(theme.name, "Faithful", name) });
                x.Add(new Keyframe(time, pos.x)); y.Add(new Keyframe(time, pos.y));
                w.Add(new Keyframe(time, r.width)); h.Add(new Keyframe(time, r.height));
            }
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("Frame", typeof(Image), "m_Sprite"), sprites.ToArray());
            SetFloat(clip, "Frame", typeof(RectTransform), "m_AnchoredPosition.x", Stepped(x));
            SetFloat(clip, "Frame", typeof(RectTransform), "m_AnchoredPosition.y", Stepped(y));
            SetFloat(clip, "Frame", typeof(RectTransform), "m_SizeDelta.x", Stepped(w));
            SetFloat(clip, "Frame", typeof(RectTransform), "m_SizeDelta.y", Stepped(h));
        }
        static AnimationCurve Smooth(params float[] pairs)
        {
            var keys = new List<Keyframe>();
            for (int i = 0; i < pairs.Length; i += 2) keys.Add(new Keyframe(pairs[i], pairs[i + 1], 0f, 0f));
            return new AnimationCurve(keys.ToArray());
        }
        static RectData DiscRect() => new RectData { name = "RevealDisc", x = 562, y = 242, width = 156, height = 156 };
        static void BuildEditableClip(AnimationClip clip, ThemeData theme, FrameManifest m)
        {
            const float end = StudioSplashController.Duration;
            SetFloat(clip, "RevealDisc", typeof(CanvasGroup), "m_Alpha", Smooth(0,0,.13f,0,.24f,1,.85f,1,1.27f,0,end,0));
            for (int axis=0; axis<2; axis++) SetFloat(clip, "RevealDisc", typeof(Transform), axis==0?"m_LocalScale.x":"m_LocalScale.y", Smooth(0,.05f,.13f,.05f,.48f,1.06f,.64f,1,1.3f,.8f,end,.8f));
            foreach (var r in theme.layers)
            {
                float start, finish, offset;
                if (r.name == "Mascot" || r.name == "Flag") { start=.17f; finish=.77f; offset=145; }
                else if (r.name.StartsWith("Sleep0", StringComparison.Ordinal)) { int index=r.name[r.name.Length-1]-'0'; start=1.08f+(index-1)*.11f; finish=start+.27f; offset=19; }
                else if (r.name.StartsWith("Sleepy_", StringComparison.Ordinal)) { int index=r.name[r.name.Length-1]-'1'; start=1.55f+index*.065f; finish=start+.28f; offset=44; }
                else if (r.name.StartsWith("Sailor_", StringComparison.Ordinal)) { int index=r.name[r.name.Length-1]-'1'; start=1.93f+index*.065f; finish=start+.28f; offset=44; }
                else { start=2.48f; finish=2.81f; offset=26; }
                float finalY = Position(r,m).y;
                SetFloat(clip,r.name,typeof(CanvasGroup),"m_Alpha",Smooth(0,0,start,0,start+.11f,1,end,1));
                SetFloat(clip,r.name,typeof(RectTransform),"m_AnchoredPosition.y",Smooth(0,finalY+offset,start,finalY+offset,finish-.08f,finalY-3,finish,finalY,end,finalY));
            }
        }
        static void InstallScene(GameObject prefab, SceneAsset destination, bool preload, bool addToBuild)
        {
            string destPath = destination == null ? "" : AssetDatabase.GetAssetPath(destination);
            if (destPath.StartsWith("Packages/", StringComparison.Ordinal)) throw new InvalidOperationException("Select a destination scene in Assets/.");
            string path = AssetDatabase.GenerateUniqueAssetPath(Output + "/Scenes/StudioSplash.unity");
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var cameraObject = new GameObject("Splash Camera", typeof(Camera));
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.GetComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.cullingMask = 0;
                camera.backgroundColor = prefab.name.Contains("Light") ? Color.white : Color.black;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                var c = instance.GetComponent<StudioSplashController>();
                c.nextScene = destPath;
                c.preloadNextScene = preload;
                PrefabUtility.RecordPrefabInstancePropertyModifications(c);
                if (!EditorSceneManager.SaveScene(scene, path)) throw new IOException("Could not save startup scene.");
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
            if (addToBuild)
            {
                var list = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
                // Avoid stacking old generated startup scenes; leave them on disk.
                list.RemoveAll(s => s.path.StartsWith(Output + "/Scenes/StudioSplash", StringComparison.Ordinal));
                list.Insert(0, new EditorBuildSettingsScene(path,true));
                if (!string.IsNullOrEmpty(destPath))
                {
                    var existing = list.FirstOrDefault(s=>s.path==destPath);
                    if (existing == null) list.Add(new EditorBuildSettingsScene(destPath,true));
                    else existing.enabled = true;
                }
                EditorBuildSettings.scenes = list.ToArray();
            }
            Debug.Log("Sleepy Sailor: startup scene created: " + path + ". Check active Build Profile scene order.");
        }
    }
}
