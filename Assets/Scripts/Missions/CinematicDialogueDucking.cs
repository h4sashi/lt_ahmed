using UnityEngine;
using UnityEngine.Audio;
using SixPathStudios.SettingsUI;

namespace LtAhmed.Missions
{
    /// <summary>Independent duck gain leaves saved Music/SFX volumes untouched.</summary>
    public sealed class CinematicDialogueDucking : MonoBehaviour
    {
        public CinematicDialoguePlayback[] dialogue;
        public AudioMixer mixer;
        public AudioMixerGroup musicGroup, duckedMusicGroup;
        public string duckParameter = "DialogueMusicDuck";
        [Range(-30, 0)] public float duckDecibels = -12;
        [Min(.01f)] public float attack = .15f, release = .65f;
        float gain, nextRoute;
        void Update()
        {
            if (mixer == null) return;
            bool speaking = false;
            foreach (var playback in dialogue) if (playback != null && playback.IsAudible) speaking = true;
            float target = speaking ? duckDecibels : 0;
            gain = Mathf.MoveTowards(gain, target, Mathf.Abs(duckDecibels) * Time.unscaledDeltaTime / (speaking ? attack : release));
            mixer.SetFloat(duckParameter, gain);
            if (Time.unscaledTime < nextRoute) return;
            nextRoute = Time.unscaledTime + .5f;
            var settings = FindFirstObjectByType<SettingsPreferences>();
            if (settings != null) settings.RouteSceneAudio();
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (source.gameObject.scene == gameObject.scene && source.outputAudioMixerGroup == musicGroup)
                    source.outputAudioMixerGroup = duckedMusicGroup;
        }
        void OnDisable() { if (mixer != null) mixer.SetFloat(duckParameter, 0); gain = 0; }
    }
}
