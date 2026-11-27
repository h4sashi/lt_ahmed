using System;
using System.Collections;
using System.IO;
using System.Linq;
using LtAhmed.SecondaryMotion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// Run in an isolated fixture containing the scene, Ahmed assets and CharacterActivator.
// Scene inspection is read-only; Play checks use a fresh player with the scene's dimensions.
public static class PaperTrailAhmedVisualValidation
{
    const string Result = "/private/tmp/lt-ahmed-paper-trail-result.txt";
    static int checks;
    static IEnumerator routine;
    static double deadline;

    static void Check(bool condition, string message)
    {
        checks++;
        if (!condition) throw new Exception(message);
    }

    public static void Run()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/PAPER TRAIL PROTOCOL 1.unity");
            var player = scene.GetRootGameObjects().Single(go => go.CompareTag("Player") && go.name == "Ahmed");
            var visual = player.transform.Find("Ahmed Default Visual").gameObject;
            Check(visual.activeInHierarchy, "Ahmed default visual is visible before Play");
            var skin = visual.GetComponentInChildren<SkinnedMeshRenderer>();
            Check(skin != null && skin.enabled && skin.sharedMesh != null && skin.sharedMesh.vertexCount == 3318, "Scene resolves the new FBX mesh");
            Check(skin.bones.Length == 87 && skin.bones.All(b => b != null), "Combined skin references all current body/hair bones");
            Check(skin.sharedMaterials.All(m => m != null), "Scene resolves Ahmed's material");
            Check(visual.GetComponent<SpringBoneRig>().chains.Sum(c => c.bones.Length) == 21, "Scene includes configured spring hair");
            Check(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(visual) == "Assets/Prefabs/PlayableCharacters/Ahmed.prefab", "Scene uses the shared prefab");
            Check(Mathf.Abs(skin.bounds.size.y - 4.1059985f) < .01f, "Visual fits the existing player height");
            Check(visual.GetComponentsInChildren<Transform>().All(t => t.gameObject.layer == player.layer), "Scene visual uses player rendering layer");
            var activator = player.GetComponent<CharacterActivator>();
            Check(activator.characters.Length == 1 && activator.characters[0].character == visual, "Runtime catalog swap will deactivate the authored visual");
            Check(activator.catalog != null, "Existing catalog connection retained");
            var legacy = player.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => !s.transform.IsChildOf(visual.transform));
            Check(legacy.All(s => !s.enabled && s.sharedMesh == null), "Obsolete unpacked skin has no broken mesh reference");
            // Do not play the world: the fixture intentionally omits unrelated level dependencies.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;
            routine = PlayChecks(); deadline = EditorApplication.timeSinceStartup + 90;
            EditorApplication.update += Tick;
            EditorApplication.isPlaying = true;
        }
        catch (Exception error) { Finish(error); }
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isCompiling) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Validation timed out");
            if (!routine.MoveNext()) Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }

    static void Finish(Exception error)
    {
        File.WriteAllText(Result, (error == null ? "PASS: " : "FAIL: ") + checks + " checks\n" +
            "Saved scene mesh/material/bones, shared prefab, player sizing/layer, old skin removal, catalog fallback registration; real CharacterActivator startup and replacement.\n" + error);
        EditorApplication.Exit(error == null ? 0 : 1);
    }

    static IEnumerator PlayChecks()
    {
        yield return null;
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PlayableCharacters/Ahmed.prefab");
        var root = new GameObject("Paper Trail scene player fixture"); root.SetActive(false);
        root.layer = 7; root.transform.position = new Vector3(-24.31f, -.53f, -93.9f);
        root.transform.rotation = Quaternion.Euler(0, 90, 0);
        var capsule = root.AddComponent<CapsuleCollider>(); capsule.height = 4.1059985f; capsule.center = Vector3.up * 2.0609128f;
        var agent = root.AddComponent<NavMeshAgent>(); agent.enabled = false; agent.baseOffset = -.13f;
        var original = root.AddComponent<Animator>(); original.runtimeAnimatorController = prefab.GetComponentInChildren<Animator>().runtimeAnimatorController;
        root.AddComponent<PlayerScript>().enabled = false;
        var fallback = Object.Instantiate(prefab, root.transform, false);
        var activator = root.AddComponent<CharacterActivator>();
        var catalog = ScriptableObject.CreateInstance<PlayableCharacterCatalog>();
        catalog.characters = new[] {new PlayableCharacterCatalog.Entry {id = "ahmed", displayName = "LT. AHMED", model = prefab}};
        activator.catalog = catalog;
        activator.characters = new[] {new Character {id = "ahmed", character = fallback, extraItems = Array.Empty<GameObject>()}};
        root.SetActive(true);
        yield return null; yield return null;
        Check(!fallback.activeSelf, "Catalog startup hides authored visual");
        Check(activator.ActiveModel != null && activator.ActiveModel.activeInHierarchy, "Runtime Ahmed model is active");
        Check(root.GetComponentsInChildren<SkinnedMeshRenderer>().Count(s => s.enabled && s.sharedMesh != null) == 1, "Exactly one visible body after startup");
        Check(activator.ActiveModel.GetComponent<SpringBoneRig>().SimulatedBoneCount == 21, "Runtime spring bones initialize");
        Check(root.GetComponent<PlayerScript>().CharacterAnimator == activator.ActiveModel.GetComponentInChildren<Animator>(), "Existing Animator binding follows replacement");
        activator.ApplyCatalogCharacter(0);
        yield return null; yield return null;
        Check(root.GetComponentsInChildren<SkinnedMeshRenderer>().Count(s => s.enabled && s.sharedMesh != null) == 1, "Exactly one visible body after character replacement");
        Check(activator.ActiveModel.GetComponent<SpringBoneRig>().SimulatedBoneCount == 21, "Replacement keeps fresh spring simulation");
        Object.Destroy(root); Object.Destroy(catalog);
    }
}
