using UnityEngine;

namespace SixPathStudios.ControlsUI
{
    /// <summary>Persists movement selection and applies it to campaign players.</summary>
    public sealed class ControlsPreferences : MonoBehaviour
    {
        public const string MovementKey = "PauseMovementType";
        public ControlsSettingsView view;
        public ControlsSettingsView.MovementType Movement { get; private set; }

        public static ControlsSettingsView.MovementType LoadMovement()
        {
            return PlayerPrefs.GetInt(MovementKey, 1) == 0
                ? ControlsSettingsView.MovementType.ClickToMove : ControlsSettingsView.MovementType.Joystick;
        }

        private void Awake()
        {
            Movement = LoadMovement();
            view.movementChanged.AddListener(SetMovement);
            // The layout editor now configures joystick controls rather than offering tap-to-move.
            if (Movement == ControlsSettingsView.MovementType.ClickToMove) SetMovement(1);
            else RefreshView();
        }

        public void SetMovement(int value)
        {
            if (value < 0 || value > 1) return;
            Movement = (ControlsSettingsView.MovementType)value;
            PlayerPrefs.SetInt(MovementKey, value);
            PlayerPrefs.Save();
            foreach (var player in FindObjectsByType<PlayerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (player.gameObject.scene == gameObject.scene)
                    player.SetClickToMove(Movement == ControlsSettingsView.MovementType.ClickToMove);
            RefreshView();
        }

        public void RefreshView() { view.SetValueWithoutNotify((int)Movement); }

        private void OnDestroy()
        {
            if (view != null) view.movementChanged.RemoveListener(SetMovement);
        }
    }
}
