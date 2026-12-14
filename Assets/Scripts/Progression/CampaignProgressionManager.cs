using System;
using System.IO;
using PlayFab;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LtAhmed.Progression
{
    // Lazy, profile-aware facade. No second gameplay terminal state machine or scene object.
    public static class CampaignProgressionManager
    {
        public const string CatalogResource = "Progression/MissionCatalog";
        static MissionCatalog catalog;
        static CampaignProgression current;
        static string scope;
        static readonly System.Collections.Generic.Dictionary<string, CampaignProgression> profiles = new System.Collections.Generic.Dictionary<string, CampaignProgression>();
#if UNITY_EDITOR
        public static void UseValidationProfile(string directory, string profile)
        {
            if (string.IsNullOrEmpty(profile) || !Path.GetFullPath(directory).StartsWith(Path.GetTempPath(), StringComparison.Ordinal))
                throw new ArgumentException("Validation must use an isolated temporary directory.");
            UnityEditor.SessionState.SetString("CampaignProgression.TestDirectory", directory);
            UnityEditor.SessionState.SetString("CampaignProgression.TestProfile", "validation:" + profile);
            Reset();
        }
        public static void ClearValidationProfile()
        {
            UnityEditor.SessionState.EraseString("CampaignProgression.TestDirectory");
            UnityEditor.SessionState.EraseString("CampaignProgression.TestProfile");
            Reset();
        }
#endif
        public static MissionCatalog Catalog => catalog != null ? catalog : (catalog = Resources.Load<MissionCatalog>(CatalogResource));
        public static CampaignProgression Current
        {
            get
            {
                string selected = CurrentScope();
                if (current == null || scope != selected)
                {
                    scope = selected;
                    if (!profiles.TryGetValue(scope, out current))
                    {
                        string directory = Path.Combine(Application.persistentDataPath, "CampaignV1");
#if UNITY_EDITOR
                        string validationDirectory = UnityEditor.SessionState.GetString("CampaignProgression.TestDirectory", "");
                        if (!string.IsNullOrEmpty(validationDirectory)) directory = validationDirectory;
#endif
                        current = new CampaignProgression(Catalog, new CampaignSaveStore(directory, scope),
                            scope, InBuild, i => PlayerPrefs.GetInt("Level_" + i, 0) == 1, PlayerPrefs.GetString("Campaign.ResumeScene", ""));
                        profiles.Add(scope, current);
                    }
                }
                return current;
            }
        }
        static string CurrentScope()
        {
#if UNITY_EDITOR
            string validation = UnityEditor.SessionState.GetString("CampaignProgression.TestProfile", "");
            if (!string.IsNullOrEmpty(validation)) return validation;
#endif
            string entity = PlayFabClientAPI.IsClientLoggedIn() && PlayFabSettings.staticPlayer.IsEntityLoggedIn() ? PlayFabSettings.staticPlayer.EntityId : null;
            return string.IsNullOrEmpty(entity) ? "guest" : "account:" + CampaignSaveStore.Hash(entity);
        }
        public static bool InBuild(MissionDefinition m) => m != null && !string.IsNullOrEmpty(m.scenePath) && Application.CanStreamedLevelBeLoaded(m.scenePath);
        public static bool CanLaunchScene(string scene)
        {
            var mission = Catalog == null ? null : Catalog.ForScene(scene);
            return mission != null && Current.CanLaunch(mission.missionId);
        }
        // All mission menu loaders use this check immediately before loading.
        public static void LaunchScene(string scene, Action cancelled = null)
        {
            var mission = Catalog == null ? null : Catalog.ForScene(scene);
            if (mission == null || !Current.CanLaunch(mission.missionId))
                throw new InvalidOperationException(Current.Error ?? "Mission is locked or unavailable.");
            SleepySailor.Economy.MissionLoadoutScreen.Show(mission.scenePath, cancelled);
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { current = null; catalog = null; scope = null; profiles.Clear(); }
    }
}
