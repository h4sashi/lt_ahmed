using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Copy temporarily into Assets/Editor, wait for compilation, then write a capture
// label to Library/ThroughWallRenderValidation.request. Results are written to
// Logs/through-wall-render-validation.txt. Remove the temporary Editor copy afterward.
// Uses an isolated preview scene with a Game camera, the real project pipelines,
// silhouette materials and TakedownSilhouettes scopes; open scenes are retained.
[InitializeOnLoad]
internal static class ThroughWallRenderValidation
{
    const string Request = "Library/ThroughWallRenderValidation.request";
    const string Report = "Logs/through-wall-render-validation.txt";

    static ThroughWallRenderValidation() { EditorApplication.update += Tick; }

    static void Tick()
    {
        if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        string label = File.ReadAllText(Request).Trim();
        File.Delete(Request);
        try { Run(label); }
        catch (Exception e) { Directory.CreateDirectory("Logs"); File.WriteAllText(Report, "FAIL\n" + e); Debug.LogException(e); }
    }

    static void Run(string label)
    {
        Directory.CreateDirectory("Logs");
        AssetDatabase.ImportAsset("Assets/Settings/URP-HighFidelity-Renderer.asset", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var log = new StringBuilder("Actual GPU pixel comparisons; " + Application.unityVersion + "\n");
        var scene = EditorSceneManager.NewPreviewScene();
        var owned = new List<Object>();
        RenderPipelineAsset previousPipeline = QualitySettings.renderPipeline;
        RenderTexture previousTarget = RenderTexture.active;
        int failures = 0;
        try
        {
            var cameraObject = new GameObject("Through-wall validation camera");
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.scene = scene;
            camera.cameraType = CameraType.Game;
            camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(scene);
            camera.transform.position = new Vector3(0, 1, -8);
            camera.transform.rotation = Quaternion.identity;
            camera.orthographic = true;
            camera.orthographicSize = 2;
            camera.aspect = 2;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 30;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = (1 << 0) | (1 << 7) | (1 << 8);
            camera.useOcclusionCulling = false;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var target = new RenderTexture(512, 256, 24, RenderTextureFormat.ARGB32);
            owned.Add(target); target.Create(); camera.targetTexture = target;
            var wallMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            wallMaterial.SetColor("_BaseColor", new Color(.12f, .12f, .12f, 1)); owned.Add(wallMaterial);
            var bodyMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            bodyMaterial.SetColor("_BaseColor", Color.cyan); owned.Add(bodyMaterial);
            var lightObject = new GameObject("Validation light");
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            lightObject.transform.rotation = Quaternion.Euler(30, 0, 0);
            var light = lightObject.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 2;
            GameObject wall = Primitive(scene, PrimitiveType.Cube, Vector3.zero, 0, wallMaterial);
            wall.transform.position = new Vector3(0, 1, -1);
            wall.transform.localScale = new Vector3(6, 4, .2f);
            Primitive(scene, PrimitiveType.Capsule, new Vector3(-1.25f, 1, 0), 7, bodyMaterial);
            Primitive(scene, PrimitiveType.Capsule, new Vector3(1.25f, 1, 0), 8, bodyMaterial);

            foreach (string quality in new[] { "Performant", "Balanced", "HighFidelity" })
            {
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/URP-" + quality + ".asset");
                foreach (var data in pipeline.rendererDataList)
                {
                    data.SetDirty();
                    foreach (var feature in data.rendererFeatures.OfType<RenderObjects>().Where(f => f.name == "PlayerHidden" || f.name == "EnemyHidden"))
                        log.AppendLine(quality + " " + feature.name + " mask=" + (int)feature.settings.filterSettings.LayerMask + " enabled=" + feature.isActive);
                }
                QualitySettings.renderPipeline = pipeline;
                wall.SetActive(false);
                Capture(camera, null); // Warm up the pipeline and shader variants.
                Color32[] clear = Capture(camera, "Logs/xray-" + label + "-" + quality + "-clear.png");
                Color32[] clearSuppressed;
                using (var scope = new TakedownSilhouettes()) clearSuppressed = Capture(camera, null);
                int clearChanges = Changed(clear, clearSuppressed, 0, 512);

                wall.SetActive(true);
                Color32[] hidden = Capture(camera, "Logs/xray-" + label + "-" + quality + "-wall.png");
                Color32[] suppressed;
                var first = new TakedownSilhouettes();
                var second = new TakedownSilhouettes();
                try
                {
                    first.Dispose();
                    suppressed = Capture(camera, "Logs/xray-" + label + "-" + quality + "-suppressed.png");
                }
                finally { first.Dispose(); second.Dispose(); }
                Color32[] restored = Capture(camera, null);
                int playerChanges = Changed(hidden, suppressed, 80, 256);
                int enemyChanges = Changed(hidden, suppressed, 256, 432);
                int restoreChanges = Changed(hidden, restored, 0, 512);
                bool passed = playerChanges > 100 && enemyChanges > 100 && clearChanges < 30 && restoreChanges < 30;
                if (!passed) failures++;
                log.AppendLine(quality + ": " + (passed ? "PASS" : "FAIL") +
                    " player silhouette pixels=" + playerChanges + ", enemy silhouette pixels=" + enemyChanges +
                    ", unoccluded overlay changes=" + clearChanges + ", restored-frame changes=" + restoreChanges);
            }
        }
        finally
        {
            QualitySettings.renderPipeline = previousPipeline;
            RenderTexture.active = previousTarget;
            EditorSceneManager.ClosePreviewScene(scene);
            foreach (Object item in owned) if (item != null) Object.DestroyImmediate(item);
        }
        log.AppendLine("RESULT: " + (failures == 0 ? "PASS" : "FAIL") + "; failing profiles=" + failures);
        Directory.CreateDirectory("Logs");
        File.WriteAllText(Report, log.ToString());
        Debug.Log(log.ToString());
    }

    static GameObject Primitive(Scene scene, PrimitiveType type, Vector3 position, int layer, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        SceneManager.MoveGameObjectToScene(go, scene);
        go.transform.position = position; go.layer = layer;
        go.GetComponent<Renderer>().sharedMaterial = material;
        return go;
    }

    static Color32[] Capture(Camera camera, string path)
    {
        camera.Render();
        RenderTexture.active = camera.targetTexture;
        var texture = new Texture2D(512, 256, TextureFormat.RGBA32, false);
        try
        {
            texture.ReadPixels(new Rect(0, 0, 512, 256), 0, 0); texture.Apply();
            if (path != null) File.WriteAllBytes(path, texture.EncodeToPNG());
            return texture.GetPixels32();
        }
        finally { Object.DestroyImmediate(texture); }
    }

    static int Changed(Color32[] a, Color32[] b, int startX, int endX)
    {
        int changed = 0;
        for (int y = 32; y < 224; y++) for (int x = startX; x < endX; x++)
        {
            int i = y * 512 + x;
            if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) > 30) changed++;
        }
        return changed;
    }
}
