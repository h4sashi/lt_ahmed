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
        // Lends the button to something that is no objective and can be used again and again. Null or empty: nothing to offer.
        public System.Func<string> extraOffer; public System.Action extraPress; bool extra;
        [Tooltip("Seconds the lent button must be held. Zero: one press.")] public float extraHold;
        // A held action: how far it has got, 0 to 1.
        public float Held { get; private set; }
        string heldId; bool down; RectTransform fill;
        sealed class HoldButton : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler, UnityEngine.EventSystems.IPointerExitHandler
        {
            public System.Action<bool> changed;
            public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => changed(true);
            public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => changed(false);
            public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => changed(false);
            void OnDisable() => changed?.Invoke(false);
        }
        public void Hold(bool pressed) { down = pressed; if (!pressed) { Held = 0; heldId = null; } }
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
            go.AddComponent<HoldButton>().changed = Hold;
            var bar = new GameObject("Held", typeof(RectTransform), typeof(Image)); fill = (RectTransform)bar.transform; fill.SetParent(rect, false); fill.anchorMin = new Vector2(.1f, .05f); fill.anchorMax = new Vector2(.1f, .13f); fill.offsetMin = fill.offsetMax = Vector2.zero;
            bar.GetComponent<Image>().color = ColdTheme.Yellow; bar.GetComponent<Image>().raycastTarget = false;
        }
        void Hold(float seconds)
        {
            string id = candidate.objectiveId; if (heldId != id) { heldId = id; Held = 0; }
            Held = down && flow.CanInteract(candidate) ? Mathf.Min(1, Held + Time.deltaTime / seconds) : 0;
            if (Held >= 1) { down = false; Held = 0; flow.TryInteract(id, flow.player); nextCheck = 0; }
        }
        void HoldExtra()
        {
            if (heldId != "extra") { heldId = "extra"; Held = 0; }
            Held = down ? Mathf.Min(1, Held + Time.deltaTime / extraHold) : 0;
            if (Held >= 1) { down = false; Held = 0; extraPress?.Invoke(); nextCheck = 0; }
        }
        void LateUpdate()
        {
            if (PromptButton == null || flow == null) return;
            if (!flow.CanAct) { candidate = null; escorting = extra = false; Hold(false); PromptButton.gameObject.SetActive(false); return; }
            if (Time.unscaledTime >= nextCheck) {
                nextCheck = Time.unscaledTime + .15f;
                candidate = flow.stages.Where(flow.CanInteract).OrderBy(s => Vector3.SqrMagnitude(flow.player.transform.position-s.destination.position)).FirstOrDefault();
                string order = null; escorting = candidate == null && escort != null && escort.Offer(out order);
                string other = candidate == null && !escorting && extraOffer != null ? extraOffer() : null; extra = !string.IsNullOrEmpty(other);
                PromptButton.gameObject.SetActive(candidate != null || escorting || extra);
                if (candidate != null) label.text = (candidate.holdSeconds > 0 ? "Hold: " : "") + ColdUI.Sentence(candidate.actionLabel); else if (extra) label.text = (extraHold > 0 ? "Hold: " : "") + ColdUI.Sentence(other); else if (escorting) label.text = ColdUI.Sentence(order);
            }
            if (candidate != null && candidate.holdSeconds > 0) Hold(candidate.holdSeconds); else if (extra && extraHold > 0) HoldExtra(); else Held = 0;
            fill.anchorMax = new Vector2(.1f + .8f * Held, .13f);
            if (PromptButton.gameObject.activeSelf) {
                var sourceBounds = HudControlLayout.ScreenBounds(zoom);
                HudControlLayout.MoveCenter(rect, sourceBounds.center + Vector2.up * (sourceBounds.height + 24));
                HudControlLayout.ClampToSafeArea(rect);
            }
        }
        void Interact() { if (candidate != null && candidate.holdSeconds > 0) return; if (extra && candidate == null) { if (extraHold > 0) return; extraPress?.Invoke(); } else if (candidate != null) flow.TryInteract(candidate.objectiveId, flow.player); else if (escorting) escort.Press(); nextCheck = 0; }
        void OnDisable() { candidate = null; if (PromptButton != null) PromptButton.gameObject.SetActive(false); }
        void OnDestroy() { if (PromptButton != null) Destroy(PromptButton.gameObject); }
    }
}
