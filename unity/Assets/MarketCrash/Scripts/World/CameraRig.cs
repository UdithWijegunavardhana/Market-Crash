using System;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Moves the camera smoothly between shots, framing each for the screen's shape. Players can look around within a shot.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        [Serializable]
        public struct Shot
        {
            public Vector3 focus;
            [Tooltip("From the focus towards the camera.")]
            public Vector3 direction;
            [Tooltip("World units that must fit across the screen.")]
            public float width;
            [Tooltip("How far above the middle of the screen the focus sits, as a fraction of its height. Leaves room for the panel below.")]
            public float lift;
            [Tooltip("World units that must fit in the free area between the panels. 0 ignores the panels; otherwise lift is ignored.")]
            public float height;
            /// <summary>From the focus to what matters most in the shot. The view closes in on it as the player turns or zooms in.</summary>
            [NonSerialized] public Vector3 interest;
        }

        private const float MinHeightPerWidth = 0.8f;
        private const float MoveSeconds = 0.75f;
        private const float LookSeconds = 0.08f;
        private const float LookHoldSeconds = 0.6f;
        private const float MinElevation = 12f;
        private const float MaxElevation = 78f;
        private const float MinZoom = 0.4f;
        private const float MaxZoom = 1.8f;
        private const float TurnToInterest = 40f;
        private const float ZoomToInterest = 0.35f;
        private const float DriftDegrees = 1.6f;
        private const float DriftSpeed = 0.35f;

        private Camera view;
        private Shot shot;
        private Vector3 position;
        private Vector3 velocity;
        private Quaternion rotation;
        private bool placed;
        private float yaw;
        private float tilt;
        private float zoom = 1f;
        private float lastLook = float.NegativeInfinity;

        public Camera View => view;

        /// <summary>Part of the screen no panel covers: top and bottom edge, as fractions from the top.</summary>
        public Vector2 FreeArea { get; set; } = new Vector2(0f, 1f);

        private void Awake() => view = GetComponent<Camera>();

        /// <summary>Changes the player's view of the current shot. It resets when the camera goes somewhere else.</summary>
        /// <param name="turnBy">Degrees around the focus.</param>
        /// <param name="tiltBy">Degrees up.</param>
        /// <param name="zoomBy">Factor on the distance: below 1 moves closer.</param>
        public void Look(float turnBy, float tiltBy, float zoomBy)
        {
            var elevation = ElevationOf(shot.direction);
            yaw += turnBy;
            tilt = Mathf.Clamp(tilt + tiltBy, MinElevation - elevation, MaxElevation - elevation);
            zoom = Mathf.Clamp(zoom * zoomBy, MinZoom, MaxZoom);
            lastLook = Time.time;
        }

        public void Frame(Shot next)
        {
            if (next.focus != shot.focus)
            {
                yaw = 0f;
                tilt = 0f;
                zoom = 1f;
                lastLook = float.NegativeInfinity;
            }
            shot = next;
            if (placed) return;
            placed = true;
            (position, rotation) = PoseOf(shot);
        }

        private void LateUpdate()
        {
            if (!placed) return;
            var (targetPosition, targetRotation) = PoseOf(shot);
            var seconds = Time.time - lastLook < LookHoldSeconds ? LookSeconds : MoveSeconds;
            position = Vector3.SmoothDamp(position, targetPosition, ref velocity, seconds);
            rotation = Quaternion.Slerp(rotation, targetRotation, 1f - Mathf.Exp(-Time.deltaTime * 2.2f / seconds));
            transform.SetPositionAndRotation(position, rotation);
        }

        private (Vector3, Quaternion) PoseOf(Shot target)
        {
            var halfHeight = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var visibleHeight = Mathf.Max(target.width / view.aspect, target.width * MinHeightPerWidth);
            var lift = target.lift;
            if (target.height > 0f)
            {
                visibleHeight = Mathf.Max(visibleHeight, target.height / (FreeArea.y - FreeArea.x));
                lift = 0.5f - (FreeArea.x + FreeArea.y) / 2f;
            }
            var distance = zoom * visibleHeight / (2f * halfHeight);
            var drift = Quaternion.Euler(0f, Mathf.Sin(Time.time * DriftSpeed) * DriftDegrees, 0f);
            var direction = target.direction.normalized;
            var side = Vector3.Cross(direction, Vector3.up).normalized;
            direction = Quaternion.Euler(0f, yaw, 0f) * drift * Quaternion.AngleAxis(tilt, side) * direction;
            var pitch = Mathf.Atan(2f * lift * halfHeight) * Mathf.Rad2Deg;
            var closeness = Mathf.Clamp01(Mathf.Max(Mathf.Abs(yaw) / TurnToInterest, (1f - zoom) / ZoomToInterest));
            var focus = target.focus + target.interest * Mathf.SmoothStep(0f, 1f, closeness);
            return (focus + direction * distance, Quaternion.LookRotation(-direction) * Quaternion.Euler(pitch, 0f, 0f));
        }

        private static float ElevationOf(Vector3 direction) => Mathf.Asin(direction.normalized.y) * Mathf.Rad2Deg;
    }
}
