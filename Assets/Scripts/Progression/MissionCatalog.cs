using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LtAhmed.Progression
{
    [CreateAssetMenu(menuName = "Lt. Ahmed/Mission Catalog")]
    public sealed class MissionCatalog : ScriptableObject
    {
        public int catalogVersion = 1;
        public List<MissionDefinition> missions = new List<MissionDefinition>();
        public IEnumerable<MissionDefinition> Ordered => missions.Where(m => m != null).OrderBy(m => m.campaignOrder);
        public MissionDefinition Find(string id) => missions.Find(m => m != null && m.missionId == id);
        public MissionDefinition ForScene(string scene) => missions.Find(m => m != null && (m.scenePath == scene || m.SceneName == scene));

        public void Validate()
        {
            if (missions == null || missions.Count == 0) throw new InvalidOperationException("Mission catalog is empty.");
            var ids = new HashSet<string>(); var scenes = new HashSet<string>(); var orders = new HashSet<int>();
            foreach (var m in missions)
            {
                if (m == null || string.IsNullOrWhiteSpace(m.missionId) || string.IsNullOrWhiteSpace(m.displayName) ||
                    string.IsNullOrWhiteSpace(m.description) || string.IsNullOrWhiteSpace(m.scenePath) || m.campaignOrder <= 0)
                    throw new InvalidOperationException("Mission catalog has missing metadata.");
                if (!ids.Add(m.missionId) || !scenes.Add(m.scenePath) || !orders.Add(m.campaignOrder))
                    throw new InvalidOperationException("Duplicate mission ID, scene or order: " + m.missionId);
            }
        }
    }
}
