using System;
using UnityEngine;

namespace LtAhmed.Progression
{
    [Serializable]
    public sealed class MissionDefinition
    {
        public string missionId;
        public string displayName;
        public string scenePath;
        public int campaignOrder;
        [TextArea] public string description;
        public Sprite thumbnail;
        public bool availableInRelease = true;
        public string SceneName => System.IO.Path.GetFileNameWithoutExtension(scenePath);
        public Sprite Thumbnail => thumbnail != null ? thumbnail : Resources.Load<Sprite>("MissionSnapshots/" + SceneName);
    }
}
