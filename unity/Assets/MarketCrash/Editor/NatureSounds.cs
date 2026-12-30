using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MarketCrash.EditorTools
{
    /// <summary>Makes the sounds of nature out of noise and tones: rain, wind, birds, crickets and thunder. And the thump of a price that crashes.</summary>
    public static class NatureSounds
    {
        public const string Folder = "Assets/MarketCrash/Audio/Generated/";
        private const int Rate = 22050;
        private const float LoopBlend = 1f;

        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            Loop("rain", 9f, Rain);
            Loop("wind", 16f, Wind);
            Loop("birds", 24f, Birds);
            Loop("crickets", 8f, Crickets);
            Save("thunder", Thunder(5f));
            Save("crash", Crash(1.4f));
            AssetDatabase.Refresh();
        }

        private static float[] Rain(int length, System.Random dice)
        {
            var wash = LowPass(HighPass(Noise(length, dice), 700f), 5200f);
            var body = LowPass(Noise(length, dice), 420f);
            var sound = new float[length];
            for (var i = 0; i < length; i++) sound[i] = wash[i] * 0.5f + body[i] * 0.5f;
            for (var drop = 0; drop < length / 260; drop++)
            {
                var start = dice.Next(length);
                var pitch = 1400f + 2600f * Any(dice);
                var loud = 0.04f + 0.12f * Any(dice) * Any(dice);
                for (var i = 0; i < 260 && start + i < length; i++) sound[start + i] += Mathf.Sin(Turn(pitch, i)) * loud * Mathf.Exp(-i / 45f);
            }
            return sound;
        }

        private static float[] Wind(int length, System.Random dice)
        {
            var low = LowPass(LowPass(Noise(length, dice), 260f), 420f);
            var high = LowPass(HighPass(Noise(length, dice), 500f), 1100f);
            var sound = new float[length];
            for (var i = 0; i < length; i++)
            {
                var time = (float)i / Rate;
                var gust = Mathf.PerlinNoise(time * 0.45f, 3f);
                sound[i] = low[i] * 3f * (0.35f + gust) + high[i] * 0.5f * gust * gust;
            }
            return sound;
        }

        /// <summary>A few birds, each with its own short song, answering each other with pauses in between.</summary>
        private static float[] Birds(int length, System.Random dice)
        {
            var sound = new float[length];
            var birds = new[] { (pitch: 3100f, sweep: 900f, notes: 4, loud: 0.55f), (pitch: 4300f, sweep: -1100f, notes: 6, loud: 0.3f), (pitch: 2300f, sweep: 350f, notes: 2, loud: 0.5f) };
            var time = 0.4f;
            while (time < (float)length / Rate - 1.4f)
            {
                var bird = birds[dice.Next(birds.Length)];
                var loud = bird.loud * (0.35f + 0.65f * Any(dice));
                var at = time;
                for (var note = 0; note < bird.notes; note++)
                {
                    var seconds = 0.06f + 0.07f * Any(dice);
                    Chirp(sound, at, seconds, bird.pitch * (0.92f + 0.16f * Any(dice)), bird.sweep, loud);
                    at += seconds + 0.03f + 0.05f * Any(dice);
                }
                time += 0.7f + 1.7f * Any(dice);
            }
            return sound;
        }

        private static void Chirp(float[] sound, float at, float seconds, float pitch, float sweep, float loud)
        {
            var start = (int)(at * Rate);
            var length = (int)(seconds * Rate);
            var turn = 0f;
            for (var i = 0; i < length && start + i < sound.Length; i++)
            {
                var share = (float)i / length;
                var trill = 1f + 0.02f * Mathf.Sin(share * 38f);
                turn += 2f * Mathf.PI * (pitch + sweep * share) * trill / Rate;
                sound[start + i] += (Mathf.Sin(turn) + 0.18f * Mathf.Sin(2f * turn)) * Mathf.Sin(Mathf.PI * share) * loud;
            }
        }

        private static float[] Crickets(int length, System.Random dice)
        {
            var sound = new float[length];
            foreach (var (pitch, every, loud, shift) in new[] { (4350f, 0.62f, 0.5f, 0f), (4700f, 0.81f, 0.3f, 0.3f), (4020f, 1.07f, 0.22f, 0.55f) })
            for (var time = shift; time < (float)length / Rate; time += every * (0.96f + 0.08f * Any(dice)))
            for (var pulse = 0; pulse < 3; pulse++)
                Chirp(sound, time + pulse * 0.045f, 0.03f, pitch, 0f, loud);
            return sound;
        }

        private static float[] Thunder(float seconds)
        {
            var dice = new System.Random(5);
            var length = (int)(seconds * Rate);
            var rumble = LowPass(LowPass(Noise(length, dice), 110f), 160f);
            var crack = LowPass(Noise(length, dice), 900f);
            var sound = new float[length];
            for (var i = 0; i < length; i++)
            {
                var time = (float)i / Rate;
                var rolls = 0.45f + 0.9f * Mathf.PerlinNoise(time * 2.6f, 8f);
                sound[i] = rumble[i] * 9f * rolls * Mathf.Exp(-time * 0.75f) + crack[i] * 1.1f * Mathf.Exp(-time * 6f);
                sound[i] *= Mathf.Clamp01(time * 30f) * Mathf.Clamp01((seconds - time) * 1.5f);
            }
            return sound;
        }

        /// <summary>A tone that slides down, and a heavy thump where it lands.</summary>
        private static float[] Crash(float seconds)
        {
            const float landsAt = 0.55f;
            var length = (int)(seconds * Rate);
            var thump = LowPass(Noise(length, new System.Random(9)), 700f);
            var sound = new float[length];
            var turn = 0f;
            for (var i = 0; i < length; i++)
            {
                var time = (float)i / Rate;
                turn += 2f * Mathf.PI * Mathf.Lerp(620f, 110f, time / landsAt) / Rate;
                if (time < landsAt) sound[i] = (Mathf.Sin(turn) + 0.4f * Mathf.Sin(2f * turn)) * 0.35f * Mathf.Clamp01(time * 40f);
                else sound[i] = (Mathf.Sin(Turn(70f, i)) * 0.9f + thump[i] * 2.4f) * Mathf.Exp(-(time - landsAt) * 7f);
            }
            return sound;
        }

        /// <summary>Blends the end into the start, so nobody hears where it begins again.</summary>
        private static void Loop(string name, float seconds, Func<int, System.Random, float[]> make)
        {
            var length = (int)(seconds * Rate);
            var blend = (int)(LoopBlend * Rate);
            var longer = make(length + blend, new System.Random(name.Length * 31));
            var sound = new float[length];
            for (var i = 0; i < length; i++)
            {
                var share = Mathf.Clamp01((float)i / blend);
                sound[i] = longer[i] * Mathf.Sqrt(share) + (i < blend ? longer[length + i] * Mathf.Sqrt(1f - share) : 0f);
            }
            Save(name, sound);
        }

        private static float[] Noise(int length, System.Random dice)
        {
            var noise = new float[length];
            for (var i = 0; i < length; i++) noise[i] = Any(dice) * 2f - 1f;
            return noise;
        }

        private static float[] LowPass(float[] sound, float hertz)
        {
            var share = 1f - Mathf.Exp(-2f * Mathf.PI * hertz / Rate);
            var level = 0f;
            var soft = new float[sound.Length];
            for (var i = 0; i < sound.Length; i++) soft[i] = level += (sound[i] - level) * share;
            return soft;
        }

        private static float[] HighPass(float[] sound, float hertz)
        {
            var low = LowPass(sound, hertz);
            for (var i = 0; i < low.Length; i++) low[i] = sound[i] - low[i];
            return low;
        }

        private static float Any(System.Random dice) => (float)dice.NextDouble();

        private static float Turn(float hertz, int sample) => 2f * Mathf.PI * hertz * sample / Rate;

        /// <summary>Writes a mono 16-bit WAV file whose loudest sample is just below the limit.</summary>
        private static void Save(string name, float[] sound)
        {
            var peak = 0f;
            foreach (var sample in sound) peak = Mathf.Max(peak, Mathf.Abs(sample));
            using var file = new BinaryWriter(File.Create(Folder + name + ".wav"));
            var bytes = sound.Length * 2;
            file.Write(Encoding.ASCII.GetBytes("RIFF"));
            file.Write(36 + bytes);
            file.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            file.Write(16);
            file.Write((short)1);
            file.Write((short)1);
            file.Write(Rate);
            file.Write(Rate * 2);
            file.Write((short)2);
            file.Write((short)16);
            file.Write(Encoding.ASCII.GetBytes("data"));
            file.Write(bytes);
            foreach (var sample in sound) file.Write((short)(sample / peak * 0.9f * short.MaxValue));
        }
    }
}
