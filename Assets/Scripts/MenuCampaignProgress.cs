using System.Collections.Generic;
using System.Linq;
using LtAhmed.Progression;

// Compatibility surface for existing serialized menu integrations.
public static class MenuCampaignProgress
{
    public const string ResumeKey = "Campaign.ResumeScene"; // Read only during one-time guest migration.
    public static bool IsMission(string path) => CampaignProgressionManager.Catalog != null && CampaignProgressionManager.Catalog.ForScene(path) != null;
    public static List<string> Missions() => CampaignProgressionManager.Current.PlayableMissions.Select(m => m.SceneName).ToList();
    public static string FirstMission => CampaignProgressionManager.Current.PlayableMissions.FirstOrDefault()?.SceneName;
    public static string ResumeMission => CampaignProgressionManager.Current.GetContinueMission()?.SceneName;
}
