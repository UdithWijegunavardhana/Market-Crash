using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarketCrash.World
{
    /// <summary>
    /// Lets players look around on every screen: drag to rotate and tilt, pinch or scroll to zoom, twist to
    /// turn. Gestures must start on the world, not on a panel.
    /// </summary>
    public class CameraGestures : MonoBehaviour
    {
        private const float DegreesPerScreenWidth = 200f;
        private const float DegreesPerScreenHeight = 90f;
        private const float DragThreshold = 0.015f;
        private const float ZoomPerScroll = 0.04f;

        [SerializeField] private UIDocument document;
        [SerializeField] private CameraRig rig;

        private readonly Dictionary<int, Vector2> pointers = new Dictionary<int, Vector2>();
        private VisualElement layer;
        private VisualElement root;
        private float travelled;

        /// <summary>Whether the current or last touch moved the camera, so its release is not a tap.</summary>
        public bool WasDrag => travelled > DragThreshold;

        public void Configure(UIDocument uiDocument, CameraRig cameraRig)
        {
            document = uiDocument;
            rig = cameraRig;
        }

        private void Start()
        {
            layer = document.rootVisualElement.Q("tags");
            root = layer.panel.visualTree;
            layer.RegisterCallback<PointerDownEvent>(OnDown);
            layer.RegisterCallback<WheelEvent>(OnWheel);
            root.RegisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerCancelEvent>(OnCancel, TrickleDown.TrickleDown);
        }

        private void OnDestroy()
        {
            if (root == null) return;
            layer.UnregisterCallback<PointerDownEvent>(OnDown);
            layer.UnregisterCallback<WheelEvent>(OnWheel);
            root.UnregisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            root.UnregisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            root.UnregisterCallback<PointerCancelEvent>(OnCancel, TrickleDown.TrickleDown);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) pointers.Clear();
        }

        private void OnDown(PointerDownEvent down)
        {
            if (pointers.Count == 0) travelled = 0f;
            pointers[down.pointerId] = down.position;
        }

        private void OnUp(PointerUpEvent up) => pointers.Remove(up.pointerId);

        private void OnCancel(PointerCancelEvent cancel) => pointers.Remove(cancel.pointerId);

        private void OnWheel(WheelEvent wheel) => rig.Look(0f, 0f, Mathf.Exp(wheel.delta.y * ZoomPerScroll));

        private void OnMove(PointerMoveEvent move)
        {
            if (!pointers.TryGetValue(move.pointerId, out var before)) return;
            Vector2 now = move.position;
            var size = root.layout.size;
            travelled += (now - before).magnitude / size.x;
            pointers[move.pointerId] = now;
            if (!WasDrag) return;

            if (pointers.Count == 1)
            {
                var step = now - before;
                rig.Look(step.x / size.x * DegreesPerScreenWidth, step.y / size.y * DegreesPerScreenHeight, 1f);
                return;
            }
            var other = pointers.First(pointer => pointer.Key != move.pointerId).Value;
            var from = before - other;
            var to = now - other;
            if (from.magnitude < 1f || to.magnitude < 1f) return;
            rig.Look(Vector2.SignedAngle(from, to), 0f, from.magnitude / to.magnitude);
        }
    }
}
