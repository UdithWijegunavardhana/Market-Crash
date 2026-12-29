using UnityEngine;
using UnityEngine.UIElements;
using PointerType = UnityEngine.UIElements.PointerType;

namespace MarketCrash.UI
{
    /// <summary>Lets the mouse drag a sideways scroll view, as fingers already can.</summary>
    public class DragScroll
    {
        private const float DragThreshold = 12f;

        private readonly ScrollView view;
        private float startX;
        private float startOffset;
        private bool pressed;

        private DragScroll(ScrollView view)
        {
            this.view = view;
        }

        public static void Attach(ScrollView view)
        {
            var drag = new DragScroll(view);
            view.RegisterCallback<PointerDownEvent>(drag.OnDown, TrickleDown.TrickleDown);
            view.RegisterCallback<PointerMoveEvent>(drag.OnMove, TrickleDown.TrickleDown);
            view.RegisterCallback<PointerUpEvent>(drag.OnUp, TrickleDown.TrickleDown);
            view.RegisterCallback<PointerCaptureOutEvent>(_ => drag.pressed = false);
        }

        private void OnDown(PointerDownEvent down)
        {
            if (down.pointerType != PointerType.mouse) return;
            pressed = true;
            startX = down.position.x;
            startOffset = view.scrollOffset.x;
        }

        private void OnMove(PointerMoveEvent move)
        {
            if (!pressed || move.pointerType != PointerType.mouse) return;
            if (move.pressedButtons == 0)
            {
                pressed = false;
                return;
            }
            var moved = move.position.x - startX;
            if (!view.HasPointerCapture(move.pointerId))
            {
                if (Mathf.Abs(moved) < DragThreshold) return;
                view.CapturePointer(move.pointerId);
            }
            view.scrollOffset = new Vector2(startOffset - moved, 0f);
        }

        private void OnUp(PointerUpEvent up)
        {
            pressed = false;
            if (view.HasPointerCapture(up.pointerId)) view.ReleasePointer(up.pointerId);
        }
    }
}
