using System;
using System.Linq;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Shows a kind of weather: changes the light, and adds rain and lightning.</summary>
    public class Weather : MonoBehaviour
    {
        [Serializable]
        public struct Look
        {
            public string kind;
            [Tooltip("Factor on the brightness of the sun.")]
            public float sun;
            [Tooltip("Factor on the brightness of the sky.")]
            public float exposure;
            [Tooltip("Color the sky, haze and sunlight move towards.")]
            public Color tint;
            [Range(0f, 1f)] public float tintAmount;
            [Tooltip("Share of the full rain. 0 is dry.")]
            [Range(0f, 1f)] public float rain;
            public bool lightning;
        }

        private const float FlashSeconds = 0.5f;
        private const float MinFlashGap = 6f;
        private const float MaxFlashGap = 14f;

        [SerializeField] private Look[] looks;
        [SerializeField] private ParticleSystem[] rain;
        [SerializeField] private Light lightning;
        [SerializeField] private float lightningIntensity = 0.7f;

        private float[] fullRates;
        private Look current;
        private float nextFlash;

        public void Configure(Look[] weatherLooks, ParticleSystem[] rainParts, Light lightningLight)
        {
            looks = weatherLooks;
            rain = rainParts;
            lightning = lightningLight;
        }

        /// <param name="kind">As sent by the server. Null or unknown kinds are plain, dry weather.</param>
        /// <param name="place">Where the camera looks. Rain falls around it.</param>
        public void Show(string kind, Vector3 place)
        {
            transform.position = place;
            if (kind == current.kind) return;
            current = looks.FirstOrDefault(look => look.kind == kind);
            nextFlash = Time.time + MinFlashGap;
            for (var i = 0; i < rain.Length; i++)
            {
                var emission = rain[i].emission;
                emission.rateOverTimeMultiplier = fullRates[i] * current.rain;
            }
        }

        /// <summary>The time of day as it looks in the current weather.</summary>
        public Daylight.Mood Under(Daylight.Mood mood)
        {
            if (current.kind == null) return mood;
            mood.sunIntensity *= current.sun;
            mood.exposure *= current.exposure;
            mood.sun = Color.Lerp(mood.sun, current.tint, current.tintAmount);
            mood.sky = Color.Lerp(mood.sky, current.tint, current.tintAmount);
            mood.horizon = Color.Lerp(mood.horizon, current.tint, current.tintAmount);
            return mood;
        }

        private void Awake()
        {
            fullRates = rain.Select(part => part.emission.rateOverTimeMultiplier).ToArray();
            foreach (var part in rain)
            {
                var emission = part.emission;
                emission.rateOverTimeMultiplier = 0f;
            }
            lightning.enabled = false;
        }

        private void Update()
        {
            var sinceFlash = Time.time - nextFlash;
            lightning.enabled = current.lightning && sinceFlash >= 0f && sinceFlash < FlashSeconds;
            if (lightning.enabled) lightning.intensity = lightningIntensity * (1f - sinceFlash / FlashSeconds);
            else if (sinceFlash >= FlashSeconds) nextFlash = Time.time + UnityEngine.Random.Range(MinFlashGap, MaxFlashGap);
        }
    }
}
