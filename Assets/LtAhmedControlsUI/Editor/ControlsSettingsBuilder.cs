using SleepySailor.ColdStateUI;
using SleepySailor.ColdStateUI.EditorTools;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SixPathStudios.ControlsUI.Editor
{
    /// <summary>The Controls page inside the shared settings: how to move, and where the buttons sit.</summary>
    public static class ControlsSettingsBuilder
    {
        const string Root = "Assets/LtAhmedControlsUI", Screen = "26-settings-controls";

        public static ControlsSettingsView BuildContent(Transform parent)
        {
            RectTransform content = ColdPage.Fill(parent, "Movement Choices");
            var view = content.gameObject.AddComponent<ControlsSettingsView>(); // Brings its CanvasGroup.
            view.visibility = content.GetComponent<CanvasGroup>();
            // The layout editor's preview still draws the joystick with these.
            view.emptyIcon = Sprite("radio_empty"); view.checkedIcon = Sprite("radio_checked"); view.unselectedSkin = Sprite("card_default");

            RectTransform rows = ColdPage.Fill(content, "Rows"); view.rows = rows.gameObject;
            var page = ColdPage.Add(Screen, rows, ColdPage.Side.Left, 9, 14);
            view.choices = new[] { Choice(page, "TAP TO MOVE", 0, view.SelectClickToMove), Choice(page, "JOYSTICK", 1, view.SelectJoystick) };
            view.movementHint = ColdPage.Room(page.Text("Drag the joystick to move."), 560);

            ColdPage.NewText(rows, "Button layout", "Button layout", 540, 402, 280, 46, 38, 600, ColdTheme.Text);
            var plate = ColdScreenBuilder.Child(rows, "ADJUST"); ColdTheme.Place(plate, 840, 381, 194, 88);
            var shape = plate.gameObject.AddComponent<ColdShape>(); shape.Set(ColdShape.Kind.Slant, ColdTheme.Slant);
            view.layoutButton = plate.gameObject.AddComponent<Button>(); view.layoutButton.targetGraphic = shape; ColdPage.Dim(view.layoutButton);
            var label = ColdPage.NewText(plate, "Label", "ADJUST", 24, 0, 146, 88, 34, 700, ColdTheme.Text);
            label.fontStyle = TMPro.FontStyles.Italic; label.alignment = TMPro.TextAlignmentOptions.Midline;
            ColdTheme.PaintChoice(shape, label, false);
            UnityEventTools.AddPersistentListener(view.layoutButton.onClick, view.OpenLayout);

            var reset = ColdPage.Add(Screen, content, ColdPage.Side.Left, 15, 16);
            view.resetButton = reset.Button("Reset controls", view.ResetControls);
            return view;
        }

        public static void LinkNavigation(ControlsSettingsView view, Button back, Button audio, Button controls, Button graphics)
        {
            view.backButton = back;
            Button tap = view.choices[0].button, stick = view.choices[1].button, adjust = view.layoutButton, reset = view.resetButton;
            ColdPage.Link(stick, back, adjust, controls, tap); ColdPage.Link(tap, back, adjust, stick);
            ColdPage.Link(adjust, stick, reset, graphics); ColdPage.Link(reset, adjust, back, graphics);
        }

        static ControlsSettingsView.Choice Choice(ColdPage page, string name, int value, UnityAction action)
        {
            var button = page.Button(name, action);
            return new ControlsSettingsView.Choice { value = value, button = button, label = ColdPage.Label(button), plate = ColdPage.Plate(button) };
        }

        static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/" + name + ".png")
            ?? throw new System.InvalidOperationException("Missing controls sprite " + name);
    }
}
