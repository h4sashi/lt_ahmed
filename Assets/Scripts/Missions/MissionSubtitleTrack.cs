using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace LtAhmed.Missions
{
    [TrackClipType(typeof(MissionSubtitleClip)), TrackBindingType(typeof(TMP_Text))]
    public sealed class MissionSubtitleTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
            => ScriptPlayable<MissionSubtitleMixer>.Create(graph, inputCount);
    }
    public sealed class MissionSubtitleBehaviour : PlayableBehaviour { public string text; }
    public sealed class MissionSubtitleMixer : PlayableBehaviour
    {
        TMP_Text label;
        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            label=playerData as TMP_Text;if(label==null)return;
            string text="";
            for(int i=0;i<playable.GetInputCount();i++) if(playable.GetInputWeight(i)>.01f)
                text=((ScriptPlayable<MissionSubtitleBehaviour>)playable.GetInput(i)).GetBehaviour().text;
            label.text=text;
        }
        public override void OnGraphStop(Playable playable){if(label!=null)label.text="";}
    }
}
