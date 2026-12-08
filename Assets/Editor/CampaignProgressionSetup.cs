using System;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class CampaignProgressionSetup
{
    public const string CatalogPath = "Assets/Resources/Progression/MissionCatalog.asset";
    // Authored initial identities. Availability follows the approved current build;
    // this installer never enables scenes or reassigns IDs.
    public static readonly string[] InitialScenes = {
        "PAPER TRAIL PROTOCOL 1", "GENESIS OF BREATH", "WINDPIPE SURREAL", "LARYNX LABYRINTH",
        "MEMO MELTDOWN", "SINUS SECRETS", "Voicebox Vale", "VOCAL CORD VORTEX", "SILENT WHIRLWIND",
        "ARCANE BREEZE", "KEYBOARD KAMIKAZE 1", "ALVEOLI ABYSS"
    };
    [MenuItem("Tools/Lt. Ahmed/Campaign/Verify or install integration")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Install outside Play mode.");
        var catalog = AssetDatabase.LoadAssetAtPath<MissionCatalog>(CatalogPath);
        if (catalog == null) throw new InvalidOperationException("Restore the authored catalog at " + CatalogPath + ". Stable IDs must not be regenerated.");
        catalog.Validate();
        var changed = new StringBuilder();
        foreach (var mission in catalog.Ordered)
        {
            Scene scene = SceneManager.GetSceneByPath(mission.scenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (!opened && scene.isDirty) throw new InvalidOperationException("Save or close the dirty scene before setup: " + mission.scenePath);
            if (opened) scene = EditorSceneManager.OpenScene(mission.scenePath, OpenSceneMode.Additive);
            try
            {
                var managers = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GameManager>(true)).ToArray();
                if (managers.Length != 1) throw new InvalidOperationException("Expected one GameManager: " + mission.scenePath);
                var manager = managers[0];
                var objectives = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MissionObjective>(true)).ToArray();
                var office = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<OfficeMissionFlow>(true)).FirstOrDefault();
                MissionObjective[] required;
                if (office != null) required = new[] { office.assaultObjective };
                else if (mission.missionId == "LTA_009" || mission.missionId == "LTA_010") required = Array.Empty<MissionObjective>();
                else required = objectives.Where(o => o.Objectives != null && o.Objectives.Contains("(1/2)")).ToArray();
                if (required.Any(o => o == null) || (required.Length == 0 && mission.missionId != "LTA_009" && mission.missionId != "LTA_010"))
                    throw new InvalidOperationException("Missing authored prerequisite: " + mission.missionId);
                if (!manager.requiredObjectives.SequenceEqual(required))
                {
                    manager.requiredObjectives = required;
                    EditorUtility.SetDirty(manager); EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    changed.AppendLine("Updated required objective references: " + mission.scenePath);
                }
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        // Existing production prefabs and manual artwork are always preserved.
        if (!File.Exists(MissionCompleteSetup.PrefabPath)) MissionCompleteSetup.Install();
        if (Resources.Load<GameObject>(MissionSelectScreen.Resource) == null) MissionSelectSetup.Install();
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/campaign-install.txt", changed.Length == 0 ? "No asset changes. Integration already installed.\n" : changed.ToString());
    }
}
