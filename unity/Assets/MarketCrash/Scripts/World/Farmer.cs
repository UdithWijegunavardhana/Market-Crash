using System;
using System.Linq;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>A player's character: walks to where the current stage needs it, then plays a mood.</summary>
    public class Farmer : MonoBehaviour
    {
        public enum Mood
        {
            Idle,
            Work,
            Cheer,
            Sulk,
        }

        /// <summary>A hat, with the ribbon that takes the color of the farmer.</summary>
        [Serializable]
        public struct Hat
        {
            public string id;
            public GameObject model;
            public Renderer band;
        }

        private const float GreetSeconds = 2f;
        private const float TapWidth = 1f;
        private const float ArriveDistance = 0.05f;
        private const float TurnSpeed = 10f;
        private const float MinSpeed = 2.6f;
        private const float MaxTravelSeconds = 2.5f;
        private const float BlendSeconds = 0.2f;
        private const float StrideSpeed = 2.6f;

        [SerializeField] private Animator animator;
        [Tooltip("The first one is worn by default.")]
        [SerializeField] private Hat[] hats;
        [SerializeField] private float tagHeight = 2.05f;

        [Tooltip("For somebody who is not a player: the hat and the color of its ribbon.")]
        [SerializeField] private string ownHat;
        [SerializeField] private Color ownColor = Color.white;

        private Vector3 target;
        private Vector3 facing = Vector3.forward;
        private Mood mood;
        private float speed;
        private string playing;
        private bool placed;
        private float greetUntil;

        public Vector3 TagPosition => transform.position + Vector3.up * tagHeight;

        public bool IsWalking => (target - transform.position).magnitude > ArriveDistance;

        public void Configure(Animator characterAnimator, Hat[] wardrobe)
        {
            animator = characterAnimator;
            hats = wardrobe;
            Wear(null);
        }

        /// <param name="hatId">Null or unknown ids are the straw hat.</param>
        public void Wear(string hatId)
        {
            var worn = Mathf.Max(0, Array.FindIndex(hats, hat => hat.id == hatId));
            for (var i = 0; i < hats.Length; i++) hats[i].model.SetActive(i == worn);
        }

        /// <summary>For somebody who is not a player, and always looks the same.</summary>
        public void DressFor(string hatId, Color color)
        {
            ownHat = hatId;
            ownColor = color;
            Wear(hatId);
        }

        private void Awake()
        {
            if (string.IsNullOrEmpty(ownHat)) return;
            Wear(ownHat);
            SetColor(ownColor);
        }

        public void SetColor(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            foreach (var band in hats.Select(hat => hat.band)) band.SetPropertyBlock(block);
        }

        /// <summary>Walks there. The first call places the farmer without walking.</summary>
        public void GoTo(Vector3 position, Vector3 lookDirection, Mood arrivalMood)
        {
            mood = arrivalMood;
            facing = lookDirection;
            if (placed && target == position) return;
            target = position;
            speed = Mathf.Max(MinSpeed, Vector3.Distance(transform.position, position) / MaxTravelSeconds);
            if (placed) return;
            PlaceAt(position, lookDirection);
        }

        /// <summary>Stands there at once, without walking.</summary>
        public void PlaceAt(Vector3 position, Vector3 lookDirection)
        {
            placed = true;
            target = position;
            facing = lookDirection;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookDirection));
        }

        /// <summary>Cheers for a moment, then goes back to the current mood.</summary>
        public void Greet() => greetUntil = Time.time + GreetSeconds;

        public bool IsHit(Ray ray) =>
            new Bounds(transform.position + Vector3.up * tagHeight / 2f, new Vector3(TapWidth, tagHeight, TapWidth)).IntersectRay(ray);

        private void Update()
        {
            var offset = target - transform.position;
            var walking = IsWalking;
            if (walking) transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

            var direction = walking ? new Vector3(offset.x, 0f, offset.z) : facing;
            if (direction.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), TurnSpeed * Time.deltaTime);

            Play(walking ? "Walk" : (Time.time < greetUntil ? Mood.Cheer : mood).ToString());
            animator.speed = walking ? Mathf.Clamp(speed / StrideSpeed, 1f, 2f) : 1f;
        }

        private void Play(string state)
        {
            if (playing == state) return;
            playing = state;
            animator.CrossFadeInFixedTime(state, BlendSeconds);
        }
    }
}
