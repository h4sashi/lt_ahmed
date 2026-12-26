using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SleepySailor.Economy
{
    /// <summary>Touch or mouse rotation belongs only to the model preview, never the equipment list.</summary>
    public sealed class DeploymentPreviewGesture : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        Action<float> rotate;
        RectTransform region;
        int? pointer;
        Vector2 previous;

        /// <summary>The region is where a drag may start. Leave it empty to use the whole picture.</summary>
        public void Initialize(Action<float> turn, RectTransform inputRegion = null) { rotate = turn; region = inputRegion; }

        public void OnBeginDrag(PointerEventData data)
        {
            if (pointer.HasValue || data.button != PointerEventData.InputButton.Left) return;
            var rect = region != null ? region : (RectTransform)transform;
            if (!RectTransformUtility.RectangleContainsScreenPoint(rect, data.pressPosition, data.pressEventCamera)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out previous)) return;
            pointer = data.pointerId;
        }

        public void OnDrag(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            var rect = region != null ? region : (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out var position)) return;
            if (rect.rect.width > 0) rotate?.Invoke(-(position.x - previous.x) / rect.rect.width * 180);
            previous = position;
        }

        public void OnEndDrag(PointerEventData data) { if (pointer == data.pointerId) pointer = null; }
        void OnDisable() => pointer = null;
        void OnApplicationFocus(bool focused) { if (!focused) pointer = null; }
        void OnApplicationPause(bool paused) { if (paused) pointer = null; }
    }
}
