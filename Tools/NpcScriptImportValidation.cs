using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Type-based AddComponent tests cannot catch a MonoScript imported as the wrong class.
// Run this in the disposable fixture, never in the open gameplay project.
public static class NpcScriptImportValidation
{
    const string ScriptPath = "Assets/Scripts/NPCcontroller.cs";
    const string ScriptGuid = "74efb3079a38648ddbbf8b9ab053da22";
    const string PrefabPath = "Assets/Editor/NpcBindingProbe.prefab";

    static int checks;
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
        Debug.Log("PASS: " + message);
    }

    public static void Run()
    {
        GameObject root = null;
        try
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(ScriptPath);
            Check(script != null && script.GetClass() == typeof(NPCController),
                "The enemy MonoScript resolves to NPCController rather than a helper value type");
            Check(AssetDatabase.GUIDToAssetPath(ScriptGuid) == ScriptPath,
                "The original enemy script GUID still resolves to the existing script asset");
            string sourcePrefab = File.ReadAllText("Assets/Fixtures/Terrorist.prefab.txt");
            Check(sourcePrefab.Contains("m_Script: {fileID: 11500000, guid: " + ScriptGuid + ", type: 3}"),
                "The existing Terrorist source prefab references the preserved script GUID");
            var record = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/GuardIncident.cs");
            Check(record != null && record.GetClass() == typeof(GuardIncident),
                "GuardIncident imports separately from the enemy MonoBehaviour");
            var coordinatorScript = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/GuardAlertCoordinator.cs");
            Check(coordinatorScript != null && coordinatorScript.GetClass() == typeof(GuardAlertCoordinator),
                "The authored coordinator imports as its MonoBehaviour rather than a helper value type");

            root = new GameObject("Enemy binding regression");
            root.SetActive(false);
            var controller = root.AddComponent<NPCController>();
            var coordinator = root.AddComponent<GuardAlertCoordinator>();
            var coordinationSettings = new SerializedObject(coordinator);
            coordinationSettings.FindProperty("escalation").enumValueIndex = (int)GuardEscalation.NearbyResponse;
            coordinationSettings.FindProperty("searchDuration").floatValue = 7.5f;
            coordinationSettings.ApplyModifiedPropertiesWithoutUndo();
            var waypointObject = new GameObject("Serialized route point");
            waypointObject.transform.SetParent(root.transform);
            var point = waypointObject.AddComponent<Waypoint>();
            controller.waypoints = new[] {point};
            controller.alertIcon = waypointObject;
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("reactionDuration").floatValue = 1.875f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            root = null;
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var loaded = prefab != null ? prefab.GetComponent<NPCController>() : null;
            Check(loaded != null && GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(prefab) == 0,
                "A serialized enemy prefab reloads with a valid NPCController and no missing script");
            var loadedSettings = new SerializedObject(loaded);
            Check(loaded.waypoints.Length == 1 && loaded.waypoints[0] != null &&
                loaded.alertIcon == loaded.waypoints[0].gameObject &&
                Mathf.Approximately(loadedSettings.FindProperty("reactionDuration").floatValue, 1.875f),
                "Prefab Inspector settings, route references and icon references survive the round trip");
            var loadedCoordinator = prefab.GetComponent<GuardAlertCoordinator>();
            Check(loadedCoordinator != null && loadedCoordinator.Escalation == GuardEscalation.NearbyResponse &&
                Mathf.Approximately(new SerializedObject(loadedCoordinator).FindProperty("searchDuration").floatValue, 7.5f),
                "An authored coordinator and level-specific escalation settings survive prefab serialization");
            File.WriteAllText("/private/tmp/lt-ahmed-npc-import-result.txt", "PASS: " + checks + " import and prefab checks\n");
            AssetDatabase.DeleteAsset(PrefabPath);
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            if (root != null) Object.DestroyImmediate(root);
            File.WriteAllText("/private/tmp/lt-ahmed-npc-import-result.txt", "FAIL: " + error + "\n");
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }
}
