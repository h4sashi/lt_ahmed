using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

namespace SixPathStudios.SettingsUI
{
    /// <summary>Applies the shared pause settings to the current playable scene.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class SettingsPreferences : MonoBehaviour
    {
        public const string MusicKey = "PauseMusicVolume";
        public const string EffectsKey = "PauseSoundEffectsVolume";
        public const string QualityKey = "GraphicsQuality";
        public const string FrameRateKey = "PauseFrameRate";
        public const string MusicParameter = "MusicVolume";
        public const string EffectsParameter = "SoundEffectsVolume";
        public SettingsAudioView view;
        public AudioMixer mixer;
        public AudioMixerGroup musicGroup, effectsGroup;
        public AudioClip[] musicClips;
        public float MusicVolume { get; private set; }
        public float EffectsVolume { get; private set; }
        public int Quality { get; private set; }
        public int FrameRate { get; private set; }

        private void Awake()
        {
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, .5f));
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectsKey, 1f));
            Quality = Mathf.Clamp(Mathf.RoundToInt(PlayerPrefs.GetFloat(QualityKey, QualitySettings.GetQualityLevel())), 0, 2);
            FrameRate = PlayerPrefs.GetInt(FrameRateKey, 60) == 30 ? 30 : 60;
            view.musicChanged.AddListener(SetMusic);
            view.soundEffectsChanged.AddListener(SetEffects);
        }
        private void Start()
        {
            ApplyAudio(); ApplyGraphics(); RouteSceneAudio(); RefreshView();
            StartCoroutine(RouteNewSources());
        }
        private IEnumerator RouteNewSources()
        {
            var interval = new WaitForSecondsRealtime(1);
            while (true) { yield return interval; RouteSceneAudio(); }
        }
        public void RouteSceneAudio()
        {
            foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (source.outputAudioMixerGroup != null) continue;
                bool music = source.gameObject.name.IndexOf("music", System.StringComparison.OrdinalIgnoreCase) >= 0;
                foreach (var clip in musicClips) if (clip != null && source.clip == clip) music = true;
                source.outputAudioMixerGroup = music ? musicGroup : effectsGroup;
            }
        }
        public static void RouteNewEffect(AudioSource source)
        {
            var settings = FindFirstObjectByType<SettingsPreferences>();
            if (settings != null && source.outputAudioMixerGroup == null) source.outputAudioMixerGroup = settings.effectsGroup;
        }
        public void SetMusic(float value)
        {
            MusicVolume = Mathf.Clamp01(value); ApplyAudio();
            PlayerPrefs.SetFloat(MusicKey, MusicVolume); PlayerPrefs.Save();
        }
        public void SetEffects(float value)
        {
            EffectsVolume = Mathf.Clamp01(value); ApplyAudio();
            PlayerPrefs.SetFloat(EffectsKey, EffectsVolume); PlayerPrefs.Save();
        }
        public void SetQuality(int value)
        {
            Quality = Mathf.Clamp(value, 0, Mathf.Min(2, QualitySettings.names.Length - 1));
            ApplyGraphics(); PlayerPrefs.SetFloat(QualityKey, Quality); PlayerPrefs.Save(); RefreshView();
        }
        public void SetFrameRate(int value)
        {
            FrameRate = value == 30 ? 30 : 60;
            ApplyFrameRate(); PlayerPrefs.SetInt(FrameRateKey, FrameRate); PlayerPrefs.Save(); RefreshView();
        }
        public void ResetGraphics()
        {
            SetQuality(1); SetFrameRate(60);
        }
        private void ApplyAudio()
        {
            if (mixer == null) return;
            mixer.SetFloat(MusicParameter, SettingsAudioMixerBridge.ToDecibels(MusicVolume));
            mixer.SetFloat(EffectsParameter, SettingsAudioMixerBridge.ToDecibels(EffectsVolume));
        }
        private void ApplyGraphics()
        {
            if (QualitySettings.names.Length > 0) QualitySettings.SetQualityLevel(Quality, true);
            ApplyFrameRate();
        }
        private void ApplyFrameRate()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameRate;
        }
        public void RefreshView()
        {
            view.SetValuesWithoutNotify(MusicVolume, EffectsVolume);
            view.SetGraphicsWithoutNotify(Quality, FrameRate);
        }
        private void OnDestroy()
        {
            if (view == null) return;
            view.musicChanged.RemoveListener(SetMusic);
            view.soundEffectsChanged.RemoveListener(SetEffects);
        }
    }
}
