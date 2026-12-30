using System.Collections.Generic;
using UnityEngine;

namespace MarketCrash.Audio
{
    /// <summary>What always plays: music for day and night, and birds, crickets, wind and rain to suit the time and weather.</summary>
    public class Soundscape : MonoBehaviour
    {
        private const float FadeSeconds = 3f;
        private const float MusicVolume = 0.17f;
        private const float BirdsVolume = 0.13f;
        private const float CricketsVolume = 0.08f;
        private const float BreezeVolume = 0.07f;
        private const float WindVolume = 0.14f;
        private const float RainVolume = 0.26f;

        [SerializeField] private SoundBank bank;

        private readonly List<Layer> layers = new List<Layer>();
        private Layer day;
        private Layer night;
        private Layer birds;
        private Layer crickets;
        private Layer wind;
        private Layer rain;

        private class Layer
        {
            public AudioSource Source;
            public bool IsMusic;
            public float Volume;
        }

        public void Configure(SoundBank soundBank) => bank = soundBank;

        /// <param name="rainAmount">0 is dry, 1 the heaviest rain.</param>
        /// <param name="windAmount">1 is a breeze.</param>
        public void Show(bool isNight, float rainAmount, float windAmount)
        {
            var dry = Mathf.Clamp01(1f - rainAmount * 2f);
            day.Volume = isNight ? 0f : MusicVolume;
            night.Volume = isNight ? MusicVolume : 0f;
            birds.Volume = isNight ? 0f : BirdsVolume * dry;
            crickets.Volume = isNight ? CricketsVolume * dry : 0f;
            wind.Volume = BreezeVolume + WindVolume * Mathf.Max(0f, windAmount - 1f);
            rain.Volume = RainVolume * Mathf.Sqrt(rainAmount);
        }

        private void Awake()
        {
            day = Add(bank.dayMusic, true);
            night = Add(bank.nightMusic, true);
            birds = Add(bank.birds, false);
            crickets = Add(bank.crickets, false);
            wind = Add(bank.wind, false);
            rain = Add(bank.rain, false);
            Show(false, 0f, 1f);
        }

        private Layer Add(AudioClip clip, bool isMusic)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            var layer = new Layer { Source = source, IsMusic = isMusic };
            layers.Add(layer);
            return layer;
        }

        /// <summary>Layers nobody hears are paused, so they cost nothing and carry on where they were.</summary>
        private void Update()
        {
            foreach (var layer in layers)
            {
                var source = layer.Source;
                var target = (layer.IsMusic ? SoundPlayer.MusicOn : SoundPlayer.SoundsOn) ? layer.Volume : 0f;
                if (target > 0f && !source.isPlaying) source.Play();
                source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime / FadeSeconds * Mathf.Max(target, MusicVolume));
                if (target <= 0f && source.volume <= 0f && source.isPlaying) source.Pause();
            }
        }
    }
}
