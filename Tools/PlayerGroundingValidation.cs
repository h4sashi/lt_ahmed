using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Run in the isolated project prepared by prepare_takedown_alignment_validation.py.
public static class PlayerGroundingValidation
{
    static IEnumerator routine;
    static double deadline;
    static int checks;
    static string runtimeError;
    static readonly List<string> groundingFailures = new List<string>();
    const string Result = "/private/tmp/lt-ahmed-player-grounding-result.txt";

    public static void Run()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
        routine = Tests();
        deadline = EditorApplication.timeSinceStartup + 240;
        Application.logMessageReceived += (message, stack, type) => {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) runtimeError = message;
        };
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }

    static void CheckSoles(bool condition, string message)
    {
        checks++;
        if (!condition) groundingFailures.Add(message);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (runtimeError != null) throw new Exception(runtimeError);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Grounding checks timed out");
            if (routine.MoveNext()) return;
            string result = "PASS: " + checks + " player grounding checks";
            System.IO.File.WriteAllText(Result, result + "\n");
            Debug.Log(result);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            System.IO.File.WriteAllText(Result, "FAIL after " + checks + " checks: " + error + "\n");
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static IEnumerator Tests()
    {
        yield return null;
        var levels = new[] {new Vector3(-16,-4,0), Vector3.zero, new Vector3(16,7.5f,0)};
        var sources = new List<NavMeshBuildSource>();
        foreach (Vector3 level in levels)
            sources.Add(new NavMeshBuildSource {shape = NavMeshBuildSourceShape.Box, size = new Vector3(12,.2f,12),
                transform = Matrix4x4.TRS(level - Vector3.up * .1f, Quaternion.identity, Vector3.one)});
        var data = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources,
            new Bounds(new Vector3(0,2,0), new Vector3(60,30,20)), Vector3.zero, Quaternion.identity);
        NavMesh.AddNavMeshData(data);
        foreach (float scale in new[] {1f,1.8f})
        foreach (float offset in new[] {-.13f,0,.2f})
        foreach (string name in new[] {"Ahmed","Dial","Lowtide","Rook","Switch","Yaaz"})
        {
            var root = new GameObject("Player grounding: " + name); root.SetActive(false);
            root.transform.localScale = Vector3.one * scale;
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true; capsule.height = 4.1059985f / scale; capsule.center = Vector3.up * (2.0609128f / scale);
            var agent = root.AddComponent<NavMeshAgent>(); agent.baseOffset = offset;
            var originalAnimator = root.AddComponent<Animator>();
            originalAnimator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Animation/playerAnim.controller");
            var activator = root.AddComponent<CharacterActivator>();
            var catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
            catalog.characters = new[] {new PlayableCharacterCatalog.Entry {displayName = name,
                model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/" + name + ".prefab")}};
            activator.catalog = catalog;
            root.SetActive(true);
            // Cover both startup before the agent's first update and changing a live model.
            if (offset == 0) {yield return null; yield return null;}
            activator.ApplyCatalogCharacter(0);
            var actor = activator.ActiveModel.GetComponentInChildren<Animator>();
            var renderers = activator.ActiveModel.GetComponentsInChildren<Renderer>();
            foreach (Vector3 level in levels)
            {
                Check(NavMesh.SamplePosition(level, out NavMeshHit floor, 1, NavMesh.AllAreas), "Missing test floor");
                Check(agent.Warp(floor.position), "Player warp failed");
                yield return null; yield return null;
                Check(Mathf.Abs(root.transform.position.y - floor.position.y - offset * scale) < .005f,
                    "Unexpected navigation root height");
                foreach (string state in new[] {"Idle","Walk"})
                {
                    actor.SetBool("Run", state == "Walk");
                    float min = float.PositiveInfinity, max = float.NegativeInfinity;
                    for (int sample = 0; sample < 32; sample++)
                    {
                        actor.Play(state,0,sample/32f); actor.Update(0);
                        Check(CharacterActivator.TryGetVisibleBounds(renderers, out Bounds bounds), "No visible player mesh");
                        float clearance = bounds.min.y - level.y;
                        min = Mathf.Min(min,clearance); max = Mathf.Max(max,clearance);
                    }
                    Debug.Log($"GROUND {name} scale={scale} offset={offset} floor={level.y} {state} min={min:F4} max={max:F4}");
                    CheckSoles(min >= -.015f, "Boot penetration: " + name + "/" + state + " " + min);
                    CheckSoles(max < .15f, "Boots float above the floor: " + name + "/" + state + " " + max);
                }
                // A normal navigation move must keep the same visual grounding.
                agent.Move(new Vector3(.5f,0,.5f)); yield return null;
                actor.SetBool("Run",false); actor.Play("Idle",0,0); actor.Update(0);
                CheckSoles(CharacterActivator.TryGetVisibleBounds(renderers,out Bounds moved) && moved.min.y >= level.y-.015f,
                    "Feet sink after agent movement");
            }
            Object.DestroyImmediate(root); Object.DestroyImmediate(catalog);
        }
        NavMesh.RemoveAllNavMeshData();
        Object.DestroyImmediate(data);
        Check(groundingFailures.Count == 0, string.Join("\n", groundingFailures));
    }
}
