using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Playables;

namespace LtAhmed.Missions
{
    /// <summary>One clean 2D voice mix, slaved to the owning cinematic's clock.</summary>
    [DefaultExecutionOrder(-100), RequireComponent(typeof(AudioSource))]
    public sealed class CinematicDialoguePlayback : MonoBehaviour
    {
        public PlayableDirector director;
        public AudioClip dialogueMix;
        public AudioMixerGroup dialogueGroup;
        [Min(0)] public double startTime;
        public AudioSource Source { get; private set; }
        public bool IsAudible => active && !suspended && Source != null && Source.isPlaying;
        bool active, suspended, applicationPaused, resumeDirector;
        void Awake()
        {
            Source = GetComponent<AudioSource>();
            Source.Stop(); Source.playOnAwake = false; Source.loop = false;
            Source.spatialBlend = 0; Source.dopplerLevel = 0; Source.volume = 1;
            Source.ignoreListenerPause = false; Source.outputAudioMixerGroup = dialogueGroup;
            Source.clip = dialogueMix;
        }
        void OnEnable()
        {
            if (director == null) return;
            director.played += Played; director.stopped += Stopped;
            if (director.state == PlayState.Playing) Played(director);
        }
        void Played(PlayableDirector owner) { StopDialogue(); active = true; }
        void Stopped(PlayableDirector owner) { StopDialogue(); }
        public void StopDialogue()
        {
            active = false; suspended = false; resumeDirector = false;
            if (Source != null) Source.Stop();
        }
        void LateUpdate()
        {
            if (!active || Source == null || director == null || dialogueMix == null) return;
            double time = director.time - startTime;
            if (time < 0 || time >= dialogueMix.length) { Source.Stop(); suspended = false; return; }
            bool pause = applicationPaused || Time.timeScale == 0 || AudioListener.pause || director.state != PlayState.Playing;
            if (pause) { if (!suspended) Source.Pause(); suspended = true; return; }
            int sample = Mathf.Clamp((int)(time * dialogueMix.frequency), 0, dialogueMix.samples - 1);
            if (!Source.isPlaying || suspended || Mathf.Abs(Source.timeSamples - sample) > dialogueMix.frequency * .12f)
            {
                // Also handles scrubbing, seeks and resume without replaying the beginning.
                Source.timeSamples = sample;
                Source.Play();
            }
            Source.pitch = Mathf.Clamp(Time.timeScale * (float)director.playableGraph.GetRootPlayable(0).GetSpeed(), .01f, 3);
            suspended = false;
        }
        void OnApplicationPause(bool pause)
        {
            applicationPaused = pause;
            if (pause && active && director != null && director.state == PlayState.Playing)
            { resumeDirector = true; director.Pause(); Source.Pause(); suspended = true; }
            else if (!pause && resumeDirector && active && director != null)
            { resumeDirector = false; director.Resume(); }
        }
        void OnDisable()
        {
            if (director != null) { director.played -= Played; director.stopped -= Stopped; }
            StopDialogue();
        }
    }
}
