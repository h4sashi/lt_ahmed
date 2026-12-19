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
        {
            var mixer=ScriptPlayable<MissionSubtitleMixer>.Create(graph,inputCount);
            mixer.GetBehaviour().owner=go;
            return mixer;
        }
    }
    public sealed class MissionSubtitleBehaviour : PlayableBehaviour { public string text; }
    public sealed class MissionSubtitleMixer : PlayableBehaviour
    {
        public GameObject owner;
        TMP_Text label;
        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            label=playerData as TMP_Text;if(label==null)return;
            string text="";
            for(int i=0;i<playable.GetInputCount();i++) if(playable.GetInputWeight(i)>.01f)
                text=((ScriptPlayable<MissionSubtitleBehaviour>)playable.GetInput(i)).GetBehaviour().text;
            label.text=MissionCinematicCharacter.FormatSubtitle(text,MissionCinematicCharacter.SpeakerName(owner));
        }
        public override void OnGraphStop(Playable playable){if(label!=null)label.text="";}
    }
}
