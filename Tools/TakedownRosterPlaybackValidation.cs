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
using SleepySailor.Economy;
using Object = UnityEngine.Object;

// Isolated Play mode integration: real player/NPC, roster avatars, controllers and clips.
public static class TakedownRosterPlaybackValidation
{
    const string Output = "/private/tmp/lt-ahmed-roster-playback.txt";
    static IEnumerator routine;
    static string error;
    static int cases, samples, checks;
    static bool defaultCorpseOnly;
    static readonly BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Static;
    static object Fixture(string method, params object[] args) => typeof(TakedownValidation).GetMethod(method, Flags).Invoke(null, args);
    static T Field<T>(string name) => (T)typeof(TakedownValidation).GetField(name, Flags).GetValue(null);
    static void Check(bool valid, string message) { if (!valid) throw new Exception(message); checks++; }
    static void Set(object instance, string field, object value) => instance.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(instance, value);
    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Application.logMessageReceived += (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message + "\n" + stack; };
        // Test ownership is confined to this process; no purchase or account mutation.
        var offers = new Dictionary<string, GameShop.Offer>();
        foreach (string pack in new[] { "silent_approach", "close_quarters", "blade_work" })
            offers.Add("takedown:" + pack, new GameShop.Offer { coinPrice = 0 });
        typeof(GameShop).GetField("offers", Flags).SetValue(null, offers);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        routine = Cases(); EditorApplication.update += Tick; EditorApplication.isPlaying = true;
    }
    public static void RunDefaultCorpseRegression()
    {
        defaultCorpseOnly = true;
        Run();
    }
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try
        {
            if (error != null) throw new Exception(error);
            if (routine.MoveNext()) return;
            File.AppendAllText(Output, $"PASS: {cases} complete execution/pickup/drop sequences, {samples} phase samples, {checks} checks.\n");
            EditorApplication.update -= Tick; EditorApplication.Exit(0);
        }
        catch (Exception e) { File.AppendAllText(Output, "FAIL: " + e + "\n"); Debug.LogException(e); EditorApplication.Exit(1); }
    }
    static IEnumerator Cases()
    {
        yield return null;
        // Advance real Play mode components at a repeatable simulated frame rate
        // instead of tying animation progress to headless editor repaint speed.
        Time.captureDeltaTime = 1f / 60f;
        // Runtime resets static economy caches on entry; install the local catalogue again.
        var offers = new Dictionary<string, GameShop.Offer>();
        foreach (string pack in new[] { "silent_approach", "close_quarters", "blade_work" }) offers.Add("takedown:" + pack, new GameShop.Offer { coinPrice = 0 });
        typeof(GameShop).GetField("offers", Flags).SetValue(null, offers);
        Fixture("SetupNavigation"); File.WriteAllText(Output, "Roster playback validation\n");
        var names = Directory.GetFiles("Assets/Prefabs/PlayableCharacters", "*.prefab").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x).ToArray();
        foreach (string model in names)
        foreach (string enemyModel in new[] { "Taliban", "FaceOff", "Bigman" })
        for (int pairIndex = 0; pairIndex < TakedownContact.Pairs.Length; pairIndex++)
        {
            if (defaultCorpseOnly && (model != "Ahmed" || enemyModel != "Taliban" || pairIndex != 8)) continue;
            int selection = pairIndex == 8 ? 0 : pairIndex + 1;
            TakedownLoadout.Save(new[] { 0, selection }, selection);
            Fixture("Setup", true, false, true);
            var player = Field<PlayerScript>("player"); var enemy = Field<NPCController>("enemy");
            Set(player, "enableTakedownCamera", false);
            player.transform.localScale = Vector3.one * (model == "Ahmed" ? 1 : 1.8f);
            enemy.transform.localScale = Vector3.one * 1.8f;
            yield return null;
            var catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
            catalog.characters = new[] { new PlayableCharacterCatalog.Entry { displayName = model,
                model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + model + ".prefab") } };
            player.GetComponent<CharacterActivator>().catalog = catalog;
            player.GetComponent<CharacterActivator>().ApplyCatalogCharacter(0);
            Check(enemy.gameObject.AddComponent<EnemyModelReplacement>().ApplyModel(new EnemyModelCatalog.Entry {
                id = enemyModel, model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/EnemyModels/" + enemyModel + ".prefab") }), "Enemy model application");
            foreach (var pair in player.takedowns) pair.enabled = pair.animatorId == selection;
            Check(player.SelectTakedown(selection), "Cannot select " + selection);
            yield return null;
            player.SetClickToMove(false);
            player.GetComponent<NavMeshAgent>().Warp(new Vector3(0,0,-2.2f));
            var a = player.CharacterAnimator; var v = enemy.GetComponent<Animator>();
            v.speed = .23f;
            string label = model + "/" + enemyModel + "/" + TakedownContact.Pairs[pairIndex];
            Check(player.TryBeginRearAttack(enemy), "Cannot start " + label);
            Check(Vector3.Distance(player.transform.position, new Vector3(0,0,-2.2f)) > .1f, "Approach gap was not closed: " + label);
            Check(!player.GetComponent<NavMeshAgent>().updatePosition && !enemy.GetComponent<NavMeshAgent>().updatePosition, "Pair must own navigation roots");
            Check(!a.GetCurrentAnimatorStateInfo(0).loop && !v.GetCurrentAnimatorStateInfo(0).loop, "Execution clips must play once: " + label);
            var visual = a.transform.localPosition;
            bool paused = false, perturbed = false;
            double timeout = EditorApplication.timeSinceStartup + 15;
            Time.timeScale = 5;
            while (player.IsAttacking)
            {
                if (EditorApplication.timeSinceStartup > timeout) throw new Exception("Stalled: " + label);
                yield return null;
                if (!player.IsAttacking) break;
                var phase = a.GetCurrentAnimatorStateInfo(0).normalizedTime;
                if (!perturbed && phase > .15f)
                {
                    v.Play(TakedownContact.Pairs[pairIndex] + "_Vic", 0, phase + .12f); v.Update(0);
                    perturbed = true; yield return null; yield return null;
                }
                if (!player.IsAttacking) break;
                Check(Mathf.Abs(a.GetCurrentAnimatorStateInfo(0).normalizedTime - v.GetCurrentAnimatorStateInfo(0).normalizedTime) < .005f, "Phase drift: " + label);
                samples++;
                if (!paused && phase > .4f)
                {
                    paused = true; player.SetCombatPaused(true);
                    float time = a.GetCurrentAnimatorStateInfo(0).normalizedTime;
                    yield return null; yield return null;
                    Check(Mathf.Abs(a.GetCurrentAnimatorStateInfo(0).normalizedTime - time) < .0001f && v.speed == 0, "Pause advances pair: " + label);
                    player.SetCombatPaused(false);
                }
            }
            Check(enemy.isDead && !enemy.IsBeingExecuted && Field<int>("missionCompletions") == 1, "Completion/score: " + label);
            Check(player.GetComponent<NavMeshAgent>().updatePosition, "Navigation restoration: " + label);
            Vector3 hip = v.GetBoneTransform(HumanBodyBones.Hips).position;
            Vector3 head = v.GetBoneTransform(HumanBodyBones.Head).position;
            File.AppendAllText(Output, $"Corpse {label}: hips={hip}, head={head}, state={v.GetCurrentAnimatorStateInfo(0).fullPathHash}, phase={v.GetCurrentAnimatorStateInfo(0).normalizedTime}, loop={v.GetCurrentAnimatorStateInfo(0).loop}\n");
            Check(Mathf.Abs(head.y - hip.y) < Vector3.Distance(head, hip) * .65f, "Corpse is still upright: " + label);
            // Real completion must leave a stable fallen pose before ownership passes to carry.
            for (int frame = 0; frame < 3; frame++) yield return null;
            Check(Vector3.Distance(hip, enemy.BodyPosition) < .001f &&
                Vector3.Distance(head, v.GetBoneTransform(HumanBodyBones.Head).position) < .001f, "Corpse pose changed after completion: " + label);
            var carry = player.GetComponent<BodyCarry>();
            Set(carry, "enableCarryCamera", false);
            var navigation = player.GetComponent<NavMeshAgent>();
            Vector3 approach = enemy.BodyPosition + Vector3.back * .8f;
            Check(NavMesh.SamplePosition(approach, out var ground, 3f, NavMesh.AllAreas) && navigation.Warp(ground.position), "Cannot approach fallen body: " + label);
            yield return null; yield return null;
            Check(carry.FindNearbyBody() == enemy, "Fallen body is unavailable for pickup: " + label);
            Check(carry.TryPickup(enemy), "Cannot pick up after takedown: " + label);
            timeout = EditorApplication.timeSinceStartup + 15;
            while (carry.Phase != BodyCarry.CarryPhase.Carrying)
            {
                Check(EditorApplication.timeSinceStartup < timeout, "Pickup stalled: " + label);
                yield return null;
            }
            Check(enemy.Carrier == carry, "Carry ownership: " + label);
            Check(carry.TryDrop(), "Cannot drop after takedown: " + label);
            while (carry.IsActive)
            {
                Check(EditorApplication.timeSinceStartup < timeout, "Drop stalled: " + label);
                yield return null;
            }
            Check(enemy.isDead && enemy.Carrier == null && Field<int>("missionCompletions") == 1, "Drop/death/score: " + label);
            cases++;
            File.AppendAllText(Output, "PASS " + label + "\n");
            Fixture("Cleanup"); Object.DestroyImmediate(catalog); yield return null;
        }
    }
}
