using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SixPathStudios.ControlsUI
{
    // Uses the existing settings shell and fonts; both menu entry points share this editor.
    public sealed class ControlLayoutPanel : MonoBehaviour
    {
        static readonly Color Paper = new Color32(244, 242, 235, 255);
        static readonly Color Gold = new Color32(255, 211, 0, 255);
        readonly string[] titles = { "JOYSTICK", "CAMERA ZOOM", "STONE THROW" };
        readonly Button[] selectors = new Button[3];
        readonly RectTransform[] handles = new RectTransform[3];
        readonly Image[] plates = new Image[3];
        ControlsSettingsView view;
        TMP_FontAsset font;
        RectTransform preview;
        GameObject editor;
        public bool IsOpen => editor != null && editor.activeSelf;
        Slider size, horizontal, vertical;
        TMP_Text sizeLabel, horizontalLabel, verticalLabel;
        HudControl selected;
        public Selectable FirstSelectable => selectors[0];
        public RectTransform Preview => preview;
        public Slider SizeSlider => size;
        public Slider HorizontalSlider => horizontal;
        public Slider VerticalSlider => vertical;
        public HudControl Selected => selected;

        public void Build(ControlsSettingsView owner)
        {
            view = owner;
            font = owner.choices[0].label.font;
            // Opened from the "Button layout" row. Its own measurements are 941 tall; the settings page is 780.
            var root = Rect("HUD Layout Editor", transform, 60, -60, 1672, 941);
            root.localScale = new Vector3(780f / 941f, 780f / 941f, 1);
            editor = root.gameObject;
            Text(root, "Layout Hint", "DRAG TO POSITION  /  ADJUST SIZE", 557, 308, 1020, 35, 27, Paper);
            for (int i = 0; i < selectors.Length; i++)
            {
                int index = i;
                selectors[i] = Button(root, titles[i], 548 + i * 353, 355, 335, 58, () => Select((HudControl)index));
            }
            preview = Rect("HUD Preview", root, 550, 433, 620, 300);
            var background = preview.gameObject.AddComponent<Image>();
            background.color = new Color(.12f, .17f, .18f, 1);
            // A quiet stage silhouette makes the controls legible without looking like a second menu.
            var skyline = Rect("Horizon", preview, 0, 0, 620, 125).gameObject.AddComponent<Image>();
            skyline.color = new Color(.18f, .24f, .25f, 1); skyline.raycastTarget = false;
            Text(preview, "Preview Caption", "GAMEPLAY PREVIEW", 20, 18, 400, 30, 23, new Color(.7f,.76f,.75f));
            for (int i = 0; i < handles.Length; i++)
            {
                var handle = Rect(titles[i] + " Preview", preview, 0, 0, 1, 1);
                handle.anchorMin = handle.anchorMax = Vector2.zero; handle.pivot = Vector2.one * .5f;
                var plate = handle.gameObject.AddComponent<Image>();
                plate.sprite = i == 0 ? view.emptyIcon : view.unselectedSkin;
                plate.type = i == 0 ? Image.Type.Simple : Image.Type.Sliced;
                handles[i] = handle; plates[i] = plate;
                if (i == 0)
                {
                    var knob = Rect("Knob", handle, 0, 0, 25, 25).gameObject.AddComponent<Image>();
                    knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = Vector2.one * .5f;
                    knob.rectTransform.anchoredPosition = Vector2.zero;
                    knob.sprite = view.checkedIcon; knob.color = Gold; knob.raycastTarget = false;
                }
                else
                {
                    var label = Text(handle, "Glyph", i == 1 ? "1x / 2x" : "STONE", 0, 0, 1, 1, i == 1 ? 20 : 17, Paper);
                    label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                    label.alignment = TextAlignmentOptions.Center;
                    label.enableAutoSizing = true; label.fontSizeMin = 10; label.fontSizeMax = 24;
                }
                var drag = handle.gameObject.AddComponent<HudControlDragHandle>();
                drag.panel = this; drag.control = (HudControl)i;
            }
            sizeLabel = Text(root, "Size Label", "SIZE", 1210, 429, 380, 38, 30, Paper);
            size = Slider(root, "Control Size", 1210, 476, 385, HudControlSettings.MinScale, HudControlSettings.MaxScale);
            horizontalLabel = Text(root, "Horizontal Label", "HORIZONTAL", 1210, 538, 380, 38, 30, Paper);
            horizontal = Slider(root, "Horizontal Position", 1210, 585, 385, 0, 1);
            verticalLabel = Text(root, "Vertical Label", "VERTICAL", 1210, 647, 380, 38, 30, Paper);
            vertical = Slider(root, "Vertical Position", 1210, 694, 385, 0, 1);
            Text(root, "Auto Apply Hint", "Changes save automatically", 554, 777, 630, 36, 25, Paper);
            Text(root, "Drag Hint", "Drag controls to move them. Layout applies to every mission.",
                554, 743, 630, 32, 20, Paper);
            Button(root, "DONE", 1210, 762, 385, 107, view.CloseLayout);
            size.onValueChanged.AddListener(value => ChangeScale(value));
            horizontal.onValueChanged.AddListener(value => ChangePosition(new Vector2(value, Position(selected).y)));
            vertical.onValueChanged.AddListener(value => ChangePosition(new Vector2(Position(selected).x, value)));
            var resetNavigation = view.resetButton.navigation;
            resetNavigation.mode = Navigation.Mode.Explicit; resetNavigation.selectOnUp = size;
            resetNavigation.selectOnRight = size; view.resetButton.navigation = resetNavigation;
            Select(HudControl.Joystick);
            editor.SetActive(false);
        }
        public void SetOpen(bool open) { if (editor != null) editor.SetActive(open); if (open) Refresh(); }
        void OnEnable() { HudControlSettings.Changed += Refresh; }
        void OnDisable() { HudControlSettings.Changed -= Refresh; HudControlSettings.Flush(true); }
        void OnApplicationPause(bool paused) { if (paused) HudControlSettings.Flush(true); }
        void Update() => HudControlSettings.Flush();
        public void Select(HudControl control) { selected = control; Refresh(); }
        Vector2 Position(HudControl control) => HudControlLayout.PreviewPosition(control);
        public void ChangeScale(float value)
        {
            var placement = HudControlSettings.Get(selected);
            placement.scale = value; HudControlSettings.Set(selected, placement);
        }
        public void ChangePosition(Vector2 value)
        {
            var placement = HudControlSettings.Get(selected);
            placement.positioned = true; placement.position = value; HudControlSettings.Set(selected, placement);
        }
        public void Drag(HudControl control, PointerEventData data)
        {
            Select(control);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(preview, data.position,
                    data.pressEventCamera, out Vector2 local)) return;
            Vector2 half = handles[(int)control].sizeDelta * .5f;
            Vector2 point = local - preview.rect.min;
            point.x = Mathf.Clamp(point.x, half.x, preview.rect.width - half.x);
            point.y = Mathf.Clamp(point.y, half.y, preview.rect.height - half.y);
            ChangePosition(point / preview.rect.size);
        }
        public void Refresh()
        {
            if (size == null) return;
            var value = HudControlSettings.Get(selected);
            Vector2 position = Position(selected);
            size.SetValueWithoutNotify(value.scale);
            horizontal.SetValueWithoutNotify(position.x); vertical.SetValueWithoutNotify(position.y);
            sizeLabel.text = "SIZE  " + Mathf.RoundToInt(value.scale * 100) + "%";
            horizontalLabel.text = "HORIZONTAL  " + Mathf.RoundToInt(position.x * 100) + "%";
            verticalLabel.text = "VERTICAL  " + Mathf.RoundToInt(position.y * 100) + "%";
            for (int i = 0; i < handles.Length; i++)
            {
                selectors[i].GetComponent<Image>().color = i == (int)selected ? Gold : new Color(.23f,.25f,.25f);
                selectors[i].GetComponentInChildren<TMP_Text>().color = i == (int)selected ? Color.black : Paper;
                float baseSize = i == 0 ? 76f : 64f;
                Vector2 extent = Vector2.one * baseSize * HudControlSettings.Get((HudControl)i).scale;
                handles[i].sizeDelta = extent;
                Vector2 point = Vector2.Scale(Position((HudControl)i), preview.rect.size);
                point.x = Mathf.Clamp(point.x, extent.x * .5f, preview.rect.width - extent.x * .5f);
                point.y = Mathf.Clamp(point.y, extent.y * .5f, preview.rect.height - extent.y * .5f);
                handles[i].anchoredPosition = point;
                plates[i].color = i == (int)selected ? Gold : new Color(.85f,.85f,.8f);
            }
        }
        RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
        TMP_Text Text(Transform parent, string name, string value, float x, float y, float width, float height, float size, Color color)
        {
            var label = Rect(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.fontSize = size; label.color = color; label.text = value;
            label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }
        Button Button(Transform parent, string name, float x, float y, float width, float height, UnityEngine.Events.UnityAction click)
        {
            var rect = Rect(name, parent, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            button.onClick.AddListener(click);
            image.color = new Color(.23f, .25f, .25f);
            var label = Text(rect, "Label", name, 10, 8, width - 20, height - 16, 29, Paper);
            label.alignment = TextAlignmentOptions.Center;
            return button;
        }
        Slider Slider(Transform parent, string name, float x, float y, float width, float min, float max)
        {
            var rect = Rect(name, parent, x, y, width, 48);
            var hit = rect.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            var track = Rect("Track", rect, 0, 17, width, 14).gameObject.AddComponent<Image>();
            track.color = new Color(.32f,.34f,.33f); track.raycastTarget = false;
            var area = Rect("Handle Area", rect, 16, 6, width - 32, 36);
            var handle = Rect("Handle", area, 0, 0, 26, 0).gameObject.AddComponent<Image>();
            handle.color = Gold; handle.rectTransform.pivot = Vector2.one * .5f;
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.minValue = min; slider.maxValue = max; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            return slider;
        }
    }
}
