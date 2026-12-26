using System.Linq;
using SixPathStudios.ControlsUI;
using SleepySailor.ColdStateUI;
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
            ColdHud.For(gameObject.scene);
            var roots = gameObject.scene.GetRootGameObjects();
            var source = roots.SelectMany(r => r.GetComponentsInChildren<Button>(true)).FirstOrDefault(b =>
                Enumerable.Range(0, b.onClick.GetPersistentEventCount()).Any(i => b.onClick.GetPersistentTarget(i) is CameraZoom && b.onClick.GetPersistentMethodName(i) == "ExecuteZoom"));
            if (source == null) { Debug.LogError("Mission interaction requires the existing zoom HUD style.", this); enabled = false; return; }
            zoom = (RectTransform)source.transform;
            var go = new GameObject("Mission action", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.SetActive(false); rect = (RectTransform)go.transform; rect.SetParent(zoom.parent, false);
            rect.sizeDelta = new Vector2(270, 88); rect.anchorMin = rect.anchorMax = zoom.anchorMin; rect.pivot = new Vector2(.5f,.5f);
            PromptButton = go.GetComponent<Button>(); ColdHud.Plate(rect, ColdShape.Kind.Slant, 24, ColdTheme.Quiet);
            PromptButton.navigation = new Navigation { mode = Navigation.Mode.None }; PromptButton.onClick.AddListener(Interact);
            label = ColdUI.Text(rect, "Action", "", 32, 8, 206, 72, 34, 700, ColdTheme.Text, false, TextAlignmentOptions.Midline, true);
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
                if (candidate != null) label.text = ColdUI.Sentence(candidate.actionLabel); else if (escorting) label.text = ColdUI.Sentence(order);
            }
            if (PromptButton.gameObject.activeSelf) {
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
