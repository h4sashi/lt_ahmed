using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Uses real meshes, avatars and paired clips in an isolated preview scene.
[InitializeOnLoad]
public static class CharacterRosterAlignmentValidation
{
    const string Output = "Library/CharacterRosterValidation.txt";
    static IEnumerator routine;
    static Scene scene;
    static StringBuilder report;
    static int frames;
    static float totalGap, worstGap;
    static double deadline;
    static CharacterRosterAlignmentValidation() => EditorApplication.update += Tick;
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (routine == null && (File.Exists("Library/CharacterRoster-Apply.request") || File.Exists("Library/CharacterRoster-Validate.request")))
        {
            bool apply = File.Exists("Library/CharacterRoster-Apply.request");
            File.Delete("Library/CharacterRoster-Apply.request"); File.Delete("Library/CharacterRoster-Validate.request"); report = new StringBuilder();
            try
            {
                if (apply) CharacterScaleSetup.NormalizeRoster();
                int priorPoses = Resources.Load<PairedTakedownAlignment>("PairedTakedownAlignment").poses.Length;
                PairedTakedownAlignmentSetup.Build();
                Check(Resources.Load<PairedTakedownAlignment>("PairedTakedownAlignment").poses.Length >= priorPoses, "Recalibration must retain contacts for optional avatars.");
                scene = EditorSceneManager.NewPreviewScene();
                frames = 0; totalGap = worstGap = 0;
                deadline = EditorApplication.timeSinceStartup + 300;
                routine = Validate();
            }
            catch (Exception error) { Finish(error); }
        }
        if (routine == null) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Roster validation timed out.");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }
    static void Finish(Exception error)
    {
        (routine as IDisposable)?.Dispose(); routine = null;
        if (scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        report ??= new StringBuilder();
        report.AppendLine(error == null ? $"PASS: {frames} contact samples; mean {totalGap / Mathf.Max(1, frames):F3} m, worst {worstGap:F3} m. Standing heights, floor placement, contact, planted feet and paused-repeat stability verified." : "FAIL: " + error);
        File.WriteAllText(Output, report.ToString());
        if (error != null) Debug.LogException(error); else Debug.Log(report.ToString().Split('\n').LastOrDefault(line => line.StartsWith("PASS:")));
    }
    static GameObject Root(string name, float scale = 1)
    {
        var root = new GameObject(name); SceneManager.MoveGameObjectToScene(root, scene);
        root.transform.localScale = Vector3.one * scale; return root;
    }
    static GameObject Model(GameObject prefab, Transform parent = null)
    {
        var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        if (parent != null) model.transform.SetParent(parent, false);
        model.SetActive(true); return model;
    }
    static void Check(bool valid, string message) { if (!valid) throw new Exception(message); }
    static float Foot(Animator animator) => Mathf.Min(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y, animator.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
    static Bounds Standing(GameObject root, Animator animator)
    {
        EnemyModelReplacement.SetNeutralPose(animator);
        Check(CharacterActivator.TryGetVisibleBounds(root.GetComponentsInChildren<Renderer>(), out var bounds), "No visible body: " + root.name);
        return bounds;
    }
    static IEnumerator Validate()
    {
        var players = Resources.Load<PlayableCharacterCatalog>(PlayableCharacterCatalog.ResourcePath).characters;
        var enemies = Resources.Load<EnemyModelCatalog>(EnemyModelCatalog.ResourcePath).models;
        foreach (var missing in enemies.Where(entry => entry.model == null)) report.AppendLine("UNAVAILABLE MODEL: " + missing.id);
        Check(players.All(entry => entry.model != null), "Playable roster contains a missing model.");
        foreach (float menuScale in new[] {1f, 1.8f})
        {
            var menu = Root("Menu roster", menuScale);
            var catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>(); catalog.characters = players;
            try
            {
                var selector = menu.AddComponent<CharacterSelector>(); selector.enabled = false; selector.catalog = catalog;
                selector.characters = players.Select(entry => new Character {id = entry.id, character = Model(entry.model, menu.transform)}).ToArray();
                foreach (var item in selector.characters) item.character.SetActive(false);
                typeof(CharacterSelector).GetMethod("MatchPreviewHeights", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(selector, null);
                foreach (var item in selector.characters)
                {
                    item.character.SetActive(true);
                    var animator = item.character.GetComponentInChildren<Animator>(); animator.Rebind(); animator.Update(0);
                    Check(CharacterActivator.TryGetVisibleBounds(item.character.GetComponentsInChildren<Renderer>(), out var idle) && Mathf.Abs(idle.min.y) < .003f, "Menu floor differs: " + item.id);
                    Check(Mathf.Abs(Standing(item.character, animator).size.y - CharacterVisualScale.Height * menuScale) < .003f, "Menu height differs from Ahmed: " + item.id);
                    item.character.SetActive(false);
                }
                report.AppendLine($"MENU: 11 standing heights and floors matched at parent scale {menuScale}.");
            }
            finally { Object.DestroyImmediate(menu); Object.DestroyImmediate(catalog); }
            yield return null;
        }
        foreach (var prefab in players.Select(entry => entry.model).Concat(enemies.Where(entry => entry.model != null).Select(entry => entry.model)))
        {
            var sample = Model(prefab);
            try
            {
                var animator = sample.GetComponentInChildren<Animator>(); animator.Rebind(); animator.Update(0);
                var standing = Standing(sample, animator);
                Check(Mathf.Abs(standing.size.y - CharacterVisualScale.Height) < .003f, "Standing height differs from Ahmed: " + prefab.name + " " + standing.size.y);
                animator.Rebind(); animator.Update(0);
                CharacterVisualScale.FitStanding(sample.transform, animator, sample.GetComponentsInChildren<Renderer>(), CharacterVisualScale.PreviewHeight, 0);
                Check(CharacterActivator.TryGetVisibleBounds(sample.GetComponentsInChildren<Renderer>(), out var idle) && Mathf.Abs(idle.min.y) < .003f, "Preview feet must meet the floor: " + prefab.name);
                var preview = Standing(sample, animator);
                Check(Mathf.Abs(preview.size.y - CharacterVisualScale.PreviewHeight) < .003f, "Unequal preview height: " + prefab.name);
                report.AppendLine($"HEIGHT {prefab.name}: prefab {standing.size.y:F4}, preview {preview.size.y:F4}");
            }
            finally { Object.DestroyImmediate(sample); }
            yield return null;
        }
        foreach (float playerScale in new[] {1f, 1.8f})
        foreach (float enemyScale in new[] {1f, 1.8f})
        foreach (var entry in players)
        foreach (var enemyEntry in enemies.Where(item => item.model != null))
        {
            var player = Root("Player", playerScale); var enemy = Root("Enemy", enemyScale);
            try
            {
                var model = Model(entry.model, player.transform);
                var attacker = model.GetComponentInChildren<Animator>(); attacker.Rebind(); attacker.Update(0);
                CharacterVisualScale.FitStanding(model.transform, attacker, model.GetComponentsInChildren<Renderer>(), CharacterVisualScale.GameplayHeight, 0);
                float opening = Foot(attacker);
                var local = attacker.transform.localPosition;
                var victim = enemy.AddComponent<Animator>();
                victim.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/enemyAnim.controller");
                var replacement = enemy.AddComponent<EnemyModelReplacement>();
                Check(replacement.ApplyModel(enemyEntry), "Cannot apply enemy " + enemyEntry.id);
                Check(Mathf.Abs(Standing(model, attacker).size.y - CharacterVisualScale.GameplayHeight) < .003f &&
                    Mathf.Abs(Standing(enemy, victim).size.y - CharacterVisualScale.GameplayHeight) < .003f, "Runtime heights must match Ahmed regardless of actor-root scale.");
                attacker.Rebind(); victim.Rebind(); attacker.Update(0); victim.Update(0);
                var solver = player.AddComponent<TakedownContact>();
                for (int pairIndex = 0; pairIndex < TakedownContact.Pairs.Length; pairIndex++)
                {
                    string label = entry.id + "/" + enemyEntry.id + "/" + TakedownContact.Pairs[pairIndex] + $" roots {playerScale}/{enemyScale}";
                    var pair = new PairedTakedown {animatorId = pairIndex + 1, attackerState = TakedownContact.Pairs[pairIndex] + "_Att", victimState = TakedownContact.Pairs[pairIndex] + "_Vic"};
                    solver.End(); attacker.transform.localPosition = local; player.transform.position = Vector3.zero;
                    Check(PairedTakedownAlignment.TryGetOffset(attacker, victim, pair, player.transform, enemy.transform, out var offset), "Missing calibration: " + label);
                    player.transform.position = offset;
                    PairedTakedown.SetAnimatorSelection(attacker, true, pair.animatorId); PairedTakedown.SetAnimatorSelection(victim, true, pair.animatorId);
                    attacker.Play(pair.AttackerStatePath, 0, 0); victim.Play(pair.VictimStatePath, 0, 0); attacker.Update(0); victim.Update(0);
                    attacker.transform.position += Vector3.up * (opening - Foot(attacker));
                    solver.Begin(attacker, victim, pair);
                    float worst = 0;
                    for (int frame = 0; frame < 7; frame++)
                    {
                        solver.RestoreAnimationPose();
                        var window = TakedownContact.ContactWindow(pairIndex); float phase = Mathf.Lerp(window.x, window.y, frame / 6f);
                        attacker.Play(pair.AttackerStatePath, 0, phase); victim.Play(pair.VictimStatePath, 0, phase); attacker.Update(0); victim.Update(0);
                        var left = attacker.GetBoneTransform(HumanBodyBones.LeftFoot).position;
                        var right = attacker.GetBoneTransform(HumanBodyBones.RightFoot).position;
                        solver.Apply();
                        float gap = Vector3.Distance(PairedTakedownAlignmentSetup.Contact(attacker, pairIndex, true), PairedTakedownAlignmentSetup.Contact(victim, pairIndex, false));
                        Check(!float.IsNaN(gap) && gap <= .22f, "Open contact: " + label + " " + gap);
                        if (pairIndex != 1) Check(Vector3.Distance(left, attacker.GetBoneTransform(HumanBodyBones.LeftFoot).position) < .003f &&
                            Vector3.Distance(right, attacker.GetBoneTransform(HumanBodyBones.RightFoot).position) < .003f, "Contact solve slides planted feet: " + label);
                        var contact = PairedTakedownAlignmentSetup.Contact(attacker, pairIndex, true);
                        solver.Apply();
                        Check(Vector3.Distance(contact, PairedTakedownAlignmentSetup.Contact(attacker, pairIndex, true)) < .002f, "Paused contact accumulates: " + label);
                        frames++; totalGap += gap; worst = Mathf.Max(worst, gap); worstGap = Mathf.Max(worstGap, gap);
                    }
                    report.AppendLine($"CONTACT {label}: worst {worst:F3} m");
                }
                solver.End();
            }
            finally { Object.DestroyImmediate(player); Object.DestroyImmediate(enemy); }
            File.WriteAllText(Output, report.ToString() + $"RUNNING: {frames} samples\n");
            yield return null;
        }
    }
}
