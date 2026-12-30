using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LtAhmed.Missions
{
    // Three finds under three empty places. The game goes on while it is open; it can be shut and opened again and keeps its cards.
    public sealed class IncidentBoard : MonoBehaviour
    {
        public RectTransform[] slots = System.Array.Empty<RectTransform>(), cards = System.Array.Empty<RectTransform>();
        [Tooltip("Card that belongs in each place.")] public int[] answer = { 0, 1, 2 }; public Button close; public TMP_Text hint;
        public bool IsOpen => gameObject.activeSelf;
        public int Tries { get; private set; }
        public bool Right { get; private set; }
        // Card in each place, or -1.
        public readonly int[] placed = { -1, -1, -1 };
        VisionsSite site; Vector3[] home; Vector2[] homeSize; Transform[] homeParent; int dragged = -1; float solvedAt, detections; Vector3 opened; RectTransform area; bool ready;

        sealed class Handle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
        {
            public IncidentBoard board; public int card; bool moved;
            public void OnBeginDrag(PointerEventData e) { moved = true; board.Lift(card); }
            public void OnDrag(PointerEventData e) => board.Move(card, e);
            public void OnEndDrag(PointerEventData e) { board.Drop(card, e); moved = false; }
            public void OnPointerClick(PointerEventData e) { if (!moved && !e.dragging) board.Tap(card); }
        }
        void Prepare()
        {
            if (ready) return; ready = true; Canvas.ForceUpdateCanvases(); area = (RectTransform)transform.GetChild(0); home = cards.Select(c => c.anchoredPosition3D).ToArray(); homeSize = cards.Select(c => c.sizeDelta).ToArray();
            for (int i = 0; i < cards.Length; i++) { var h = cards[i].gameObject.AddComponent<Handle>(); h.board = this; h.card = i; } if (close != null) close.onClick.AddListener(Close);
        }
        public void Open(VisionsSite owner)
        {
            site = owner; if (Right || !owner.BoardReady) return; gameObject.SetActive(true); Prepare(); opened = owner.flow.player.transform.position; detections = owner.lookouts.guards.Sum(g => g.PlayerDetectionCount); dragged = -1; Hint("Drag or tap each one into its place.");
        }
        public void Close() { dragged = -1; gameObject.SetActive(false); }
        void Hint(string text) { if (hint != null) hint.text = text; }
        int SlotOf(int card) => System.Array.IndexOf(placed, card);
        public void Lift(int card) { if (Right) return; dragged = card; int s = SlotOf(card); if (s >= 0) placed[s] = -1; cards[card].SetAsLastSibling(); }
        void Move(int card, PointerEventData e) { if (dragged == card && RectTransformUtility.ScreenPointToWorldPointInRectangle(area, e.position, e.pressEventCamera, out var p)) cards[card].position = p; }
        void Drop(int card, PointerEventData e)
        {
            if (dragged != card) return; dragged = -1; int into = -1; for (int i = 0; i < slots.Length; i++) if (RectTransformUtility.RectangleContainsScreenPoint(slots[i], e.position, e.pressEventCamera)) into = i; if (into >= 0) Place(card, into);
        }
        public void Tap(int card) { if (Right) return; int s = SlotOf(card); if (s >= 0) { placed[s] = -1; return; } int free = System.Array.IndexOf(placed, -1); if (free >= 0) Place(card, free); }
        public void Place(int card, int slot)
        {
            if (Right) return; int s = SlotOf(card); if (s >= 0) placed[s] = -1; placed[slot] = card; if (placed.Contains(-1)) return;
            // All three are down: the right ones stay, the wrong ones slide back.
            if (placed.SequenceEqual(answer)) { Right = true; solvedAt = Time.time; Hint("2 SEPT, 14 SEPT, 15 SEPT: it fits."); return; }
            Tries++; for (int i = 0; i < placed.Length; i++) if (placed[i] != answer[i]) placed[i] = -1; Hint("The dates do not follow each other. Try again."); site.WrongOrder();
        }
        void Update()
        {
            if (site == null) return; if (!site.flow.CanAct) { Close(); return; }
            for (int i = 0; i < cards.Length; i++)
            {
                if (i == dragged) continue; int s = SlotOf(i); var to = s >= 0 ? area.InverseTransformPoint(slots[s].TransformPoint(slots[s].rect.center + Vector2.up * 18)) : Vector3.zero; if (s < 0) { cards[i].anchoredPosition3D = Vector3.Lerp(cards[i].anchoredPosition3D, home[i], 1 - Mathf.Exp(-12 * Time.deltaTime)); continue; }
                cards[i].localPosition = Vector3.Lerp(cards[i].localPosition, to, 1 - Mathf.Exp(-16 * Time.deltaTime));
            }
            if (Right) { if (Time.time - solvedAt > .9f) { Close(); site.Solved(Tries); } return; }
            // Whoever is seen, or walks away, lets go of the board.
            if ((site.flow.player.transform.position - opened).magnitude > 2.6f || site.lookouts.guards.Sum(g => g.PlayerDetectionCount) > detections) Close();
        }
    }
}
