using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace LtAhmed.MissionSelectUI {
 public sealed class MissionSwipeScroll : ScrollRect {
  public event Action DragStarted, DragFinished, WheelMoved;
  public override void OnBeginDrag(PointerEventData e) { if(e.button!=PointerEventData.InputButton.Left)return; base.OnBeginDrag(e); DragStarted?.Invoke(); }
  public override void OnEndDrag(PointerEventData e) { if(e.button!=PointerEventData.InputButton.Left)return; base.OnEndDrag(e); DragFinished?.Invoke(); }
  public override void OnScroll(PointerEventData e) { base.OnScroll(e); WheelMoved?.Invoke(); }
 }
}
