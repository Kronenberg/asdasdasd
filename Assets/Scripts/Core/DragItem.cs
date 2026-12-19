using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Axiom.Core
{
    /// <summary>
    /// Makes a UI element draggable inside Area. The element must be a direct child of Area
    /// (anchored to its centre) and have a graphic with raycastTarget enabled.
    /// </summary>
    public class DragItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform Area;
        public bool Locked;
        public Action<DragItem> Dropped;
        public Action<DragItem> Moved;

        RectTransform rt;
        Vector2 grabOffset;
        bool dragging;

        public RectTransform Rect => rt != null ? rt : (rt = (RectTransform)transform);

        public void OnBeginDrag(PointerEventData e)
        {
            if (Locked) return;
            dragging = true;
            Tween.Stop(Rect, "pos"); // cancel any fly-in / fly-back animation
            Rect.SetAsLastSibling();
            // Offset from where the button went down, not from where the drag threshold was crossed:
            // otherwise a quick flick leaves the card lagging behind the pointer.
            if (ToLocal(e.pressPosition, e, out var p)) grabOffset = Rect.anchoredPosition - p;
            if (ToLocal(e.position, e, out var now)) Rect.anchoredPosition = now + grabOffset;
            Tween.ScaleTo(Rect, 1.12f);
            Sfx.Pick();
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging) return;
            if (ToLocal(e.position, e, out var p)) Rect.anchoredPosition = p + grabOffset;
            Moved?.Invoke(this);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            Tween.ScaleTo(Rect, 1f);
            Sfx.Drop();
            Dropped?.Invoke(this);
        }

        bool ToLocal(Vector2 screenPos, PointerEventData e, out Vector2 p)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, screenPos, e.pressEventCamera, out p);
        }
    }
}
