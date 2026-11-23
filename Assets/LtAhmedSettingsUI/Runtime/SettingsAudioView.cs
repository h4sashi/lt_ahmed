using System;
using TMPro;
using SixPathStudios.ControlsUI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SixPathStudios.SettingsUI
{
    public sealed class SettingsAudioView : MonoBehaviour
    {
        public enum Section { Audio, Controls, Graphics }
        [Serializable] public sealed class VolumeEvent : UnityEvent<float> { }
        [Serializable] public sealed class Choice
        {
            public Button button;
            public Image skin;
            public TMP_Text label;
            public Image[] icons;
            public void SetSelected(bool selected, Sprite normal, Sprite active)
            {
                skin.sprite = selected ? active : normal;
                Color tint = selected ? new Color32(17, 17, 15, 255) : new Color32(244, 242, 235, 255);
                label.color = tint;
                foreach (var icon in icons) if (icon != null) icon.color = tint;
            }
        }

        public CanvasGroup visibility;
        public Slider musicSlider, soundEffectsSlider;
        public TMP_Text musicPercent, soundEffectsPercent, sectionHeading, controlsText, resetLabel;
        public RectTransform sectionUnderline;
        public GameObject audioContent, graphicsContent, controlsContent;
        public Button backButton, resetButton;
        public Choice[] tabs, qualityOptions, frameRateOptions;
        public Sprite normalSkin, selectedSkin;
        public SettingsPreferences preferences;
        public ControlsSettingsView controlsView;
        public ControlsPreferences controlsPreferences;
        public bool startVisible;
        [Range(0, 1)] public float defaultMusic = .5f;
        [Range(0, 1)] public float defaultSoundEffects = 1f;
        public VolumeEvent musicChanged = new VolumeEvent();
        public VolumeEvent soundEffectsChanged = new VolumeEvent();
        public UnityEvent backRequested = new UnityEvent();
        public UnityEvent controlsRequested = new UnityEvent();
        public UnityEvent graphicsRequested = new UnityEvent();
        public float MusicVolume => musicSlider != null ? musicSlider.value : 0;
        public float SoundEffectsVolume => soundEffectsSlider != null ? soundEffectsSlider.value : 0;
        public bool IsVisible { get; private set; }
        public Section CurrentSection { get; private set; }

        private void Awake() { SetVisible(startVisible); }
        private void OnEnable()
        {
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
            soundEffectsSlider.onValueChanged.AddListener(OnSoundEffectsChanged);
            RefreshLabels();
        }
        private void OnDisable()
        {
            musicSlider.onValueChanged.RemoveListener(OnMusicChanged);
            soundEffectsSlider.onValueChanged.RemoveListener(OnSoundEffectsChanged);
        }
        public void Show() { ShowSection(Section.Audio); }
        public void Hide() { SetVisible(false); }
        public void FocusBack() { if (IsVisible && backButton != null) backButton.Select(); }
        public void SetVisible(bool visible)
        {
            IsVisible = visible;
            if (visibility == null) return;
            visibility.alpha = visible ? 1 : 0;
            visibility.interactable = visible;
            visibility.blocksRaycasts = visible;
            if (!visible && controlsView != null) controlsView.Hide();
        }
        public void ShowSection(Section section)
        {
            CurrentSection = section;
            SetVisible(true);
            audioContent.SetActive(section == Section.Audio);
            controlsContent.SetActive(section == Section.Controls);
            graphicsContent.SetActive(section == Section.Graphics);
            bool movementChoices = controlsView != null && controlsView.gameObject.activeSelf;
            if (controlsView != null)
            {
                if (section == Section.Controls && movementChoices) controlsView.Show();
                else controlsView.Hide();
            }
            sectionHeading.text = section.ToString().ToUpperInvariant();
            sectionUnderline.sizeDelta = new Vector2(section == Section.Audio ? 176 : 260, 10);
            resetButton.gameObject.SetActive(section != Section.Controls);
            resetLabel.text = section == Section.Audio ? "RESET AUDIO" : "RESET GRAPHICS";
            for (int i = 0; i < tabs.Length; i++) tabs[i].SetSelected(i == (int)section, normalSkin, selectedSkin);
            if (preferences != null) preferences.RefreshView();
            if (controlsPreferences != null) controlsPreferences.RefreshView();
            // Sliders retain left/right for value adjustment. Tabs lead into the active page.
            Selectable first = section == Section.Audio ? musicSlider : section == Section.Graphics ? qualityOptions[0].button :
                movementChoices ? controlsView.choices[0].button : backButton;
            foreach (var tab in tabs)
            {
                var n = tab.button.navigation; n.selectOnRight = first; tab.button.navigation = n;
            }
            var back = backButton.navigation; back.selectOnRight = first; backButton.navigation = back;
            var reset = resetButton.navigation;
            reset.selectOnUp = section == Section.Audio ? soundEffectsSlider : frameRateOptions[0].button;
            resetButton.navigation = reset;
        }
        public void SelectAudio() { ShowSection(Section.Audio); }
        public void RequestControls() { ShowSection(Section.Controls); controlsRequested.Invoke(); }
        public void RequestGraphics() { ShowSection(Section.Graphics); graphicsRequested.Invoke(); }
        public void RequestBack() { backRequested.Invoke(); }
        public void SetControlsInstructions(string text)
        {
            controlsText.text = text;
            controlsText.gameObject.SetActive(true);
            if (controlsView != null) controlsView.gameObject.SetActive(false);
        }
        public void ResetCurrent()
        {
            if (CurrentSection == Section.Audio) ResetAudio();
            else if (preferences != null) preferences.ResetGraphics();
        }
        public void ResetAudio()
        {
            SetValuesWithoutNotify(defaultMusic, defaultSoundEffects);
            musicChanged.Invoke(MusicVolume); soundEffectsChanged.Invoke(SoundEffectsVolume);
        }
        public void SelectLow() { preferences.SetQuality(0); }
        public void SelectMedium() { preferences.SetQuality(1); }
        public void SelectHigh() { preferences.SetQuality(2); }
        public void Select30FPS() { preferences.SetFrameRate(30); }
        public void Select60FPS() { preferences.SetFrameRate(60); }
        public void SetValuesWithoutNotify(float music, float soundEffects)
        {
            musicSlider.SetValueWithoutNotify(Sanitize(music));
            soundEffectsSlider.SetValueWithoutNotify(Sanitize(soundEffects));
            RefreshLabels();
        }
        public void SetGraphicsWithoutNotify(int quality, int fps)
        {
            for (int i = 0; i < qualityOptions.Length; i++) qualityOptions[i].SetSelected(i == quality, normalSkin, selectedSkin);
            for (int i = 0; i < frameRateOptions.Length; i++) frameRateOptions[i].SetSelected((i == 0 ? 30 : 60) == fps, normalSkin, selectedSkin);
        }
        private void OnMusicChanged(float value) { RefreshLabels(); musicChanged.Invoke(Sanitize(value)); }
        private void OnSoundEffectsChanged(float value) { RefreshLabels(); soundEffectsChanged.Invoke(Sanitize(value)); }
        private void RefreshLabels()
        {
            if (musicPercent != null) musicPercent.text = Mathf.RoundToInt(MusicVolume * 100) + "%";
            if (soundEffectsPercent != null) soundEffectsPercent.text = Mathf.RoundToInt(SoundEffectsVolume * 100) + "%";
        }
        private static float Sanitize(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0 : Mathf.Clamp01(value);
    }
}
