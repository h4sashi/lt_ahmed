using UnityEngine;
using UnityEngine.Audio;

namespace SixPathStudios.SettingsUI
{
    /// <summary>Optional adapter. Use this OR your existing manager's event handlers.</summary>
    public sealed class SettingsAudioMixerBridge : MonoBehaviour
    {
        public SettingsAudioView view;
        public AudioMixer mixer;
        [Tooltip("Exact exposed Music group volume parameter, in decibels.")]
        public string musicParameter = "";
        [Tooltip("Exact exposed Sound Effects group volume parameter, in decibels.")]
        public string soundEffectsParameter = "";

        private bool started;
        private SettingsAudioView boundView;
        private void Start() { started = true; Bind(); }
        private void OnEnable() { if (started) Bind(); }
        private void OnDisable() { Unbind(); }

        private void Bind()
        {
            Unbind();
            if (view == null || mixer == null) return;
            boundView = view;
            boundView.musicChanged.AddListener(ApplyMusic);
            boundView.soundEffectsChanged.AddListener(ApplySoundEffects);
            RefreshFromMixer();
        }

        private void Unbind()
        {
            if (boundView != null)
            {
                boundView.musicChanged.RemoveListener(ApplyMusic);
                boundView.soundEffectsChanged.RemoveListener(ApplySoundEffects);
            }
            boundView = null;
        }

        /// <summary>Call again before Show if another system changes the mixer.</summary>
        public void RefreshFromMixer()
        {
            if (!started || view == null || mixer == null) return;
            float music = view.MusicVolume, sfx = view.SoundEffectsVolume, decibels;
            if (!string.IsNullOrEmpty(musicParameter) && mixer.GetFloat(musicParameter, out decibels)) music = FromDecibels(decibels);
            if (!string.IsNullOrEmpty(soundEffectsParameter) && mixer.GetFloat(soundEffectsParameter, out decibels)) sfx = FromDecibels(decibels);
            view.SetValuesWithoutNotify(music, sfx);
        }

        private void ApplyMusic(float value) { Apply(musicParameter, value); }
        private void ApplySoundEffects(float value) { Apply(soundEffectsParameter, value); }
        private void Apply(string parameter, float value)
        {
            if (!started || mixer == null || string.IsNullOrEmpty(parameter)) return;
            if (!mixer.SetFloat(parameter, ToDecibels(value)))
                Debug.LogWarning("Audio mixer parameter is not exposed or could not be set: " + parameter, this);
        }

        public static float ToDecibels(float normalized)
        {
            if (float.IsNaN(normalized) || float.IsInfinity(normalized) || normalized <= 0) return -80f;
            return Mathf.Max(-80f, 20f * Mathf.Log10(Mathf.Clamp01(normalized)));
        }
        public static float FromDecibels(float decibels)
        {
            if (float.IsNaN(decibels) || decibels <= -80) return 0;
            return Mathf.Clamp01(Mathf.Pow(10f, decibels / 20f));
        }
    }
}
