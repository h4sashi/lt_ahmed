using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Runs in the isolated fixture with the project's actual enemy render passes.
public static class EnemySilhouetteValidation
{
    const string Output = "/private/tmp/lt-ahmed-enemy-roster";
    static Camera camera;
    static SkinnedMeshRenderer[] bodies;
    static UniversalRenderPipelineAsset pipeline;
    static int frames, variant;
    static int checks;

    static void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        checks++;
        Debug.Log("PASS: " + message);
    }

    public static void Run()
    {
        try
        {
            Directory.CreateDirectory(Output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = Resources.Load<EnemyModelCatalog>("EnemyModels");
            bodies = new SkinnedMeshRenderer[4];
            for (int i = 0; i < 4; i++)
            {
                var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"));
                root.transform.SetPositionAndRotation(new Vector3((i - 1.5f) * 2, 0, 0), Quaternion.identity);
                root.transform.localScale = Vector3.one;
                root.GetComponent<EnemyModelReplacement>().ApplyModel(catalog.models[i]);
                foreach (var script in root.GetComponentsInChildren<MonoBehaviour>(true))
                    if (script != null) script.enabled = false;
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true)) canvas.gameObject.SetActive(false);
                foreach (var agent in root.GetComponentsInChildren<NavMeshAgent>(true)) agent.enabled = false;
                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                    if (!(renderer is SkinnedMeshRenderer)) renderer.enabled = false;
                bodies[i] = root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.enabled);
                var animator = root.GetComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Opaque wall occluding all four enemies";
            wall.transform.position = new Vector3(0, 1, 2);
            wall.transform.localScale = new Vector3(12, 5, .2f);
            var wallMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            wallMaterial.SetColor("_BaseColor", new Color(.16f, .18f, .2f));
            wall.GetComponent<Renderer>().sharedMaterial = wallMaterial;
            camera = new GameObject("Silhouette validation camera").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(0, 1, 8), Quaternion.Euler(0, 180, 0));
            camera.orthographic = true;
            camera.orthographicSize = 1.4f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.gray;
            camera.cullingMask = (1 << 0) | (1 << LayerMask.NameToLayer("Enemy"));
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            SetVariant();
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }
        catch (Exception e) { Fail(e); }
    }

    static void SetVariant()
    {
        string quality = new[] {"Performant", "Balanced", "HighFidelity"}[variant / 2];
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/URP-" + quality + "-Renderer.asset");
        var hidden = renderer.rendererFeatures.Single(f => f.name == "EnemyHidden") as RenderObjects;
        var visible = renderer.rendererFeatures.Single(f => f.name == "EnemyVisible") as RenderObjects;
        int mask = 1 << LayerMask.NameToLayer("Enemy");
        Check(hidden != null && visible != null && hidden.settings.filterSettings.LayerMask == mask &&
            visible.settings.filterSettings.LayerMask == mask, quality + " includes whole enemy bodies in both passes");
        Check(hidden.settings.overrideDepthState && hidden.settings.depthCompareFunction == CompareFunction.Greater &&
            !hidden.settings.enableWrite, quality + " draws the silhouette only behind geometry without writing depth");
        var material = hidden.settings.overrideMaterial;
        Check(material.GetTexture("_BaseMap") == null && material.GetColor("_BaseColor").a > 0 &&
            material.GetColor("_BaseColor").a < 1 && material.GetFloat("_ZWrite") == 0,
            "Red transparency covers every UV without a particle texture mask");
        pipeline = UniversalRenderPipelineAsset.Create(renderer);
        pipeline.msaaSampleCount = variant % 2 == 0 ? 1 : 4;
        pipeline.renderScale = 1;
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        camera.targetTexture = new RenderTexture(1600, 560, 24) {antiAliasing = pipeline.msaaSampleCount};
        camera.targetTexture.Create();
        frames = 0;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || ++frames < 35) return;
        try
        {
            // Read the camera's regular URP render after skinning has updated.
            var previous = RenderTexture.active;
            RenderTexture.active = camera.targetTexture;
            var capture = new Texture2D(1600, 560, TextureFormat.RGB24, false);
            capture.ReadPixels(new Rect(0, 0, 1600, 560), 0, 0);
            capture.Apply();
            File.WriteAllBytes(Output + "/enemy-silhouette-" + variant + ".png", capture.EncodeToPNG());
            for (int model = 0; model < bodies.Length; model++)
            {
                // Renderer bounds include a conservative animation margin;
                // use the posed geometry to locate the actual body bands.
                var mesh = new Mesh();
                bodies[model].BakeMesh(mesh);
                var vertices = mesh.vertices.Select(bodies[model].transform.TransformPoint).ToArray();
                var bounds = new Bounds(vertices[0], Vector3.zero);
                foreach (var vertex in vertices) bounds.Encapsulate(vertex);
                Object.Destroy(mesh);
                var low = camera.WorldToViewportPoint(bounds.min);
                var high = camera.WorldToViewportPoint(bounds.max);
                int left = Mathf.Clamp((int)(Mathf.Min(low.x, high.x) * capture.width), 0, capture.width - 1);
                int right = Mathf.Clamp((int)(Mathf.Max(low.x, high.x) * capture.width), left + 1, capture.width);
                float bottom = Mathf.Min(low.y, high.y), top = Mathf.Max(low.y, high.y);
                for (int band = 0; band < 4; band++)
                {
                    int count = 0;
                    int y0 = Mathf.Clamp((int)(Mathf.Lerp(bottom, top, band / 4f) * capture.height), 0, capture.height - 1);
                    int y1 = Mathf.Clamp((int)(Mathf.Lerp(bottom, top, (band + 1) / 4f) * capture.height), y0 + 1, capture.height);
                    for (int y = y0; y < y1; y++)
                        for (int x = left; x < right; x++)
                        {
                            Color c = capture.GetPixel(x, y);
                            if (c.r > c.g * 1.25f && c.r > c.b * 1.4f) count++;
                        }
                    Check(count > 60, "Variant " + variant + " model " + model + " body band " + band + " has red silhouette pixels: " + count);
                }
            }
            RenderTexture.active = previous;
            Object.Destroy(capture);
            var target = camera.targetTexture;
            camera.targetTexture = null;
            target.Release(); Object.Destroy(target);
            if (++variant < 6) { SetVariant(); return; }
            File.WriteAllText(Output + "/silhouette-result.txt", "PASS: " + checks + " render checks; four complete bodies behind an opaque wall, all three renderers, MSAA off and 4x.\n");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Fail(e); }
    }

    static void Fail(Exception e)
    {
        Debug.LogException(e);
        File.WriteAllText(Output + "/silhouette-result.txt", e.ToString());
        EditorApplication.update -= Tick;
        EditorApplication.Exit(1);
    }
}
