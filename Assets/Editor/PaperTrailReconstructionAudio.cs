using System;
using System.Collections;
using SixPathStudios.SettingsUI;
using System.IO;
using System.Linq;
using Cinemachine;
using LtAhmed.Missions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Playables;
using UnityEngine.Timeline;

public static partial class PaperTrailReconstruction
{
    const string AudioFolder="Assets/Sound/Cold_State_Paper_Trail_Audio";
    const string AudioEvidence="Docs/CampaignRedesign/Evidence/paper-trail-audio";
    static void InstallPaperTrailAudio()
    {
        Open();Directory.CreateDirectory(AudioEvidence);
        var cine=All<MissionCinematicController>().Single();var close=All<MissionClosingSequence>().Single();
        var mixer=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/LtAhmedSettingsUI/Generated/PauseSettings.mixer");
        var dialogue=mixer.FindMatchingGroups("Dialogue").Single();
        var music=mixer.FindMatchingGroups("Music").Single(g=>g.name=="Music");
        var duck=mixer.FindMatchingGroups("Cinematic Music Duck").Single();
        var intro=InstallVoice(cine.opening,"Opening",13,dialogue);
        var ending=InstallVoice(close.director,"Ending",0,dialogue);
        var ducker=cine.gameObject.GetComponent<CinematicDialogueDucking>()??cine.gameObject.AddComponent<CinematicDialogueDucking>();
        ducker.dialogue=new[]{intro,ending};ducker.mixer=mixer;ducker.musicGroup=music;ducker.duckedMusicGroup=duck;
        var opening=(TimelineAsset)cine.opening.playableAsset;var closing=(TimelineAsset)close.director.playableAsset;
        // Spoken text is installed from independently checked transcription, not filename order.
        InstallSubtitleCues(opening,"Opening",13);InstallSubtitleCues(closing,"Ending",0);
        var cams=opening.GetOutputTracks().OfType<CinemachineTrack>().Single().GetClips().OrderBy(c=>c.start).ToArray();
        double[] cuts={0,6,12,16.875,26.575,30};
        for(int i=0;i<cams.Length;i++){cams[i].start=cuts[i];cams[i].duration=cuts[i+1]-cuts[i];}
        foreach(var signal in opening.GetOutputTracks().OfType<SignalTrack>().SelectMany(t=>t.GetMarkers()))signal.time=26.575;
        var motions=opening.GetOutputTracks().OfType<AnimationTrack>().First().GetClips().OrderBy(c=>c.start).ToArray();
        motions[3].start=12.5;motions[3].duration=4.35;
        motions[4].start=16.65;motions[4].duration=2.85;
        // Listening during the Commander's briefing, followed by a restrained acknowledgement.
        var nod=Clip("Assets/Animation/Cinematics/Head Nod.fbx");
        var listen=Clip("Assets/Animation/Cinematics/Listening Idle.fbx");
        ((AnimationPlayableAsset)motions[5].asset).clip=listen;motions[5].start=19.3;motions[5].duration=7.5;
        ((AnimationPlayableAsset)motions[6].asset).clip=nod;motions[6].start=26.6;motions[6].duration=3.4;
        var closingCams=closing.GetOutputTracks().OfType<CinemachineTrack>().Single().GetClips().OrderBy(c=>c.start).ToArray();
        double[] endingCuts={0,4.915,9.29,11};for(int i=0;i<3;i++){closingCams[i].start=endingCuts[i];closingCams[i].duration=endingCuts[i+1]-endingCuts[i];}
        var endMotions=closing.GetOutputTracks().OfType<AnimationTrack>().First().GetClips().OrderBy(c=>c.start).ToArray();
        endMotions[0].duration=9.5;endMotions[1].start=9.25;endMotions[1].duration=1.75;
        if(closing.durationMode==TimelineAsset.DurationMode.FixedLength)closing.fixedDuration=11;
        var action=All<MissionCinematicWorldAction>().Single();
        action.radioGestureStart=16.65f;action.radioGestureEnd=19.5f;action.observationStart=13;action.observationEnd=16.4f;
        EditorUtility.SetDirty(action);
        foreach(var timeline in new[]{opening,closing}){
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(timeline)))EditorUtility.SetDirty(asset);
        }
        // Re-ground only the retimed performance; retain the already accepted entry trajectory.
        cine.stagedActors.SetActive(true);cine.opening.RebuildGraph();RegroundDialogue(cine.opening,cine.actorStaging,cine.shotStaging,30,13.2f);
        close.actors.SetActive(true);close.director.RebuildGraph();RegroundDialogue(close.director,close.actorStaging,close.shotStaging,11,0);
        cine.opening.time=0;cine.opening.Evaluate();cine.EvaluateStaging();cine.opening.Stop();
        close.director.time=0;close.director.Evaluate();MissionCinematicController.EvaluateStaging(close.director,close.actorStaging,close.shotStaging);close.director.Stop();
        cine.stagedActors.SetActive(false);close.actors.SetActive(false);Save();Open();
        File.WriteAllText(AudioEvidence+"/installation.txt","Opening: 30s; supplied mix at 13s, clear of door entry. Ending: 11s; supplied mix at 0s. Dialogue is a child of Sound Effects; music duck is a child of Music. Existing volume parameters and radio processing preserved.\n");
    }
    static CinematicDialoguePlayback InstallVoice(PlayableDirector director,string scene,double offset,AudioMixerGroup group)
    {
        var voice=director.GetComponent<CinematicDialoguePlayback>()??director.gameObject.AddComponent<CinematicDialoguePlayback>();
        voice.director=director;voice.startTime=offset;voice.dialogueGroup=group;
        var path=AudioFolder+"/Cinematics/Paper_Trail_"+scene+"_Mix.wav";
        var importer=(AudioImporter)AssetImporter.GetAtPath(path);var settings=importer.defaultSampleSettings;
        settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.PCM;settings.preloadAudioData=true;
        importer.defaultSampleSettings=settings;importer.forceToMono=false;importer.SaveAndReimport();
        voice.dialogueMix=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        var source=voice.GetComponent<AudioSource>();source.playOnAwake=false;source.loop=false;source.spatialBlend=0;source.outputAudioMixerGroup=group;source.clip=voice.dialogueMix;
        director.timeUpdateMode=DirectorUpdateMode.GameTime;EditorUtility.SetDirty(voice);return voice;
    }
    static void InstallSubtitleCues(TimelineAsset timeline,string scene,double offset)
    {
        var track=timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single();track.name=scene+" / recorded dialogue";
        foreach(var clip in track.GetClips().ToArray())track.DeleteClip(clip);
        // TSV: scene, speaker, speech start, speech end, verified words.
        foreach(var line in File.ReadAllLines(AudioEvidence+"/verified-dialogue.tsv").Skip(1)){
            var columns=line.Split('\t');if(columns[0]!=scene)continue;
            var clip=track.CreateClip<MissionSubtitleClip>();clip.start=offset+double.Parse(columns[2],System.Globalization.CultureInfo.InvariantCulture);
            clip.duration=double.Parse(columns[3],System.Globalization.CultureInfo.InvariantCulture)-clip.start+offset;
            ((MissionSubtitleClip)clip.asset).subtitle=columns[1].ToUpperInvariant()+": "+columns[4];
            clip.displayName=columns[1]+" / "+columns[4];
        }
    }
    static void RegroundDialogue(PlayableDirector director,MissionCinematicController.StagedActor[] actors,MissionCinematicController.StagedShot[] shots,float duration,float preserveUntil)
    {
        var actor=actors[0];var previous=actor.groundedRootHeight;actor.groundedRootHeight=null;
        CalibrateContinuous(director,actors,shots,duration);director.RebuildGraph();
        var heights=new Keyframe[(int)(duration*60)+1];
        for(int i=0;i<heights.Length;i++){
            float t=Mathf.Min(duration-.001f,i/60f);director.time=t;director.Evaluate();MissionCinematicController.EvaluateStaging(director,actors,shots);
            heights[i]=new Keyframe(i/60f,t<preserveUntil&&previous!=null?previous.Evaluate(t):actor.animator.transform.position.y);
        }
        actor.groundedRootHeight=new AnimationCurve(heights);director.Stop();
    }
}

public static partial class PaperTrailReconstruction
{
    static bool audioOnly;
    static void ValidatePaperTrailAudio()
    {
        Open();Directory.CreateDirectory(AudioEvidence);Directory.CreateDirectory(AudioEvidence+"/document-extraction");validation.Clear();count=0;
        var cine=All<MissionCinematicController>().Single();var close=All<MissionClosingSequence>().Single();
        var voices=All<CinematicDialoguePlayback>();Check(voices.Length==2,"Exactly two reusable voice players, bound to opening and recovery directors");
        foreach(var voice in voices){
            Check(voice.director!=null&&voice.dialogueMix!=null&&voice.dialogueGroup.name=="Dialogue","Complete dialogue bindings: "+voice.name);
            Check(voice.startTime+voice.dialogueMix.length<voice.director.duration,"Cinematic contains entire mix, including radio tail: "+voice.name);
            var source=voice.GetComponent<AudioSource>();Check(!source.playOnAwake&&!source.loop&&source.spatialBlend==0&&source.outputAudioMixerGroup==voice.dialogueGroup,"Clean centered source; no auto-start or looping");
            Check(voice.GetComponents<AudioLowPassFilter>().Length==0&&voice.GetComponents<AudioHighPassFilter>().Length==0,"No duplicate radio filters");
            var timeline=(TimelineAsset)voice.director.playableAsset;
            Check(!timeline.GetOutputTracks().OfType<AudioTrack>().Any(),"No duplicate Timeline voice playback");
            var cues=timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single().GetClips().OrderBy(c=>c.start).ToArray();
            Check(cues.Length==3&&cues.All(c=>c.end<=voice.startTime+voice.dialogueMix.length),"Three spoken subtitle cues fit supplied mix");
        }
        Check(Math.Abs(cine.opening.duration-30)<.01&&Math.Abs(close.director.duration-11)<.01,"30s opening retained; recovery extended to 11s for complete final line");
        Check(close.PlaysOnRecovery&&close.playAfterObjectiveId=="classified-file","Recovery remains at archive, followed by player-controlled extraction");
        var mixer=voices[0].dialogueGroup.audioMixer;var groups=mixer.FindMatchingGroups("");
        Check(groups.Any(g=>g.name=="Cinematic Music Duck")&&groups.Any(g=>g.name=="Sound Effects"),"Additive mixer buses retain existing settings hierarchy");
        File.WriteAllText(AudioEvidence+"/edit-validation.txt",validation+"PASS: "+count+" audio EditMode checks.\n");
    }
    static IEnumerator AudioScenario()
    {
        yield return Wait(1);var cine=Manager.missionCinematic;var flow=Manager.authoredMission;
        var voice=cine.opening.GetComponent<CinematicDialoguePlayback>();
        Check(cine.IsBlockingGameplay&&!flow.CanAct&&!voice.Source.isPlaying,"Opening locks gameplay before dialogue offset");
        while(cine.opening.time<14)yield return null;
        Check(voice.Source.isPlaying&&voice.IsAudible,"Opening mix starts on its authored Timeline offset");
        Check(Math.Abs(voice.Source.time-(cine.opening.time-13))<.2,"Voice clock follows Timeline within 200ms: audio="+voice.Source.time+", timeline="+cine.opening.time);
        float duck;voice.dialogueGroup.audioMixer.GetFloat("DialogueMusicDuck",out duck);Check(duck<-10,"Dialogue reduces music by 12dB without changing saved music gain");
        float settingsMusic;voice.dialogueGroup.audioMixer.GetFloat(SettingsPreferences.MusicParameter,out settingsMusic);
        double paused=cine.opening.time;Time.timeScale=0;yield return null;yield return null;
        Check(!voice.Source.isPlaying&&Math.Abs(cine.opening.time-paused)<.1,"Timescale pause suspends both voice and Timeline");
        Time.timeScale=1;yield return Wait(.3f);Check(voice.Source.isPlaying,"Timescale resume continues voice");
        cine.opening.Pause();yield return null;yield return null;Check(!voice.Source.isPlaying,"Director pause suspends voice");
        cine.opening.Resume();yield return Wait(.3f);Check(voice.Source.isPlaying,"Director resume continues at current cue");
        while(cine.IsBlockingGameplay)yield return null;
        Check(!voice.Source.isPlaying&&cine.RestoreCount==1&&flow.CanAct,"Natural opening end stops voice and restores gameplay once");
        yield return Wait(.8f);voice.dialogueGroup.audioMixer.GetFloat("DialogueMusicDuck",out duck);
        float restoredMusic;voice.dialogueGroup.audioMixer.GetFloat(SettingsPreferences.MusicParameter,out restoredMusic);
        Check(Mathf.Abs(duck)<.01f&&Mathf.Abs(restoredMusic-settingsMusic)<.01,"Music recovers smoothly while user music setting stays unchanged");
        yield return Reload();cine=Manager.missionCinematic;voice=cine.opening.GetComponent<CinematicDialoguePlayback>();
        cine.opening.time=17;cine.opening.Evaluate();yield return Wait(.2f);Check(voice.Source.isPlaying,"Retry starts a fresh dialogue owner and supports a Timeline seek");
        cine.Skip();cine.Skip();yield return null;Check(!voice.Source.isPlaying&&cine.RestoreCount==1&&Manager.authoredMission.CanAct,"Repeated opening skip stops voice and restores gameplay once");
        // Existing focused recovery regression includes natural playback, physical extraction,
        // single progression receipt, repeated skip, interrupted recovery and scene reloads.
        yield return DocumentExtractionScenario();
    }
}
