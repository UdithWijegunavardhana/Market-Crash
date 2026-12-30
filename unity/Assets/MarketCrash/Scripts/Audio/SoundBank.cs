using System;
using UnityEngine;

namespace MarketCrash.Audio
{
    /// <summary>Short sounds the game can play.</summary>
    public enum Sound
    {
        Tap,
        Refuse,
        Confirm,
        Plant,
        Harvest,
        Coins,
        Build,
        Bell,
        LevelUp,
        Hen,
        Sheep,
        Cow,
        Thunder,
        Crash,
    }

    /// <summary>Every recording in the game, and how loud each is played.</summary>
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public struct Effect
        {
            public Sound sound;
            [Tooltip("One is picked at random each time.")]
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume;
            [Tooltip("Seconds to play from a random place in a long recording. 0 plays all of it.")]
            public float excerpt;
        }

        public Effect[] effects;
        public AudioClip dayMusic;
        public AudioClip nightMusic;
        public AudioClip birds;
        public AudioClip crickets;
        public AudioClip wind;
        public AudioClip rain;
    }
}
