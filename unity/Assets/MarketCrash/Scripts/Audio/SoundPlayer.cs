using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MarketCrash.Audio
{
    /// <summary>Plays short sounds, and remembers whether the player wants sounds and music. Silent when the scene has no player.</summary>
    public class SoundPlayer : MonoBehaviour
    {
        private const string SoundsPref = "party.sounds";
        private const string MusicPref = "party.music";
        private const int Voices = 8;
        private const float PitchStray = 0.06f;
        private const float SameSoundGap = 0.06f;
        private const float ExcerptFade = 0.25f;

        [SerializeField] private SoundBank bank;

        private readonly Dictionary<Sound, SoundBank.Effect> effects = new Dictionary<Sound, SoundBank.Effect>();
        private readonly Dictionary<Sound, float> lastPlayed = new Dictionary<Sound, float>();
        private readonly List<Voice> voices = new List<Voice>();

        private static SoundPlayer instance;

        private class Voice
        {
            public AudioSource Source;
            public float Volume;
            public float EndsAt;
        }

        public static bool SoundsOn
        {
            get => PlayerPrefs.GetInt(SoundsPref, 1) == 1;
            set => PlayerPrefs.SetInt(SoundsPref, value ? 1 : 0);
        }

        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt(MusicPref, 1) == 1;
            set => PlayerPrefs.SetInt(MusicPref, value ? 1 : 0);
        }

        public void Configure(SoundBank soundBank) => bank = soundBank;

        /// <param name="loudness">Factor on the usual volume, for sounds further away.</param>
        public static void Play(Sound sound, float loudness = 1f)
        {
            if (instance != null && SoundsOn) instance.PlayNow(sound, loudness);
        }

        private void Awake()
        {
            instance = this;
            foreach (var effect in bank.effects) effects[effect.sound] = effect;
            for (var i = 0; i < Voices; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                voices.Add(new Voice { Source = source });
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void PlayNow(Sound sound, float loudness)
        {
            if (!effects.TryGetValue(sound, out var effect)) return;
            if (lastPlayed.TryGetValue(sound, out var last) && Time.unscaledTime - last < SameSoundGap) return;
            lastPlayed[sound] = Time.unscaledTime;

            var voice = voices.FirstOrDefault(free => !free.Source.isPlaying) ?? voices.OrderBy(busy => busy.EndsAt).First();
            var clip = effect.clips[Random.Range(0, effect.clips.Length)];
            var isExcerpt = effect.excerpt > 0f && clip.length > effect.excerpt;
            voice.Volume = effect.volume * loudness;
            voice.EndsAt = Time.unscaledTime + (isExcerpt ? effect.excerpt : clip.length);
            voice.Source.clip = clip;
            voice.Source.volume = voice.Volume;
            voice.Source.pitch = 1f + Random.Range(-PitchStray, PitchStray);
            voice.Source.time = isExcerpt ? Random.Range(0f, clip.length - effect.excerpt) : 0f;
            voice.Source.Play();
        }

        private void Update()
        {
            foreach (var voice in voices)
            {
                if (!voice.Source.isPlaying) continue;
                var left = voice.EndsAt - Time.unscaledTime;
                if (left < ExcerptFade && voice.Source.time + ExcerptFade < voice.Source.clip.length) voice.Source.volume = voice.Volume * Mathf.Clamp01(left / ExcerptFade);
                if (left <= 0f && voice.Source.volume <= 0f) voice.Source.Stop();
            }
        }
    }
}
