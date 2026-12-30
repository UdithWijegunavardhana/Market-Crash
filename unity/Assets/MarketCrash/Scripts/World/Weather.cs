using System;
using System.Linq;
using MarketCrash.Audio;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Shows a kind of weather: changes the light and the wind, and adds rain and lightning.</summary>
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
            [Tooltip("How far plants bend. 1 is a breeze.")]
            public float wind;
        }

        private const float Breeze = 1f;
        private const float WindChangeSeconds = 2f;
        private const float DaySky = 0.9f;
        private static readonly int Wind = Shader.PropertyToID("_Wind");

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
        private float wind = Breeze;
        private float windTime;

        public void Configure(Look[] weatherLooks, ParticleSystem[] rainParts, Light lightningLight)
        {
            looks = weatherLooks;
            rain = rainParts;
            lightning = lightningLight;
        }

        /// <summary>0 is dry, 1 the heaviest rain.</summary>
        public float Rain => current.rain;

        /// <summary>1 is a breeze.</summary>
        public float WindNow => wind;

        public static bool IsWet(string kind) => kind == "rain" || kind == "storm";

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
            var tint = current.tint * Mathf.Min(1f, mood.sky.maxColorComponent / DaySky);
            mood.sunIntensity *= current.sun;
            mood.exposure *= current.exposure;
            mood.sun = Color.Lerp(mood.sun, current.tint, current.tintAmount);
            mood.sky = Color.Lerp(mood.sky, tint, current.tintAmount);
            mood.horizon = Color.Lerp(mood.horizon, tint, current.tintAmount);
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
            wind = Mathf.MoveTowards(wind, current.kind == null ? Breeze : current.wind, Time.deltaTime / WindChangeSeconds);
            windTime += Time.deltaTime * (0.8f + 0.6f * wind);
            Shader.SetGlobalVector(Wind, new Vector4(wind, windTime));
            var sinceFlash = Time.time - nextFlash;
            var flashes = current.lightning && sinceFlash >= 0f && sinceFlash < FlashSeconds;
            if (flashes && !lightning.enabled) SoundPlayer.Play(Sound.Thunder);
            lightning.enabled = flashes;
            if (lightning.enabled) lightning.intensity = lightningIntensity * (1f - sinceFlash / FlashSeconds);
            else if (sinceFlash >= FlashSeconds) nextFlash = Time.time + UnityEngine.Random.Range(MinFlashGap, MaxFlashGap);
        }
    }
}
