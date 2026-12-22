using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using LtAhmed.Missions;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

public static partial class WindpipeReconstruction
{
    static bool voiceValidation;
    const string VoiceTrackName = "Windpipe / recorded dialogue";

    static void InstallWindpipeVoice()
    {
        // Keep the user's current Windpipe edits, including unsaved Inspector changes.
        if (SceneManager.GetActiveScene().path != ScenePath) Open();
        var flow = All<MissionFlowController>().Single();
        var local = flow.GetComponent<WindpipeExchange>();
        BindWindpipeVoice(flow.manager.missionCinematic.opening,
            new[] { "COMMANDER_01", "AHMED_01", "COMMANDER_02" }, new[] { 7d, 14.2, 24 });
        BindWindpipeVoice(local.observationSequence.director,
            new[] { "AHMED_02", "CONTACT_01", "Octane_1", "CONTACT_02", "COMMANDER_03" },
            new[] { .5, 5.5, 10.5, 15, 20 });
        BindWindpipeVoice(local.identificationSequence.director,
            new[] { "CONTACT_03", "OCTANE_02", "AHMED_03", "CONTACT_04", "COMMANDER_04" },
            new[] { .5, 4.8, 10.7, 15.9, 19.2 });
        BindWindpipeVoice(local.reportSequence.director,
            new[] { "AHMED_04", "COMMANDER_05", "AHMED_05", "COMMANDER_06" },
            new[] { .5, 8, 12.4, 18.2 });
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        ValidateWindpipeVoice();
    }

    static AudioClip WindpipeVoice(string prefix)
    {
        var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Sound/Windpipe" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileNameWithoutExtension(p).StartsWith(prefix + (prefix.StartsWith("COMMANDER") ? "_Radio" : " "), StringComparison.Ordinal))
            .ToArray();
        Require(paths.Length == 1, "Exactly one Windpipe recording for " + prefix);
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(paths[0]);
        Require(clip != null && clip.length > 0, "Playable Windpipe recording: " + paths[0]);
        return clip;
    }

    static void BindWindpipeVoice(PlayableDirector director, string[] names, double[] starts)
    {
        var timeline = (TimelineAsset)director.playableAsset;
        var words = timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single();
        var lines = words.GetClips().OrderBy(c => c.start)
            .Where(c => ((MissionSubtitleClip)c.asset).subtitle.Contains(":")).ToArray();
        Require(lines.Length == names.Length, "Every spoken subtitle has a recording: " + timeline.name);
        foreach (var old in timeline.GetOutputTracks().OfType<AudioTrack>().Where(t => t.name == VoiceTrackName).ToArray())
        { director.ClearGenericBinding(old); timeline.DeleteTrack(old); }
        var voice = timeline.CreateTrack<AudioTrack>(null, VoiceTrackName);
        var playback = director.transform.Find("Windpipe / voice playback");
        if (playback == null) playback = Group("Windpipe / voice playback", director.transform);
        var source = playback.GetComponent<AudioSource>();
        if (source == null) source = playback.gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false; source.loop = false; source.spatialBlend = 0;
        source.volume = 1; source.priority = 0; source.dopplerLevel = 0; source.ignoreListenerPause = false;
        source.outputAudioMixerGroup = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/LtAhmedSettingsUI/Generated/PauseSettings.mixer")
            .FindMatchingGroups("").Single(g => g.name == "Dialogue");
        director.SetGenericBinding(voice, source);
        words.name = "Speaker labelled subtitles / recorded dialogue";
        for (int i = 0; i < names.Length; i++)
        {
            var recording = WindpipeVoice(names[i]);
            var clip = voice.CreateClip(recording); clip.start = starts[i]; clip.duration = recording.length;
            ((AudioPlayableAsset)clip.asset).loop = false;
            lines[i].start = starts[i]; lines[i].duration = recording.length;
            var subtitle = (MissionSubtitleClip)lines[i].asset;
            subtitle.voiceSlot = recording; EditorUtility.SetDirty(subtitle);
        }
        // Hold the last camera and pose until the complete final radio line finishes.
        double oldEnd = Math.Round(timeline.duration, 6);
        double newEnd = Math.Max(oldEnd, voice.GetClips().Max(c => c.end) + .25);
        foreach (var track in timeline.GetOutputTracks().Where(t => t is AnimationTrack || t is CinemachineTrack))
            foreach (var clip in track.GetClips().Where(c => Math.Abs(c.end - oldEnd) < .001))
                clip.duration += newEnd - oldEnd;
        timeline.fixedDuration = newEnd;
        if (newEnd > oldEnd)
            foreach (var action in director.GetComponents<MissionCinematicWorldAction>())
            { action.documentHoldEnd += (float)(newEnd - oldEnd); action.documentReleaseEnd += (float)(newEnd - oldEnd); EditorUtility.SetDirty(action); }
        EditorUtility.SetDirty(timeline); EditorUtility.SetDirty(director);
    }

    static void ValidateWindpipeVoice()
    {
        var log = new StringBuilder("Windpipe recordings at original speed; subtitle and voice times in seconds.\n");
        int count = 0;
        foreach (var director in All<PlayableDirector>().Where(d => d.playableAsset is TimelineAsset t && t.GetOutputTracks().Any(track => track.name == VoiceTrackName)))
        {
            var timeline = (TimelineAsset)director.playableAsset;
            var track = timeline.GetOutputTracks().OfType<AudioTrack>().Single(t => t.name == VoiceTrackName);
            var source = director.GetGenericBinding(track) as AudioSource;
            Require(source != null && !source.playOnAwake && !source.loop && source.spatialBlend == 0 && source.outputAudioMixerGroup.name == "Dialogue", "Bound 2D dialogue source: " + timeline.name);
            var lines = timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single().GetClips().ToArray();
            double previousEnd = 0;
            log.AppendLine("\n" + timeline.name + " / " + timeline.duration.ToString("F3") + " seconds");
            foreach (var clip in track.GetClips().OrderBy(c => c.start))
            {
                var recording = (AudioPlayableAsset)clip.asset;
                Require(recording.clip != null && !recording.loop && clip.timeScale == 1 && clip.clipIn == 0 && Math.Abs(clip.duration - recording.clip.length) < .001, "Full recording at natural speed");
                Require(clip.start >= previousEnd && clip.end <= timeline.duration, "No overlap or truncated ending: " + recording.clip.name);
                var line = lines.Single(c => ((MissionSubtitleClip)c.asset).voiceSlot == recording.clip);
                Require(Math.Abs(line.start - clip.start) < .001 && Math.Abs(line.end - clip.end) < .001, "Subtitle follows recording: " + recording.clip.name);
                log.AppendLine(clip.start.ToString("F3") + "–" + clip.end.ToString("F3") + " " + AssetDatabase.GetAssetPath(recording.clip) + " | " + ((MissionSubtitleClip)line.asset).subtitle);
                previousEnd = clip.end; count++;
            }
        }
        Require(count == 17, "All 17 Windpipe recordings assigned once");
        log.AppendLine("\nPASS: All 17 recordings have bound sources, matching subtitles, full durations and no voice overlap.");
        File.WriteAllText(Evidence + "/voice-schedule.txt", log.ToString());
    }

    static void PlaytestWindpipeVoice()
    {
        ValidateWindpipeVoice(); voiceValidation = true; Playtest(); stack.Clear(); stack.Push(WindpipeVoiceScenario());
    }

    static IEnumerator CheckWindpipeVoicePlayback(PlayableDirector director, Action skip, bool skipWhileSpeaking = false)
    {
        var timeline = (TimelineAsset)director.playableAsset;
        var voice = timeline.GetOutputTracks().OfType<AudioTrack>().Single(t => t.name == VoiceTrackName);
        var source = (AudioSource)director.GetGenericBinding(voice);
        var words = timeline.GetOutputTracks().OfType<MissionSubtitleTrack>().Single();
        var label = (TMP_Text)director.GetGenericBinding(words);
        foreach (var clip in voice.GetClips().OrderBy(c => c.start))
        {
            while (director.time < clip.start + .5) yield return null;
            Check(director.state == PlayState.Playing && source.isPlaying, "Timeline voice playing: " + clip.displayName);
            var expected = words.GetClips().Single(c => Math.Abs(c.start - clip.start) < .001);
            Check(label.text.Contains(((MissionSubtitleClip)expected.asset).subtitle.Split(':')[1].Trim()), "Matching subtitle visible: " + clip.displayName);
        }
        if (skipWhileSpeaking) skip();
        else while (director.state == PlayState.Playing) yield return null;
        yield return null;
        Check(!source.isPlaying, (skipWhileSpeaking ? "Skip" : "Natural completion") + " stops voice: " + timeline.name);
    }

    static IEnumerator WindpipeVoiceScenario()
    {
        yield return Wait(.5f); Seed(); yield return Reload();
        var flow = All<MissionFlowController>().Single();
        yield return CheckWindpipeVoicePlayback(flow.manager.missionCinematic.opening, flow.manager.missionCinematic.Skip);
        SuspendGuards();
        foreach (var id in new[] { "observe-exchange", "identify-courier", "manifest" })
        {
            Warp(flow.player, flow.stages.Single(s => s.objectiveId == id).destination.position);
            yield return Wait(.2f); Interact(flow, id);
            var sequence = flow.interludes.Concat(new[] { flow.closing }).Single(s => s.playAfterObjectiveId == id);
            yield return CheckWindpipeVoicePlayback(sequence.director, sequence.Skip, id == "manifest");
        }
        Check(flow.RequirementsSatisfied && flow.extraction.Available, "Voiced investigation retains extraction handoff");
        yield return Reload(); flow = All<MissionFlowController>().Single();
        var opening = flow.manager.missionCinematic.opening;
        while (opening.time < 8) yield return null;
        opening.Pause(); double pausedAt = opening.time;
        yield return Wait(.3f);
        Check(Math.Abs(opening.time - pausedAt) < .001, "Director pause holds the voice clock");
        opening.Resume(); yield return Wait(.3f);
        var source = (AudioSource)opening.GetGenericBinding(((TimelineAsset)opening.playableAsset).GetOutputTracks().OfType<AudioTrack>().Single());
        Check(opening.time > pausedAt && source.isPlaying, "Voice resumes with the cinematic");
        Check(flow.manager.TryFailMission("Validation: voice interrupted"), "Existing mission failure interrupts voiced opening");
        yield return Wait(.3f); Check(!source.isPlaying, "Mission failure stops dialogue");
        yield return Reload(); flow = All<MissionFlowController>().Single();
        Check(flow.manager.missionCinematic.opening.time < 2, "Retry starts a fresh voice timeline");
        flow.manager.missionCinematic.Skip();
        Check(runtimeErrors.Count == 0, "No game-script errors during Windpipe voice playback");
    }
}
