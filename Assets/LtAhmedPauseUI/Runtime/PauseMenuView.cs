using TMPro;
using SixPathStudios.SettingsUI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SixPathStudios.PauseUI
{
    /// <summary>Presentation only. Connect requests to your existing game/pause manager.</summary>
    public sealed class PauseMenuView : MonoBehaviour
    {
        [Header("Presentation")]
        public CanvasGroup visibility;
        public Button resumeButton;
        public TMP_Text missionTitle;
        public TMP_Text objective;
        public Image missionThumbnail;
        public PauseBackgroundBlur backgroundBlur;
        public bool startVisible = false;

        [Header("Pause submenus")]
        public GameObject mainContent;
        public GameObject submenu;
        public SettingsAudioView settingsView;
        public TMP_Text controlsText;

        [Header("Connect to the game's existing systems")]
        public UnityEvent resumeRequested = new UnityEvent();
        public UnityEvent restartMissionRequested = new UnityEvent();
        public UnityEvent settingsRequested = new UnityEvent();
        public UnityEvent controlsRequested = new UnityEvent();
        public UnityEvent mainMenuRequested = new UnityEvent();

        public bool IsVisible { get; private set; }
        public bool IsSubmenuOpen => submenu != null && submenu.activeSelf;

        private void Awake() { SetVisible(startVisible); }

        public void Show() { SetVisible(true); }
        public void Hide() { SetVisible(false); }

        public void SetVisible(bool visible)
        {
            if (IsSubmenuOpen) CloseSubmenu();
            if (submenu != null) submenu.SetActive(false);
            if (!visible && backgroundBlur != null) backgroundBlur.Clear();
            IsVisible = visible;
            if (visibility == null) return;
            visibility.alpha = visible ? 1f : 0f;
            visibility.interactable = visible;
            visibility.blocksRaycasts = visible;
        }

        /// <summary>Call for keyboard/controller navigation; touch does not require selection.</summary>
        public void FocusResume() { if (IsVisible && resumeButton != null) resumeButton.Select(); }

        public void SetMission(string title, string objectiveText, Sprite thumbnail)
        {
            if (missionTitle != null) missionTitle.text = title;
            if (objective != null) objective.text = objectiveText;
            if (missionThumbnail != null && thumbnail != null) missionThumbnail.sprite = thumbnail;
        }

        // Gameplay actions are owned by PauseScript; this view owns its submenus.
        public void RequestResume() { resumeRequested.Invoke(); }
        public void RequestRestartMission() { restartMissionRequested.Invoke(); }
        public void RequestSettings() { OpenSubmenu(true); settingsRequested.Invoke(); }
        public void RequestControls() { OpenSubmenu(false); controlsRequested.Invoke(); }
        public void RequestMainMenu() { mainMenuRequested.Invoke(); }

        private void OpenSubmenu(bool settings)
        {
            if (!IsVisible || submenu == null || settingsView == null) return;
            if (mainContent != null) mainContent.SetActive(false);
            submenu.SetActive(true);
            settingsView.ShowSection(settings ? SettingsAudioView.Section.Audio : SettingsAudioView.Section.Controls);
            settingsView.FocusBack();
        }

        public void CloseSubmenu()
        {
            if (settingsView != null) settingsView.Hide();
            if (submenu != null) submenu.SetActive(false);
            if (mainContent != null) mainContent.SetActive(true);
            FocusResume();
        }
    }
}
