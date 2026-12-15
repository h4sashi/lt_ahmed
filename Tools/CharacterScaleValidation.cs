using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Native mesh measurements; renderer animation bounds are deliberately excluded.
public static class CharacterScaleValidation
{
    static readonly string[] Players = { "Ahmed", "Dial", "Lowtide", "Rook", "Switch", "Yaaz", "Kenji", "Papyrus", "Octane", "Taji", "Kairo" };
    static readonly string[] Enemies = { "Taliban", "FaceOff", "Bigman" };
    static IEnumerator gameplay;
    static string gameplayError;
    static double gameplayDeadline;
    static int gameplayCases;
    static readonly BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
    static object Fixture(string method, params object[] args) => typeof(TakedownValidation).GetMethod(method, PrivateStatic).Invoke(null, args);
    static T Field<T>(string name) => (T)typeof(TakedownValidation).GetField(name, PrivateStatic).GetValue(null);

    public static void RunGameplay()
    {
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) gameplayError = message + "\n" + stack;
        };
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        gameplayDeadline = EditorApplication.timeSinceStartup + 240;
        gameplay = GameplayCases(); EditorApplication.update += TickGameplay; EditorApplication.isPlaying = true;
    }

    static IEnumerator GameplayCases()
    {
        yield return null;
        Fixture("SetupNavigation");
        foreach (string playerName in new[] { "Ahmed", "Papyrus" })
        foreach (string enemyName in Enemies)
        for (int index = 0; index < TakedownContact.Pairs.Length; index++)
        {
            Fixture("Setup", true, false, true);
            var player = Field<PlayerScript>("player"); var enemy = Field<NPCController>("enemy");
            typeof(PlayerScript).GetField("enableTakedownCamera", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, false);
            Fixture("EquipTestRifle");
            player.transform.localScale = Vector3.one * (playerName == "Ahmed" ? 1f : 1.8f);
            enemy.transform.localScale = Vector3.one * 1.8f;
            player.GetComponent<UnityEngine.AI.NavMeshAgent>().baseOffset = -.13f;
            yield return null; yield return null;
            var catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
            catalog.characters = new[] { new PlayableCharacterCatalog.Entry { displayName = playerName,
                model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + playerName + ".prefab") } };
            var activator = player.GetComponent<CharacterActivator>(); activator.catalog = catalog; activator.ApplyCatalogCharacter(0);
            var replacement = enemy.gameObject.AddComponent<EnemyModelReplacement>();
            if (!replacement.ApplyModel(new EnemyModelCatalog.Entry { id = enemyName,
                model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyModels/" + enemyName + ".prefab") }))
                throw new Exception("Enemy replacement failed");
            int selection = index == 8 ? 0 : index + 1;
            foreach (var pair in player.takedowns) pair.enabled = pair.animatorId == selection;
            player.SelectTakedown(selection);
            yield return null; yield return null;
            Vector3 visual = player.CharacterAnimator.transform.localPosition;
            Time.timeScale = 12;
            string label = playerName + "/" + enemyName + "/" + TakedownContact.Pairs[index];
            if (!player.TryBeginRearAttack(enemy)) throw new Exception("Cannot start: " + label);
            double timeout = EditorApplication.timeSinceStartup + 10;
            if (index == 6)
            {
                while (player.CharacterAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime < .4f)
                {
                    if (EditorApplication.timeSinceStartup > timeout) throw new Exception("Contact never starts: " + label);
                    yield return null;
                }
                player.SetCombatPaused(true); player.enabled = false;
                Vector3 hand = player.CharacterAnimator.GetBoneTransform(HumanBodyBones.LeftHand).position;
                for (int frame = 0; frame < 4; frame++) yield return null;
                if (Vector3.Distance(hand, player.CharacterAnimator.GetBoneTransform(HumanBodyBones.LeftHand).position) > .01f)
                    throw new Exception("Paused contact moves: " + label);
                player.enabled = true; player.SetCombatPaused(false);
            }
            while (player.IsAttacking)
            {
                if (EditorApplication.timeSinceStartup > timeout) throw new Exception("Takedown stalls: " + label);
                yield return null;
            }
            if (!enemy.isDead || enemy.IsBeingExecuted || Field<int>("missionCompletions") != 1 ||
                Vector3.Distance(visual, player.CharacterAnimator.transform.localPosition) > .001f)
                throw new Exception("Takedown cleanup/score failed: " + label);
            var carry = player.GetComponent<BodyCarry>();
            // Approach the fallen mesh, including throws that move it away
            // from the navigation root where the enemy was killed.
            var navigation = player.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Vector3 approach = enemy.BodyPosition + Vector3.back * .8f;
            if (!UnityEngine.AI.NavMesh.SamplePosition(approach, out var pickupGround, 3, UnityEngine.AI.NavMesh.AllAreas) ||
                !navigation.Warp(pickupGround.position)) throw new Exception("Cannot approach corpse: " + label);
            yield return null; yield return null;
            if (!carry.TryPickup(enemy)) throw new Exception("Cannot pick up: " + label);
            while (carry.Phase != BodyCarry.CarryPhase.Carrying)
            {
                if (EditorApplication.timeSinceStartup > timeout + 10) throw new Exception("Pickup stalls: " + label);
                yield return null;
            }
            if (!carry.TryDrop()) throw new Exception("Cannot drop: " + label);
            while (carry.IsActive)
            {
                if (EditorApplication.timeSinceStartup > timeout + 20) throw new Exception("Drop stalls: " + label);
                yield return null;
            }
            gameplayCases++; Debug.Log("PASS: kill, score, pickup, drop and cleanup: " + label);
            Fixture("Cleanup"); Object.DestroyImmediate(catalog);
            yield return null;
        }
    }

    static void TickGameplay()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (gameplayError != null) throw new Exception(gameplayError);
            if (EditorApplication.timeSinceStartup > gameplayDeadline) throw new Exception("Roster gameplay checks timed out");
            if (gameplay.MoveNext()) return;
            File.WriteAllText("/private/tmp/lt-ahmed-scale-gameplay.txt", "PASS: " + gameplayCases + " kill/pickup/drop sequences; 2 players, 3 enemies, all 8 takedowns; pause and cleanup checked.\n");
            EditorApplication.update -= TickGameplay; EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            File.WriteAllText("/private/tmp/lt-ahmed-scale-gameplay.txt", error.ToString());
            Debug.LogException(error); EditorApplication.update -= TickGameplay; EditorApplication.Exit(1);
        }
    }

    public static void NormalizeAndValidate() => ValidateSizes(true);
    public static void ValidateOnly() => ValidateSizes(false);

    static void ValidateSizes(bool normalize)
    {
        try
        {
            if (normalize) CharacterScaleSetup.NormalizeRoster();
            var report = new StringBuilder();
            foreach (bool enemy in new[] { false, true })
            foreach (string name in enemy ? Enemies : Players)
            foreach (float scale in new[] { 1f, 1.8f })
            {
                string path = "Assets/Prefabs/" + (enemy ? "EnemyModels/" : "PlayableCharacters/") + name + ".prefab";
                var actor = new GameObject(name + " actor");
                actor.transform.localScale = Vector3.one * scale;
                var instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), actor.transform, false);
                try
                {
                    var animator = instance.GetComponentInChildren<Animator>();
                    animator.Rebind(); animator.Update(0);
                    Bounds bounds = Visible(instance);
                    EnemyModelReplacement.SetNeutralPose(animator);
                    Bounds standing = Visible(instance);
                    if (Mathf.Abs(standing.size.y - CharacterVisualScale.Height * scale) > .003f || Mathf.Abs(bounds.min.y) > .003f)
                        throw new Exception(name + " height=" + standing.size.y + "; floor=" + bounds.min.y);
                    report.AppendLine(name + " actorScale=" + scale + " standing=" + standing.size.y.ToString("F4") + " gameplay=" + bounds.size.y.ToString("F4") + " floor=" + bounds.min.y.ToString("F4"));
                }
                finally { Object.DestroyImmediate(actor); }
            }
            ValidateActorScales(report);
            ValidateMenu(report);
            File.WriteAllText("/private/tmp/lt-ahmed-character-scale-after.txt", report.ToString());
            Debug.Log("CHARACTER HEIGHT VALIDATION PASSED: 28 prefab fits, 28 gameplay actor fits and 11 menu previews.");
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    static void ValidateActorScales(StringBuilder report)
    {
        foreach (bool enemy in new[] { false, true })
        foreach (string name in enemy ? Enemies : Players)
        foreach (float scale in new[] { 1f, 1.8f })
        {
            var actor = new GameObject(name + " runtime actor");
            PlayableCharacterCatalog catalog = null;
            try
            {
                actor.transform.SetPositionAndRotation(new Vector3(3, .3f * scale, -4), Quaternion.Euler(0, 37, 0));
                actor.transform.localScale = Vector3.one * scale;
                Vector3 position = actor.transform.position;
                var agent = actor.AddComponent<UnityEngine.AI.NavMeshAgent>(); agent.enabled = false;
                agent.baseOffset = .15f; agent.height = 1.5f; agent.radius = .2f;
                var capsule = actor.AddComponent<CapsuleCollider>(); capsule.height = 2.28f; capsule.radius = .25f;
                var animator = actor.AddComponent<Animator>();
                animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                    "Assets/Animation/" + (enemy ? "enemy" : "player") + "Anim.controller");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + (enemy ? "EnemyModels/" : "PlayableCharacters/") + name + ".prefab");
                if (enemy)
                {
                    var replacement = actor.AddComponent<EnemyModelReplacement>();
                    var entry = new EnemyModelCatalog.Entry { id = name, model = prefab };
                    if (!replacement.ApplyModel(entry) || !replacement.ApplyModel(entry)) throw new Exception("Enemy fit failed: " + name);
                }
                else
                {
                    catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
                    catalog.characters = new[] { new PlayableCharacterCatalog.Entry { id = name, displayName = name, model = prefab } };
                    var activator = actor.AddComponent<CharacterActivator>(); activator.catalog = catalog;
                    activator.ApplyCatalogCharacter(0);
                    animator = activator.ActiveModel.GetComponentInChildren<Animator>();
                }
                Bounds gameplay = Visible(actor);
                EnemyModelReplacement.SetNeutralPose(animator);
                Bounds standing = Visible(actor);
                if (Mathf.Abs(standing.size.y - CharacterVisualScale.GameplayHeight) > .003f ||
                    Mathf.Abs(gameplay.min.y - (position.y - agent.baseOffset * scale)) > .003f)
                    throw new Exception("Actor fit: " + name + " height=" + standing.size.y + " floor=" + gameplay.min.y);
                if (actor.transform.position != position || actor.transform.localScale != Vector3.one * scale ||
                    agent.height != 1.5f || agent.radius != .2f || capsule.height != 2.28f || capsule.radius != .25f)
                    throw new Exception("Visual fit changed navigation or collision on " + name);
                report.AppendLine("Runtime " + name + " actorScale=" + scale + ": height/floor/navigation/capsule preserved");
            }
            finally { Object.DestroyImmediate(actor); if (catalog != null) Object.DestroyImmediate(catalog); }
        }
    }

    static void ValidateMenu(StringBuilder report)
    {
        var root = new GameObject("Menu previews");
        var catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
        try
        {
            var selector = root.AddComponent<CharacterSelector>(); selector.catalog = catalog;
            var parent = new GameObject("Character parent"); parent.transform.SetParent(root.transform, false);
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/StealthFinishers_Knife_and_Hand/AnimationController/AC_Standing_Idle.controller");
            if (controller == null) throw new Exception("Missing real menu standing controller");
            selector.characters = Players.Select(name => {
                var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + name + ".prefab"), parent.transform, false);
                model.GetComponentInChildren<Animator>().runtimeAnimatorController = controller;
                model.SetActive(false);
                return new Character { character = model };
            }).ToArray();
            var fit = typeof(CharacterSelector).GetMethod("MatchPreviewHeights", BindingFlags.NonPublic | BindingFlags.Instance);
            parent.SetActive(false); fit.Invoke(selector, null); parent.SetActive(true); fit.Invoke(selector, null);
            Bounds reference = default;
            foreach (var character in selector.characters)
            {
                if (character.character.activeSelf) throw new Exception("Menu fit changed the selection");
                character.character.SetActive(true);
                var animator = character.character.GetComponentInChildren<Animator>(); animator.Rebind(); animator.Update(0);
                Bounds bounds = Visible(character.character);
                if (reference.size.y == 0) reference = bounds;
                if (Mathf.Abs(bounds.size.y - reference.size.y) > .003f || Mathf.Abs(bounds.min.y - reference.min.y) > .003f)
                    throw new Exception("Unequal menu preview: " + character.character.name);
                report.AppendLine("Menu " + character.character.name + ": height=" + bounds.size.y.ToString("F4") + " floor=" + bounds.min.y.ToString("F4"));
                character.character.SetActive(false);
            }
        }
        finally { Object.DestroyImmediate(root); Object.DestroyImmediate(catalog); }
    }

    static float Foot(Animator animator) => Mathf.Min(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y,
        animator.GetBoneTransform(HumanBodyBones.RightFoot).position.y);

    public static void ValidateContacts()
    {
        try
        {
            var report = new StringBuilder();
            float beforeTotal = 0, afterTotal = 0, worst = 0;
            int samples = 0;
            foreach (float actorScale in new[] { 1f, 1.8f })
            foreach (string playerName in Players)
            foreach (string enemyName in Enemies)
            {
                var player = new GameObject("Player");
                var enemy = new GameObject("Enemy");
                try
                {
                    player.transform.localScale = Vector3.one * actorScale;
                    enemy.transform.localScale = Vector3.one * 1.8f;
                    var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + playerName + ".prefab"), player.transform, false);
                    var a = model.GetComponentInChildren<Animator>();
                    a.Rebind(); a.Update(0);
                    CharacterVisualScale.FitStanding(model.transform, a, model.GetComponentsInChildren<Renderer>(), CharacterVisualScale.GameplayHeight, 0);
                    float openingFoot = Foot(a);
                    Vector3 local = a.transform.localPosition;
                    var v = enemy.AddComponent<Animator>();
                    v.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
                    var replacement = enemy.AddComponent<EnemyModelReplacement>();
                    if (!replacement.ApplyModel(new EnemyModelCatalog.Entry { id = enemyName,
                        model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyModels/" + enemyName + ".prefab") }))
                        throw new Exception("Replacement failed: " + enemyName);
                    Bounds visible = Visible(enemy);
                    EnemyModelReplacement.SetNeutralPose(v);
                    Bounds standing = Visible(enemy);
                    v.Rebind(); v.Update(0);
                    if (Mathf.Abs(standing.size.y - CharacterVisualScale.Height * 1.8f) > .003f || Mathf.Abs(visible.min.y) > .003f)
                        throw new Exception("Runtime " + enemyName + " height=" + standing.size.y + " floor=" + visible.min.y);
                    var solver = player.AddComponent<TakedownContact>();
                    for (int pairIndex = 0; pairIndex < TakedownContact.Pairs.Length; pairIndex++)
                    {
                        string name = TakedownContact.Pairs[pairIndex];
                        var pair = new PairedTakedown { animatorId = pairIndex + 1, attackerState = name + "_Att", victimState = name + "_Vic" };
                        solver.End(); a.transform.localPosition = local;
                        player.transform.position = Vector3.zero;
                        if (!PairedTakedownAlignment.TryGetOffset(a, v, pair, player.transform, enemy.transform, out Vector3 offset))
                            throw new Exception("Missing alignment: " + playerName + "/" + enemyName + "/" + name);
                        player.transform.position = offset;
                        PairedTakedown.SetAnimatorSelection(a, true, pairIndex + 1);
                        PairedTakedown.SetAnimatorSelection(v, true, pairIndex + 1);
                        a.Play(pair.AttackerStatePath, 0, 0); v.Play(pair.VictimStatePath, 0, 0); a.Update(0); v.Update(0);
                        a.transform.position += Vector3.up * (openingFoot - Foot(a));
                        solver.Begin(a, v, pair);
                        float before = 0, after = 0, max = 0;
                        Vector3 meanDelta = Vector3.zero;
                        for (int frame = 0; frame < 7; frame++)
                        {
                            solver.RestoreAnimationPose();
                            Vector2 window = TakedownContact.ContactWindow(pairIndex);
                            float t = Mathf.Lerp(window.x, window.y, frame / 6f);
                            a.Play(pair.AttackerStatePath, 0, t); v.Play(pair.VictimStatePath, 0, t); a.Update(0); v.Update(0);
                            Vector3 target = PairedTakedownAlignmentSetup.Contact(v, pairIndex, false);
                            Vector3 leftFoot = a.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                            Vector3 rightFoot = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
                            var bones = frame == 6 ? player.GetComponentsInChildren<Transform>() : null;
                            var positions = bones?.Select(b => b.localPosition).ToArray();
                            var rotations = bones?.Select(b => b.localRotation).ToArray();
                            float gap = Vector3.Distance(PairedTakedownAlignmentSetup.Contact(a, pairIndex, true), target);
                            meanDelta += PairedTakedownAlignmentSetup.Contact(a, pairIndex, true) - target;
                            solver.Apply();
                            float result = Vector3.Distance(PairedTakedownAlignmentSetup.Contact(a, pairIndex, true), target);
                            if (pairIndex != 1 && (Vector3.Distance(leftFoot, a.GetBoneTransform(HumanBodyBones.LeftFoot).position) > .003f ||
                                Vector3.Distance(rightFoot, a.GetBoneTransform(HumanBodyBones.RightFoot).position) > .003f))
                                throw new Exception("Foot slides: " + playerName + "/" + enemyName + "/" + name + "; t=" + t +
                                    "; left=" + Vector3.Distance(leftFoot, a.GetBoneTransform(HumanBodyBones.LeftFoot).position) +
                                    "; right=" + Vector3.Distance(rightFoot, a.GetBoneTransform(HumanBodyBones.RightFoot).position));
                            if (result > .22f) throw new Exception("Open contact: " + playerName + "/" + enemyName + "/" + name + " gap=" + result);
                            // The target is a bone centre. Allow clearance for
                            // the skull/neck surface when the hand starts inside it.
                            if (float.IsNaN(result) || result > Mathf.Max(gap + .015f, .17f)) throw new Exception("Contact worsened: " + playerName + "/" + enemyName + "/" + name + " " + gap + " => " + result);
                            Vector3 contactPose = PairedTakedownAlignmentSetup.Contact(a, pairIndex, true);
                            Vector3 hipPose = a.GetBoneTransform(HumanBodyBones.Hips).position;
                            solver.Apply();
                            if (Vector3.Distance(contactPose, PairedTakedownAlignmentSetup.Contact(a, pairIndex, true)) > .002f ||
                                Vector3.Distance(hipPose, a.GetBoneTransform(HumanBodyBones.Hips).position) > .002f)
                                throw new Exception("Contact accumulates while paused: " + playerName + "/" + name);
                            a.speed = v.speed = 0; solver.RestoreAnimationPose(); a.Update(0); v.Update(0); solver.Apply();
                            if (Vector3.Distance(contactPose, PairedTakedownAlignmentSetup.Contact(a, pairIndex, true)) > .002f)
                                throw new Exception("Frozen animation loses contact: " + playerName + "/" + name);
                            a.speed = v.speed = 1;
                            if (frame == 6)
                            {
                                solver.End();
                                for (int bone = 0; bone < bones.Length; bone++)
                                    if (Vector3.Distance(bones[bone].localPosition, positions[bone]) > .0001f ||
                                        Quaternion.Angle(bones[bone].localRotation, rotations[bone]) > .05f)
                                        throw new Exception("Cleanup leaves a modified bone: " + playerName + "/" + name + "/" + bones[bone].name);
                            }
                            before += gap; after += result; max = Mathf.Max(max, result); samples++;
                        }
                        beforeTotal += before; afterTotal += after; worst = Mathf.Max(worst, max);
                        report.AppendLine(playerName + "/" + enemyName + "/" + name + " actorScale=" + actorScale + " average=" + (before / 7).ToString("F3") + " => " + (after / 7).ToString("F3") + "; max=" + max.ToString("F3") + "; delta=" + (meanDelta / 7).ToString("F3"));
                    }
                    solver.End();
                }
                finally { Object.DestroyImmediate(player); Object.DestroyImmediate(enemy); }
            }
            report.Insert(0, "Samples=" + samples + "; mean gap=" + (beforeTotal / samples).ToString("F3") + " => " + (afterTotal / samples).ToString("F3") + "; worst=" + worst.ToString("F3") + "\n");
            File.WriteAllText("/private/tmp/lt-ahmed-takedown-contacts.txt", report.ToString());
            Debug.Log("ROSTER CONTACT VALIDATION PASSED: " + samples + " real-animation samples. " + report.ToString().Split('\n')[0]);
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    public static void RenderContacts()
    {
        try
        {
            CharacterScaleSetup.NormalizeRoster();
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = null;
            QualitySettings.renderPipeline = null;
            RenderSettings.ambientLight = Color.white * .7f;
            var light = new GameObject("Preview light").AddComponent<Light>();
            light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(45, -30, 0);
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f,.15f,.18f);
            camera.orthographic = true; camera.orthographicSize = 1.75f;
            var target = new RenderTexture(700, 700, 24); camera.targetTexture = target;
            var texture = new Texture2D(700, 700, TextureFormat.RGB24, false);
            var sheet = new Texture2D(2800, 1400, TextureFormat.RGB24, false);
            foreach (string playerName in new[] { "Ahmed", "Papyrus" })
            {
                for (int index = 0; index < 8; index++)
                {
                    var player = new GameObject("Player"); var enemy = new GameObject("Enemy");
                    player.transform.localScale = enemy.transform.localScale = Vector3.one * 1.8f;
                    var model = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + playerName + ".prefab"), player.transform, false);
                    var a = model.GetComponentInChildren<Animator>(); a.Rebind(); a.Update(0);
                    float opening = Foot(a);
                    var v = enemy.AddComponent<Animator>();
                    v.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
                    enemy.AddComponent<EnemyModelReplacement>().ApplyModel(new EnemyModelCatalog.Entry { id = "Taliban",
                        model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyModels/Taliban.prefab") });
                    foreach (var root in new[] { player, enemy })
                    foreach (var renderer in root.GetComponentsInChildren<Renderer>())
                        renderer.sharedMaterials = renderer.sharedMaterials.Select(original => {
                            var material = new Material(Shader.Find("Standard"));
                            material.mainTexture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.mainTexture;
                            material.color = root == player ? new Color(.7f,.85f,1) : new Color(1,.8f,.7f);
                            return material;
                        }).ToArray();
                    string name = TakedownContact.Pairs[index];
                    var pair = new PairedTakedown { animatorId = index + 1, attackerState = name + "_Att", victimState = name + "_Vic" };
                    PairedTakedownAlignment.TryGetOffset(a, v, pair, player.transform, enemy.transform, out Vector3 offset);
                    player.transform.position = offset;
                    PairedTakedown.SetAnimatorSelection(a, true, index + 1); PairedTakedown.SetAnimatorSelection(v, true, index + 1);
                    a.Play(pair.AttackerStatePath, 0, 0); v.Play(pair.VictimStatePath, 0, 0); a.Update(0); v.Update(0);
                    a.transform.position += Vector3.up * (opening - Foot(a));
                    Vector2 window = TakedownContact.ContactWindow(index);
                    float t = (window.x + window.y) * .5f;
                    a.Play(pair.AttackerStatePath, 0, t); v.Play(pair.VictimStatePath, 0, t); a.Update(0); v.Update(0);
                    var solver = player.AddComponent<TakedownContact>(); solver.Begin(a, v, pair); solver.Apply();
                    Bounds bounds = Visible(player); bounds.Encapsulate(Visible(enemy));
                    Vector3 centre = bounds.center;
                    camera.transform.position = centre + new Vector3(6, 2, 5); camera.transform.LookAt(centre);
                    camera.Render(); RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0,0,700,700),0,0); texture.Apply();
                    sheet.SetPixels(index % 4 * 700, (1 - index / 4) * 700, 700, 700, texture.GetPixels());
                    Object.DestroyImmediate(player); Object.DestroyImmediate(enemy);
                }
                sheet.Apply(); File.WriteAllBytes("/private/tmp/lt-ahmed-contacts-" + playerName.ToLowerInvariant() + ".png", sheet.EncodeToPNG());
            }
            RenderTexture.active = null; camera.targetTexture = null;
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    public static Bounds Visible(GameObject model)
    {
        Bounds bounds = default;
        bool found = false;
        var mesh = new Mesh();
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!skin.enabled || !skin.gameObject.activeInHierarchy) continue;
            // Unity 6's true option compensates for the renderer's inherited
            // scale before its local vertices are transformed back to world.
            skin.BakeMesh(mesh, true);
            foreach (var local in mesh.vertices)
            {
                Vector3 world = skin.transform.TransformPoint(local);
                if (!found) { bounds = new Bounds(world, Vector3.zero); found = true; }
                else bounds.Encapsulate(world);
            }
        }
        Object.DestroyImmediate(mesh);
        if (!found) throw new Exception("No visible skin on " + model.name);
        return bounds;
    }
}
