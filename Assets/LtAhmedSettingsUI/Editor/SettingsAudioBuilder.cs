using SixPathStudios.ControlsUI.Editor;
using SleepySailor.ColdStateUI.EditorTools;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SixPathStudios.SettingsUI.Editor
{
    /// <summary>One settings page, built from the measured layout and shared by the pause menu and the main menu.</summary>
    public static class SettingsAudioBuilder
    {
        const string Audio = "25-settings-audio", Graphics = "27-settings-graphics";

        public static SettingsAudioView BuildPanel(Transform parent, SettingsPreferences preferences, bool screenSafeArea)
        {
            RectTransform panel = ColdPage.Fill(parent, "Settings Panels");
            var view = panel.gameObject.AddComponent<SettingsAudioView>();
            view.visibility = panel.gameObject.AddComponent<CanvasGroup>();
            view.preferences = preferences; preferences.view = view;
            // The rows reach x = 1470, so a 16:9 phone shrinks the page a little instead of cutting them off.
            RectTransform frame = ColdPage.Frame(panel, 1500, screenSafeArea);

            var shell = ColdPage.Add(Audio, frame, ColdPage.Side.Left, 0, 8);
            view.backButton = shell.Button("Back", view.RequestBack);
            view.tabs = new[] { Tab(shell, "AUDIO", view.SelectAudio), Tab(shell, "CONTROLS", view.RequestControls), Tab(shell, "GRAPHICS", view.RequestGraphics) };

            RectTransform audio = ColdPage.Fill(frame, "Audio Content"); view.audioContent = audio.gameObject;
            var sound = ColdPage.Add(Audio, audio, ColdPage.Side.Left, 9, 14);
            view.musicSlider = sound.Slider("Music"); view.soundEffectsSlider = sound.Slider("Sound effects");
            view.musicPercent = ColdPage.Room(sound.Text("50"), 80); view.soundEffectsPercent = ColdPage.Room(sound.Text("100"), 80);

            RectTransform graphics = ColdPage.Fill(frame, "Graphics Content"); view.graphicsContent = graphics.gameObject;
            var picture = ColdPage.Add(Graphics, graphics, ColdPage.Side.Left, 9, 20);
            view.qualityOptions = new[] { Option(picture, "LOW", view.SelectLow), Option(picture, "MEDIUM", view.SelectMedium), Option(picture, "HIGH", view.SelectHigh) };
            view.frameRateOptions = new[] { Option(picture, "30 FPS", view.Select30FPS), Option(picture, "60 FPS", view.Select60FPS) };

            RectTransform controls = ColdPage.Fill(frame, "Controls Content"); view.controlsContent = controls.gameObject;
            view.controlsText = ColdPage.NewText(controls, "Control Layout", "", 540, 206, 900, 390, 32, 500, SleepySailor.ColdStateUI.ColdTheme.Text);
            view.controlsText.textWrappingMode = TMPro.TextWrappingModes.Normal;
            view.controlsText.gameObject.SetActive(false); // Fixed-control modes can opt into this instead.
            view.controlsView = ControlsSettingsBuilder.BuildContent(controls);
            ControlsSettingsBuilder.LinkNavigation(view.controlsView, view.backButton, view.tabs[0].button, view.tabs[1].button, view.tabs[2].button);

            // Wide enough for "Reset graphics", the longer of its two labels.
            var reset = ColdPage.Add(Graphics, frame, ColdPage.Side.Left, 21, 22);
            view.resetButton = reset.Button("Reset graphics", view.ResetCurrent); view.resetLabel = ColdPage.Label(view.resetButton);
            view.resetLabel.alignment = TMPro.TextAlignmentOptions.MidlineLeft;

            Button back = view.backButton, one = view.tabs[0].button, two = view.tabs[1].button, three = view.tabs[2].button;
            ColdPage.Link(back, null, one, null, view.musicSlider); ColdPage.Link(one, back, two, null, view.musicSlider);
            ColdPage.Link(two, one, three, null, view.musicSlider); ColdPage.Link(three, two, back, null, view.musicSlider);
            ColdPage.Link(view.musicSlider, back, view.soundEffectsSlider); ColdPage.Link(view.soundEffectsSlider, view.musicSlider, view.resetButton);
            ColdPage.Link(view.resetButton, view.soundEffectsSlider, back, three);
            var quality = view.qualityOptions; var rate = view.frameRateOptions;
            for (int i = 0; i < 3; i++)
                ColdPage.Link(quality[i].button, back, rate[i == 0 ? 0 : 1].button, i == 0 ? three : quality[i - 1].button, i == 2 ? null : quality[i + 1].button);
            for (int i = 0; i < 2; i++)
                ColdPage.Link(rate[i].button, quality[i].button, view.resetButton, i == 0 ? three : rate[0].button, i == 1 ? null : rate[1].button);

            view.SetValuesWithoutNotify(.5f, 1); view.SetGraphicsWithoutNotify(1, 60);
            for (int i = 0; i < view.tabs.Length; i++) view.tabs[i].SetSelected(i == 0, null, null);
            graphics.gameObject.SetActive(false); controls.gameObject.SetActive(false); panel.gameObject.SetActive(false);
            return view;
        }

        static SettingsAudioView.Choice Tab(ColdPage page, string name, UnityAction action) { var made = Option(page, name, action); made.tab = true; return made; }
        static SettingsAudioView.Choice Option(ColdPage page, string name, UnityAction action)
        {
            var button = page.Button(name, action);
            return new SettingsAudioView.Choice { button = button, label = ColdPage.Label(button), plate = ColdPage.Plate(button), icons = new Image[0] };
        }
    }
}
