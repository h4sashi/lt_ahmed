using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class EnemyRosterValidation
{
    const string Output = "/private/tmp/lt-ahmed-enemy-roster";
    static int checks;
    static IEnumerator routine;
    static double deadline;
    static string runtimeError;
    static readonly BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("FAILED: " + message);
        checks++;
        Debug.Log("PASS: " + message);
    }

    public static void Build()
    {
        try { EnemyModelSetup.BuildAssets(); Validate(); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    public static void Validate()
    {
        try
        {
            Directory.CreateDirectory(Output);
            var catalog = Resources.Load<EnemyModelCatalog>("EnemyModels");
            Check(catalog != null && catalog.models.Length == 4, "All four enemy types are connected");
            var scene = SceneManager.GetActiveScene();
            for (int cycle = 0; cycle < 10; cycle++)
                Check(Enumerable.Range(0, 4).Select(_ => EnemyModelReplacement.DrawModel(catalog, scene).id).Distinct().Count() == 4,
                    "Each shuffled four-enemy group uses every model, cycle " + cycle);
            foreach (var entry in catalog.models)
            {
                var prefabRig = entry.model.GetComponent<Animator>();
                Check(prefabRig.avatar != null && prefabRig.avatar.isValid && prefabRig.avatar.isHuman, entry.id + " humanoid avatar");
                foreach (string path in new[] {"Assets/Prefabs/Terrorist.prefab", "Assets/StandaloneEnemy.prefab"})
                    ValidateSwap(entry, path);
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText(Output + "/asset-result.txt", "PASS: " + checks + " native asset, distribution and animation checks\n");
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Output + "/asset-result.txt", e.ToString());
            Debug.LogException(e); EditorApplication.Exit(1);
        }
    }

    static void ValidateSwap(EnemyModelCatalog.Entry entry, string path)
    {
        var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        try
        {
            actor.transform.SetPositionAndRotation(new Vector3(4, 2, 7), Quaternion.Euler(0, 123, 0));
            var position = actor.transform.position;
            var rotation = actor.transform.rotation;
            var scale = actor.transform.localScale;
            var animator = actor.GetComponent<Animator>();
            var controller = animator.runtimeAnimatorController;
            var icons = actor.GetComponentsInChildren<SpriteRenderer>(true).Select(r => (renderer: r, layer: r.gameObject.layer)).ToArray();
            var canvases = actor.GetComponentsInChildren<Canvas>(true).Select(c => (canvas: c, active: c.gameObject.activeInHierarchy)).ToArray();
            var weapon = actor.GetComponent<Weapon>();
            var origin = weapon != null ? weapon.origin : null;
            var agent = actor.GetComponent<NavMeshAgent>();
            var npc = actor.GetComponent<NPCController>();
            var legacyBodyParts = actor.GetComponentsInChildren<MeshRenderer>(true)
                .Where(r => r.GetComponentInParent<Canvas>() == null).ToArray();
            int originalRootLayer = actor.layer;
            int originalBodyLayer = actor.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .First(skin => skin.enabled && skin.gameObject.activeInHierarchy).gameObject.layer;
            var view = npc != null && npc.fovMesh != null ? npc.fovMesh.GetComponent<Renderer>() : null;
            bool viewEnabled = view != null && view.enabled;
            if (path != "Assets/StandaloneEnemy.prefab")
                Check(actor.GetComponent<EnemyModelReplacement>() != null, "Saved replacement component resolves: " + path);
            var swap = actor.GetComponent<EnemyModelReplacement>() ?? actor.AddComponent<EnemyModelReplacement>();
            Check(swap.ApplyModel(entry), path + " accepts " + entry.id);
            Check(swap.ApplyModel(entry) && swap.AppliedModelId == entry.id, "Replacement is idempotent");
            Check(actor.GetComponent<Animator>() == animator && animator.runtimeAnimatorController == controller &&
                animator.avatar == entry.model.GetComponent<Animator>().avatar, "Root Animator and original controller remain connected");
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            Check(actor.transform.position == position && actor.transform.rotation == rotation && actor.transform.localScale == scale,
                "Placement and root scale are preserved");
            Check(actor.GetComponentsInChildren<Animator>().Count(a => a.avatar != null) == 1, "One live humanoid Animator owns the actor");
            Check(icons.All(icon => icon.renderer != null && icon.renderer.gameObject.layer == icon.layer), "Minimap/support icon layers are preserved");
            Check(view == null || view.enabled == viewEnabled, "Field-of-view renderer visibility is preserved");
            Check(canvases.All(c => c.canvas != null && c.canvas.gameObject.activeInHierarchy == c.active), "Camp interaction canvas visibility is preserved");
            if (weapon != null)
            {
                Check(weapon.origin == origin && origin.parent.parent == animator.GetBoneTransform(HumanBodyBones.RightHand), "Original firing origin and rifle attach to the new hand");
                Check(actor.GetComponent<NavMeshAgent>() == agent, "Original navigation agent remains attached");
                var lod = actor.GetComponent<LODGroup>();
                Check(lod != null && lod.GetLODs().Single().renderers.Contains(origin.parent.GetComponent<MeshRenderer>()), "New body and rifle share distant culling");
            }
            var skins = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Where(skin => skin.enabled).ToArray();
            Check(skins.Length == 1 && skins.All(s => s.bones.All(b => b != null) && s.rootBone != null), "Only the new bound body is visible");
            if (npc == null)
                Check(legacyBodyParts.All(r => !r.enabled || !r.gameObject.activeInHierarchy), "Retired camp costume parts are hidden");
            Check(actor.layer == originalRootLayer, "Root interaction layer is preserved");
            Check(skins.All(s => s.gameObject.layer == (npc != null ? LayerMask.NameToLayer("Enemy") : originalBodyLayer)),
                "Entire combat body uses the silhouette layer; camp bodies retain their authored layer");
            var carry = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Resources/CarryBodyEnemy.controller");
            foreach (var clip in controller.animationClips.Concat(carry.animationClips).Distinct())
            {
                Check(clip.isHumanMotion, "Retargetable clip: " + clip.name);
                var graph = PlayableGraph.Create("Enemy replacement animation check");
                try
                {
                    var playable = AnimationClipPlayable.Create(graph, clip);
                    AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(playable);
                    graph.Play();
                    Vector3 firstHead = Vector3.zero;
                    float displacement = 0;
                    for (int frame = 0; frame < 4; frame++)
                    {
                        playable.SetTime(clip.length * frame / 4.0);
                        graph.Evaluate(0);
                        Vector3 head = animator.GetBoneTransform(HumanBodyBones.Head).position;
                        Check(float.IsFinite(head.x) && float.IsFinite(head.y) && float.IsFinite(head.z), "Finite retargeted pose");
                        if (frame == 0) firstHead = head;
                        displacement = Mathf.Max(displacement, Vector3.Distance(firstHead, head));
                        var mesh = new Mesh();
                        skins[0].BakeMesh(mesh);
                        Check(mesh.vertexCount > 0 && mesh.bounds.size.magnitude > .01f && mesh.bounds.size.magnitude < 20,
                            "Retargeted skin is finite and correctly scaled: " + entry.id + " " + path + " " + mesh.bounds);
                        if (clip.name == "infantry_guard_idle")
                        {
                            Vector3 neck = animator.GetBoneTransform(HumanBodyBones.Neck).position;
                            Vector3 up = (head - neck).normalized;
                            float actorScale = Mathf.Abs(actor.transform.lossyScale.y);
                            bool hasHead = mesh.vertices.Select(skins[0].transform.TransformPoint).Any(vertex =>
                                Vector3.Distance(vertex, head) < .45f * actorScale && Vector3.Dot(vertex - head, up) > .075f * actorScale);
                            Check(hasHead, "Animated head geometry remains around the head bone");
                        }
                        Object.DestroyImmediate(mesh);
                    }
                    Check(displacement > .000001f, "New skeleton animates: " + clip.name);
                }
                finally { graph.Destroy(); }
            }
        }
        finally { Object.DestroyImmediate(actor); }
    }

    static object Fixture(string method, params object[] args) => typeof(TakedownValidation).GetMethod(method, PrivateStatic).Invoke(null, args);
    static T Field<T>(string name) => (T)typeof(TakedownValidation).GetField(name, PrivateStatic).GetValue(null);

    public static void RunGameplay()
    {
        Directory.CreateDirectory(Output);
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) runtimeError = message + "\n" + stack;
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        deadline = EditorApplication.timeSinceStartup + 180;
        routine = GameplayCases();
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static IEnumerator GameplayCases()
    {
        yield return null;
        Fixture("SetupNavigation");
        for (int pair = 0; pair < 8; pair++)
        {
            var types = new HashSet<string>();
            for (int type = 0; type < 4; type++)
            {
                Fixture("Setup", true, false, true);
                var player = Field<PlayerScript>("player");
                var enemy = Field<NPCController>("enemy");
                Fixture("EquipTestRifle");
                if (pair == 0)
                {
                    if (type == 3) enemy.gameObject.SetActive(false);
                    typeof(EnemyModelReplacement).GetMethod("SceneLoaded", PrivateStatic).Invoke(null,
                        new object[] {enemy.gameObject.scene, LoadSceneMode.Single});
                    if (type == 3)
                    {
                        Check(enemy.GetComponent<EnemyModelReplacement>().AppliedModelId == null, "Inactive waves defer model creation until activation");
                        enemy.gameObject.SetActive(true);
                    }
                }
                else enemy.gameObject.AddComponent<EnemyModelReplacement>();
                var swap = enemy.GetComponent<EnemyModelReplacement>();
                types.Add(swap.AppliedModelId);
                foreach (var option in player.takedowns) option.enabled = false;
                player.takedowns[pair].enabled = true;
                player.SelectTakedown(player.takedowns[pair].animatorId);
                yield return null; yield return null;
                Time.timeScale = 8;
                Check(enemy.animator == enemy.GetComponent<Animator>() && enemy.animator.isHuman,
                    "AI caches the retained root Animator for " + swap.AppliedModelId);
                Check(player.TryBeginRearAttack(enemy), "New model starts paired takedown " + pair);
                double timeout = EditorApplication.timeSinceStartup + 8;
                while (player.IsAttacking)
                {
                    Check(EditorApplication.timeSinceStartup < timeout, "Takedown progresses without stalling");
                    yield return null;
                }
                Check(enemy.isDead && !enemy.IsBeingExecuted && Field<int>("missionCompletions") == 1,
                    "Takedown finishes and scores exactly once");
                var carry = player.GetComponent<BodyCarry>();
                Check(carry.TryPickup(enemy), "New corpse can be picked up");
                timeout = EditorApplication.timeSinceStartup + 8;
                while (carry.Phase != BodyCarry.CarryPhase.Carrying)
                {
                    Check(EditorApplication.timeSinceStartup < timeout, "Pickup progresses without stalling");
                    yield return null;
                }
                Check(carry.TryDrop(), "New corpse can be put down");
                while (carry.IsActive)
                {
                    Check(EditorApplication.timeSinceStartup < timeout + 8, "Drop progresses without stalling");
                    yield return null;
                }
                Fixture("Cleanup");
                yield return null;
            }
            Check(types.Count == 4, "All four models pass takedown/carry pair " + pair);
        }
    }

    static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
            if (runtimeError != null) throw new Exception(runtimeError);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Enemy gameplay checks timed out");
            if (routine.MoveNext()) return;
            File.WriteAllText(Output + "/gameplay-result.txt", "PASS: " + checks + " runtime checks, four models across all eight takedowns and corpse pickup/drop\n");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            File.WriteAllText(Output + "/gameplay-result.txt", e.ToString());
            Debug.LogException(e); EditorApplication.update -= Tick; EditorApplication.Exit(1);
        }
    }

    public static void Preview() => RenderPreview();
    static Camera liveCamera;
    static RenderTexture liveTarget;
    static int liveFrames;
    public static void RunLivePreview()
    {
        RenderPreview(false);
        foreach (var script in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) script.enabled = false;
        foreach (var agent in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None)) agent.enabled = false;
        liveCamera = GameObject.Find("Preview camera").GetComponent<Camera>();
        liveTarget = new RenderTexture(1600, 800, 24); liveCamera.targetTexture = liveTarget;
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        EditorApplication.update += LiveTick;
        EditorApplication.isPlaying = true;
    }
    static void LiveTick()
    {
        if (!EditorApplication.isPlaying || ++liveFrames < 30) return;
        liveCamera.Render(); RenderTexture.active = liveTarget;
        var image = new Texture2D(1600, 800, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0,0,1600,800),0,0); image.Apply();
        File.WriteAllBytes(Output + "/enemy-live.png", image.EncodeToPNG());
        EditorApplication.update -= LiveTick; EditorApplication.Exit(0);
    }
    public static void InspectClips()
    {
        using (var report = new StreamWriter(Output + "/clip-inspection.txt"))
        {
            foreach (string path in new[] {"Assets/Prefabs/Terrorist.prefab", "Assets/Prefabs/EnemyModels/Asawana.prefab"})
            {
                var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); root.transform.localScale = Vector3.one;
                var animator = root.GetComponent<Animator>(); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var clip in animator.runtimeAnimatorController.animationClips.Distinct())
                {
                    var graph = PlayableGraph.Create();
                    var playable = AnimationClipPlayable.Create(graph, clip);
                    AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(playable);
                    graph.Play(); playable.SetTime(.4); graph.Evaluate(0);
                    var head = animator.GetBoneTransform(HumanBodyBones.Head);
                    var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
                    report.WriteLine(path + " / " + clip.name + " head=" + head.position + " neck=" + neck.position + " scale=" + head.localScale);
                    if (path.Contains("EnemyModels"))
                    {
                        var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
                        var original = skin.sharedMesh.vertices;
                        float top = original.Max(v => v.y), bottom = original.Min(v => v.y);
                        var indices = Enumerable.Range(0, original.Length).Where(index => original[index].y > top - (top-bottom)*.12f).ToArray();
                        var baked = new Mesh(); skin.BakeMesh(baked);
                        var vertices = baked.vertices;
                        Vector3 centroid = indices.Select(index => skin.transform.TransformPoint(vertices[index])).Aggregate(Vector3.zero, (a,b)=>a+b) / indices.Length;
                        report.WriteLine("HEAD GEOMETRY " + centroid + " distance=" + Vector3.Distance(centroid,head.position) + " original bounds=" + skin.sharedMesh.bounds + " baked=" + baked.bounds);
                        foreach (int index in indices.Take(3))
                        {
                            var weights = skin.sharedMesh.boneWeights[index];
                            report.WriteLine("VERTEX " + original[index] + " => " + vertices[index] + " bone=" + skin.bones[weights.boneIndex0].name + " weight="+weights.weight0);
                        }
                        Object.DestroyImmediate(baked);
                    }
                    foreach (var binding in AnimationUtility.GetCurveBindings(clip).Where(b => b.propertyName.Contains("Scale")))
                        report.WriteLine("SCALE " + binding.path + " " + binding.propertyName + " value=" + AnimationUtility.GetEditorCurve(clip,binding).Evaluate(.4f));
                    graph.Destroy();
                }
                Object.DestroyImmediate(root);
            }
        }
        EditorApplication.Exit(0);
    }
    public static void RunGameplayWithPreview()
    {
        foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>().Where(w => w.GetType().Name.Contains("TMP_PackageResourceImporter"))) window.Close();
        RenderPreview(false);
        RunGameplay();
    }

    static void RenderPreview(bool quit = true)
    {
        try
        {
            Directory.CreateDirectory(Output);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var catalog = Resources.Load<EnemyModelCatalog>("EnemyModels");
            var graphs = new List<PlayableGraph>();
            for (int i = 0; i < 4; i++)
            {
                var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Terrorist.prefab"));
                root.transform.SetPositionAndRotation(new Vector3((i - 1.5f) * 2.3f, 0, 0), Quaternion.identity);
                root.transform.localScale = Vector3.one;
                var replacement = root.GetComponent<EnemyModelReplacement>();
                if (replacement == null) replacement = root.AddComponent<EnemyModelReplacement>();
                replacement.ApplyModel(catalog.models[i]);
                foreach (var canvas in root.GetComponentsInChildren<Canvas>(true)) canvas.gameObject.SetActive(false);
                foreach (var sprite in root.GetComponentsInChildren<SpriteRenderer>(true)) sprite.enabled = false;
                var animator = root.GetComponent<Animator>();
                var graph = PlayableGraph.Create("Enemy roster preview");
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var clip = animator.runtimeAnimatorController.animationClips.First(c => c.name.Contains("Idle"));
                var playable = AnimationClipPlayable.Create(graph, clip);
                AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(playable);
                graph.Play(); playable.SetTime(.4f); graph.Evaluate(0);
                // Camera.Render is called before the next engine update.
                foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                    skin.updateWhenOffscreen = true;
                }
                graphs.Add(graph);
                foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                {
                    if (renderer is ParticleSystemRenderer || !renderer.enabled) continue;
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(original => {
                        var material = new Material(Shader.Find("Standard"));
                        material.mainTexture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.mainTexture;
                        material.SetFloat("_Glossiness", .25f);
                        return material;
                    }).ToArray();
                }
            }
            RenderSettings.ambientLight = Color.gray;
            var light = new GameObject("Key light").AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.4f;
            light.transform.rotation = Quaternion.Euler(30, -150, 0);
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(0, 2.8f, 9), Quaternion.LookRotation(new Vector3(0, -1.7f, -9)));
            camera.orthographic = true; camera.orthographicSize = 2.6f;
            camera.backgroundColor = new Color(.08f, .095f, .11f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.cullingMask = ~0;
            var target = new RenderTexture(1600, 800, 24);
            camera.targetTexture = target; camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1600, 800, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1600, 800), 0, 0); image.Apply();
            File.WriteAllBytes(Output + "/enemy-roster.png", image.EncodeToPNG());
            foreach (var graph in graphs) graph.Destroy();
            RenderTexture.active = null; camera.targetTexture = null;
            Object.DestroyImmediate(image); Object.DestroyImmediate(target);
            if (quit) EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }
}
