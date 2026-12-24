using System.Linq;
using SixPathStudios.ControlsUI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LtAhmed.Missions
{
    // One contextual action, anchored to the player's existing customizable zoom control.
    public sealed class MissionInteractionPrompt : MonoBehaviour
    {
        public MissionFlowController flow;
        [Tooltip("Optional. Lends the same button to a person being led when no objective needs it.")]
        public MissionEscort escort;
        bool escorting;
        public Button PromptButton { get; private set; }
        MissionStage candidate;
        RectTransform zoom, rect;
        TMP_Text label;
        float nextCheck;
        void Start()
        {
            var roots = gameObject.scene.GetRootGameObjects();
            var source = roots.SelectMany(r => r.GetComponentsInChildren<Button>(true)).FirstOrDefault(b =>
                Enumerable.Range(0, b.onClick.GetPersistentEventCount()).Any(i => b.onClick.GetPersistentTarget(i) is CameraZoom && b.onClick.GetPersistentMethodName(i) == "ExecuteZoom"));
            if (source == null) { Debug.LogError("Mission interaction requires the existing zoom HUD style.", this); enabled = false; return; }
            zoom = (RectTransform)source.transform;
            var go = new GameObject("Mission action", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.SetActive(false); rect = (RectTransform)go.transform; rect.SetParent(zoom.parent, false);
            rect.sizeDelta = new Vector2(110, 80); rect.anchorMin = rect.anchorMax = zoom.anchorMin; rect.pivot = new Vector2(.5f,.5f);
            var image = go.GetComponent<Image>(); var original = source.GetComponent<Image>();
            if (original != null) { image.sprite = original.sprite; image.type = original.type; }
            image.color = new Color(.12f,.15f,.16f,.96f);
            PromptButton = go.GetComponent<Button>(); PromptButton.targetGraphic = image;
            PromptButton.navigation = new Navigation { mode = Navigation.Mode.None }; PromptButton.onClick.AddListener(Interact);
            var text = new GameObject("Action", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)); text.transform.SetParent(rect, false);
            label = text.GetComponent<TMP_Text>(); var style = source.GetComponentInChildren<TMP_Text>(true); if (style != null) label.font = style.font;
            label.fontSize = 20; label.fontSizeMin = 12; label.fontSizeMax = 20; label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Center; label.color = new Color(.95f,.8f,.4f); label.raycastTarget = false;
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.one*5; label.rectTransform.offsetMax = Vector2.one*-5;
        }
        void LateUpdate()
        {
            if (PromptButton == null || flow == null) return;
            if (!flow.CanAct) { candidate = null; escorting = false; PromptButton.gameObject.SetActive(false); return; }
            if (Time.unscaledTime >= nextCheck) {
                nextCheck = Time.unscaledTime + .15f;
                candidate = flow.stages.Where(flow.CanInteract).OrderBy(s => Vector3.SqrMagnitude(flow.player.transform.position-s.destination.position)).FirstOrDefault();
                string order = null; escorting = candidate == null && escort != null && escort.Offer(out order);
                PromptButton.gameObject.SetActive(candidate != null || escorting);
                if (candidate != null) label.text = candidate.actionLabel; else if (escorting) label.text = order;
            }
            if (PromptButton.gameObject.activeSelf) {
                rect.localScale = zoom.localScale;
                var sourceBounds = HudControlLayout.ScreenBounds(zoom);
                HudControlLayout.MoveCenter(rect, sourceBounds.center + Vector2.up * (sourceBounds.height + 24));
                HudControlLayout.ClampToSafeArea(rect);
            }
        }
        void Interact() { if (candidate != null) flow.TryInteract(candidate.objectiveId, flow.player); else if (escorting) escort.Press(); nextCheck = 0; }
        void OnDisable() { candidate = null; if (PromptButton != null) PromptButton.gameObject.SetActive(false); }
        void OnDestroy() { if (PromptButton != null) Destroy(PromptButton.gameObject); }
    }
}
