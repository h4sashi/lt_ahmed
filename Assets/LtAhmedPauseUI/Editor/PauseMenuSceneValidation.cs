using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace SixPathStudios.PauseUI.Editor
{
    public static class PauseMenuSceneValidation
    {
        [MenuItem("Tools/Lt. Ahmed/Pause UI/Validate All Playable Scenes")]
        public static void Validate()
        {
            string campaignGuid = AssetDatabase.AssetPathToGUID("Assets/Scripts/PauseScript.cs");
            string domainGuid = AssetDatabase.AssetPathToGUID("Assets/ZDomain/Scripts/ZPauseManager.cs");
            string prefabGuid = AssetDatabase.AssetPathToGUID(PauseMenuBuilder.PrefabPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PauseMenuBuilder.PrefabPath);
            if (prefab == null || prefab.GetComponent<PauseMenuView>() == null) throw new Exception("Shared pause prefab is missing.");
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(prefab.GetComponent<PauseMenuView>(), out string viewGuid, out long viewId);
            var report = new StringBuilder();
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes", "Assets/ZDomain/Scenes" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string text = File.ReadAllText(path);
                var controllers = Regex.Matches(text, @"^--- !u!114 &[^\n]+\n.*?(?=^--- !u!|\z)", RegexOptions.Multiline | RegexOptions.Singleline)
                    .Cast<Match>().Where(m => m.Value.Contains("guid: " + campaignGuid) || m.Value.Contains("guid: " + domainGuid)).ToArray();
                if (controllers.Length == 0) continue;
                if (controllers.Length != 1) throw new Exception(path + " has duplicate pause managers.");
                string controller = controllers[0].Value;
                if (!controller.Contains("  m_Enabled: 1\n") ||
                    !controller.Contains("pauseMenuPrefab: {fileID: " + viewId + ", guid: " + prefabGuid + ", type: 3}"))
                    throw new Exception(path + " does not have an enabled manager assigned to the shared prefab.");
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null ||
                    !AssetDatabase.GetDependencies(path, false).Contains(PauseMenuBuilder.PrefabPath))
                    throw new Exception(path + " did not import its shared pause-menu dependency.");
                report.AppendLine("PASS: " + path);
                count++;
            }
            if (count == 0) throw new Exception("No playable scenes found.");
            report.AppendLine("PASS: " + count + " playable scenes have one enabled manager and the imported shared pause menu.");
            Directory.CreateDirectory("Library/PauseUI");
            File.WriteAllText("Library/PauseUI/SceneValidation.txt", report.ToString());
            Debug.Log("Shared pause menu validated in " + count + " playable scenes.");
        }
    }
}
