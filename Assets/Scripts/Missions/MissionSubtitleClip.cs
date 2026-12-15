using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
namespace LtAhmed.Missions
{
    public sealed class MissionSubtitleClip : PlayableAsset, ITimelineClipAsset
    {
        [TextArea] public string subtitle;
        public AudioClip voiceSlot;
        public ClipCaps clipCaps => ClipCaps.None;
        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var p=ScriptPlayable<MissionSubtitleBehaviour>.Create(graph);
            p.GetBehaviour().text=subtitle;return p;
        }
    }
}
