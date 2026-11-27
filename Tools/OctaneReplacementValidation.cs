using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LtAhmed.SecondaryMotion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Run in the isolated model fixture with -executeMethod OctaneReplacementValidation.Run.
public static class OctaneReplacementValidation
{
    const string Result = "/private/tmp/lt-ahmed-octane-result.txt";
    static string outputPath = Result;
    static string character;
    static string PrefabPath => $"Assets/Prefabs/PlayableCharacters/{character}.prefab";
    static readonly (string name, string guid, long root, long animator)[] characters = {
        ("Octane", "9545441309746400ba69d5d75f3eb3a8", 4927831469225976898, 7745569993214371822)
    };
    static readonly List<string> results = new List<string>();
    static IEnumerator routine;
    static string runtimeError;
    static double deadline;
    static int checks;

    static void Check(bool valid, string message)
    {
        checks++;
        if (!valid) throw new Exception(character + ": " + message);
    }

    public static void Run()
    {
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var entry in characters)
            {
                character = entry.name;
                OctaneSpringBoneSetup.Setup();
                string first = File.ReadAllText(PrefabPath);
                OctaneSpringBoneSetup.Setup();
                Check(first == File.ReadAllText(PrefabPath), "Repeated setup must not accumulate bounds padding or change identities");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab, out string guid, out long rootId);
                Check(guid == entry.guid && rootId == entry.root,
                    "Catalog/menu prefab identity must be retained");
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab.GetComponentInChildren<Animator>(true), out string animatorGuid, out long animatorId);
                Check(animatorId == entry.animator, "Existing menu Animator override retains its target");
                var instance = Object.Instantiate(prefab);
                try { Configuration(instance); Capture(prefab); Alignment(instance); Motion(instance); }
                finally { Object.DestroyImmediate(instance); }
            }
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            routine = PlayAllChecks();
            deadline = EditorApplication.timeSinceStartup + 120;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }
        catch (Exception e) { Finish(e); }
    }

    static Transform[] HairBones(SpringBoneRig rig) => rig.chains.SelectMany(c => c.bones).ToArray();

    static void Configuration(GameObject instance)
    {
        var rig = instance.GetComponent<SpringBoneRig>();
        Check(rig != null && rig.enabled && rig.animator.isHuman, "Enabled humanoid hair rig");
        Check(rig.animator.runtimeAnimatorController == AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller"), "Existing gameplay controller retained");
        var bones = HairBones(rig);
        Check(bones.Length > 0 && bones.Distinct().Count() == bones.Length, "Nonempty nonoverlapping hair chains");
        Check(rig.chains.All(c => c.profile != null), "Every chain has its physics profile");
        var head = rig.animator.GetBoneTransform(HumanBodyBones.Head);
        Transform scalp = head.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Hair");
        Check(bones.All(b => b.IsChildOf(head)) && (scalp == null || !bones.Contains(scalp)), "Only strands simulated; Head and scalp stay fixed");
        var humans = Enumerable.Range(0, (int)HumanBodyBones.LastBone).Select(i => rig.animator.GetBoneTransform((HumanBodyBones)i)).Where(t => t != null).ToArray();
        Check(!bones.Intersect(humans).Any(), "Hair excluded from humanoid mappings");
        var skin = instance.GetComponentInChildren<SkinnedMeshRenderer>();
        var weightedHair = skin.bones.Where(b => b != null && !b.name.EndsWith("_end", StringComparison.OrdinalIgnoreCase) &&
            (b != scalp && b.IsChildOf(scalp))).Distinct().ToArray();
        Check(bones.Length == 37 && rig.chains.Length > 0, "All exported strands connected in unique chains");
        Check(weightedHair.All(bones.Contains), "Every imported weighted hair strand is connected");
        Check(rig.collisionVolumes.Length == 2 && rig.collisionVolumes.All(v => v.anchor != null && v.radius > 0), "Head and shoulder collision volumes");
        Check(Mathf.Abs(skin.bounds.size.y - 2.2f) < .01f && Mathf.Abs(skin.bounds.min.y) < .01f, "Existing prefab height and floor retained");
        var imported = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GetAssetPath(rig.animator.avatar)).GetComponentInChildren<SkinnedMeshRenderer>();
        Check(skin.localBounds.size.x > imported.localBounds.size.x && skin.localBounds.size.z > imported.localBounds.size.z, "Bounds include lateral hair movement");
        results.Add($"{character} configuration: {bones.Length} strand bones in {rig.chains.Length} chains; head/scalp anchors preserved; all {weightedHair.Length} imported strand bones covered; Locs profile; head/shoulder collisions; 2.2-unit height and original floor.");
    }

    static void Capture(GameObject prefab)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var preview = new PreviewRenderUtility();
        Material material = null;
        try
        {
            var model = Object.Instantiate(prefab); preview.AddSingleGO(model);
            var actor = model.GetComponentInChildren<Animator>(); actor.Rebind(); actor.Update(0f);
            var original = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Materials/PlayableCharacters/{character}.mat");
            // The small fixture uses the built-in renderer; the shipped URP material is retained.
            material = new Material(Shader.Find("Standard"));
            material.mainTexture = original.GetTexture("_BaseMap"); material.SetFloat("_Glossiness", .15f);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray();
            var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
            var baked = new Mesh(); skin.BakeMesh(baked, true);
            var vertices = baked.vertices.Select(skin.transform.TransformPoint).ToArray();
            var bounds = new Bounds(vertices[0], Vector3.zero);
            foreach (var vertex in vertices) bounds.Encapsulate(vertex);
            Object.DestroyImmediate(baked);
            preview.camera.orthographic = true; preview.camera.nearClipPlane = .01f; preview.camera.farClipPlane = 20;
            preview.camera.clearFlags = CameraClearFlags.SolidColor;
            preview.camera.backgroundColor = new Color(.32f, .32f, .32f, 1);
            preview.lights[0].intensity = 1.7f; preview.lights[0].transform.rotation = Quaternion.Euler(30, 200, 0);
            preview.lights[1].intensity = .8f; preview.ambientColor = new Color(.4f, .4f, .4f);
            preview.camera.orthographicSize = bounds.size.y * .6f;
            preview.camera.transform.SetPositionAndRotation(bounds.center + new Vector3(.6f, 0, 5), Quaternion.LookRotation(new Vector3(-.6f, 0, -5)));
            WritePreview(preview, $"/private/tmp/lt-ahmed-{character.ToLowerInvariant()}-integrated.png", 640, 800);
            var head = actor.GetBoneTransform(HumanBodyBones.Head);
            var neck = actor.GetBoneTransform(HumanBodyBones.Neck);
            float top = head.position.y + .35f, bottom = neck.position.y - .16f;
            Vector3 focus = head.position; focus.y = (top + bottom) * .5f;
            preview.camera.orthographicSize = (top - bottom) * .56f;
            preview.camera.transform.SetPositionAndRotation(focus + Vector3.forward * 5, Quaternion.LookRotation(Vector3.back));
            string portrait = $"Assets/Sprites/PlayableCharacters/{character}.png";
            Directory.CreateDirectory(Path.GetDirectoryName(portrait));
            WritePreview(preview, portrait, 356, 256);
            AssetDatabase.ImportAsset(portrait, ImportAssetOptions.ForceSynchronousImport);
            results.Add(character + ": native textured preview and updated roster portrait generated.");
        }
        finally { preview.Cleanup(); if (material != null) Object.DestroyImmediate(material); }
    }

    static void WritePreview(PreviewRenderUtility preview, string path, int width, int height)
    {
        preview.BeginStaticPreview(new Rect(0, 0, width, height)); preview.Render(true);
        var image = preview.EndStaticPreview(); File.WriteAllBytes(path, image.EncodeToPNG()); Object.DestroyImmediate(image);
    }

    static void Alignment(GameObject instance)
    {
        var actor = instance.GetComponentInChildren<Animator>();
        var calibration = AssetDatabase.LoadAssetAtPath<PairedTakedownAlignment>(PairedTakedownAlignmentSetup.AssetPath);
        string hash = AssetDatabase.GetAssetDependencyHash(AssetDatabase.GetAssetPath(actor.avatar)).ToString();
        Check(calibration.sources.Any(s => s.avatar == actor.avatar && s.dependencyHash == hash), "Calibration matches replacement FBX");
        actor.Rebind(); actor.Update(0f);
        for (int pair = 0; pair < PairedTakedownAlignmentSetup.Pairs.Length; pair++)
        {
            string state = PairedTakedownAlignmentSetup.Pairs[pair] + "_Att";
            var pose = calibration.poses.Single(p => p.avatar == actor.avatar && p.state == state);
            PairedTakedown.SetAnimatorSelection(actor, true, pair + 1);
            actor.Play("Base Layer." + state, 0, 0); actor.Update(0f);
            Vector3 left = actor.GetBoneTransform(HumanBodyBones.LeftFoot).position;
            Vector3 right = actor.GetBoneTransform(HumanBodyBones.RightFoot).position;
            Check(Vector3.Distance(pose.openingFoot, actor.transform.InverseTransformPoint(left.y < right.y ? left : right)) < .0001f,
                "Opening-foot alignment matches " + state);
            Vector3 contact = Vector3.zero;
            Vector2 window = PairedTakedownAlignmentSetup.ContactWindow(pair);
            for (int sample = 0; sample < 9; sample++)
            {
                actor.Play("Base Layer." + state, 0, Mathf.Lerp(window.x, window.y, sample / 8f)); actor.Update(0f);
                contact += actor.transform.InverseTransformPoint(PairedTakedownAlignmentSetup.Contact(actor, pair, true));
            }
            Check(Vector3.Distance(pose.contact, contact / 9f) < .0001f, "Contact alignment matches " + state);
        }
        results.Add("Octane alignment: all eight takedown contact windows and opening-foot offsets match the replacement Avatar; dependency hash current.");
    }

    static void Motion(GameObject instance)
    {
        var rig = instance.GetComponent<SpringBoneRig>();
        rig.enabled = false; rig.reducedDistance = rig.sleepDistance = 0;
        var actor = rig.animator;
        actor.Rebind(); actor.Update(0f);
        rig.Rebuild();
        var bones = HairBones(rig);
        Check(rig.SimulatedBoneCount == bones.Length, "All configured bones initialize");
        var offsets = bones.Select(b => b.localPosition).ToArray();
        var rotations = bones.Select(b => b.localRotation).ToArray();
        var humans = Enumerable.Range(0, (int)HumanBodyBones.LastBone).Select(i => actor.GetBoneTransform((HumanBodyBones)i)).Where(t => t != null).ToArray();
        float largest = 0;
        var states = new[] { "Idle", "Walk" }.Concat(PairedTakedownAlignmentSetup.Pairs.Select(p => p + "_Att")).ToArray();
        for (int state = 0; state < states.Length; state++)
        {
            string path = "Base Layer." + states[state];
            Check(actor.HasState(0, Animator.StringToHash(path)), "Missing animation " + path);
            PairedTakedown.SetAnimatorSelection(actor, state >= 2, state - 1);
            rig.ResetSimulation();
            for (int frame = 0; frame < 90; frame++)
            {
                instance.transform.SetPositionAndRotation(new Vector3(Mathf.Sin(frame * .08f) * .25f, 0, frame * .01f), Quaternion.Euler(0, Mathf.Sin(frame * .06f) * 30, 0));
                actor.Play(path, 0, frame / 90f); actor.Update(0f);
                var positions = humans.Select(t => t.localPosition).ToArray();
                var orientations = humans.Select(t => t.localRotation).ToArray();
                rig.Simulate(1f / 60);
                for (int i = 0; i < bones.Length; i++)
                {
                    float angle = Quaternion.Angle(bones[i].localRotation, rotations[i]);
                    Check(!float.IsNaN(angle) && angle <= 25.1f, "Hair remains within profile angle limit");
                    Check(Vector3.Distance(bones[i].localPosition, offsets[i]) < .00001f, "Hair segment rest offsets retained");
                    largest = Mathf.Max(largest, angle);
                }
                for (int i = 0; i < humans.Length; i++)
                    Check(Vector3.Distance(humans[i].localPosition, positions[i]) < .00001f && Quaternion.Angle(humans[i].localRotation, orientations[i]) < .06f,
                        "Spring pass must preserve humanoid/takedown pose");
            }
        }
        Check(largest > 1, "Hair must respond to movement");
        results.Add($"{character} motion: idle, walk, and all eight takedowns sampled with translation/turns; maximum strand deflection {largest:F2} degrees; segment offsets and humanoid poses preserved.");
    }

    static IEnumerator PlayAllChecks()
    {
        foreach (var entry in characters)
        {
            character = entry.name;
            var test = PlayChecks();
            while (test.MoveNext()) yield return null;
        }
        var activation = ActivationChecks();
        while (activation.MoveNext()) yield return null;
    }

    public static void RuntimeIntegration()
    {
        outputPath = "/private/tmp/lt-ahmed-octane-activation-result.txt";
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        routine = ActivationChecks();
        deadline = EditorApplication.timeSinceStartup + 120;
        Application.logMessageReceived += OnLog;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static IEnumerator ActivationChecks()
    {
        yield return null;
        var catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
        catalog.characters = characters.Select(entry => new PlayableCharacterCatalog.Entry {
            id = entry.name.ToLowerInvariant(), displayName = entry.name,
            model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/PlayableCharacters/{entry.name}.prefab")
        }).ToArray();
        var player = new GameObject("Character activation fixture");
        // Add before the lightweight player stand-in so Awake does not read a saved selection.
        var activator = player.AddComponent<CharacterActivator>(); activator.catalog = catalog;
        var owner = player.AddComponent<PlayerScript>();
        var capsule = player.AddComponent<CapsuleCollider>(); capsule.height = 2.2f; capsule.center = Vector3.up * 1.1f;
        player.transform.position = new Vector3(2, .4f, 1); player.transform.localScale = Vector3.one * 1.2f;
        var previousAnimator = player.AddComponent<Animator>(); previousAnimator.enabled = false;
        previousAnimator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
        var grip = new GameObject("Grip"); grip.transform.SetParent(player.transform, false);
        var weapon = new GameObject("Kunai"); weapon.transform.SetParent(grip.transform, false);
        weapon.transform.localScale = Vector3.one * .2f;
        weapon.transform.localPosition = new Vector3(.05f, 0, .1f);
        player.AddComponent<WeaponActivator>().weapons = new[] { new WeaponDetails { weapon = weapon } };
        Vector3 weaponScale = weapon.transform.lossyScale;
        for (int i = 0; i < 2; i++)
        {
            character = characters[0].name;
            activator.ApplyCatalogCharacter(0);
            var visual = activator.ActiveModel;
            Check(visual != null, "Catalog character spawns");
            var actor = visual.GetComponentInChildren<Animator>();
            Check(owner.CharacterAnimator == actor && actor.isHuman, "Gameplay receives the replacement Animator");
            Check(CharacterActivator.TryGetVisibleBounds(visual.GetComponentsInChildren<Renderer>(), out Bounds visible), "Visible skin can be measured");
            Check(Mathf.Abs(visible.min.y - capsule.bounds.min.y) < .005f, "Evaluated boots align to the gameplay floor after scaling");
            Check(weapon.transform.parent == actor.GetBoneTransform(HumanBodyBones.RightHand), "Weapon attached to replacement right hand");
            Check(Vector3.Distance(weaponScale, weapon.transform.lossyScale) < .001f, "Weapon world scale preserved");
            yield return null; yield return null;
            Check(weapon.activeInHierarchy && visual.GetComponent<SpringBoneRig>().SimulatedBoneCount == 37,
                "Character swap retains equipment and initializes all hair strands");
            Check(visual.GetComponentsInChildren<Renderer>().All(r => r.renderingLayerMask == 257), "Gameplay rendering layers preserved");
            results.Add(character + " gameplay activation: scaled visual grounded, correct Animator connected, weapon reparented at original scale, all strands active.");
        }
        Object.Destroy(player); Object.Destroy(catalog); yield return null;
    }

    static IEnumerator PlayChecks()
    {
        yield return null;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var instance = Object.Instantiate(prefab);
        yield return null; yield return null;
        var rig = instance.GetComponent<SpringBoneRig>();
        var bones = HairBones(rig);
        Check(rig.SimulatedBoneCount == bones.Length, "Play-mode startup initializes every strand");
        var actor = rig.animator;
        actor.Rebind(); actor.Update(0f);
        float movement = 0;
        var previous = bones.Select(b => b.localRotation).ToArray();
        for (int i = 0; i < 45; i++)
        {
            instance.transform.position += Vector3.right * .025f;
            yield return null;
            for (int b = 0; b < bones.Length; b++) movement = Mathf.Max(movement, Quaternion.Angle(bones[b].localRotation, previous[b]));
        }
        Check(movement > .1f, "Automatic LateUpdate produces strand movement after Animator.Rebind");
        instance.SetActive(false); instance.SetActive(true); yield return null; yield return null;
        Check(rig.SimulatedBoneCount == bones.Length && actor.enabled && !actor.applyRootMotion, "Menu/pooled reactivation retains configuration and Animator settings");
        Object.Destroy(instance); yield return null;
        instance = Object.Instantiate(prefab); yield return null; yield return null;
        Check(instance.GetComponent<SpringBoneRig>().SimulatedBoneCount == bones.Length, "Respawn gets a fresh working simulation");
        Object.Destroy(instance);
        results.Add(character + " Play mode: automatic post-animation LateUpdate, Animator.Rebind, disable/enable, and respawn passed.");
    }

    static void OnLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeError = message;
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (runtimeError != null) throw new Exception(runtimeError);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Play checks timed out");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception e) { Finish(e); }
    }

    static void Finish(Exception error)
    {
        string report = (error == null ? "PASS" : "FAIL") + $": {checks} checks\n" + string.Join("\n", results) + "\n" + error;
        File.WriteAllText(outputPath, report);
        Debug.Log(report);
        EditorApplication.Exit(error == null ? 0 : 1);
    }
}
