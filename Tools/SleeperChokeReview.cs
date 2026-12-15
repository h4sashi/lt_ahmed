using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Run only in the disposable validation project. No gameplay scene is saved.
public static class SleeperChokeReview
{
    public static void CalibrateAndRender()
    {
        var models = Directory.GetFiles("Assets/Prefabs/PlayableCharacters", "*.prefab").Select(Path.GetFileNameWithoutExtension)
            .Concat(new[] {"Enemy:Taliban", "Enemy:FaceOff", "Enemy:Bigman"}).ToArray();
        typeof(PairedTakedownAlignmentSetup).GetMethod("Calibrate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            .Invoke(null, new object[] {models, true});
        Render();
    }
    public static void Render() => RenderPhases(new[] {.20f, .35f, .55f, .78f}, "review");
    public static void RenderEnding() => RenderPhases(new[] {.76f, .84f, .90f, .96f}, "ending");
    public static void RenderFinal()
    {
        Render();
        RenderEnding();
        TakedownPoseReview.Render();
    }
    static void RenderPhases(float[] phases, string name)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var pipeline = GraphicsSettings.defaultRenderPipeline;
        var quality = QualitySettings.renderPipeline;
        var materials = new System.Collections.Generic.List<Material>();
        var target = new RenderTexture(600, 600, 24);
        var tile = new Texture2D(600, 600, TextureFormat.RGB24, false);
        var sheet = new Texture2D(2400, 1800, TextureFormat.RGB24, false);
        var active = RenderTexture.active;
        var report = new StringBuilder();
        try
        {
            GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            var camera = new GameObject("Review camera").AddComponent<Camera>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
            camera.scene = scene; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.18f, .2f, .24f);
            camera.orthographic = true; camera.orthographicSize = 1.7f; camera.targetTexture = target;
            var light = new GameObject("Review light").AddComponent<Light>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(light.gameObject, scene);
            light.type = LightType.Directional; light.intensity = 1.8f;
            light.transform.rotation = Quaternion.Euler(35, -35, 0);
            for (int column = 0; column < 4; column++)
            {
                var root = new GameObject("Player"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/Ahmed.prefab"), root.transform);
                var a = model.GetComponentInChildren<Animator>(); a.Rebind(); a.Update(0);
                CharacterVisualScale.FitStanding(model.transform, a, model.GetComponentsInChildren<Renderer>(), CharacterVisualScale.GameplayHeight, 0);
                float opening = Foot(a);
                var enemy = new GameObject("Enemy"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(enemy, scene);
                var v = enemy.AddComponent<Animator>();
                v.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
                enemy.AddComponent<EnemyModelReplacement>().ApplyModel(new EnemyModelCatalog.Entry { id = "Taliban", model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyModels/Taliban.prefab") });
                foreach (var actor in new[] {root, enemy}) foreach (var renderer in actor.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(original => {
                        var m = new Material(Shader.Find("Standard")); materials.Add(m);
                        m.mainTexture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.mainTexture;
                        m.color = actor == root ? new Color(.7f, .85f, 1) : new Color(1, .8f, .7f); return m;
                    }).ToArray();
                var pair = new PairedTakedown { animatorId = 7, attackerState = TakedownContact.Pairs[6] + "_Att", victimState = TakedownContact.Pairs[6] + "_Vic" };
                PairedTakedownAlignment.TryGetOffset(a, v, pair, root.transform, enemy.transform, out var offset); root.transform.position = offset;
                PairedTakedown.SetAnimatorSelection(a, true, 7); PairedTakedown.SetAnimatorSelection(v, true, 7);
                a.Play(pair.AttackerStatePath, 0, 0); v.Play(pair.VictimStatePath, 0, 0); a.Update(0); v.Update(0);
                a.transform.position += Vector3.up * (opening - Foot(a));
                float phase = phases[column];
                a.Play(pair.AttackerStatePath, 0, phase); v.Play(pair.VictimStatePath, 0, phase); a.Update(0); v.Update(0);
                report.AppendLine($"PHASE {phase}, root offset {offset}");
                Dump(report, "raw", a, v);
                var solver = root.AddComponent<TakedownContact>(); solver.Begin(a, v, pair); solver.Apply();
                Dump(report, "solved", a, v);
                for (int row = 0; row < 3; row++)
                {
                    Vector3 centre = (a.GetBoneTransform(HumanBodyBones.Hips).position + v.GetBoneTransform(HumanBodyBones.Hips).position) * .5f + Vector3.up * .35f;
                    camera.transform.position = centre + new[] {new Vector3(0, .7f, 7), new Vector3(7, .7f, 0), new Vector3(-5, 1.2f, 6)}[row];
                    camera.transform.LookAt(centre); camera.Render();
                    RenderTexture.active = target; tile.ReadPixels(new Rect(0, 0, 600, 600), 0, 0); tile.Apply();
                    sheet.SetPixels(column * 600, (2-row)*600, 600, 600, tile.GetPixels());
                }
                Object.DestroyImmediate(root); Object.DestroyImmediate(enemy);
            }
            sheet.Apply(); File.WriteAllBytes("/private/tmp/lt-ahmed-choke-" + name + ".png", sheet.EncodeToPNG());
            File.WriteAllText("/private/tmp/lt-ahmed-choke-" + name + ".txt", report.ToString());
        }
        finally
        {
            RenderTexture.active = active; GraphicsSettings.defaultRenderPipeline = pipeline; QualitySettings.renderPipeline = quality;
            EditorSceneManager.ClosePreviewScene(scene);
            Object.DestroyImmediate(target); Object.DestroyImmediate(tile); Object.DestroyImmediate(sheet);
            foreach (var m in materials) Object.DestroyImmediate(m);
        }
    }
    static float Foot(Animator a) => Mathf.Min(a.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, a.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
    static void Dump(StringBuilder report, string label, Animator a, Animator v)
    {
        report.AppendLine(label);
        foreach (var actor in new[] {a, v}) foreach (var bone in new[] {HumanBodyBones.Hips, HumanBodyBones.Chest, HumanBodyBones.Neck, HumanBodyBones.Head,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand})
            report.AppendLine((actor == a ? "A " : "V ") + bone + " " + actor.GetBoneTransform(bone).position.ToString("F4"));
    }
}
