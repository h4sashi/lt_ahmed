using System.Linq;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Object=UnityEngine.Object;

public static partial class GenesisReconstruction
{
    static AudioTrack GenesisVoiceTrack(PlayableDirector director,TimelineAsset timeline)
    {
        foreach(var track in timeline.GetOutputTracks().OfType<AudioTrack>().Where(t=>t.name=="Genesis / recorded dialogue").ToArray())timeline.DeleteTrack(track);
        foreach(var child in director.transform.Cast<Transform>().Where(t=>t.name=="Genesis / voice playback").ToArray())Object.DestroyImmediate(child.gameObject);
        var source=Group("Genesis / voice playback",director.transform).gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;source.loop=false;source.spatialBlend=0;source.volume=1;source.priority=0;
        var voice=timeline.CreateTrack<AudioTrack>(null,"Genesis / recorded dialogue");director.SetGenericBinding(voice,source);return voice;
    }
    static AudioClip GenesisVoice(string name)
    {
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sound/Genesis/Genesis-"+name+(name.Contains("Commander")?"-Radio.wav":".mp3"));
        Require(clip!=null&&clip.length>0,"Missing Genesis voice recording: "+name);return clip;
    }
    // Matched to the originals: the new radio recordings add 230 ms before speech.
    static double GenesisSpeechDelay(string name)=>name.Contains("Commander")?.23:0;
    static double GenesisVoiceLine(AudioTrack voice,MissionSubtitleTrack words,string name,double start,string text,double spokenStart,double spokenEnd)
    {
        var source=GenesisVoice(name);var clip=voice.CreateClip(source);clip.start=start;clip.duration=source.length;clip.displayName=name;
        ((AudioPlayableAsset)clip.asset).loop=false;
        GenesisCue(words,start+GenesisSpeechDelay(name)+spokenStart,spokenEnd-spokenStart,text);
        return start+source.length;
    }
    static void BuildGenesisOpeningVoice(MissionCinematicController opening)
    {
        var director=opening.opening;var timeline=(TimelineAsset)director.playableAsset;
        var words=timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single();
        foreach(var clip in words.GetClips().Where(c=>c.start>=9&&c.start<14||c.start>=20&&c.start<27).ToArray())words.DeleteClip(clip);
        words.name="Opening / recorded dialogue and context";
        var voice=GenesisVoiceTrack(director,timeline);
        GenesisVoiceLine(voice,words,"Opening-Ahmed-1",20,"Ahmed: He didn’t leave voluntarily.",0,1.7);
        GenesisVoiceLine(voice,words,"Opening-Commander-1",23,"Commander: Recover his report.",0,1.55);
        EditorUtility.SetDirty(timeline);
    }
    static void CheckGenesisVoice(PlayableDirector director,int count)
    {
        var timeline=(TimelineAsset)director.playableAsset;var voice=timeline.GetOutputTracks().OfType<AudioTrack>().Single();var clips=voice.GetClips().ToArray();
        var source=director.GetGenericBinding(voice) as AudioSource;
        Check(clips.Length==count&&source!=null&&!source.playOnAwake&&source.spatialBlend==0,"Recorded voice track has "+count+" bound, two-dimensional clips");
        Check(clips.All(c=>{var a=(AudioPlayableAsset)c.asset;return a.clip!=null&&!a.loop&&c.clipIn==0&&c.timeScale==1&&System.Math.Abs(c.duration-a.clip.length)<.001&&c.end<=director.duration;}),"Recordings retain their full natural length and stop within Timeline");
        var words=timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single().GetClips().ToArray();
        Check(clips.All(c=>words.Any(w=>System.Math.Abs(w.start-c.start-GenesisSpeechDelay(((AudioPlayableAsset)c.asset).clip.name))<.001)&&words.Where(w=>w.start>=c.start&&w.start<c.end).All(w=>w.end<=c.end)),"Subtitle phrases share the voice clock, including radio lead-in, and remain inside their recording");
        Check(clips.Where(c=>((AudioPlayableAsset)c.asset).clip.name.Contains("Commander")).All(c=>AssetDatabase.GetAssetPath(((AudioPlayableAsset)c.asset).clip).EndsWith("-Radio.wav")),"Commander uses the replacement radio WAV recordings");
    }
    static void WriteGenesisVoiceSchedule(params PlayableDirector[] directors)
    {
        var result=new System.Text.StringBuilder("Supplied Genesis recordings, original playback speed. Subtitle phrase boundaries checked against local speech transcription. Times are Timeline seconds.\n");
        foreach(var director in directors) {
            var timeline=(TimelineAsset)director.playableAsset;result.AppendLine("\n"+timeline.name+" / duration "+director.duration.ToString("F3"));
            foreach(var track in timeline.GetOutputTracks())foreach(var clip in track.GetClips()) {
                if(clip.asset is AudioPlayableAsset voice)result.AppendLine("VOICE "+clip.start.ToString("F3")+"–"+clip.end.ToString("F3")+" "+AssetDatabase.GetAssetPath(voice.clip));
                if(clip.asset is MissionSubtitleClip text)result.AppendLine("TEXT  "+clip.start.ToString("F3")+"–"+clip.end.ToString("F3")+" "+text.subtitle.Replace('\n',' '));
            }
        }
        System.IO.File.WriteAllText(RecoveryEvidence+"/voice-schedule.txt",result.ToString());
    }
}
