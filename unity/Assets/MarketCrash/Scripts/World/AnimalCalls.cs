using System.Collections.Generic;
using MarketCrash.Audio;
using UnityEngine;

namespace MarketCrash.World
{
    /// <summary>Lets the animals of the farm on show speak up now and then.</summary>
    public class AnimalCalls
    {
        private const float ShortestPause = 7f;
        private const float LongestPause = 18f;
        private const float FromAfar = 0.45f;

        private static readonly Dictionary<string, Sound> Voices = new Dictionary<string, Sound>
        {
            ["hen"] = Sound.Hen,
            ["sheep"] = Sound.Sheep,
            ["cow"] = Sound.Cow,
        };

        private float nextCall;

        public static void Answer(string kind, float loudness = 1f)
        {
            if (Voices.TryGetValue(kind, out var voice)) SoundPlayer.Play(voice, loudness);
        }

        /// <param name="herd">Kind of each animal.</param>
        public void Listen(IReadOnlyList<string> herd)
        {
            if (Time.time < nextCall) return;
            nextCall = Time.time + Random.Range(ShortestPause, LongestPause);
            if (herd.Count > 0) Answer(herd[Random.Range(0, herd.Count)], FromAfar);
        }
    }
}
