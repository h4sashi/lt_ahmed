using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Scene names survive changes to the order of enabled Build Settings entries.
public static class MenuCampaignProgress
{
    public const string ResumeKey = "Campaign.ResumeScene";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= RecordScene;
        SceneManager.sceneLoaded += RecordScene;
    }

    public static bool IsMission(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        return path.StartsWith("Assets/Scenes/", StringComparison.Ordinal) &&
            Path.GetDirectoryName(path).Replace('\\', '/') == "Assets/Scenes" &&
            (name == "Voicebox Vale" || (name == name.ToUpperInvariant() && name != ""));
    }

    public static List<string> Missions()
    {
        var missions = new List<string>();
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(i);
            if (IsMission(path)) missions.Add(Path.GetFileNameWithoutExtension(path));
        }
        return missions;
    }

    public static string FirstMission
    {
        get { var missions = Missions(); return missions.Count > 0 ? missions[0] : null; }
    }

    public static string ResumeMission
    {
        get
        {
            var missions = Missions();
            string saved = PlayerPrefs.GetString(ResumeKey, "");
            return missions.Contains(saved) ? saved : (missions.Count > 0 ? missions[0] : null);
        }
    }

    static void RecordScene(Scene scene, LoadSceneMode mode)
    {
        if (!IsMission(scene.path)) return;
        PlayerPrefs.SetString(ResumeKey, scene.name);
        PlayerPrefs.Save();
    }
}
