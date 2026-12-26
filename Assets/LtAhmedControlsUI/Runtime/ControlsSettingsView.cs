using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SleepySailor.ColdStateUI;

namespace SixPathStudios.ControlsUI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ControlsSettingsView : MonoBehaviour
    {
        public enum MovementType { ClickToMove = 0, Joystick = 1 }
        [Serializable] public sealed class IntEvent : UnityEvent<int> { }
        [Serializable] public sealed class Choice
        {
            public int value;
            public Button button;
            public Image skin, header, indicator;
            public TMP_Text label;
            public ColdShape plate;
        }
        public CanvasGroup visibility;
        public Button backButton, resetButton;
        public Sprite selectedSkin, unselectedSkin, checkedIcon, emptyIcon;
        public Choice[] choices;
        [Tooltip("The movement and button layout rows, hidden while the layout editor is open.")]
        public GameObject rows;
        public Button layoutButton;
        public TMP_Text movementHint;
        public bool startVisible;
        [Tooltip("Initial preview only. Initialize from your save/settings service before Show.")]
        [SerializeField] private MovementType movement = MovementType.Joystick;
        [Tooltip("Set your game's intended reset default.")]
        public MovementType defaultMovement = MovementType.Joystick;
        [Header("0 = Click to Move; 1 = Joystick")]
        public IntEvent movementChanged = new IntEvent();
        public UnityEvent backRequested = new UnityEvent();
        public UnityEvent audioRequested = new UnityEvent();
        public UnityEvent graphicsRequested = new UnityEvent();
        public MovementType CurrentMovement => movement;
        public bool IsVisible { get; private set; }
        private bool initialized;
        public ControlLayoutPanel LayoutPanel { get; private set; }
        public Selectable FirstControl => LayoutPanel != null && LayoutPanel.IsOpen ? LayoutPanel.FirstSelectable : choices[0].button;

        private void Awake() { EnsureInitialized(); }
        private void EnsureInitialized()
        {
            if(initialized)return;
            initialized=true;
            if(visibility==null)visibility=GetComponent<CanvasGroup>();
            if (Application.isPlaying)
            {
                LayoutPanel = gameObject.AddComponent<ControlLayoutPanel>();
                LayoutPanel.Build(this);
            }
            SetVisible(startVisible);RefreshVisuals();
        }
        public void Show() { EnsureInitialized();SetVisible(true);RefreshVisuals(); if (LayoutPanel != null) LayoutPanel.Refresh(); }
        public void Hide() { EnsureInitialized();CloseLayout();SetVisible(false); }
        public void OpenLayout() { SetLayoutOpen(true); }
        public void CloseLayout() { SetLayoutOpen(false); }
        private void SetLayoutOpen(bool open)
        {
            EnsureInitialized();
            if(LayoutPanel==null || LayoutPanel.IsOpen==open)return;
            LayoutPanel.SetOpen(open);if(rows!=null)rows.SetActive(!open);
            if(IsVisible)(open?FirstControl:layoutButton!=null?layoutButton:FirstControl).Select();
        }
        public void FocusBack() { if(IsVisible && backButton!=null)backButton.Select(); }
        private void SetVisible(bool visible)
        {
            IsVisible=visible;
            if(!visible && EventSystem.current!=null)
            {
                GameObject selected=EventSystem.current.currentSelectedGameObject;
                if(selected!=null && selected.transform.IsChildOf(transform))EventSystem.current.SetSelectedGameObject(null);
            }
            if(visibility==null)return;
            visibility.alpha=visible?1:0;visibility.interactable=visible;visibility.blocksRaycasts=visible;
        }
        public bool SetValueWithoutNotify(int value)
        {
            if(value<0 || value>1)return false;
            movement=(MovementType)value;RefreshVisuals();return true;
        }
        public void SelectClickToMove() { SelectMovement(0); }
        public void SelectJoystick() { SelectMovement(1); }
        public void SelectMovement(int value)
        {
            if(value<0 || value>1 || (int)movement==value)return;
            movement=(MovementType)value;RefreshVisuals();movementChanged.Invoke(value);
        }
        public void ResetControls()
        {
            HudControlSettings.Reset();
            int value=defaultMovement==MovementType.ClickToMove?0:1;
            SetValueWithoutNotify(value);movementChanged.Invoke(value);
        }
        public void RequestBack() { backRequested.Invoke(); }
        public void RequestAudio() { audioRequested.Invoke(); }
        public void RequestGraphics() { graphicsRequested.Invoke(); }
        private void RefreshVisuals()
        {
            if(movementHint!=null)movementHint.text=movement==MovementType.Joystick?"Drag the joystick to move.":"Tap a place to walk there.";
            if(choices==null)return;
            foreach(Choice choice in choices)
            {
                if(choice==null)continue;
                bool active=choice.value==(int)movement;
                if(choice.plate!=null){ColdTheme.PaintChoice(choice.plate,choice.label,active);continue;}
                Color tint=active?new Color32(17,17,15,255):new Color32(244,242,235,255);
                if(choice.skin!=null)choice.skin.sprite=active?selectedSkin:unselectedSkin;
                if(choice.header!=null)choice.header.enabled=active;
                if(choice.label!=null)choice.label.color=tint;
                if(choice.indicator!=null){choice.indicator.sprite=active?checkedIcon:emptyIcon;choice.indicator.color=tint;}
            }
        }
    }
}
