using UnityEngine;
using UnityEngine.EventSystems;

namespace SixPathStudios.ControlsUI
{
    public sealed class HudControlDragHandle : MonoBehaviour, IPointerDownHandler, IBeginDragHandler,
        IDragHandler, IPointerUpHandler, IEndDragHandler, IInitializePotentialDragHandler
    {
        public ControlLayoutPanel panel;
        public HudControl control;
        int? pointer;
        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue || data.button != PointerEventData.InputButton.Left) return;
            pointer = data.pointerId; panel.Select(control);
        }
        public void OnBeginDrag(PointerEventData data) { }
        public void OnDrag(PointerEventData data) { if (pointer == data.pointerId) panel.Drag(control, data); }
        public void OnPointerUp(PointerEventData data) { if (pointer == data.pointerId) { pointer = null; HudControlSettings.Flush(true); } }
        public void OnEndDrag(PointerEventData data) => OnPointerUp(data);
        void OnDisable() { pointer = null; }
    }
}
