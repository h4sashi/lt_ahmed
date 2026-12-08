using System;
using System.Collections.Generic;
using UnityEngine;

namespace LtAhmed.Progression
{
    public static class CampaignLegacyMigration
    {
        // Frozen audited/shipped mapping, NOT today's Build Settings. No legacy key
        // can prove victory because LevelManager wrote on entry in historical scenes.
        public static readonly string[] BaselineIds = {
            "LTA_001", "LTA_002", "LTA_003", "LTA_004", "LTA_005", "LTA_006",
            "LTA_007", "LTA_008", "LTA_009", "LTA_010", "LTA_011", "LTA_012"
        };
        [Serializable] sealed class Backup { public string mapping = "2776465-baseline-access-only"; public string resume; public List<int> flags = new List<int>(); }
        public static void Import(CampaignSaveData data, MissionCatalog catalog, Func<int, bool> flag, string resume, ICampaignSaveStore store)
        {
            var backup = new Backup { resume = resume };
            for (int i = 0; i < BaselineIds.Length; i++) if (flag(i + 1)) backup.flags.Add(i + 1);
            // Original preferences remain untouched; backup must succeed before import.
            store.BackupLegacy(JsonUtility.ToJson(backup));
            foreach (int index in backup.flags)
            {
                string id = BaselineIds[index - 1];
                var record = data.missions.Find(m => m.missionId == id);
                if (record == null) { record = new MissionRecord { missionId = id }; data.missions.Add(record); }
                record.unlocked = record.legacyAccess = true;
                if (Debug.isDebugBuild) Debug.LogWarning("Ambiguous legacy Level_" + index + " retained as access only for " + id + "; no verified completion or rewards imported.");
            }
            var last = catalog.ForScene(resume);
            if (last != null) data.lastPlayedMissionId = last.missionId;
        }
    }
}
